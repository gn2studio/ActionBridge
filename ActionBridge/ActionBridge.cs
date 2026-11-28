using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;

namespace ActionBridge;

/// <summary>
/// <see cref="IActionBridge"/> 기본 구현입니다. 요청 타입마다 강타입 디스패처를 한 번만 만들어
/// 캐시하므로, 호출마다 리플렉션으로 메서드를 찾지 않습니다.
/// </summary>
public sealed class ActionBridge : IActionBridge
{
    private static readonly ConcurrentDictionary<(Type RequestType, Type ResponseType), object> DispatcherCache = new();

    private readonly IServiceProvider _serviceProvider;

    /// <summary>디스패처를 만듭니다.</summary>
    public ActionBridge(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    /// <inheritdoc />
    public Task<TResponse> SendAsync<TResponse>(IBridgeRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var dispatcher = (RequestDispatcher<TResponse>)DispatcherCache.GetOrAdd(
            (request.GetType(), typeof(TResponse)),
            static key => CreateDispatcher(key.RequestType, key.ResponseType));

        return dispatcher.DispatchAsync(_serviceProvider, request, cancellationToken);
    }

    private static object CreateDispatcher(Type requestType, Type responseType)
    {
        var dispatcherType = typeof(RequestDispatcher<,>).MakeGenericType(requestType, responseType);
        return Activator.CreateInstance(dispatcherType)
            ?? throw new InvalidOperationException($"'{requestType}' 요청의 디스패처를 생성하지 못했습니다.");
    }
}

internal abstract class RequestDispatcher<TResponse>
{
    public abstract Task<TResponse> DispatchAsync(IServiceProvider provider, IBridgeRequest<TResponse> request, CancellationToken cancellationToken);
}

internal sealed class RequestDispatcher<TRequest, TResponse> : RequestDispatcher<TResponse>
    where TRequest : IBridgeRequest<TResponse>
{
    public override Task<TResponse> DispatchAsync(IServiceProvider provider, IBridgeRequest<TResponse> request, CancellationToken cancellationToken)
    {
        var handler = provider.GetService<IBridgeHandler<TRequest, TResponse>>();
        if (handler is null)
        {
            throw new InvalidOperationException(
                $"'{typeof(TRequest).FullName}' 요청을 처리할 IBridgeHandler<{typeof(TRequest).Name}, {typeof(TResponse).Name}> 가 등록되지 않았습니다. " +
                "AddActionBridge 로 핸들러가 있는 어셈블리를 등록했는지 확인하세요.");
        }

        var typedRequest = (TRequest)request;
        BridgeHandlerDelegate<TResponse> pipeline = ct => handler.HandleAsync(typedRequest, ct);

        var behaviors = provider.GetServices<IBridgeBehavior<TRequest, TResponse>>().ToArray();

        for (var i = behaviors.Length - 1; i >= 0; i--)
        {
            var behavior = behaviors[i];
            var next = pipeline;
            pipeline = ct => behavior.HandleAsync(typedRequest, next, ct);
        }

        return pipeline(cancellationToken);
    }
}
