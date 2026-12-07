using System.Reflection;
using System.Reflection.Emit;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 실제 Game 검사의 SDL 전체 수명을 격리하고 새 생성 검사에서 빠진 직렬 경계를 검출한다.
namespace Netstorm.Client.Tests;

/// <summary>MonoGame의 SDL_Init/SDL_Quit가 다른 검사 창의 수명과 겹치지 않는지 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class SdlGameLifetimeTests
{
    /// <summary>명령의 실제 피연산자 길이로 IL을 순회하기 위한 CLR 명령 표다.</summary>
    private static readonly IReadOnlyDictionary<ushort, OpCode> Instructions = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(instruction => unchecked((ushort)instruction.Value));

    /// <summary>부분 클래스·중첩 장면·람다 안의 실제 Game 생성자 호출도 최상위 검사 클래스에 귀속한다.</summary>
    private static IEnumerable<Type> GameConstructorConsumers()
    {
        // 각 타입이 직접 선언한 모든 접근 수준의 인스턴스·정적 메서드와 생성자를 읽는다.
        const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        // 컴파일된 전체 검사 어셈블리를 검사하므로 소스 경로나 파일별 부분 클래스 선언에 의존하지 않는다.
        foreach (Type type in typeof(SdlGameLifetimeTests).Assembly.GetTypes())
        {
            // 생성자와 컴파일러가 생성한 람다를 포함해 실제 명령열을 읽는다.
            foreach (MethodBase method in type.GetMethods(declared).Cast<MethodBase>().Concat(type.GetConstructors(declared)))
            {
                byte[]? body = method.GetMethodBody()?.GetILAsByteArray();
                if (body is null) continue;
                int offset = 0;
                // opcode와 피연산자를 함께 건너뛰어 데이터 바이트를 newobj로 오인하지 않는다.
                while (offset < body.Length)
                {
                    ushort value = body[offset++];
                    if (value == 0xfe) value = (ushort)(0xfe00 | body[offset++]);
                    OpCode instruction = Instructions[value];
                    if (instruction == OpCodes.Newobj && method.Module.ResolveMethod(BitConverter.ToInt32(body, offset),
                        type.GetGenericArguments(), method.IsGenericMethod ? method.GetGenericArguments() : null)?.DeclaringType == typeof(ClientHostGame))
                    {
                        Type consumer = type;
                        // 중첩 장면과 람다는 xUnit이 실행하는 바깥 클래스의 Collection을 따른다.
                        while (consumer.DeclaringType is { } parent) consumer = parent;
                        yield return consumer;
                    }
                    offset += instruction.OperandType switch
                    {
                        OperandType.InlineNone => 0,
                        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                        OperandType.InlineVar => 2,
                        OperandType.InlineI8 or OperandType.InlineR => 8,
                        OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(body, offset),
                        _ => 4,
                    };
                }
            }
        }
    }

    /// <summary>성공·실패 생성과 부분 클래스 모두 같은 프로세스의 다른 검사와 겹치지 않게 등록되어야 한다.</summary>
    [Fact]
    public void EveryGameConstructorConsumerDisablesParallelExecution()
    {
        Type[] consumers = GameConstructorConsumers().Distinct().ToArray();
        Assert.Contains(typeof(HostPriestWorldLiveTests), consumers);
        Assert.Contains(typeof(HostMissionTransitionTests), consumers);
        // 각 실제 생성 소비자가 선택한 Collection 정의의 전역 병렬 금지까지 확인한다.
        foreach (Type consumer in consumers)
        {
            CollectionAttribute? collection = consumer.GetCustomAttribute<CollectionAttribute>();
            Assert.True(collection is not null, $"{consumer.FullName}: 실제 SDL Game 수명을 직렬 Collection에 등록해야 합니다");
            CollectionDefinitionAttribute? definition = typeof(SdlGameLifetimeTests).Assembly.GetTypes()
                .Select(type => type.GetCustomAttribute<CollectionDefinitionAttribute>())
                .SingleOrDefault(candidate => candidate?.Name == collection.Name);
            Assert.True(definition?.DisableParallelization == true, $"{consumer.FullName}: {collection.Name}은 다른 SDL 검사와 겹치면 안 됩니다");
            // xUnit의 비동기 진입점은 await 뒤 스레드가 바뀔 수 있으므로 창 검사는 전용 문맥을 동기 진입점에서 구동한다.
            foreach (MethodInfo method in consumer.GetMethods())
                if (method.GetCustomAttribute<FactAttribute>() is not null)
                    Assert.True(method.ReturnType == typeof(void), $"{consumer.FullName}.{method.Name}: 비동기 SDL 검사는 SdlGameTestThread.Run 안에서 실행해야 합니다");
        }
    }

    /// <summary>실제 비동기 중단 뒤에도 창 조회와 finally의 반납이 생성 스레드로 돌아오는지 확인한다.</summary>
    [Fact]
    public void AwaitedGameWorkReturnsToItsCreatingThread()
    {
        if (!OperatingSystem.IsWindows()) return;
        SynchronizationContext? previous = SynchronizationContext.Current;
        SdlGameTestThread.Run(async () =>
        {
            if (!OperatingSystem.IsWindows()) return;
            using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]));
            int creator = Environment.CurrentManagedThreadId;
            await Task.Yield();
            Assert.Equal(creator, Environment.CurrentManagedThreadId);
            Assert.NotEqual((nint)0, WindowsSdlWindow.NativeHandle(game.Window.Handle));
        });
        Assert.Same(previous, SynchronizationContext.Current);
    }

    /// <summary>서로 다른 OS 스레드에서도 생성·반납을 직렬로 마치면 다음 실제 숨김 창이 계속 유효하다.</summary>
    [Fact]
    public void SequentialGameLifetimesKeepFollowingNativeWindowsValid()
    {
        if (!OperatingSystem.IsWindows()) return;
        // 같은 스레드에서 생성·반납한 뒤에만 다음 스레드를 시작한다. 게임 Run과 그래픽 장치는 열지 않는다.
        for (int index = 0; index < 4; index++)
        {
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                // 새 스레드의 네이티브 호출 경계에서도 Windows 전용 계약을 확인한다.
                if (!OperatingSystem.IsWindows()) return;
                try
                {
                    using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]));
                    Assert.NotEqual((nint)0, game.Window.Handle);
                    Assert.NotEqual((nint)0, WindowsSdlWindow.NativeHandle(game.Window.Handle));
                }
                catch (Exception error) { failure = error; }
            });
            thread.Start(); thread.Join();
            Assert.Null(failure);
        }
    }
}
