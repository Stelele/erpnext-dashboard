using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Mediator;

/// <summary>Configuration options for <see cref="ServiceCollectionExtensions.AddMediator"/>.</summary>
public sealed class MediatorConfiguration
{
    internal List<Assembly> AssembliesToRegister { get; } = [];

    internal List<ServiceDescriptor> BehaviorsToRegister { get; } = [];

    /// <summary>Service lifetime to register services under. Defaults to <see cref="ServiceLifetime.Transient"/>.</summary>
    public ServiceLifetime Lifetime { get; set; } = ServiceLifetime.Transient;

    /// <summary>Register handlers from the assembly containing the given type.</summary>
    public MediatorConfiguration RegisterServicesFromAssemblyContaining<T>() =>
        RegisterServicesFromAssembly(typeof(T).Assembly);

    /// <summary>Register handlers from the given assembly.</summary>
    public MediatorConfiguration RegisterServicesFromAssembly(Assembly assembly)
    {
        AssembliesToRegister.Add(assembly);

        return this;
    }

    /// <summary>Register an open generic behaviour against <see cref="IPipelineBehavior{TRequest,TResponse}"/>.</summary>
    public MediatorConfiguration AddOpenBehavior(Type openBehaviorType, ServiceLifetime serviceLifetime = ServiceLifetime.Transient)
    {
        if (!openBehaviorType.IsGenericTypeDefinition)
            throw new InvalidOperationException($"{openBehaviorType.Name} must be an open generic type");

        var implementedOpenBehaviorInterfaces = openBehaviorType.GetInterfaces()
            .Where(i => i.IsGenericType)
            .Select(i => i.GetGenericTypeDefinition())
            .Where(i => i == typeof(IPipelineBehavior<,>))
            .ToHashSet();

        if (implementedOpenBehaviorInterfaces.Count == 0)
            throw new InvalidOperationException($"{openBehaviorType.Name} must implement {typeof(IPipelineBehavior<,>).FullName}");

        BehaviorsToRegister.Add(new ServiceDescriptor(typeof(IPipelineBehavior<,>), openBehaviorType, serviceLifetime));

        return this;
    }

    /// <summary>Register a closed behaviour type against every <see cref="IPipelineBehavior{TRequest,TResponse}"/> it implements.</summary>
    public MediatorConfiguration AddBehavior<TImplementationType>(ServiceLifetime serviceLifetime = ServiceLifetime.Transient)
        where TImplementationType : class
    {
        var implementedBehaviorInterfaces = typeof(TImplementationType).GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>))
            .ToList();

        if (implementedBehaviorInterfaces.Count == 0)
            throw new InvalidOperationException($"{typeof(TImplementationType).Name} must implement {typeof(IPipelineBehavior<,>).FullName}");

        foreach (var implementedBehaviorInterface in implementedBehaviorInterfaces)
            BehaviorsToRegister.Add(new ServiceDescriptor(implementedBehaviorInterface, typeof(TImplementationType), serviceLifetime));

        return this;
    }
}
