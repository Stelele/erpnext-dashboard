using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Shared.Mediator;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the mediator and every request/notification handler found in the configured
    /// assemblies. Behaviours are applied in registration order: the first registered is the
    /// outermost.
    /// </summary>
    public static IServiceCollection AddMediator(this IServiceCollection services, Action<MediatorConfiguration>? configure = null)
    {
        var configuration = new MediatorConfiguration();
        configure?.Invoke(configuration);

        services.TryAdd(new ServiceDescriptor(typeof(IMediator), typeof(Mediator), configuration.Lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(ISender), sp => sp.GetRequiredService<IMediator>(), configuration.Lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IPublisher), sp => sp.GetRequiredService<IMediator>(), configuration.Lifetime));

        foreach (var assembly in configuration.AssembliesToRegister.Distinct())
            RegisterHandlersFromAssembly(services, assembly, configuration.Lifetime);

        foreach (var behavior in configuration.BehaviorsToRegister)
            services.Add(behavior);

        return services;
    }

    private static void RegisterHandlersFromAssembly(IServiceCollection services, Assembly assembly, ServiceLifetime lifetime)
    {
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || type.IsInterface || type.IsGenericTypeDefinition)
                continue;

            foreach (var interfaceType in type.GetInterfaces())
            {
                if (!interfaceType.IsGenericType)
                    continue;

                var interfaceDefinition = interfaceType.GetGenericTypeDefinition();
                if (interfaceDefinition != typeof(IRequestHandler<,>) &&
                    interfaceDefinition != typeof(IRequestHandler<>) &&
                    interfaceDefinition != typeof(INotificationHandler<>))
                    continue;

                services.TryAddEnumerable(new ServiceDescriptor(interfaceType, type, lifetime));
            }
        }
    }
}
