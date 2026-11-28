using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace ActionBridge;

/// <summary>
/// ActionBridge 등록 옵션입니다.
/// </summary>
public sealed class ActionBridgeOptions
{
    internal List<Assembly> Assemblies { get; } = new();

    internal List<ServiceDescriptor> BehaviorDescriptors { get; } = new();

    /// <summary>핸들러 수명입니다. 기본값은 <see cref="ServiceLifetime.Transient"/> 입니다.</summary>
    public ServiceLifetime HandlerLifetime { get; set; } = ServiceLifetime.Transient;

    /// <summary><see cref="IActionBridge"/> 수명입니다. 기본값은 <see cref="ServiceLifetime.Scoped"/> 입니다.</summary>
    public ServiceLifetime BridgeLifetime { get; set; } = ServiceLifetime.Scoped;

    /// <summary>지정한 어셈블리에서 핸들러를 찾아 등록합니다.</summary>
    public ActionBridgeOptions RegisterServicesFromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        if (!Assemblies.Contains(assembly))
        {
            Assemblies.Add(assembly);
        }

        return this;
    }

    /// <summary>지정한 어셈블리들에서 핸들러를 찾아 등록합니다.</summary>
    public ActionBridgeOptions RegisterServicesFromAssemblies(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var assembly in assemblies)
        {
            RegisterServicesFromAssembly(assembly);
        }

        return this;
    }

    /// <summary>지정한 타입이 속한 어셈블리에서 핸들러를 찾아 등록합니다.</summary>
    public ActionBridgeOptions RegisterServicesFromAssemblyContaining<TMarker>()
        => RegisterServicesFromAssembly(typeof(TMarker).Assembly);

    /// <summary>
    /// 닫힌 제네릭 파이프라인 동작을 등록합니다. 등록 순서대로 바깥에서 안쪽으로 실행됩니다.
    /// </summary>
    public ActionBridgeOptions AddBehavior<TBehavior>(ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TBehavior : class
        => AddBehavior(typeof(TBehavior), lifetime);

    /// <summary>
    /// 닫힌 제네릭 파이프라인 동작을 등록합니다. 등록 순서대로 바깥에서 안쪽으로 실행됩니다.
    /// </summary>
    /// <exception cref="ArgumentException">IBridgeBehavior 를 구현하지 않은 타입인 경우.</exception>
    public ActionBridgeOptions AddBehavior(Type behaviorType, ServiceLifetime lifetime = ServiceLifetime.Transient)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);

        if (behaviorType.IsGenericTypeDefinition)
        {
            throw new ArgumentException($"'{behaviorType.Name}' 은(는) 개방형 제네릭입니다. AddOpenBehavior 를 사용하세요.", nameof(behaviorType));
        }

        var registered = false;
        foreach (var interfaceType in behaviorType.GetInterfaces())
        {
            if (!interfaceType.IsGenericType || interfaceType.GetGenericTypeDefinition() != typeof(IBridgeBehavior<,>))
            {
                continue;
            }

            BehaviorDescriptors.Add(ServiceDescriptor.Describe(interfaceType, behaviorType, lifetime));
            registered = true;
        }

        if (!registered)
        {
            throw new ArgumentException($"'{behaviorType.Name}' 은(는) IBridgeBehavior<,> 를 구현하지 않습니다.", nameof(behaviorType));
        }

        return this;
    }

    /// <summary>
    /// 모든 요청에 적용되는 개방형 제네릭 파이프라인 동작을 등록합니다.
    /// 예: <c>AddOpenBehavior(typeof(LoggingBehavior&lt;,&gt;))</c>
    /// </summary>
    /// <exception cref="ArgumentException">개방형 제네릭 IBridgeBehavior 구현이 아닌 경우.</exception>
    public ActionBridgeOptions AddOpenBehavior(Type openBehaviorType, ServiceLifetime lifetime = ServiceLifetime.Transient)
    {
        ArgumentNullException.ThrowIfNull(openBehaviorType);

        if (!openBehaviorType.IsGenericTypeDefinition)
        {
            throw new ArgumentException($"'{openBehaviorType.Name}' 은(는) 개방형 제네릭이 아닙니다. AddBehavior 를 사용하세요.", nameof(openBehaviorType));
        }

        var implementsBehavior = openBehaviorType.GetInterfaces()
            .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IBridgeBehavior<,>));

        if (!implementsBehavior)
        {
            throw new ArgumentException($"'{openBehaviorType.Name}' 은(는) IBridgeBehavior<,> 를 구현하지 않습니다.", nameof(openBehaviorType));
        }

        BehaviorDescriptors.Add(ServiceDescriptor.Describe(typeof(IBridgeBehavior<,>), openBehaviorType, lifetime));
        return this;
    }
}
