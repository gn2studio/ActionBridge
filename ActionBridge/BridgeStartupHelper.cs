using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ActionBridge;

/// <summary>
/// 이 호스트가 직접 처리하는 기능의 Handler 를 등록한다(백엔드 코딩규칙 9장).
/// [중요] ManagedDS.Business 어셈블리 전체를 등록하지 않고 namespace 단위로 등록한다. 전체를 등록하면 이 호스트에 없는 DbContext 를 쓰는 Handler 때문에
///    Development 의 시작 검사(모든 서비스를 만들 수 있는지)에서 호스트가 뜨지 않는다
/// </summary>
public static class BridgeStartupHelper
{
    /// <summary>
    /// IActionBridge 와, 지정한 namespace(그 아래 포함)의 Handler 를 등록한다. 로컬 미리보기가 이미 IActionBridge 를 등록했으면 그대로 쓴다
    /// </summary>
    /// <param name="services">service</param>
    /// <param name="namespaces">예: "ManagedDS.Business.Features.Vocs"</param>
    /// <returns>service</returns>
    public static IServiceCollection RegisterBridgeHandlers<T>(this IServiceCollection services, params string[] namespaces)
    {
        services.TryAddScoped<IActionBridge, ActionBridge>();

        var handlers = typeof(T).Assembly.GetTypes().Where(x =>
            x.IsClass && !x.IsAbstract && x.Namespace != null &&
            namespaces.Any(ns => x.Namespace == ns || x.Namespace.StartsWith(ns + ".", StringComparison.Ordinal)) &&
            x.GetInterfaces().Any(y => y.IsGenericType && y.GetGenericTypeDefinition() == typeof(IBridgeHandler<,>)));

        foreach (var handler in handlers)
        {
            var interfaceType = handler.GetInterfaces().First(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IBridgeHandler<,>));
            services.AddTransient(interfaceType, handler);
        }

        return services;
    }
}