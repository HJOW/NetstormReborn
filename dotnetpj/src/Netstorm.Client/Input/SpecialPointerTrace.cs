using Netstorm.Core.Original;

// 일반 좌클릭 선택 뒤 Ctrl+special의 단일 지점 가상70 순회를 복원한다.
namespace Netstorm.Client.Input;

// 투영/탐색/진단 하위는 같은 현재 월드에서 빌린다.
public sealed class SpecialPointerTraceHooks
{
    /// <summary>4971e0의 사건 좌표 역투영이며 폴링 좌표로 바꾸지 않는다.</summary>
    /// <remarks>사용법은 현재 마우스 사건을 월드 점으로 바꿀 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int, int, RawPathPoint>? Project { get; init; }

    /// <summary>4202f0의 단일 지점 탐색이며 처음 후보를 반환한다.</summary>
    /// <remarks>사용법은 투영점에서 첫 후보를 찾을 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<RawPathPoint, uint>? Begin { get; init; }

    /// <summary>현재 객체의 직접 가상70이며 Form 재귀 44dab0과 다르다.</summary>
    /// <remarks>사용법은 각 후보의 가상70 통지를 실행할 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Trace { get; init; }

    /// <summary>같은 finder의 다음 후보를 가상 효과 뒤 조회한다.</summary>
    /// <remarks>사용법은 통지 뒤 다음 후보로 진행할 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? Next { get; init; }
}

// 4da263..2e6의 단락/순회이며 호출자는 Select 뒤의 현재 special을 전달한다.
public static class SpecialPointerTrace
{
    /// <summary>도달한 경계만 지연 검사한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="callback">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 각 후보를 처리하기 직전에 호출한다. 미선택 경계는 요구하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("Ctrl special 지점 진단의 실제 하위 미연결");

    /// <summary>조회 결과가 0이면 후보·진단을 호출하지 않는다.</summary>
    /// <param name="control">Ctrl 누름 여부다.</param>
    /// <param name="special">현재 special 누적값이다.</param>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="hooks">같은 현재 월드의 투영·탐색·진단 장치다.</param>
    /// <remarks>사용법은 일반 좌클릭 선택 뒤 편집 후처리보다 먼저 호출한다. 2026-12-07 H-1f3a3c에서 추가됐고 cpppj/src/client/SpecialPointerTrace.cpp와 같다.</remarks>
    public static void TraceSpecialPointer(bool control, uint special, InputEvent input, SpecialPointerTraceHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (special == 0 || !control) return;
        RawPathPoint point = Need(hooks.Project)(input.X, input.Y);
        uint current = Need(hooks.Begin)(point);
        // 가상70 복귀 뒤 현재 finder를 진행하며 중복 후보도 임의로 제거하지 않는다.
        while (current != 0)
        {
            Need(hooks.Trace)(current);
            current = Need(hooks.Next)();
        }
    }
}
