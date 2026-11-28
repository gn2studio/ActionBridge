namespace ActionBridge;

/// <summary>
/// 응답 타입을 함께 선언하는 요청 계약입니다. 이 인터페이스를 구현한 타입은
/// <see cref="IActionBridge.SendAsync{TResponse}(IBridgeRequest{TResponse}, CancellationToken)"/> 로 전달할 수 있습니다.
/// </summary>
/// <typeparam name="TResponse">요청 처리 결과 타입입니다.</typeparam>
public interface IBridgeRequest<out TResponse>
{
}

/// <summary>
/// 파이프라인의 다음 단계(다른 동작 또는 최종 핸들러)를 호출하는 대리자입니다.
/// </summary>
/// <typeparam name="TResponse">요청 처리 결과 타입입니다.</typeparam>
public delegate Task<TResponse> BridgeHandlerDelegate<TResponse>(CancellationToken cancellationToken = default);

/// <summary>
/// 요청 하나를 처리하는 핸들러입니다. 요청 타입마다 정확히 하나만 등록할 수 있습니다.
/// </summary>
/// <typeparam name="TRequest">처리할 요청 타입입니다.</typeparam>
/// <typeparam name="TResponse">요청 처리 결과 타입입니다.</typeparam>
public interface IBridgeHandler<in TRequest, TResponse>
    where TRequest : IBridgeRequest<TResponse>
{
    /// <summary>요청을 처리합니다.</summary>
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// 핸들러 실행 전후를 감싸는 파이프라인 동작입니다. 로깅, 검증, 트랜잭션 같은 횡단 관심사를
/// 핸들러 코드를 건드리지 않고 추가할 때 사용합니다. 등록 순서대로 바깥에서 안쪽으로 실행됩니다.
/// </summary>
/// <typeparam name="TRequest">처리할 요청 타입입니다.</typeparam>
/// <typeparam name="TResponse">요청 처리 결과 타입입니다.</typeparam>
public interface IBridgeBehavior<in TRequest, TResponse>
    where TRequest : IBridgeRequest<TResponse>
{
    /// <summary>요청을 가로채 처리하고, 필요하면 <paramref name="next"/> 를 호출해 다음 단계로 넘깁니다.</summary>
    Task<TResponse> HandleAsync(TRequest request, BridgeHandlerDelegate<TResponse> next, CancellationToken cancellationToken = default);
}

/// <summary>
/// 요청을 해당 핸들러로 전달하는 디스패처입니다.
/// </summary>
public interface IActionBridge
{
    /// <summary>
    /// 요청을 등록된 핸들러로 전달하고 결과를 반환합니다.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> 가 null 인 경우.</exception>
    /// <exception cref="InvalidOperationException">요청에 대응하는 핸들러가 등록되지 않은 경우.</exception>
    Task<TResponse> SendAsync<TResponse>(IBridgeRequest<TResponse> request, CancellationToken cancellationToken = default);
}
