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

    /// <summary>원본 strlen/strcpy의 첫 NUL 뒤는 설명·마나에 포함하지 않는다.</summary>
    /// <param name="value">원본 바이트 문자열이다.</param>
    /// <returns>첫 NUL 앞부분이다.</returns>
    /// <remarks>사용법은 마나·설명 조회 뒤 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string KnowledgeText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        int end = value.IndexOf('\0');
        return end < 0 ? value : value.Substring(0, end);
    }

    /// <summary>두 원문 카드의 동일 112BYTE 수집/정렬/행 배치를 공유하고 원소 범위와 머리만 구별한다.</summary>
    /// <param name="types">같은 현재 TYPE 표다.</param>
    /// <param name="state">화면/언어/아이콘 치수와 원본 타입/명령 전역이다.</param>
    /// <param name="hooks">같은 실제 Gump 장치다.</param>
    /// <param name="world">World 카드면 참이고 Storm 카드면 거짓이다.</param>
    /// <returns>전체 카드 토큰을 생성 순서대로 반환한다.</returns>
    /// <remarks>사용법은 Storm/World 진입 때 호출한다. false는 492b60의 Storm, true는 493210의 World다. 원본 타입 순서를 그대로 순회하고 내용물 조회 뒤 선택한 네 테마의 범위를 판정한다. cpppj RawKnowledgeMenu.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static List<uint> ShowKnowledgeThemeMenu(IReadOnlyList<OriginalTypeRecord> types, KnowledgeMenuState state, KnowledgeMenuHooks hooks, bool world)
    {
        if (Need(hooks.Blocked)())
        {
            return [];
        }

        Need(hooks.Cancel)();
        uint technology = Need(hooks.CurrentTechnology)();
        var records = new List<KnowledgeRecord>();
        // 전체 타입을 돌며 지식 메뉴에 올릴 기록을 모은다.
        for (uint type = 0; type < (uint)types.Count; type++)
        {
            OriginalTypeRecord current = types[(int)type];
            if (current.Group == 10 || (current.Flags2 & 0x200000u) != 0 || type == state.TempleProduct)
            {
                continue;
            }

            bool owned = Need(hooks.Owns)(technology, type);
            string mana = KnowledgeText(Need(hooks.Mana)(type));
            if (world ? current.Theme < 4 || current.Theme > 7 : current.Theme < 0 || current.Theme > 3)
            {
                continue;
            }

            var record = new KnowledgeRecord { Type = type, Mana = mana };
            record.Available = owned || mana.Length == 0;
            record.Description = KnowledgeText(Need(hooks.Description)(type));
            record.InProduction = Need(hooks.InProduction)(type);
            if (record.Mana.Length > 9 || record.Description.Length > 81)
            {
                throw new InvalidOperationException("원본 지식 행112BYTE의 문자열 범위");
            }

            records.Add(record);
        }

        if (records.Count > 96)
        {
            throw new InvalidOperationException("원본 지식 창의 머리 포함100개 메뉴 범위");
        }

        KnowledgeSort.SortKnowledgeRecords(records, types);
        var offsets = new int[4];
        var menus = new List<uint>();
        string[] headings = world ? ["EARTH", "FIRE", "WATER.", "MOON"] : ["WIND", "RAIN", "THUN.", "SUN"];
        // 기록 수에 테마 머리글 4개를 더한 만큼 메뉴를 만든다.
        for (int index = 0; index < records.Count + 4; index++)
        {
            uint token = Need(hooks.Begin)();
            menus.Add(token);
            Need(hooks.Node)(token).MenuFlags |= 0x1000000u;
            uint theme;
            if (index < 4)
            {
                theme = (uint)index;
                Need(hooks.Title)(Need(hooks.Translate)(headings[index]));
                Need(hooks.Separator)();
                Need(hooks.Item)($"~[Imana.{index + (world ? 12 : 4)}]", state.HelpCommand, KnowledgeParameter.FromTheme("themeHelp"), true);
                Need(hooks.Item)(string.Empty, state.HelpCommand, KnowledgeParameter.FromTheme("themeHelp"), true);
                Need(hooks.Item)(string.Empty, state.HelpCommand, KnowledgeParameter.FromTheme("themeHelp"), true);
            }
            else
            {
                KnowledgeRecord record = records[index - 4];
                theme = unchecked((uint)types[(int)record.Type].Theme);
                Need(hooks.Item)($"~[I{record.Type}.{(record.Available ? "#" : "&")}]", state.HelpCommand, KnowledgeParameter.FromNumber(record.Type), true);
                string first = record.Description;
                string second = string.Empty;
                bool splitName = false;
                // 긴 이름을 뒤에서부터 살펴 공백이나 '-'에서 두 줄로 나눈다.
                for (int split = first.Length; split > 0; split--)
                {
                    if (split < first.Length && (first[split] == ' ' || first[split] == '-') && split > 1 && first.Length > 8)
                    {
                        second = first.Substring(split + 1);
                        first = first.Substring(0, split);
                        splitName = true;
                        break;
                    }
                }

                if (Need(hooks.Excluded)(record.Type))
                {
                    Need(hooks.Item)(Need(hooks.Translate)("~y~EExcluded"), state.HelpCommand, KnowledgeParameter.FromNumber(record.Type), record.Available);
                    Need(hooks.Item)(string.Empty, state.HelpCommand, KnowledgeParameter.FromNumber(record.Type), record.Available);
                }
                else if (state.Language == 3)
                {
                    Need(hooks.Item)(string.Empty, state.HelpCommand, KnowledgeParameter.FromNumber(record.Type), record.Available);
                    Need(hooks.Item)(string.Empty, state.HelpCommand, KnowledgeParameter.FromNumber(record.Type), record.Available);
                }
                else
                {
                    Need(hooks.Item)("~5" + first, state.HelpCommand, KnowledgeParameter.FromNumber(record.Type), record.Available);
                    Need(hooks.Item)(splitName ? "~5" + second : string.Empty, state.HelpCommand, KnowledgeParameter.FromNumber(record.Type), record.Available);
                }
            }

            uint row = (theme + 1u) & 3u;
            int step = state.IconHeight + 46;
            int y = step * unchecked((int)row) - step * 4 / 2 - 18 + state.Height / 2;
            int x = (int)((double)(state.Width / 2) - (double)state.IconWidth * 8.8 * 0.5) + offsets[row];
            Need(hooks.Attach)(x, y);
            Need(hooks.Push)(token);
            Need(hooks.Width)(token, (float)((double)state.IconWidth * 1.1));
            Need(hooks.Height)(token, (float)step);
            Need(hooks.Pop)(token);
            MenuGumpNode node = Need(hooks.Node)(token);
            node.TargetWidth = (float)(((double)node.Width - node.TargetWidth) * 0.5 + node.TargetWidth);
            offsets[row] = (int)((double)offsets[row] + node.BaseWidth + 2.0);
            node.Flags &= ~0x4000u;
        }

        // 만든 메뉴들의 화면 위치를 정한다.
        foreach (uint token in menus)
        {
            Need(hooks.Position)(token);
        }

        // 만든 메뉴들에 표시 플래그 0x4000을 켠다.
        foreach (uint token in menus)
        {
            Need(hooks.Node)(token).Flags |= 0x4000u;
        }

        Need(hooks.Mark)(world ? GameMenuCommands.ShowTecMenu2Command : KnowledgeMenuScript.ShowTechnologyCommand);
        return menus;
    }

    /// <summary>00492b60: 전체 카드 토큰을 생성 순서대로 반환한다.</summary>
    /// <param name="types">같은 현재 TYPE 표다.</param>
    /// <param name="state">화면/언어/아이콘 치수와 원본 타입/명령 전역이다.</param>
    /// <param name="hooks">같은 실제 Gump 장치다.</param>
    /// <returns>전체 카드 토큰을 생성 순서대로 반환한다.</returns>
    /// <remarks>사용법은 Storm 진입 때 호출한다. 기존 Storm 호출의 공개 계약과 기본 F6를 유지한다. cpppj RawKnowledgeMenu.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static List<uint> ShowKnowledgeMenu(IReadOnlyList<OriginalTypeRecord> types, KnowledgeMenuState state, KnowledgeMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        return ShowKnowledgeThemeMenu(types, state, hooks, false);
    }

    /// <summary>00493210의 theme 4..7과 아이콘 12..15를 같은 정렬/실제 카드로 작성한다.</summary>
    /// <param name="types">같은 현재 TYPE 표다.</param>
    /// <param name="state">화면/언어/아이콘 치수와 원본 타입/명령 전역이다.</param>
    /// <param name="hooks">같은 실제 Gump 장치다.</param>
    /// <returns>전체 카드 토큰을 생성 순서대로 반환한다.</returns>
    /// <remarks>사용법은 World 진입 때 호출한다. World 원소는 별도 명령으로만 선택한다. cpppj RawKnowledgeMenu.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static List<uint> ShowWorldKnowledgeMenu(IReadOnlyList<OriginalTypeRecord> types, KnowledgeMenuState state, KnowledgeMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        return ShowKnowledgeThemeMenu(types, state, hooks, true);
    }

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
        // 두 진영용 메뉴를 차례로 만든다.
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

        // 만든 메뉴들의 화면 위치를 정한다.
        foreach (uint token in menus)
        {
            Need(hooks.Position)(token);
        }

        // 만든 메뉴들에 표시 플래그 0x4000을 켠다.
        foreach (uint token in menus)
        {
            Need(hooks.Node)(token).Flags |= 0x4000u;
        }

        Need(hooks.Mark)(GameMenuCommands.ShowTecSideMenuCommand);
        return menus;
    }
}
