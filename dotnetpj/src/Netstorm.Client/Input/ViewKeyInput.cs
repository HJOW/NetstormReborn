using Netstorm.Core.Original;

// 표시 단축키가 현재 전역과 선택된 원문 하위 장치를 사용한다.
namespace Netstorm.Client.Input;

/// <summary>정수 설정을 현재 지역값으로 조회하는 원본 경계다.</summary>
public delegate bool ViewKeyReadInt(string key, ref int value);

/// <summary>표시 키의 도달한 시점에 호출할 현재 외부 장치다.</summary>
public sealed class ViewKeyInputHooks
{
    /// <summary>현재 게임의 정지 상태다.</summary>
    public Func<bool>? Paused { get; set; }
    /// <summary>설정의 현재 정수를 읽는다.</summary>
    public ViewKeyReadInt? ReadInt { get; set; }
    /// <summary>현재 안내를 표시한다.</summary>
    public Action<string>? Tell { get; set; }
    /// <summary>같은 원본 FIFO에 명령을 예약한다.</summary>
    public Action<uint, int, int>? Queue { get; set; }
    /// <summary>현재 Fort 연결 관문이다.</summary>
    public Func<uint>? Fort { get; set; }
    /// <summary>현재 메타맵 관문이다.</summary>
    public Func<uint>? Metamap { get; set; }
    /// <summary>현재 편집 모드다.</summary>
    public Func<uint>? Editor { get; set; }
    /// <summary>현재 실제 선택 강조를 바꾼다.</summary>
    public Action<uint>? Highlight { get; set; }
    /// <summary>현재 배너 사용 값이다.</summary>
    public Func<uint>? UseBanners { get; set; }
    /// <summary>배너 설정을 실제 Config에 쓴다.</summary>
    public Action<uint>? WriteBanners { get; set; }
}

/// <summary>원본 F2·F3·F7·F8 표시 키의 현재 관문과 호출 순서다.</summary>
public static class ViewKeyInput
{
    /// <summary>F2의 원본 키 사건이다.</summary>
    private const uint F2 = 0x710000;
    /// <summary>F3의 원본 키 사건이다.</summary>
    private const uint F3 = 0x720000;
    /// <summary>F7의 원본 키 사건이다.</summary>
    private const uint F7 = 0x760000;
    /// <summary>F8의 원본 키 사건이다.</summary>
    private const uint F8 = 0x770000;
    /// <summary>아래 표시 전환의 초기 명령이다.</summary>
    private const uint ToggleBottom = 0x02000088;
    /// <summary>안내 첫 단계의 초기 명령이다.</summary>
    private const uint First = 0x02000091;
    /// <summary>도달한 외부 장치가 없으면 해당 위치에서만 실패한다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("표시 키의 실제 장치 미연결");

    /// <summary>키와 수식자·정지 및 설정을 원본 순서로 읽고 필요한 효과를 실행한다.</summary>
    /// <param name="input">공통 모달과 선행 입력 관문을 통과한 사건이다.</param>
    /// <param name="hideBuildings">같은 현재 건물 숨김 DWORD다.</param>
    /// <param name="redraw">같은 현재 월드 갱신 DWORD다.</param>
    /// <param name="hooks">도달한 위치의 실제 조회와 효과다.</param>
    /// <returns>표시 키를 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, UIntBox hideBuildings, UIntBox redraw, ViewKeyInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hideBuildings); ArgumentNullException.ThrowIfNull(redraw); ArgumentNullException.ThrowIfNull(hooks);
        uint code = input.Code & 0x03ffffffu;
        if ((input.Code & InputCode.Release) != 0 || code is not (F2 or F3 or F7 or F8)) return false;
        if (code == F7 && (input.Code & (InputCode.Shift | InputCode.Control)) == (InputCode.Shift | InputCode.Control)) return false;
        if (code == F8 && (input.Code & (InputCode.Control | InputCode.Shift)) == 0)
        {
            if (Need(hooks.Fort)() != 0) Need(hooks.Queue)(First, 0, 0);
            else if (Need(hooks.Metamap)() != 0) Need(hooks.Tell)("ChalIntro");
            if (Need(hooks.Editor)() != 0) Need(hooks.Highlight)(1);
        }
        if ((code == F3 || code == F8) && (input.Code & InputCode.Shift) != 0 && (input.Code & InputCode.Control) == 0)
        {
            int mode = 0; Need(hooks.ReadInt)("theammode", ref mode); Need(hooks.Tell)(mode != 0 ? "SetIslands(0)" : "SetIslands(1)");
        }
        if (Need(hooks.Paused)()) return true;
        if (code == F2) { redraw.Value = 1; hideBuildings.Value = hideBuildings.Value == 0 ? 1u : 0; }
        else if (code == F7) Need(hooks.WriteBanners)(Need(hooks.UseBanners)() == 0 ? 1u : 0);
        else if (code == F3 && (input.Code & (InputCode.Control | InputCode.Shift)) == 0) Need(hooks.Queue)(ToggleBottom, 0, 2);
        return true;
    }
}
