using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;

namespace ActionBridge;

/// <summary>
/// ActionBridge 등록 확장입니다.
/// </summary>
public static class ActionBridgeServiceCollectionExtensions
{
    /// <summary>
    /// 지정한 어셈블리에서 <see cref="IBridgeHandler{TRequest, TResponse}"/> 구현을 찾아 등록하고
    /// <see cref="IActionBridge"/> 를 사용할 수 있게 합니다.
    /// </summary>
    public static IServiceCollection AddActionBridge(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        return services.AddActionBridge(options => options.RegisterServicesFromAssemblies(assemblies));
    }

    /// <summary>
    /// ActionBridge 를 세부 옵션과 함께 등록합니다.
    /// </summary>
    /// <example>
    /// <code>
    /// services.AddActionBridge(options =>
    /// {
    ///     options.RegisterServicesFromAssemblyContaining&lt;Program&gt;();
    ///     options.AddOpenBehavior(typeof(LoggingBehavior&lt;,&gt;));
    /// });
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">한 요청에 핸들러가 둘 이상 발견된 경우.</exception>
    public static IServiceCollection AddActionBridge(this IServiceCollection services, Action<ActionBridgeOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var options = new ActionBridgeOptions();
        configure(options);

        services.TryAdd(ServiceDescriptor.Describe(typeof(IActionBridge), typeof(ActionBridge), options.BridgeLifetime));

        foreach (var assembly in options.Assemblies)
        {
            RegisterHandlers(services, assembly, options.HandlerLifetime);
        }

        foreach (var descriptor in options.BehaviorDescriptors)
        {
            services.TryAddEnumerable(descriptor);
        }

        return services;
    }

    private static void RegisterHandlers(IServiceCollection services, Assembly assembly, ServiceLifetime lifetime)
    {
        foreach (var type in GetLoadableTypes(assembly))
        {
            if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
            {
                continue;
            }

            foreach (var interfaceType in type.GetInterfaces())
            {
                if (!interfaceType.IsGenericType || interfaceType.GetGenericTypeDefinition() != typeof(IBridgeHandler<,>))
                {
                    continue;
                }

                var existing = services.FirstOrDefault(descriptor => descriptor.ServiceType == interfaceType);
                if (existing is not null)
                {
                    if (existing.ImplementationType == type)
                    {
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"'{interfaceType}' 에 대한 핸들러가 이미 '{existing.ImplementationType?.FullName}' 로 등록되어 있습니다. " +
                        $"요청 하나에는 핸들러 하나만 등록할 수 있습니다. 충돌한 타입: '{type.FullName}'");
                }

                services.Add(ServiceDescriptor.Describe(interfaceType, type, lifetime));
            }
        }
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(type => type is not null)!;
        }
    }
}
