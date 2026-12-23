using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Mediator;

/// <summary>
/// Default mediator implementation relying on single- and multi-instance delegates for resolving handlers.
/// </summary>
public sealed class Mediator(IServiceProvider serviceProvider) : IMediator
{
    private static readonly ConcurrentDictionary<(Type RequestType, Type ResponseType), RequestHandlerBase> RequestHandlers = new();
    private static readonly ConcurrentDictionary<Type, RequestHandlerBase> VoidRequestHandlers = new();
    private static readonly ConcurrentDictionary<Type, NotificationHandlerWrapper> NotificationHandlers = new();

    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var handler = (RequestHandlerWrapper<TResponse>)RequestHandlers.GetOrAdd(
            (request.GetType(), typeof(TResponse)),
            static key => CreateWrapper(
                typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(key.RequestType, key.ResponseType),
                key.RequestType));

        return handler.Handle(request, _serviceProvider, cancellationToken);
    }

    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
        where TRequest : IRequest
    {
        ArgumentNullException.ThrowIfNull(request);

        var handler = (RequestHandlerWrapper)VoidRequestHandlers.GetOrAdd(
            request.GetType(),
            static requestType => CreateWrapper(
                typeof(RequestHandlerWrapperImpl<>).MakeGenericType(requestType),
                requestType));

        return handler.Handle(request, _serviceProvider, cancellationToken);
    }

    public Task<object?> Send(object request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();
        var requestInterfaceType = requestType.GetInterfaces()
            .FirstOrDefault(static i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>));

        if (requestInterfaceType is null)
        {
            if (!typeof(IRequest).IsAssignableFrom(requestType))
                throw new ArgumentException($"{requestType.Name} does not implement {nameof(IRequest)}", nameof(request));

            var voidHandler = (RequestHandlerWrapper)VoidRequestHandlers.GetOrAdd(
                requestType,
                static type => CreateWrapper(
                    typeof(RequestHandlerWrapperImpl<>).MakeGenericType(type),
                    type));

            return AwaitAsObject(voidHandler.Handle((IRequest)request, _serviceProvider, cancellationToken));
        }

        var responseType = requestInterfaceType.GetGenericArguments()[0];
        var handler = RequestHandlers.GetOrAdd(
            (requestType, responseType),
            static key => CreateWrapper(
                typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(key.RequestType, key.ResponseType),
                key.RequestType));

        return handler.Handle(request, _serviceProvider, cancellationToken);
    }

    private static RequestHandlerBase CreateWrapper(Type wrapperType, Type requestType) =>
        (RequestHandlerBase)(Activator.CreateInstance(wrapperType)
            ?? throw new InvalidOperationException($"Could not create wrapper type for {requestType}"));

    private static async Task<object?> AwaitAsObject(Task<Unit> task) =>
        await task.ConfigureAwait(false);

    public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(notification);

        return PublishNotification(notification, cancellationToken);
    }

    public Task Publish(object notification, CancellationToken cancellationToken = default) =>
        notification switch
        {
            null => throw new ArgumentNullException(nameof(notification)),
            INotification instance => PublishNotification(instance, cancellationToken),
            _ => throw new ArgumentException($"{nameof(notification)} does not implement {nameof(INotification)}")
        };

    private Task PublishNotification(INotification notification, CancellationToken cancellationToken)
    {
        var handler = NotificationHandlers.GetOrAdd(notification.GetType(), static notificationType =>
        {
            var wrapperType = typeof(NotificationHandlerWrapperImpl<>).MakeGenericType(notificationType);
            return (NotificationHandlerWrapper)(Activator.CreateInstance(wrapperType)
                ?? throw new InvalidOperationException($"Could not create wrapper for {notificationType}"));
        });

        return handler.Handle(notification, _serviceProvider, cancellationToken);
    }
}

internal abstract class RequestHandlerBase
{
    public abstract Task<object?> Handle(object request, IServiceProvider serviceProvider, CancellationToken cancellationToken);
}

internal abstract class RequestHandlerWrapper<TResponse> : RequestHandlerBase
{
    public abstract Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken cancellationToken);
}

internal abstract class RequestHandlerWrapper : RequestHandlerBase
{
    public abstract Task<Unit> Handle(IRequest request, IServiceProvider serviceProvider, CancellationToken cancellationToken);
}

internal sealed class RequestHandlerWrapperImpl<TRequest, TResponse> : RequestHandlerWrapper<TResponse>
    where TRequest : IRequest<TResponse>
{
    public override async Task<object?> Handle(object request, IServiceProvider serviceProvider, CancellationToken cancellationToken) =>
        await Handle((IRequest<TResponse>)request, serviceProvider, cancellationToken).ConfigureAwait(false);

    public override Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        Task<TResponse> Handler(CancellationToken t = default) =>
            serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>()
                .Handle((TRequest)request, t == default ? cancellationToken : t);

        return serviceProvider
            .GetServices<IPipelineBehavior<TRequest, TResponse>>()
            .Reverse()
            .Aggregate((RequestHandlerDelegate<TResponse>)Handler,
                (next, pipeline) => t => pipeline.Handle((TRequest)request, next, t == default ? cancellationToken : t))();
    }
}

internal sealed class RequestHandlerWrapperImpl<TRequest> : RequestHandlerWrapper
    where TRequest : IRequest
{
    public override async Task<object?> Handle(object request, IServiceProvider serviceProvider, CancellationToken cancellationToken) =>
        await Handle((IRequest)request, serviceProvider, cancellationToken).ConfigureAwait(false);

    public override Task<Unit> Handle(IRequest request, IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        async Task<Unit> Handler(CancellationToken t = default)
        {
            await serviceProvider.GetRequiredService<IRequestHandler<TRequest>>()
                .Handle((TRequest)request, t == default ? cancellationToken : t);

            return Unit.Value;
        }

        return serviceProvider
            .GetServices<IPipelineBehavior<TRequest, Unit>>()
            .Reverse()
            .Aggregate((RequestHandlerDelegate<Unit>)Handler,
                (next, pipeline) => t => pipeline.Handle((TRequest)request, next, t == default ? cancellationToken : t))();
    }
}

internal abstract class NotificationHandlerWrapper
{
    public abstract Task Handle(INotification notification, IServiceProvider serviceProvider, CancellationToken cancellationToken);
}

internal sealed class NotificationHandlerWrapperImpl<TNotification> : NotificationHandlerWrapper
    where TNotification : INotification
{
    public override Task Handle(INotification notification, IServiceProvider serviceProvider, CancellationToken cancellationToken) =>
        PublishSequentially(
            serviceProvider.GetServices<INotificationHandler<TNotification>>(),
            (TNotification)notification,
            cancellationToken);

    private static async Task PublishSequentially(
        IEnumerable<INotificationHandler<TNotification>> handlers,
        TNotification notification,
        CancellationToken cancellationToken)
    {
        foreach (var handler in handlers)
            await handler.Handle(notification, cancellationToken).ConfigureAwait(false);
    }
}
