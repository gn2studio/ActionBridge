# ActionBridge

ActionBridge는 .NET 애플리케이션에서 요청을 담당 핸들러에 전달하고 결과를 돌려주는 작은 라이브러리입니다. GN2에서 MediatR의 요청·응답 기능을 대체하기 위해 만들었습니다. 호출하는 쪽은 요청과 응답 타입만 알면 되고, 핸들러는 .NET 의존성 주입(DI)을 통해 연결됩니다.

## 빠른 시작

.NET 10 이상을 대상으로 하는 ASP.NET Core 빈 웹 프로젝트(`dotnet new web`)의 폴더에서 패키지를 설치합니다.

```bat
dotnet add package GN2.ActionBridge
```

`Program.cs`를 다음과 같이 작성합니다.

```csharp
using ActionBridge;

var builder = WebApplication.CreateBuilder(args);

// 지정한 어셈블리에서 핸들러를 찾아 DI에 등록합니다.
builder.Services.AddActionBridge(typeof(GetGreetingHandler).Assembly);

var app = builder.Build();

app.MapGet("/hello/{name}", (string name, IActionBridge bridge, CancellationToken ct) =>
    bridge.SendAsync(new GetGreeting(name), ct));

app.Run();

// 요청을 선언할 때 응답 타입을 지정합니다.
public sealed record GetGreeting(string Name) : IBridgeRequest<string>;

public sealed class GetGreetingHandler : IBridgeHandler<GetGreeting, string>
{
    public Task<string> HandleAsync(GetGreeting request, CancellationToken cancellationToken)
        => Task.FromResult($"{request.Name}님, 안녕하세요!");
}
```

`dotnet run`으로 실행한 뒤 콘솔에 표시된 주소에서 `/hello/Roslyn`을 열면 `Roslyn님, 안녕하세요!`라는 응답을 받습니다.

## 파이프라인

로깅이나 유효성 검사처럼 여러 핸들러에서 반복되는 처리는 `IBridgeBehavior<TRequest, TResponse>`로 구현할 수 있습니다. 동작 안에서 `next(cancellationToken)`을 호출하면 다음 동작이나 핸들러로 넘어갑니다.

예를 들어 모든 요청에 적용할 `LoggingBehavior<TRequest, TResponse>`를 구현했다면, 위 예제의 `AddActionBridge` 등록 코드를 다음과 같이 바꿉니다.

```csharp
builder.Services.AddActionBridge(options =>
{
    options.RegisterServicesFromAssemblyContaining<GetGreetingHandler>();
    options.AddOpenBehavior(typeof(LoggingBehavior<,>));
});
```

특정 요청에만 적용하는 동작은 `options.AddBehavior<TBehavior>()`로 등록합니다. 여러 동작을 등록하면 먼저 등록한 동작이 가장 바깥에서 핸들러 실행을 감쌉니다.
