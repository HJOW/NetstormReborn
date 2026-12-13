using Netstorm.Core.Original;

namespace Netstorm.Client.Input; // 게임 메뉴의 건물 숨김과 화면 갱신을 현재 전역에 반영한다.

/// <summary>cpppj GameMenuActions의 HideBuildings 명령 분기다.</summary>
public static class GameMenuHideBuildings
{
    /// <summary>원본 명령 누름만 현재 건물 숨김과 갱신 DWORD에 적용한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <param name="hidden">같은 Client의 현재 건물 숨김 값이다.</param>
    /// <param name="redraw">같은 월드의 실제 갱신 요청이다.</param>
    /// <returns>해당 명령을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, UIntBox hidden, UIntBox redraw)
    {
        if ((input.Code & 0x03ffffffu) != 0x020000f1u) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        ArgumentNullException.ThrowIfNull(hidden); ArgumentNullException.ThrowIfNull(redraw);
        redraw.Value = 1; hidden.Value = hidden.Value == 0 ? 1u : 0u; return true;
    }
}
