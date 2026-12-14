// 원문 우클릭 월드 객체 메뉴 관문을 입력 순서대로 판정한다.
namespace Netstorm.Client.Input;

/// <summary>월드 우클릭이 읽는 현재 입력 모드와 소유자 장치다.</summary>
/// <remarks>사용법은 제품 Game이 같은 실제 Session 장치로 채워 순수 판정에 전달한다. 근거: cpppj src/client/UserInput.cpp 64~70행의 오른쪽 버튼 갈래다. 2026-12-14 R6-G5c1에서 추가했고 객체 메뉴 열기(R6-G5c2)는 호출자가 잇는다.</remarks>
public sealed class RawWorldRightClickHooks
{
    /// <summary>현재 월드 입력 모드다. 0이 아니면 강조 초기화와 선택 초기화를 수행한다.</summary>
    public Func<uint>? InputMode { get; init; }
    /// <summary>현재 로컬 특수 선택 값이다. Ctrl 강제 Pick 판정에 사용한다.</summary>
    public Func<uint>? Special { get; init; }
    /// <summary>현재 편집 모드다. 0이 아니면 취득 뒤 소유자 따라가기를 수행한다.</summary>
    public Func<uint>? Editor { get; init; }
    /// <summary>현재 도전(메타맵) 모드다. 0이면 빈 곳 우클릭도 선택을 초기화한다.</summary>
    public Func<uint>? Challenge { get; init; }
    /// <summary>현재 PlayerKnown 값이다. 0이면 빈 곳 우클릭도 선택을 초기화한다.</summary>
    public Func<uint>? PlayerKnown { get; init; }
    /// <summary>현재 화면점의 객체 SID를 원본 후보 순서와 픽셀 판정으로 고른다. 없으면 0이다.</summary>
    public Func<int, int, uint, uint>? Pick { get; init; }
    /// <summary>현재 선택 강조 모드를 변경한다.</summary>
    public Action<uint>? Highlight { get; init; }
    /// <summary>현재 선택을 원본 세 인자로 수행한다. (0,0,0)은 초기화다.</summary>
    public Func<uint, uint, uint, uint>? Select { get; init; }
    /// <summary>편집 취득 뒤 현재 Player Core를 따라간다.</summary>
    public Action<uint>? Follow { get; init; }
}

/// <summary>cpppj UserInput 오른쪽 버튼 갈래의 순수 판정이다.</summary>
/// <remarks>호출자는 활성 조각 회전과 정지·모달 관문을 먼저 처리한다. 이 판정은 뗌을 소비하지 않고 오른쪽 누름만 처리한다. 근거: cpppj src/client/UserInput.cpp 28~30행(뗌·정지 선행)과 64~70행이다. 2026-12-14 R6-G5c1에서 추가했다.</remarks>
public static class RawWorldRightClick
{
    /// <summary>같은 하위 비트 마스크로 현재 사건이 오른쪽 누름인지 판정한다.</summary>
    /// <param name="input">현재 실제 큐 사건이다.</param>
    /// <returns>오른쪽 버튼 누름이면 참이다.</returns>
    public static bool IsRightPress(InputEvent input)
    {
        return (input.Code & 0x03ffffffu) == InputCode.RightButton && (input.Code & InputCode.Release) == 0;
    }

    /// <summary>명시 하위가 없으면 그 위치에서 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("월드 우클릭 실제 하위 장치 미연결(R6-G5c1)");

    /// <summary>오른쪽 누름을 원본 순서대로 분배하고 메뉴용 SID를 돌려준다.</summary>
    /// <param name="input">공통 GUI와 활성 커서가 소비하지 않은 현재 입력이다.</param>
    /// <param name="hooks">같은 실제 Session의 현재 장치다.</param>
    /// <returns>객체 메뉴용 SID 또는 0이다. 0도 우클릭을 소비했음을 뜻하며 호출자는 다른 월드로 넘기지 않는다.</returns>
    /// <remarks>입력 모드가 0이 아니면 강조 0과 선택 (0,0,0)을 수행하고 메뉴를 열지 않는다. 취득이 있으면 편집 모드에서만 선택 (SID,0,0)과 따라가기를 수행하고 SID를 돌려준다. 비어 있으면 도전이 아니거나 PlayerKnown이 0일 때 선택 (0,0,0)을 수행한다. 객체 메뉴 열기 자체는 R6-G5c2에서 잇는다.</remarks>
    public static uint Dispatch(InputEvent input, RawWorldRightClickHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (!IsRightPress(input)) return 0;
        if (Need(hooks.InputMode)() != 0)
        {
            Need(hooks.Highlight)(0);
            _ = Need(hooks.Select)(0, 0, 0);
            return 0;
        }
        uint force = (input.Code & InputCode.Control) != 0 && (Need(hooks.Special)() != 0 || Need(hooks.Editor)() != 0) ? 1u : 0u;
        uint picked = Need(hooks.Pick)(input.X, input.Y, force);
        if (picked != 0)
        {
            if (Need(hooks.Editor)() != 0)
            {
                _ = Need(hooks.Select)(picked, 0, 0);
                Need(hooks.Follow)(picked);
            }
            return picked;
        }
        if (Need(hooks.Challenge)() == 0 || Need(hooks.PlayerKnown)() == 0)
        {
            _ = Need(hooks.Select)(0, 0, 0);
        }
        return 0;
    }
}
