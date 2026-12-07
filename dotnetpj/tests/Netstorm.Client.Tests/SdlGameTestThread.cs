using System.Collections.Concurrent;

// 실제 SDL 창을 소유한 검사에서 비동기 I/O 뒤에도 같은 생성 스레드로 복귀하게 한다.
namespace Netstorm.Client.Tests;

/// <summary>루프백 검사 본체의 await를 현재 검사 스레드에서 처리한다. 제품 게임 루프를 대체하지 않는다.</summary>
internal static class SdlGameTestThread
{
    /// <summary>비동기 이어 실행을 창 생성 스레드의 대기열에 넣는 검사 전용 문맥이다.</summary>
    private sealed class PumpContext : SynchronizationContext, IDisposable
    {
        /// <summary>현재 스레드에서 순서대로 실행할 이어 실행과 인자다.</summary>
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _pending = new();

        /// <summary>완료된 I/O의 이어 실행을 호출 스레드에서 직접 실행하지 않고 창 소유자에게 보낸다.</summary>
        public override void Post(SendOrPostCallback callback, object? state) => _pending.Add((callback, state));

        /// <summary>비동기 호출이 복사한 문맥도 같은 소유자 대기열을 사용한다.</summary>
        public override SynchronizationContext CreateCopy() => this;

        /// <summary>모든 이어 실행을 현재 스레드에서 처리하고 완료된 작업의 원래 예외를 전달한다.</summary>
        public void Complete(Task work)
        {
            // 짧은 대기로 I/O 완료를 기다리되 각 await의 이어 실행은 이 스레드에서만 호출한다.
            while (!work.IsCompleted)
                if (_pending.TryTake(out var continuation, 50)) continuation.Callback(continuation.State);
            work.GetAwaiter().GetResult();
        }

        /// <summary>검사 본체와 finally의 Game 반납이 끝난 뒤 검사 대기열을 반납한다.</summary>
        public void Dispose() => _pending.Dispose();
    }

    /// <summary>Game 생성부터 비동기 I/O·finally 반납까지 같은 OS 스레드에서 마치고 이전 검사 문맥을 복원한다.</summary>
    public static void Run(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        SynchronizationContext? previous = SynchronizationContext.Current;
        using var context = new PumpContext();
        SynchronizationContext.SetSynchronizationContext(context);
        try { context.Complete(action()); }
        finally { SynchronizationContext.SetSynchronizationContext(previous); }
    }
}
