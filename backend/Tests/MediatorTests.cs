using Microsoft.Extensions.DependencyInjection;
using Shared.Mediator;

namespace Tests;

public class MediatorTests
{
    private static ServiceProvider BuildMediator(
        Action<MediatorConfiguration>? configureMediator = null,
        Action<IServiceCollection>? configureServices = null)
    {
        var services = new ServiceCollection();
        services.AddMediator(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(MediatorTests).Assembly);
            configureMediator?.Invoke(cfg);
        });
        configureServices?.Invoke(services);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Send_returns_handler_response()
    {
        using var provider = BuildMediator();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await mediator.Send(new PingRequest("hello"));

        Assert.Equal("pong:hello", result);
    }

    [Fact]
    public async Task Send_object_dispatches_by_runtime_type()
    {
        using var provider = BuildMediator();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await mediator.Send((object)new PingRequest("boxed"));

        Assert.Equal("pong:boxed", result);
    }

    [Fact]
    public async Task Send_without_response_runs_handler()
    {
        using var provider = BuildMediator(configureServices: s => s.AddSingleton<VoidProbe>());
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        await mediator.Send(new VoidRequest());

        Assert.True(scope.ServiceProvider.GetRequiredService<VoidProbe>().Executed);
    }

    [Fact]
    public async Task Pipeline_behaviors_run_in_registration_order_first_is_outermost()
    {
        using var provider = BuildMediator(
            cfg =>
            {
                cfg.AddOpenBehavior(typeof(TraceBehaviorA<,>));
                cfg.AddOpenBehavior(typeof(TraceBehaviorB<,>));
            },
            s => s.AddSingleton<TraceRecorder>());

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        await mediator.Send(new TraceRequest());

        Assert.Equal(
            ["A:before", "B:before", "handler", "B:after", "A:after"],
            scope.ServiceProvider.GetRequiredService<TraceRecorder>().Entries);
    }

    [Fact]
    public async Task Publish_runs_every_handler_sequentially()
    {
        using var provider = BuildMediator(configureServices: s => s.AddSingleton<ConcurrencyProbe>());
        using var scope = provider.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        await publisher.Publish(new TestNotification());
        await publisher.Publish((object)new TestNotification());

        var probe = scope.ServiceProvider.GetRequiredService<ConcurrencyProbe>();
        Assert.Equal(4, probe.Completed);
        Assert.False(probe.Overlap);
    }

    [Fact]
    public async Task Send_without_registered_handler_throws()
    {
        using var provider = BuildMediator();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => mediator.Send(new UnhandledRequest()));
    }

    [Fact]
    public async Task Behavior_can_replace_the_cancellation_token()
    {
        using var provider = BuildMediator(cfg => cfg.AddOpenBehavior(typeof(TokenReplacingBehavior<,>)));
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
        var original = new CancellationTokenSource().Token;

        var tokenWasReplaced = await mediator.Send(new TokenProbeRequest(original), original);

        Assert.True(tokenWasReplaced);
    }

    [Fact]
    public async Task Send_with_covariant_response_type_fails_with_missing_handler_not_invalid_cast()
    {
        using var provider = BuildMediator();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        // Populate the wrapper cache for (PingRequest, string) first.
        Assert.Equal("pong:x", await mediator.Send(new PingRequest("x")));

        // IRequest<out TResponse> is covariant, so this compiles; there is no
        // IRequestHandler<PingRequest, object> registered.
        await Assert.ThrowsAsync<InvalidOperationException>(() => mediator.Send<object>(new PingRequest("x")));
    }

    [Fact]
    public void AddOpenBehavior_rejects_closed_generic_types()
    {
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() =>
            services.AddMediator(cfg => cfg.AddOpenBehavior(typeof(TraceBehaviorA<TraceRequest, string>))));
    }

    // ---- handlers and requests used by the tests ----

    public sealed record PingRequest(string Payload) : IRequest<string>;

    public sealed class PingRequestHandler : IRequestHandler<PingRequest, string>
    {
        public Task<string> Handle(PingRequest request, CancellationToken cancellationToken) =>
            Task.FromResult($"pong:{request.Payload}");
    }

    public sealed class VoidProbe
    {
        public bool Executed { get; set; }
    }

    public sealed record VoidRequest : IRequest;

    public sealed class VoidRequestHandler(VoidProbe probe) : IRequestHandler<VoidRequest>
    {
        public Task Handle(VoidRequest request, CancellationToken cancellationToken)
        {
            probe.Executed = true;
            return Task.CompletedTask;
        }
    }

    public sealed class TraceRecorder
    {
        public List<string> Entries { get; } = [];
    }

    public sealed record TraceRequest : IRequest<string>;

    public sealed class TraceRequestHandler(TraceRecorder recorder) : IRequestHandler<TraceRequest, string>
    {
        public Task<string> Handle(TraceRequest request, CancellationToken cancellationToken)
        {
            recorder.Entries.Add("handler");
            return Task.FromResult("done");
        }
    }

    public sealed class TraceBehaviorA<TRequest, TResponse>(TraceRecorder recorder) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            recorder.Entries.Add("A:before");
            var response = await next(cancellationToken);
            recorder.Entries.Add("A:after");
            return response;
        }
    }

    public sealed class TraceBehaviorB<TRequest, TResponse>(TraceRecorder recorder) : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            recorder.Entries.Add("B:before");
            var response = await next(cancellationToken);
            recorder.Entries.Add("B:after");
            return response;
        }
    }

    public sealed class ConcurrencyProbe
    {
        public bool InHandler { get; set; }
        public bool Overlap { get; set; }
        public int Completed { get; set; }
    }

    public sealed record TestNotification : INotification;

    public sealed class TestNotificationHandlerA(ConcurrencyProbe probe) : INotificationHandler<TestNotification>
    {
        public async Task Handle(TestNotification notification, CancellationToken cancellationToken)
        {
            if (probe.InHandler) probe.Overlap = true;
            probe.InHandler = true;
            await Task.Delay(20, cancellationToken);
            probe.InHandler = false;
            probe.Completed++;
        }
    }

    public sealed class TestNotificationHandlerB(ConcurrencyProbe probe) : INotificationHandler<TestNotification>
    {
        public async Task Handle(TestNotification notification, CancellationToken cancellationToken)
        {
            if (probe.InHandler) probe.Overlap = true;
            probe.InHandler = true;
            await Task.Delay(20, cancellationToken);
            probe.InHandler = false;
            probe.Completed++;
        }
    }

    public sealed record UnhandledRequest : IRequest<string>;

    public sealed record TokenProbeRequest(CancellationToken Expected) : IRequest<bool>;

    public sealed class TokenProbeRequestHandler : IRequestHandler<TokenProbeRequest, bool>
    {
        public Task<bool> Handle(TokenProbeRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(cancellationToken != request.Expected);
    }

    public sealed class TokenReplacingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken) =>
            next(new CancellationTokenSource().Token);
    }
}
