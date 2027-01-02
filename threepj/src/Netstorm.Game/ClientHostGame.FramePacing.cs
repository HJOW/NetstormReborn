using System.Runtime.InteropServices;

// 설정 파일의 실행 우선순위와 프레임 끝 쉬기를 원문 메인 루프의 자리에서 적용한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj ClientMain.cpp 메인 루프의 highPriorityValue·sleepPerLoop 단계다.</summary>
/// <remarks>2026-12-27 2.485 DN-EXP-F-06에서 추가했다. 두 설정의 기본값은 0이라 평소에는 아무 일도 하지 않는다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>현재 스레드의 가짜 핸들을 얻는다. 닫지 않는다.</summary>
    [DllImport("kernel32.dll")] private static extern nint GetCurrentThread();
    /// <summary>현재 스레드의 우선순위를 읽는다.</summary>
    [DllImport("kernel32.dll")] private static extern int GetThreadPriority(nint thread);
    /// <summary>현재 스레드의 우선순위를 바꾼다. 원문처럼 결과는 검사하지 않는다.</summary>
    [DllImport("kernel32.dll")] private static extern int SetThreadPriority(nint thread, int priority);

    /// <summary>원하는 값과 현재 우선순위로 새 우선순위를 고른다.</summary>
    /// <param name="wanted">highPriorityValue다. 1은 높음, 2는 최고이며 나머지는 보통이다.</param>
    /// <param name="current">운영 체제가 돌려준 현재 우선순위다.</param>
    /// <returns>바꿀 값이다. 이미 맞으면 null이다.</returns>
    /// <remarks>근거: cpppj ConfigurationCommandInput.cpp의 PlanNativeThreadPriority다.</remarks>
    public static int? PlanThreadPriority(int wanted, int current)
    {
        int level = current is 1 or 2 ? 1 : current == 15 ? 2 : 0;
        return level == wanted ? null : wanted == 1 ? 1 : wanted == 2 ? 15 : 0;
    }

    /// <summary>프레임 시작에서 창이 활성일 때만 설정한 우선순위를 적용한다. Windows가 아니면 하지 않는다.</summary>
    private void ApplyNativeThreadPriority()
    {
        if (!OperatingSystem.IsWindows()) return;
        int wanted = _surfaceGlobals.Storage.OwnerMode.Challenge || !IsActive ? 0 : _nativeOptionGlobals.HighPriority.Value;
        if (PlanThreadPriority(wanted, GetThreadPriority(GetCurrentThread())) is int priority) _ = SetThreadPriority(GetCurrentThread(), priority);
    }

    /// <summary>프레임을 그린 뒤 sleepPerLoop에 적은 밀리초만큼 쉰다. 0과 음수는 쉬지 않는다.</summary>
    private void SleepNativeFrame()
    {
        if (_nativeOptionGlobals.SleepPerLoop.Value > 0) Thread.Sleep(_nativeOptionGlobals.SleepPerLoop.Value);
    }
}
