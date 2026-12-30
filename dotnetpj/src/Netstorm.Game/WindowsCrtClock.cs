using System.Runtime.InteropServices;

// Subscriber 생성기의 clock은 게임 시계/timeGetTime과 구별한다.
namespace Netstorm.Client.Host;

/// <summary>Windows CRT clock_t의 실제 signed32 반환을 원문 DWORD 비트로 전달한다.</summary>
public static class WindowsCrtClock
{
    /// <summary>같은 프로세스의 CRT 시작 이후 clock을 읽는다. 원문의 실패값-1도 그대로 반환한다.</summary>
    [DllImport("ucrtbase.dll", EntryPoint = "clock", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ReadNative();
    /// <summary>실제 선택 위치에서만 호출하며 게임 정지/검사 고정 시각으로 대체하지 않는다.</summary>
    private static readonly DateTime Started = System.Diagnostics.Process.GetCurrentProcess().StartTime;

    /// <summary>프로세스 시작 뒤 지난 밀리초를 돌려준다.</summary>
    public static uint Read()
    {
        // Windows의 clock()처럼 프로세스가 시작된 뒤 흐른 시간의 밀리초다. 2026-12-27 R10-10(2.489)
        if (!OperatingSystem.IsWindows()) return unchecked((uint)(long)(DateTime.Now - Started).TotalMilliseconds);
        return unchecked((uint)ReadNative());
    }
}
