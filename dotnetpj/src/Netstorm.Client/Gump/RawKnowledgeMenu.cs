using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 원본 ShowTechnology의 Storm/World 선택 두 행을 같은 실제 Gump에 작성한다.
namespace Netstorm.Client.Gump;

// 원문 492b60/493210/4938c0의 별도 일반 명령만 선택하며 기본 메뉴는 Storm을 유지한다.
public enum KnowledgeMenuKind
{
    /// <summary>원문 492b60의 Storm 카드다.</summary>
    Storm = 0,

    /// <summary>원문 493210의 World 카드다.</summary>
    World = 1,

    /// <summary>원문 4938c0의 Storm/World 두 행이다.</summary>
    Side = 2,
}

/// <summary>화면/언어/아이콘 치수와 원본 타입/명령 전역을 현재 호출에서 제공한다.</summary>
public sealed class KnowledgeMenuState
{
    /// <summary>00531860의 현재 값이다.</summary>
    /// <remarks>사용법은 메뉴 부착 위치 계산 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public int Width { get; set; } = 640;

    /// <summary>00531864의 현재 값이다.</summary>
    /// <remarks>사용법은 메뉴 부착 위치 계산 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public int Height { get; set; } = 480;

    /// <summary>00540cbc의 현재 값이다.</summary>
    /// <remarks>사용법은 카드 배치 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public int IconWidth { get; set; } = 65;

    /// <summary>00540cc0의 현재 값이다.</summary>
    /// <remarks>사용법은 카드 배치 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public int IconHeight { get; set; } = 60;

    /// <summary>00542384의 현재 값이다.</summary>
    /// <remarks>사용법은 설명 줄 작성 때 읽는다. 언어 3은 설명 줄을 비운다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint Language { get; set; } = 1;

    /// <summary>0054126c의 현재 값이다.</summary>
    /// <remarks>사용법은 카드 수집 때 제외한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint TempleProduct { get; set; } = 133;

    /// <summary>00542754의 실제 도움말 명령이다.</summary>
    /// <remarks>사용법은 카드 행 작성 때 전달한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public uint HelpCommand { get; set; } = 0x02000017u;
}

/// <summary>실제 타입 번호와 정적 themeHelp 문자열을 구별한다.</summary>
/// <param name="Number">실제 타입 번호다.</param>
/// <param name="Text">정적 themeHelp 문자열이다.</param>
/// <param name="IsNumber">타입 번호면 참이다.</param>
public readonly record struct KnowledgeParameter(uint Number, string? Text, bool IsNumber)
{
    /// <summary>실제 타입 번호를 만든다.</summary>
    /// <param name="number">실제 타입 번호다.</param>
    /// <returns>번호 매개변수다.</returns>
    /// <remarks>사용법은 카드 행 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static KnowledgeParameter FromNumber(uint number) => new(number, null, true);

    /// <summary>정적 themeHelp 문자열을 만든다.</summary>
    /// <param name="theme">themeHelp 문자열이다.</param>
    /// <returns>문자열 매개변수다.</returns>
    /// <remarks>사용법은 머리 행 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static KnowledgeParameter FromTheme(string theme) => new(0, theme, false);
}

/// <summary>게임 계산/GUI 조각은 같은 기존 몸체를 사용하며 도달한 효과만 필수로 요구한다.</summary>
public sealed class KnowledgeMenuHooks
{
    /// <summary>00594fc8의 현재 메타맵 모드다.</summary>
    /// <remarks>사용법은 진입 때 읽는다. 비제로면 아무 카드도 만들지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<bool>? Blocked { get; init; }

    /// <summary>실제 00446e70 커서 취소다.</summary>
    /// <remarks>사용법은 진입 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? Cancel { get; init; }

    /// <summary>실제 0048fc60을 한 번 호출한다.</summary>
    /// <remarks>사용법은 카드 수집 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? CurrentTechnology { get; init; }

    /// <summary>같은 현재 부모에서 flags4/kind 타입/index 0을 조회한다.</summary>
    /// <remarks>사용법은 카드 수집 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, uint, bool>? Owns { get; init; }

    /// <summary>현재 TYPE 마나의 원본 바이트다.</summary>
    /// <remarks>사용법은 카드 수집 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, string>? Mana { get; init; }

    /// <summary>실제 번역 설명의 원본 바이트다.</summary>
    /// <remarks>사용법은 카드 수집 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, string>? Description { get; init; }

    /// <summary>실제 Deck 포함의 현재 조회다.</summary>
    /// <remarks>사용법은 카드 수집 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, bool>? InProduction { get; init; }

    /// <summary>52f7e0 제외 목록의 현재 조회다.</summary>
    /// <remarks>사용법은 카드 수집 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, bool>? Excluded { get; init; }

    /// <summary>원본 네 머리/Excluded 번역이다.</summary>
    /// <remarks>사용법은 머리·제외 행 작성 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<string, string>? Translate { get; init; }

    /// <summary>실제 BeginVertical(0)로 현재 메뉴를 한 칸 만든다.</summary>
    /// <remarks>사용법은 메뉴 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? Begin { get; init; }

    /// <summary>실제 현재 메뉴 저장소이며 flags/목표폭을 같은 주소에 쓴다.</summary>
    /// <remarks>사용법은 메뉴 작성 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, MenuGumpNode>? Node { get; init; }

    /// <summary>같은 controlled AddTitle이다.</summary>
    /// <remarks>사용법은 머리 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string>? Title { get; init; }

    /// <summary>같은 controlled AddSeparator다.</summary>
    /// <remarks>사용법은 머리 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? Separator { get; init; }

    /// <summary>실제 include 1/forceColor 0의 AddText다.</summary>
    /// <remarks>사용법은 행 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string, uint, KnowledgeParameter, bool>? Item { get; init; }

    /// <summary>현재 메뉴를 루트에 부착하고 controlled 칸을 내린다.</summary>
    /// <remarks>사용법은 메뉴 완성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<int, int>? Attach { get; init; }

    /// <summary>실제 가상 +18의 분리다.</summary>
    /// <remarks>사용법은 크기 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Push { get; init; }

    /// <summary>실제 가상 +1c의 재부착이다.</summary>
    /// <remarks>사용법은 크기 작성 뒤 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Pop { get; init; }

    /// <summary>실제 475f20이다.</summary>
    /// <remarks>사용법은 크기 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, float>? Width { get; init; }

    /// <summary>실제 475fb0이다.</summary>
    /// <remarks>사용법은 크기 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, float>? Height { get; init; }

    /// <summary>원본 464740의 현재 정수 위치다.</summary>
    /// <remarks>사용법은 완성 뒤 두 메뉴 모두 다시 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, ScreenPoint>? Position { get; init; }

    /// <summary>4c5340(command,null)의 마지막 명령·80BYTE 빈 표식이다.</summary>
    /// <remarks>사용법은 완성 끝에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Mark { get; init; }
}

/// <summary>원본 ShowTechnology의 Storm/World 선택 두 행을 같은 실제 Gump에 작성한다.</summary>
public static class RawKnowledgeMenu
{
    /// <summary>선택된 실제 효과의 누락을 빈 성공으로 숨기지 않는다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="effect">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("지식 창의 실제 게임/GUI 효과 연결 누락");

    /// <summary>원문 4938c0은 기술 보유/번역을 조회하지 않고 두고정 메뉴의 명령행만 작성한다.</summary>
    /// <param name="state">화면 치수다.</param>
    /// <param name="hooks">같은 실제 Gump 장치다.</param>
    /// <returns>Storm·World 두 메뉴 토큰이다.</returns>
    /// <remarks>사용법은 측면 메뉴 진입 때 호출한다. Storm 메뉴를 먼저 만들고 World 메뉴를 그 오른쪽에 붙인다. 둘 다 완성한 뒤 실제 현재 위치를 다시 읽고, 원문의 두 번째 순회에서만 팝업 표식을 켠다. cpppj RawKnowledgeMenu.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static List<uint> ShowKnowledgeSideMenu(KnowledgeMenuState state, KnowledgeMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        if (Need(hooks.Blocked)())
        {
            return [];
        }

        Need(hooks.Cancel)();
        var menus = new List<uint>();
        for (int index = 0; index < 2; index++)
        {
            uint token = Need(hooks.Begin)();
            menus.Add(token);
            Need(hooks.Node)(token).MenuFlags |= 0x1000000u;
            uint command = index != 0 ? GameMenuCommands.ShowTecMenu2Command : KnowledgeMenuScript.ShowTechnologyCommand;
            Need(hooks.Item)("~[IMANA.16]", command, KnowledgeParameter.FromNumber(0), true);
            Need(hooks.Item)(index != 0 ? "~3      The Furies of the World" : "~3      The Furies of the Storm", command, KnowledgeParameter.FromNumber(0), true);
            Need(hooks.Attach)(state.Width / 2 - 260 + index * 320, state.Height / 2 - 190);
            Need(hooks.Push)(token);
            Need(hooks.Width)(token, 300.0f);
            Need(hooks.Height)(token, 300.0f);
            Need(hooks.Pop)(token);
            MenuGumpNode node = Need(hooks.Node)(token);
            node.TargetWidth = (float)((node.Width - node.TargetWidth) * 0.5 + node.TargetWidth);
            node.Flags &= ~0x4000u;
        }

        foreach (uint token in menus)
        {
            Need(hooks.Position)(token);
        }

        foreach (uint token in menus)
        {
            Need(hooks.Node)(token).Flags |= 0x4000u;
        }

        Need(hooks.Mark)(GameMenuCommands.ShowTecSideMenuCommand);
        return menus;
    }
}
