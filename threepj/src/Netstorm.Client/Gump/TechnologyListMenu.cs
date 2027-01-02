using Netstorm.Core.Original;

namespace Netstorm.Client.Gump; // 희생 보상 창의 기술 목록을 이미 열린 HTML 메뉴 열에 적는다.

/// <summary><see cref="TechnologyListMenu"/>가 빌리는 실제 게임 조회와 메뉴 작성 장치다.</summary>
/// <remarks>사용법: 고른 갈래에 필요한 것만 채운다. 빈 것에 닿으면 예외다. 2026-12-25 DN 2.460에서 추가했다.</remarks>
public sealed class TechnologyListMenuHooks
{
    /// <summary>현재 TYPE 개수다. 반복할 때마다 다시 읽는다.</summary>
    public Func<int>? TypeCount { get; init; }
    /// <summary>번호로 읽는 현재 TYPE 기록이다.</summary>
    public Func<uint, OriginalTypeRecord>? Type { get; init; }
    /// <summary>목록에서 빼는 사제 TYPE이다.</summary>
    public Func<uint>? PriestType { get; init; }
    /// <summary>행을 만들지 않는 신전 생산물 TYPE이다.</summary>
    public Func<uint>? TempleProduct { get; init; }
    /// <summary>현재 플레이어의 기술 부모 SID다.</summary>
    public Func<uint>? CurrentTechnology { get; init; }
    /// <summary>제단의 현재 단계(1부터)다.</summary>
    public Func<uint, uint>? Level { get; init; }
    /// <summary>기술 부모가 그 TYPE을 가졌으면 0이 아니다.</summary>
    public Func<uint, uint, uint>? Owns { get; init; }
    /// <summary>현재 언어의 번역이다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>TYPE의 번역된 이름이다.</summary>
    public Func<uint, string>? Description { get; init; }
    /// <summary>"이름 (단계)" 서식이다.</summary>
    public Func<string, string, int, string>? Format { get; init; }
    /// <summary>메뉴 행 추가다. 글, 명령, 인자, 고를 수 있는지 순서다.</summary>
    public Action<string, uint, uint, bool>? Item { get; init; }
    /// <summary>단계가 범위 밖일 때의 원문 진단 줄 번호다.</summary>
    public Action<uint>? Assertion { get; init; }
    /// <summary>현재 메뉴를 실제 제단에 붙인다. 제단이 없어지면 창도 닫힌다.</summary>
    public Action<uint>? Reference { get; init; }
    /// <summary>원소 이름의 번역이다.</summary>
    public Func<int, string>? ThemeName { get; init; }
    /// <summary>글 하나를 끼우는 서식이다.</summary>
    public Func<string, string, string>? FormatString { get; init; }
    /// <summary>수 하나를 끼우는 서식이다.</summary>
    public Func<string, int, string>? FormatNumber { get; init; }
    /// <summary>구분선 추가다.</summary>
    public Action? Separator { get; init; }
    /// <summary>제단 자리의 표면 SID다. 지도 밖이면 0이다.</summary>
    public Func<uint, uint>? Surface { get; init; }
    /// <summary>현재 객체 풀 크기다.</summary>
    public Func<uint>? PoolCapacity { get; init; }
    /// <summary>황금(스톰 파워) TYPE이다.</summary>
    public Func<uint>? NuggetType { get; init; }
    /// <summary>랭크 상승을 뜻하는 noIsland TYPE이다.</summary>
    public Func<uint>? NoIslandType { get; init; }
    /// <summary>현재 랭크다.</summary>
    public Func<uint>? Rank { get; init; }
    /// <summary>랭크 상한이다.</summary>
    public Func<int>? MaximumRank { get; init; }
    /// <summary>본섬 번호를 읽는 함수다. 플레이어 기록을 먼저 고르고 값은 나중에 읽는다.</summary>
    public Func<Func<uint>>? HomeIsland { get; init; }
    /// <summary>표면 SID의 섬 번호다.</summary>
    public Func<uint, uint>? Island { get; init; }
}

/// <summary>희생 보상으로 고를 기술·제단 업그레이드·스톰 파워 행을 적는다.</summary>
/// <remarks>
/// 사용법: HTML 메타 <c>*TECHLIST*</c>는 <see cref="AppendAll"/>, <c>*THEMETECHLIST*</c>는 <see cref="AppendTheme"/>를 부른다.
/// cpppj client/TechnologyListMenu.cpp(원문 004cb320·004cb3f0·004cb4b0·004cb690)와 같은 순서다. 2026-12-25 DN 2.460에서 추가했다.
/// </remarks>
/// <param name="hooks">실제 조회와 작성 장치다.</param>
public sealed class TechnologyListMenu(TechnologyListMenuHooks hooks)
{
    /// <summary>행 후보를 담는 원문의 고정 칸 수다.</summary>
    private const int ListCapacity = 40;
    /// <summary>기술 하나를 고르는 실제 명령이다.</summary>
    public const uint LearnCommand = 0x020000d5u;
    /// <summary>제단 업그레이드를 요청하는 실제 명령이다.</summary>
    public const uint UpgradeCommand = 0x020000d4u;
    /// <summary>아무 일도 하지 않는 제목 행의 명령이다.</summary>
    public const uint DoNothingCommand = 0x02000089u;
    /// <summary>원소를 가리지 않고 모두 세는 원문의 테마 번호다.</summary>
    private const int EveryTheme = 5;
    /// <summary>목록에서 늘 빠지는 TYPE 묶음이다.</summary>
    private const int ExcludedGroup = 10;

    /// <summary>닿은 장치만 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("기술 목록의 실제 장치 미연결");

    /// <summary>이미 가진 기술을 센다.</summary>
    /// <param name="output">받을 칸이다. 비어 있으면 세기만 한다.</param><param name="stored">저장한 수다.</param>
    /// <param name="theme">원소다.</param><param name="level">단계(0부터)다.</param><returns>맞는 전체 수다.</returns>
    public int CountKnown(Span<uint> output, ref int stored, int theme, int level) => Count(output, ref stored, theme, level, true);

    /// <summary>가졌는지와 무관하게 후보를 센다.</summary>
    /// <param name="output">받을 칸이다. 비어 있으면 세기만 한다.</param><param name="stored">저장한 수다.</param>
    /// <param name="theme">원소다.</param><param name="level">단계(0부터)다.</param><returns>맞는 전체 수다.</returns>
    public int CountCandidates(Span<uint> output, ref int stored, int theme, int level) => Count(output, ref stored, theme, level, false);

    /// <summary>두 세기의 공통 본체다. 칸이 모자라도 전체 수는 계속 센다.</summary>
    private int Count(Span<uint> output, ref int stored, int theme, int level, bool known)
    {
        if (level is (< 0 or > 2) and not -1) Need(hooks.Assertion)(known ? 0xb94u : 0xbadu);
        uint parent = Need(hooks.CurrentTechnology)(); int count = 0;
        // 소유 조회 뒤에 바뀐 TYPE 개수를 다음 조건에서 다시 읽는다.
        for (int index = 0; index < Need(hooks.TypeCount)(); index++)
        {
            OriginalTypeRecord type = Need(hooks.Type)((uint)index);
            if ((uint)index == Need(hooks.PriestType)() || type.Group == ExcludedGroup
                || (theme != EveryTheme && (type.Theme != theme || type.Level != level))) continue;
            if (known && Need(hooks.Owns)(parent, (uint)index) == 0) continue;
            if (stored < output.Length) output[stored++] = (uint)index;
            count++;
        }
        return count;
    }

    /// <summary>한 원소의 기술 행을 단계 순서로 적는다. 이미 가진 기술은 고를 수 없는 행이다.</summary>
    /// <param name="target">제단 SID다.</param><param name="theme">원소다.</param>
    public void AppendTheme(uint target, int theme)
    {
        int level = unchecked((int)(Need(hooks.Level)(target) - 1u));
        Span<uint> known = stackalloc uint[ListCapacity], candidates = stackalloc uint[ListCapacity];
        int knownStored = 0, candidateStored = 0;
        _ = CountKnown(known, ref knownStored, theme, level);
        int count = CountCandidates(candidates, ref candidateStored, theme, level);
        uint parent = Need(hooks.CurrentTechnology)();
        // 낮은 단계부터 적는다. 단계가 음수면 행이 없다.
        for (int current = 0; current <= level; current++)
        {
            // 칸보다 후보가 많으면 원문처럼 저장한 수의 나머지로 다시 읽는다.
            for (int index = 0; index < count; index++)
            {
                uint number = candidateStored != 0 ? candidates[index % candidateStored] : 0;
                OriginalTypeRecord type = Need(hooks.Type)(number);
                if (type.Level != current || number == Need(hooks.TempleProduct)()) continue;
                uint owned = Need(hooks.Owns)(parent, number);
                string pattern = Need(hooks.Translate)("%s (Level %d)");
                int displayLevel = type.Level + 1;
                string label = Need(hooks.Format)(pattern, Need(hooks.Description)(number), displayLevel);
                Need(hooks.Item)(label, LearnCommand, number, owned == 0);
            }
            if (current == int.MaxValue) break;
        }
    }

    /// <summary>네 원소의 기술, 제단 업그레이드(또는 랭크 상승), 스톰 파워 행을 모두 적는다.</summary>
    /// <param name="target">제단이다. 하위 WORD만 SID로 쓴다.</param>
    public void AppendAll(uint target)
    {
        target &= 0xffffu;
        uint rawLevel = Need(hooks.Level)(target); int level = unchecked((int)(rawLevel - 1u));
        Need(hooks.Reference)(target);
        // 원소마다 제목, 기술 행, 구분선을 적는다. 결과를 버리는 두 세기도 원문 조회 순서대로 부른다.
        for (int theme = 0; theme < 4; theme++)
        {
            int stored = 0;
            _ = CountCandidates([], ref stored, theme, level); _ = CountKnown([], ref stored, theme, level);
            Need(hooks.Item)(Need(hooks.FormatString)("~y%s", Need(hooks.ThemeName)(theme)), DoNothingCommand, 0, false);
            AppendTheme(target, theme); Need(hooks.Separator)();
        }
        uint surface = Need(hooks.Surface)(target), parent = Need(hooks.CurrentTechnology)(); int known = 0, total = 0;
        // 가진 기술 전체를 센다. 원소와 단계는 가리지 않는다.
        for (int index = 0; index < Need(hooks.TypeCount)(); index++)
            if (Counts(index) && Need(hooks.Owns)(parent, (uint)index) != 0) known++;
        _ = Need(hooks.CurrentTechnology)();
        // 기술 전체를 센다.
        for (int index = 0; index < Need(hooks.TypeCount)(); index++)
            if (Counts(index)) total++;
        if (total <= known)
        {
            // 모든 기술을 가졌으면 랭크 상승을 권한다. 랭크는 원문처럼 비교마다 다시 읽는다.
            _ = Need(hooks.Rank)();
            int next = NextRank();
            next = next < 0 ? 0 : NextRank();
            Need(hooks.Item)(Need(hooks.FormatNumber)(Need(hooks.Translate)("ADVANCE TO RANK %d!!"), unchecked(next + 1)), LearnCommand, Need(hooks.NoIslandType)(), true);
        }
        else if (level == 2)
            Need(hooks.Item)(Need(hooks.FormatString)(Need(hooks.Translate)("Altar at Max %sLevel"), ""), DoNothingCommand, 0, false);
        else
        {
            bool enabled = false;
            // 본섬 위의 제단만 업그레이드할 수 있다.
            if (level < 2 && surface != 0 && surface < Need(hooks.PoolCapacity)())
            {
                Func<uint> home = Need(hooks.HomeIsland)(); uint island = Need(hooks.Island)(surface); enabled = island == home();
            }
            Need(hooks.Item)(Need(hooks.FormatNumber)(Need(hooks.Translate)("Upgrade Altar to Level %d"), unchecked((int)(rawLevel + 1u))), UpgradeCommand, target, enabled);
        }
        Need(hooks.Item)(Need(hooks.Translate)("Get 5,000 ~[IfortGump.3]"), LearnCommand, Need(hooks.NuggetType)(), true);
    }

    /// <summary>사제와 제외 묶음이 아닌 기술 TYPE인지 본다.</summary>
    private bool Counts(int index)
    {
        OriginalTypeRecord type = Need(hooks.Type)((uint)index);
        return (uint)index != Need(hooks.PriestType)() && type.Group != ExcludedGroup;
    }

    /// <summary>상한을 넘지 않는 다음 랭크다.</summary>
    private int NextRank()
    {
        uint rank = Need(hooks.Rank)(); int maximum = Need(hooks.MaximumRank)();
        return maximum < unchecked((int)(rank + 1u)) ? Need(hooks.MaximumRank)() : unchecked((int)(Need(hooks.Rank)() + 1u));
    }
}
