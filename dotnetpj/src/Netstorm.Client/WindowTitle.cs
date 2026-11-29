using System.Text;

// 현재 Fort/미션의 제목 선택을 실제 설정·미션 getter·OS 창에 전달한다.
namespace Netstorm.Client;

/// <summary>원문 제목 함수가 선택하는 현재 Fort/모드/Template와 미션 플래그다.</summary>
public sealed record WindowTitleState
{
    /// <summary>현재 C문자열을 읽은 이름이다. NULL과 빈 이름은 모두 빈 창 제목을 선택한다.</summary>
    public string? FortName { get; init; }
    /// <summary>다른 미션/요새보다 우선하는 현재 편집 모드다.</summary>
    public bool Editor { get; init; }
    /// <summary>현재 missionPost 모드다.</summary>
    public bool Mission { get; init; }
    /// <summary>실제 Template 헤더+0 DWORD가 비영인지다.</summary>
    public bool TemplatePresent { get; init; }
    /// <summary>실제 같은 헤더+8 DWORD가 비영인지다.</summary>
    public bool TemplateReadOnly { get; init; }
    /// <summary>현재 미션+68이며 Test Battle보다 먼저 선택한다.</summary>
    public bool Demo { get; init; }
    /// <summary>현재 미션+64다.</summary>
    public bool TestBattle { get; init; }
}
/// <summary>현재 설정 치환·실제 미션 제목·완성한 OS 제목을 잇는 장치다.</summary>
public sealed class WindowTitleHooks
{
    /// <summary>원문 설정 키와 첫 치환 인자다. NULL과 빈 문자열을 구별한다.</summary>
    public Func<string, string?, string>? PathSpec { get; init; }
    /// <summary>미션 분기에서만 현재 실제 title을 읽는다.</summary>
    public Func<string>? MissionTitle { get; init; }
    /// <summary>마지막에 한 번 적용하는 실제 창 제목이다.</summary>
    public Action<string>? SetTitle { get; init; }
}
/// <summary>WindowTitle.cpp의 편집/readonly/demo/test/미션 분기와256BYTE 출력 계약이다.</summary>
public static class WindowTitle
{
    /// <summary>현재 상태를 한 번 선택하고 실제 설정·미션 조회 순서 뒤에만 제목을 적용한다.</summary>
    public static void Refresh(WindowTitleState state, WindowTitleHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.PathSpec is not { } path || hooks.MissionTitle is not { } missionTitle || hooks.SetTitle is not { } setTitle) throw new ArgumentException("창 제목의 실제 설정/미션/창 소비자 누락", nameof(hooks));
        string title;
        if (string.IsNullOrEmpty(state.FortName)) title = path("blankWindowName", null);
        else if (state.Editor) title = path("EditorWindowName", state.FortName);
        else if (!state.Mission)
        {
            title = state.TemplatePresent && state.TemplateReadOnly ? path("readonly", null) + " " : "";
            title += path("windowName", state.FortName);
        }
        else
        {
            string key = state.Demo ? "demoWindowName" : state.TestBattle ? "testBattleWindowName" : "missionWindowName";
            string mission = missionTitle(); title = path(key, mission);
        }
        if (title.Contains('\0') || Encoding.UTF8.GetByteCount(title) >= 256) throw new ArgumentException("원본 창 제목의 NUL/256BYTE 물리 범위 초과", nameof(hooks));
        setTitle(title);
    }
}
