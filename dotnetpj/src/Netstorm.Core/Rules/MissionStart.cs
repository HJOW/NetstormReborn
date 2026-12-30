using Netstorm.Assets;

// 화면과 장치에 매이지 않는 공용 코드의 네임스페이스다. 이 파일에는 TechPermissions, MissionStart 형식이 있다.
namespace Netstorm.Core.Rules;

/// <summary>
/// 타입별 "만들 수 있는 기술" 표. 머리 값 techAllowed 는 이 표의 **시작 상태**일 뿐이다: 원본은 미션 시작에 머리 값으로 표를 채우고
/// (Mission.cpp FUN_00482eb0), 튜토리얼 단계 처리가 실행 중에 표를 바꾼다 — 예: 튜토리얼 2 는 단계 B 에서 sunFactory 를 허용한다
/// (docs/exe/mission-header-flags.md). 그래서 이 표는 <see cref="SetAll"/>·<see cref="Set"/> 으로 바꿀 수 있다.
/// 머리 값 해석 순서: ';' 로 나눈 토큰을 차례로 읽으며 "deny"·"allow" 는 현재 모드를 바꾸고, "all" 은 모든 타입에,
/// 타입 이름은 그 타입에만 현재 모드를 적용한다 (Totalmade.cpp FUN_004c23c0·004c23e0, 조회는 FUN_004c2400).
/// techAllowed 가 없으면 모든 타입이 허용된다.
/// 원본이 이 표를 확인하는 곳은 메뉴·덱(사제 Construct 메뉴 항목, 생산 목록 메뉴, 덱 갱신, 신전의 골렘 항목)이다.
/// </summary>
public sealed class TechPermissions
{
    /// <summary>모든 타입의 기본값 (마지막 "all" 이 정한 값, 처음에는 허용)</summary>
    private bool _defaultAllowed = true;

    /// <summary>타입별로 따로 정한 값 (이름 → 허용 여부, 대소문자 무시)</summary>
    private readonly Dictionary<string, bool> _overrides = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>techAllowed 문자열을 해석한다</summary>
    /// <param name="value">머리 값 (없으면 모두 허용)</param>
    public static TechPermissions Parse(string? value)
    {
        var permissions = new TechPermissions();
        bool allow = true;
        // 토큰을 원본과 같은 순서로 적용한다
        foreach (string raw in (value ?? "").Split(';'))
        {
            string token = raw.Trim();
            if (token.Length == 0)
            {
                continue;
            }
            if (token.Equals("deny", StringComparison.OrdinalIgnoreCase))
            {
                allow = false;
            }
            else if (token.Equals("allow", StringComparison.OrdinalIgnoreCase))
            {
                allow = true;
            }
            else if (token.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                // "all" 은 앞서 정한 개별 값까지 모두 덮어쓴다 (원본은 표 전체를 다시 채운다)
                permissions.SetAll(allow);
            }
            else
            {
                permissions.Set(token, allow);
            }
        }
        return permissions;
    }

    /// <summary>모든 타입의 허용 여부를 한 값으로 다시 채운다 (원본 FUN_004c23c0: 개별 값은 모두 사라진다)</summary>
    /// <param name="allowed">허용 여부</param>
    public void SetAll(bool allowed)
    {
        _defaultAllowed = allowed;
        _overrides.Clear();
    }

    /// <summary>타입 하나의 허용 여부를 바꾼다 (원본 FUN_004c23e0: 미션 시작 해석과 튜토리얼 단계 처리가 부른다)</summary>
    /// <param name="typeName">.type 이름</param>
    /// <param name="allowed">허용 여부</param>
    public void Set(string typeName, bool allowed) => _overrides[typeName] = allowed;

    /// <summary>타입을 만들거나 등록할 수 있는지</summary>
    /// <param name="typeName">.type 이름</param>
    public bool IsAllowed(string typeName) => _overrides.TryGetValue(typeName, out bool allowed) ? allowed : _defaultAllowed;

    /// <summary>
    /// 같은 값을 가진 독립된 표를 만든다. 표는 실행 중에 바뀌므로 세션마다 자기 복사본을 써야 한다
    /// (같은 <see cref="MissionStart"/> 로 세션을 둘 만들었을 때 한쪽의 변경이 다른 쪽에 새지 않게 한다).
    /// </summary>
    public TechPermissions Clone()
    {
        var copy = new TechPermissions { _defaultAllowed = _defaultAllowed };
        // 개별 값을 그대로 옮긴다
        foreach ((string name, bool allowed) in _overrides)
        {
            copy._overrides[name] = allowed;
        }
        return copy;
    }

    /// <summary>
    /// 표의 내용을 이름 순서로 나열한다 (기본값 뒤에 개별 값). 세션 검사합이 Dictionary 순회 순서에 의존하지 않도록
    /// 이름을 소문자로 바꿔 순서대로 내준다.
    /// </summary>
    public IEnumerable<(string Name, bool Allowed)> Snapshot() =>
        _overrides.Select(pair => (pair.Key.ToLowerInvariant(), pair.Value)).OrderBy(pair => pair.Item1, StringComparer.Ordinal);

    /// <summary>모든 타입의 기본 허용 값 (마지막 "all" 이 정한 값)</summary>
    public bool DefaultAllowed => _defaultAllowed;
}

/// <summary>
/// 미션 머리 값에서 읽은 플레이어 시작 조건 (docs/formats/mission-script.md 머리 값 표).
/// myStartMoney·myTech 의 의미는 문서와 원본 실행 관찰로 확인했다:
/// 튜토리얼 1(myStartMoney = 0)은 0 SP, 튜토리얼 2(10000, myTech = "sunArcher")는 10,000 SP·Sun Disc Thrower 지식으로 시작한다
/// (docs/screens/README.md 1.6·1.7절).
/// </summary>
/// <param name="Title">미션 제목 (title)</param>
/// <param name="LoadFort">불러올 맵 이름 (loadFort, 없으면 미션 파일 이름)</param>
/// <param name="StartStormPower">시작 Storm Power (myStartMoney, 없으면 null — 전투 옵션의 시작 금액을 쓴다)</param>
/// <param name="Knowledge">시작 지식 (myTech 의 ';' 구분 타입 이름)</param>
/// <param name="Tech">만들 수 있는 기술 (techAllowed)</param>
/// <param name="DenySalvage">회수 금지의 시작 값 (denySalvage). 실행 중 바뀔 수 있다 — 튜토리얼 2 는 1 로 시작해 단계 H 에서 0 이 된다</param>
/// <param name="DenyAscend">승천 금지의 시작 값 (denyAscend)</param>
/// <param name="AiOff">AI 끔 (aiOff)</param>
/// <param name="TutorialNumber">튜토리얼 번호 (tutorialNumber, 없으면 null)</param>
public sealed record MissionStart(string? Title, string? LoadFort, int? StartStormPower, IReadOnlyList<string> Knowledge,
    TechPermissions Tech, bool DenySalvage, bool DenyAscend, bool AiOff, int? TutorialNumber)
{
    /// <summary>원본 그룹 조회 표의 유효 생산 그룹. 지식 창의 표시 순서·표시 제외 조건과 독립적이다.</summary>
    private static readonly string[] TechnologyGroups =
        ["archer", "cannon", "blocker", "aviary", "flyer", "battery", "fence", "walker", "balloon"];

    /// <summary>AI 플레이어 번호의 최대값 (원본 머리 값 ai1~ai8, exe 승패 판정 FUN_004c36c0 도 1~8 을 검사한다)</summary>
    public const int MaximumPlayer = 8;

    /// <summary>임시 전략 AI를 연결한 공개 캠페인 미션 (1-1·1-2, 없으면 null). 다른 미션에는 임시 전략을 적용하지 않는다.</summary>
    public CampaignMission? Campaign => CampaignAccess.Find(LoadFort) ?? CampaignAccess.Find(Title);

    /// <summary>임시 전략 AI를 쓰는 공개 캠페인 미션인지.</summary>
    public bool UsesCampaignAi => Campaign != null;
    /// <summary>
    /// 번호 없는 구식 머리 값 aiStartMoney (없으면 null). 원본에서 번호 없는 ai 설정은 **플레이어 2** 의 기본 입력이다.
    /// 맵의 개발용 Money와 구분한다. 플레이어별 값은 <see cref="AiStormPower"/> 로 얻는다.
    /// </summary>
    public int? AiStartMoney { get; init; }
    /// <summary>번호 없는 구식 머리 값 aiTech 의 시작 지식 (플레이어 2 의 기본 입력). 플레이어별 값은 <see cref="AiKnowledgeFor"/> 로 얻는다.</summary>
    public IReadOnlyList<string> AiKnowledge { get; init; } = [];

    /// <summary>번호가 붙은 머리 값 aiNStartMoney (AI 번호 → 시작 Storm Power). 적히지 않은 번호는 없다.</summary>
    public IReadOnlyDictionary<int, int> AiStartMoneyByPlayer { get; init; } = new Dictionary<int, int>();

    /// <summary>번호가 붙은 머리 값 aiNTech (AI 번호 → 시작 지식 이름 목록). 적히지 않은 번호는 없다.</summary>
    public IReadOnlyDictionary<int, IReadOnlyList<string>> AiKnowledgeByPlayer { get; init; } = new Dictionary<int, IReadOnlyList<string>>();

    /// <summary>
    /// AI 플레이어의 시작 Storm Power. 번호가 붙은 값(aiNStartMoney)이 먼저이고, 플레이어 2 는 번호 없는 aiStartMoney 를
    /// 대신 쓸 수 있으며, 어느 것도 없으면 0 이다. 사람 플레이어의 시작 값은 <see cref="StormPower"/> 다.
    /// </summary>
    /// <param name="player">AI 플레이어 번호 (2~8)</param>
    /// <remarks>
    /// 원본 시작 조건 읽기 004c2b20 → 004c2d40 (기준 구현 cpppj/src/o/Player.cpp, docs/exe/cpp-world-reconstruction.md).
    /// 2026-10-10 추가: 이전에는 번호 없는 값만 읽고 공개 캠페인 미션에만 적용해, Save the Island! 의 AI 가 2000 대신
    /// 전투 옵션 금액으로, TEST01 의 AI 2·3 이 0 대신 전투 옵션 금액으로 시작했다 (LEFT_JOBS.dotnetpj.md 6-2).
    /// </remarks>
    public int AiStormPower(int player) =>
        AiStartMoneyByPlayer.TryGetValue(player, out int money) ? money : player == LegacyAiPlayer ? AiStartMoney ?? 0 : 0;

    /// <summary>
    /// AI 플레이어의 시작 지식 이름 목록 (all 은 확장하지 않은 머리 값 그대로). 번호가 붙은 값(aiNTech)이 먼저이고,
    /// 플레이어 2 는 번호 없는 aiTech 를 대신 쓸 수 있으며, 어느 것도 없으면 빈 목록이다.
    /// all 확장은 <see cref="ExpandKnowledge"/> 로 한다.
    /// </summary>
    /// <param name="player">AI 플레이어 번호 (2~8)</param>
    public IReadOnlyList<string> AiKnowledgeFor(int player) =>
        AiKnowledgeByPlayer.TryGetValue(player, out IReadOnlyList<string>? names) ? names : player == LegacyAiPlayer ? AiKnowledge : [];

    /// <summary>번호 없는 구식 ai 머리 값(aiName·aiTech·aiStartMoney 등)이 가리키는 플레이어 번호.</summary>
    public const int LegacyAiPlayer = 2;
    /// <summary>원본 aiCollectors의 초기 수집 유닛 수.</summary>
    public int AiCollectors { get; init; }
    /// <summary>AI 판단 간격(초). 원본 aiTimeBetweenMoves를 우선한다.</summary>
    public int AiMoveInterval { get; init; } = 6;

    /// <summary>
    /// 소유자별 동맹 목록 원문 (머리 값 aiNAllyList = "1;4"). 원본 AI 생성이 그 소유자(N)의 한 방향 동맹 행에 더한다.
    /// 값은 따옴표만 벗긴 원문이며 해석은 <see cref="AllyMask"/> 가 원본 규칙(';' 구분·atol)으로 한다.
    /// </summary>
    public IReadOnlyDictionary<int, string> AllyListTexts { get; init; } = new Dictionary<int, string>();

    /// <summary>
    /// 모든 AI 에 공통인 동맹 목록 원문 (번호 없는 머리 값 aiAllyList). 원본 AI 설정은 공통 값을 먼저 적용한 뒤
    /// 소유자별 값을 더하므로(004c2d40) 이 값은 플레이어 2 만이 아니라 모든 AI 에 적용된다.
    /// </summary>
    public string CommonAllyListText { get; init; } = "";

    /// <summary>
    /// 소유자 N 의 AI 동맹 마스크: 공통 aiAllyList 와 aiNAllyList 의 항목을 합친다. 항목은 ';' 로만 나누고(쉼표는 구분자가 아니다)
    /// 각 항목에 atol 을 적용해 양수일 때만 <c>1 &lt;&lt; (값 &amp; 31)</c> 비트를 OR 한다. 목록의 앞 10개 항목만 읽는다.
    /// 자기 비트는 여기서 더하지 않는다(<see cref="PlayerParticipation.SetAlliance"/> 가 더한다).
    /// 이 마스크는 N 쪽 한 방향이며 반대 방향은 별도다.
    /// </summary>
    /// <param name="owner">AI 소유자 번호(1~8).</param>
    /// <remarks>
    /// 원본 RawMissionAiSettings(0040f030/004c2d90): 공통(-1)→소유자 순서, 빈 값은 쓰지 않는 누적 OR. myAllyList 는 원본 실행 파일에
    /// 없는 키라 읽지 않는다(2026-10-15 감사 D03 — 2026-10-01 에 승패 오발동 우회로 넣었던 해석을 철회).
    /// </remarks>
    public uint AllyMask(int owner)
    {
        uint mask = 0;
        string[] texts = [CommonAllyListText, AllyListTexts.GetValueOrDefault(owner, "")];
        // 공통 → 소유자 순서로 목록의 앞 10개 항목만 읽는다.
        foreach (string text in texts)
        {
            // 항목마다 atol 을 적용하고 양수만 비트로 더한다.
            for (int index = 0; index < AllyListItemLimit; index++)
            {
                int value = ConfigNumbers.ParseLong(ConfigNumbers.ListItem(text, index));
                if (value > 0) mask |= 1u << (value & 31);
            }
        }
        return mask;
    }

    /// <summary>원본이 동맹 목록에서 읽는 항목 수의 상한(앞 10개).</summary>
    private const int AllyListItemLimit = 10;

    /// <summary>
    /// AI 플레이어의 색 번호 덮어쓰기 (aiNColor = red → N 의 색 2). 색 이름 목록에 없는 값은 넣지 않는다.
    /// 원본은 AI 플레이어를 만들 때만 적용하므로, 편집기 Test Battle 처럼 AI 를 만들지 않는 전투에서는 비워 둔다
    /// (2026-10-03 TEST01 녹화: ai2color=orange·ai3color=red 인데 화면은 기본색인 빨강·흰색이었다).
    /// </summary>
    public IReadOnlyDictionary<int, int> AiColors { get; init; } = new Dictionary<int, int>();

    /// <summary>
    /// 기절하지 않은 사제·동맹 사제도 수송 유닛이 집을 수 있는지 (allowAnyCapture). 구출 미션(3-4 Enemy Territory)이 쓴다.
    /// </summary>
    public bool AllowAnyCapture { get; init; }

    /// <summary>미션 스크립트의 머리 값으로 만든다</summary>
    /// <param name="script">미션 스크립트</param>
    public static MissionStart FromScript(MissionScript script) => FromHeader(script.GetHeader);

    /// <summary>머리 값 조회 함수로 만든다 (값은 원본처럼 따옴표를 벗겨 쓴다)</summary>
    /// <param name="header">키 → 원문 값 (없으면 null)</param>
    public static MissionStart FromHeader(Func<string, string?> header)
    {
        // 머리말 값을 공백과 따옴표를 벗겨 돌려주며 없으면 null이다.
        string? Text(string key) => header(key) is { } raw ? raw.Trim().Trim('"').Trim() : null;
        // 머리말 값을 정수로 읽으며 실패하면 null이다.
        int? Number(string key) => int.TryParse(Text(key), out int value) ? value : null;
        // 머리말 값이 0이 아닌 정수이면 참이다.
        bool Flag(string key) => Number(key) is { } value && value != 0;
        string[] knowledge = (Text("myTech") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var allies = new Dictionary<int, string>();
        var colors = new Dictionary<int, int>();
        var money = new Dictionary<int, int>();
        var tech = new Dictionary<int, IReadOnlyList<string>>();
        // 이름 목록 문자열("a;b")을 나눈다
        static string[] Names(string? text) => (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        // ai1~ai8 의 동맹 목록·색·시작 금액·시작 지식을 읽는다. 번호 없는 구식 키는 원본처럼 플레이어 2 가 대신 쓴다
        // (동맹·색은 여기서 합치고, 금액·지식은 AiStormPower·AiKnowledgeFor 가 조회할 때 합친다).
        for (int player = 1; player <= MaximumPlayer; player++)
        {
            // 이 번호의 ai 머리 값을 읽는다: "ai<번호><접미어>" 가 먼저이고 플레이어 2 는 번호 없는 "ai<접미어>" 도 본다
            string? Ai(string suffix) => Text($"ai{player}{suffix}") ?? (player == LegacyAiPlayer ? Text($"ai{suffix}") : null);
            // 동맹 목록은 번호 없는 값이 플레이어 2 전용이 아니라 모든 AI 의 공통 기본값이므로 ai<번호>AllyList 만 따로 읽는다.
            if (Text($"ai{player}AllyList") is { Length: > 0 } allyList)
            {
                allies[player] = allyList;
            }
            int color = PlayerColors.Parse(Ai("Color"));
            if (color > PlayerColors.None)
            {
                colors[player] = color;
            }
            if (Number($"ai{player}StartMoney") is int start)
            {
                money[player] = start;
            }
            if (Text($"ai{player}Tech") is { } names)
            {
                tech[player] = Names(names);
            }
        }
        return new MissionStart(Text("title"), Text("loadFort"), Number("myStartMoney"), knowledge,
            TechPermissions.Parse(Text("techAllowed")), Flag("denySalvage"), Flag("denyAscend"), Flag("aiOff"), Number("tutorialNumber"))
        {
            AllyListTexts = allies,
            CommonAllyListText = Text("aiAllyList") ?? "",
            AiColors = colors,
            AllowAnyCapture = Flag("allowAnyCapture"),
            AiStartMoney = Number("aiStartMoney"),
            AiKnowledge = Names(Text("aiTech")),
            AiStartMoneyByPlayer = money,
            AiKnowledgeByPlayer = tech,
            AiCollectors = Math.Clamp(Number("aiCollectors") ?? 0, 0, 8),
            AiMoveInterval = Math.Max(1, Number("aiTimeBetweenMoves") ?? 6),
        };
    }

    /// <summary>
    /// 생산 창 상태에 시작 지식을 넣는다. all은 원본처럼 group이 있는 타입들로 확장하고 techAllowed로 막힌 타입은 제외한다.
    /// </summary>
    /// <param name="deck">플레이어 생산 창</param>
    /// <param name="types">all 확장에 쓸 타입 목록. 개별 이름만 있는 경우에는 생략할 수 있다.</param>
    public void ApplyKnowledge(ProductionDeck deck, TypeCatalog? types = null)
    {
        // 시작 지식 중 허용된 타입만 배운다
        foreach (string name in ExpandKnowledge(Knowledge, types).Where(Tech.IsAllowed))
        {
            deck.LearnKnowledge(name);
        }
    }

    /// <summary>
    /// 시작 지식의 all을 원본 Player.cpp 004914e0의 group != NO_GROUP(10) 목록으로 확장한다.
    /// 그룹 순서는 타입 로딩 순서이며, 생산 창의 집합이 중복 이름을 제거한다.
    /// </summary>
    public static IEnumerable<string> ExpandKnowledge(IEnumerable<string> names, TypeCatalog? types = null)
    {
        // 명시 이름과 all을 원본 입력 순서대로 처리한다.
        foreach (string name in names)
        {
            if (!name.Equals("all", StringComparison.OrdinalIgnoreCase)) { yield return name; continue; }
            if (types == null) throw new ArgumentException("시작 지식 all을 확장하려면 타입 목록이 필요합니다.", nameof(types));
            // 원본 group 조회 표의 생산 그룹에 속하는 타입만 넣는다. 효과·장식은 그룹이 없다.
            foreach (TypeInfo type in types.Types)
            {
                if (type.Definition.GetString("group") is { } group
                    && TechnologyGroups.Contains(group, StringComparer.OrdinalIgnoreCase)) yield return type.Name;
            }
        }
    }

    /// <summary>시작 Storm Power: 미션 값이 있으면 그것, 없으면 전투 옵션의 시작 금액</summary>
    /// <param name="options">전투 옵션</param>
    public int StormPower(BattleOptions options) => StartStormPower ?? options.StartingStormPower;
}
