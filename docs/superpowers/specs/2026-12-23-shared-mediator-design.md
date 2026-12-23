# Shared Mediator Design

> **Goal:** replace MediatR 14 (commercial licence) with a small in-repo library that
> covers exactly what this backend uses, with a MediatR-compatible surface so the
> migration is a `using` swap.

## Why

```
MediatR 13+ ──► RPL-1.5 or paid licence
                 │
                 ├─ licence key in appsettings / user secrets / docker env
                 ├─ key in every test host
                 └─ upgrade path owned by a vendor
```

We use a fraction of MediatR:

| MediatR feature | Used here | Where |
|---|---|---|
| `IRequest` / `IRequest<T>` | yes | `Application/Abstractions/{Command,Query}.cs` |
| `IRequestHandler<,>` / `<>` | yes | ~30 handlers |
| `ISender.Send` | yes | ~35 endpoint call sites |
| `IMediator` | yes | most endpoints |
| `INotification` + `IPublisher.Publish` | yes | `Domain/Abstractions/Base.cs`, `DashboardDbContext.SaveChangesAsync` |
| `INotificationHandler<>` | **zero implementations** | — |
| `IPipelineBehavior<,>` | yes | validation + caching |
| `Unit` | yes | ~10 handlers |
| streams / pre-post processors / exception handlers | no | — |

## Research: the original MediatR (v12.5.0, last Apache-2.0)

Read from source, not memory. Semantics we must match:

```
ISender.Send(request)
   │
   ├─ cache lookup: request type ──► RequestHandlerWrapper<TResponse>  (static ConcurrentDictionary)
   │
   └─ wrapper.Handle(request, serviceProvider, ct)
         │
         ├─ behaviors = GetServices<IPipelineBehavior<TRequest,TResponse>>()
         │                 .Reverse()                    ◄── first registered = outermost
         │                 .Aggregate(handler, wrap)
         │
         └─ pipeline(ct) ──► behavior ──► behavior ──► handler.Handle(request, ct)
```

| Semantics | MediatR 12.5.0 behaviour (from source) |
|---|---|
| Behaviour order | `GetServices(...).Reverse().Aggregate(...)` → **first registered is outermost** |
| Handler lifetime | transient (configuration default `ServiceLifetime.Transient`) |
| Mediator lifetime | same as configuration, transient by default |
| Pipeline delegate | `delegate Task<TResponse> RequestHandlerDelegate<TResponse>(CancellationToken t = default)` |
| Cancellation token | behaviour may replace it: `t == default ? cancellationToken : t` |
| Notification publish | `ForeachAwaitPublisher` → handlers awaited **sequentially, in registration order** |
| Missing handler | `GetRequiredService` throws `InvalidOperationException` |
| `IRequest` vs `IRequest<T>` | separate markers (`IRequest : IBaseRequest`), not `IRequest<Unit>` |
| `Unit` | readonly struct, `Value`, `Task`, equality, `CompareTo` |

## Alternatives (researched)

| Library | Licence | API compatibility | Why not (this time) |
|---|---|---|---|
| MediatR 12.5.0 (pin) | Apache-2.0 | identical | no fixes or security updates, ever |
| AnyMediator | Apache-2.0 | same type names; package + namespace + registration swap | young, ~1k downloads; another dependency to own |
| Mediant | MIT | drop-in-shaped (`IRequest<T>`, `INotification`, `IPipelineBehavior<,>`) | young; ships a Result pattern we do not need |
| Mediator (martinothamar) | MIT | similar names, but `ValueTask`, different delegate, `AddMediator` in entry project, **singleton by default** (breaks scoped `DbContext` unless configured) | not a drop-in; migration touches every handler |
| FreeMediator / NanoMediator | MIT | drop-in-ish | minimal feature set, young |
| Wolverine | MIT | not compatible (middleware, message bus) | overkill for in-process CQRS |

**Chosen: own implementation inside `backend/Shared`.** The alternatives are all young,
and the used surface is ~200 lines; owning it removes the licence and the vendor risk.

## Design

```
backend/
├── Shared/                    ◄── the small shared library (namespace Shared.Mediator)
│   ├── Mediator/
│   │   ├── IRequest.cs              IBaseRequest · IRequest · IRequest<out T>
│   │   ├── INotification.cs
│   │   ├── IRequestHandler.cs      <in TRequest, TResponse> · <in TRequest>
│   │   ├── INotificationHandler.cs
│   │   ├── IPipelineBehavior.cs     + RequestHandlerDelegate<T>
│   │   ├── ISender.cs  IPublisher.cs  IMediator.cs
│   │   ├── Unit.cs
│   │   ├── Mediator.cs             implementation + cached wrappers
│   │   ├── MediatorConfiguration.cs
│   │   └── ServiceCollectionExtensions.cs
│   └── IWebApplication.cs
│
├── Domain/        ──► Shared        (INotification, Unit)
├── Infrastructure ──► Domain        (IPublisher in DbContext)
├── Application    ──► Domain, Infrastructure  (handlers, behaviors, AddMediator)
├── Endpoints      ──► Application   (ISender / IMediator)
└── Host           ──► all           (composition root)
```

Dependency direction stays acyclic: `Shared` has no project references.

### API surface (exactly what is used)

```csharp
IBaseRequest
IRequest : IBaseRequest
IRequest<out TResponse> : IBaseRequest
INotification
IRequestHandler<in TRequest, TResponse> : Handle(TRequest, CancellationToken) : Task<TResponse>
IRequestHandler<in TRequest>            : Handle(TRequest, CancellationToken) : Task
INotificationHandler<in TNotification>  : Handle(TNotification, CancellationToken) : Task
IPipelineBehavior<in TRequest, TResponse>
RequestHandlerDelegate<TResponse>(CancellationToken t = default)
ISender     : Send<TResponse>(IRequest<TResponse>) · Send<TRequest>(TRequest) · Send(object)
IPublisher  : Publish(object) · Publish<TNotification>(TNotification)
IMediator   : ISender, IPublisher
Unit
```

Explicitly **not** implemented: stream requests/behaviors, request pre/post processors,
exception handlers/actions, notification publisher strategies, generic handler
registration, custom mediator implementation type.

### Registration

```csharp
builder.Services.AddMediator(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CreateUserCommand).Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));   // outermost, as today
    cfg.AddOpenBehavior(typeof(CachePipelineBehavior<,>));
});
```

Scanning registers every concrete `IRequestHandler<,>` / `IRequestHandler<>` /
`INotificationHandler<>` with `TryAddEnumerable`, transient by default
(`cfg.Lifetime` overrides). `IMediator`, `ISender` and `IPublisher` resolve to the same
`Mediator` instance per scope.

### Parity rules baked in

```
first registered behaviour = outermost
notifications = sequential await, registration order
behaviour may pass a non-default CancellationToken to next(...)
no handler registered ──► InvalidOperationException
```

## Migration map

| Change | Files |
|---|---|
| `using MediatR;` → `using Shared.Mediator;` | 31 `.cs` files under `backend/` |
| `MediatR.IPublisher` → `Shared.Mediator.IPublisher` | `Tests/AdminSeederTests.cs` |
| Remove `MediatR` / `MediatR.Contracts` package refs | `Application`, `Infrastructure`, `Domain` `.csproj` |
| Add `Shared` project reference | `Domain` (flows transitively) |
| Replace `AddMediatR` + licence key | `Application/DependancyInjection.cs` |
| Remove licence key config | `appsettings.json`, `docker-compose.yml`, `IntegrationTestFactory.cs`, READMEs |

## Verification

- `dotnet build backend/Api.slnx`
- `dotnet test backend/Tests/Tests.csproj` (existing suite must stay green)
- New unit tests: send with response · send without response · pipeline order ·
  notification fan-out order · missing handler throws · behaviour can override the token

## Review adjudication (OCR)

Round 1 (local review, 2026-12-23):

| Finding | Disposition |
|---|---|
| `t == default ? cancellationToken : t` prevents a behaviour from deliberately passing `CancellationToken.None` to `next()` | **Not fixed.** Matches MediatR 12.5.0 exactly (`RequestHandlerWrapper.cs`). Allowing an explicit `None` needs a nullable-token delegate, which changes the API for every behaviour — out of scope. |

Round 2 (PR #18 review):

| Finding | Disposition |
|---|---|
| `RequestHandlers` cache keyed only by request runtime type; wrapper is bound to a `TResponse` or void shape | **Fixed.** Generic wrappers are cached by `(requestType, responseType)`; void requests use a separate cache. Covered by a covariance test. |
| `AddOpenBehavior` accepts a closed generic type | **Fixed.** Guard now requires `IsGenericTypeDefinition`. Covered by a test. |
| `CachePipelineBehavior` does not forward `ct` to `next()` (two call sites) | **Fixed.** Both call sites pass `ct` explicitly. |
| `t == default ? cancellationToken : t` (repeated) | **Not fixed**, same reason as round 1. The behaviour now forwards `ct`, so the practical cancellation concern is addressed without changing the delegate semantics. |
