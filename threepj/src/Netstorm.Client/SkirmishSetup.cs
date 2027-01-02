using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Netstorm.Core.Original;

// AGENTS 12차 스커미시의 설정 저장·Tell 대상 해석·화면 본문·시작 대본이다. 근거: cpppj client/SkirmishSetup.cpp.
namespace Netstorm.Client;

/// <summary>금지 유닛 후보 한 칸이다.</summary>
/// <param name="Type">미션 techAllowed에 쓰는 내부 타입 이름이다.</param>
/// <param name="Label">화면에 보이는 영어 이름(번역 키)이다.</param>
public readonly record struct SkirmishBannable(string Type, string Label);

/// <summary>AI 한 명의 설정이다.</summary>
/// <param name="Difficulty">이 AI에만 적용하는 난이도다(옵션 난이도 대신).</param>
/// <param name="Ally">참이면 플레이어와 같은 편이다.</param>
public readonly record struct SkirmishAi(AiDifficultyLevel Difficulty, bool Ally);

/// <summary>설정 화면 전체의 값이다. options.cfg에 저장해 다음 실행에도 유지한다.</summary>
/// <remarks>2026-12-19 2.318에서 추가했다.</remarks>
public sealed class SkirmishSettings
{
    /// <summary>AI 수(1..7)이며 소유자 2..(1+AiCount)가 쓴다.</summary>
    public int AiCount { get; set; } = 1;
    /// <summary>소유자 2..8의 AI 설정이다.</summary>
    public SkirmishAi[] Ai { get; } = Enumerable.Repeat(new SkirmishAi(AiDifficultyLevel.Normal, false), SkirmishSetup.MaxAi).ToArray();
    /// <summary>금지한 내부 타입 이름이며 최대 5개다.</summary>
    public List<string> Bans { get; } = [];
    /// <summary>설정을 읽은 시점의 양끝 난이도 해금 상태다.</summary>
    /// <remarks>2026-12-22 2.356에서 CPP1493의 스커미시 AI별 잠금 단계 숨김을 위해 추가했다.</remarks>
    public DifficultyUnlocks Unlocks { get; set; } = DifficultyUnlocks.Locked;
}

/// <summary>스커미시 Tell 대상의 종류다.</summary>
public enum SkirmishScreen
{
    /// <summary>스커미시 대상이 아니다.</summary>
    None,
    /// <summary>첫 설정 화면이다.</summary>
    Main,
    /// <summary>AI 수 고르기다.</summary>
    Count,
    /// <summary>한 AI의 난이도·진영이다.</summary>
    Ai,
    /// <summary>금지 유닛이다.</summary>
    Bans,
    /// <summary>값 적용 동작이다.</summary>
    Set,
    /// <summary>게임 시작이다.</summary>
    Start,
}

/// <summary>해석한 Tell 대상이다.</summary>
/// <param name="Kind">화면 종류다.</param>
/// <param name="Args">괄호 안 인자다.</param>
public readonly record struct SkirmishTarget(SkirmishScreen Kind, IReadOnlyList<string> Args);

/// <summary>시작에 쓰는 생성 미션이다. 월드는 참가자별 시작 섬·중앙섬·무작위 간헐천으로 만든다.</summary>
/// <param name="Script">생성한 미션 대본이다.</param>
/// <param name="Islands">소유자 1..N+1 순서의 시작 섬이다.</param>
/// <param name="Central">중앙섬 영역 기록 6바이트다.</param>
/// <param name="MapSize">맵 크기 옵션(0..3)이다.</param>
public sealed record SkirmishLaunch(string Script, IReadOnlyList<(string Fort, int Territory)> Islands, byte[] Central, int MapSize);

/// <summary>스커미시의 게임 규칙·화면 문구·설정 저장만 두며 창과 월드는 호출자가 소유한다.</summary>
public static class SkirmishSetup
{
    /// <summary>생성 미션 이름이다.</summary>
    public const string MissionName = "Skirmish";
    /// <summary>AI 수의 최대값이다(소유자 2..8).</summary>
    public const int MaxAi = 7;
    /// <summary>금지 유닛의 최대 개수다(AGENTS 12차).</summary>
    public const int MaxBans = 5;
    /// <summary>금지 유닛 화면 한 쪽의 항목 수다.</summary>
    public const int BansPerPage = 12;
    /// <summary>스커미시 Tell 대상의 접두다.</summary>
    private const string Prefix = "patch1101.skirmish";

    /// <summary>금지 유닛 후보 표다. 내부 이름은 원문 타입 이름이고 영어 이름은 TYPE 자료의 description과 같다.</summary>
    /// <remarks>2027-01-01 DN 2.525: 추정으로 적어 틀렸던 네 이름을 자료에 맞췄다.</remarks>
    public static readonly SkirmishBannable[] Bannable =
    [
        new("windBattery", "Wind Generator"), new("rainBattery", "Rain Generator"), new("thunderBattery", "Thunder Generator"),
        new("sunArcher", "Sun Disc Thrower"), new("windArcher", "Crossbow"), new("thunderArcher", "Vander Tower"),
        new("sunCannon", "Sun Cannon"), new("rainCannon", "Ice Cannon"), new("thunderCannon", "Thunder Cannon"),
        new("sunBlocker", "Stone Tower"), new("windBlocker", "Wind Tower"), new("rainBlocker", "Ice Tower"), new("thunderBlocker", "Bulwark"),
        new("sunFence", "Sun Barricade"), new("rainFence", "Acid Barricade"), new("thunderFence", "Arc Spire"),
        new("sunBalloon", "Balloon"), new("windBalloon", "Air Ship"), new("rainBalloon", "Cloud Floater"),
        new("sunAviary", "Whirlibase"), new("windAviary", "Devil Maker"), new("rainAviary", "Man o'War Pool"),
        new("sunWalker", "Golem"), new("windWalker", "Sail Skater"), new("rainWalker", "Crystal Crab"),
        new("bulf", "Bulf"), new("outpost", "Outpost"),
    ];

    /// <summary>언어별 고정 문구다. {n}/{a}/{b}/{c}는 호출자가 채운다.</summary>
    private sealed record Words(string Title, string Intro, string CountLine, string AiLine, string BansLine, string Start, string Cancel, string Back,
        string CountTitle, string CountIntro, string AiTitle, string AiIntro, string BansTitle, string BansIntro,
        string Easy, string Normal, string Hard, string Enemy, string Ally, string Next, string Previous, string Clear, string MaxNote);

    /// <summary>영어 문구다.</summary>
    private static readonly Words English = new("Skirmish", "Choose your opponents and press Start. Islands and geysers are random.", "AI players: {n}",
        "AI {a}: {b} / {c}", "Banned units: {n}/5", "Start", "Cancel", "Back", "Number of AI players", "Pick how many AI players join this game.",
        "AI {a}", "Choose this AI's difficulty and side.", "Banned units", "Select up to 5 units or buildings that nobody may build. Selected items use the selection icon.",
        "Easy", "Normal", "Hard", "Enemy", "Ally", "Next page", "Previous page", "Clear all", "Five units are banned. Unmark one to choose another.");
    /// <summary>한국어 문구다.</summary>
    private static readonly Words Korean = new("스커미시", "상대를 고른 뒤 시작을 누르세요. 섬과 간헐천은 무작위입니다.", "인공지능 수: {n}",
        "AI {a}: {b} / {c}", "금지 유닛: {n}/5", "시작", "취소", "뒤로", "인공지능 수", "이 게임에 참가할 인공지능 수를 고르세요.",
        "AI {a}", "이 인공지능의 난이도와 진영을 고르세요.", "금지 유닛", "아무도 지을 수 없는 건물·유닛을 최대 5개까지 고르세요. 고른 항목은 선택 아이콘으로 표시됩니다.",
        "쉬움", "보통", "어려움", "적", "동맹", "다음 쪽", "이전 쪽", "모두 해제", "금지 유닛이 5개입니다. 다른 것을 고르려면 하나를 해제하세요.");
    /// <summary>일본어 문구다.</summary>
    private static readonly Words Japanese = new("スカーミッシュ", "対戦相手を選んで<br>開始を押してください。<br>島と間欠泉は<br>ランダムです。", "AI人数: {n}",
        "AI {a}: {b} / {c}", "禁止ユニット: {n}/5", "開始", "キャンセル", "戻る", "AIの人数", "このゲームに参加する<br>AIの人数を選んでください。",
        "AI {a}", "このAIの難易度と<br>陣営を選んでください。", "禁止ユニット", "誰も建てられない建物や<br>ユニットを最大5つまで<br>選びます。選んだ項目には<br>選択アイコンが付きます。",
        "易しい", "通常", "硬い", "敵", "同盟", "次のページ", "前のページ", "すべて解除", "禁止ユニットが5つです。<br>別のものを選ぶには<br>1つ解除してください。");
    /// <summary>한 번 읽은 유럽어 문구다.</summary>
    private static readonly ConcurrentDictionary<uint, Words> European = new();

    /// <summary>원문 언어 번호의 문구를 돌려준다. 유럽어(2·3·4)는 공통 자료 ui.json에서 읽는다.</summary>
    private static Words WordsFor(uint language)
    {
        string? name = language switch { 2 => "french", 3 => "german", 4 => "spanish", _ => null };
        if (name is null) return language == ProductPresentation.KoreanLanguage ? Korean : language == ProductPresentation.JapaneseLanguage ? Japanese : English;
        return European.GetOrAdd(language, _ =>
        {
            using Stream stream = typeof(SkirmishSetup).Assembly.GetManifestResourceStream("ui." + name + ".json")
                ?? throw new InvalidOperationException("유럽어 UI 자료 누락: " + name);
            using var document = JsonDocument.Parse(stream);
            JsonElement words = document.RootElement.GetProperty("skirmish");
            // 언어 문구 JSON에서 키의 문자열을 읽는다.
            string Get(string key) => words.GetProperty(key).GetString()!;
            return new Words(Get("title"), Get("intro"), Get("countLine"), Get("aiLine"), Get("bansLine"), Get("start"), Get("cancel"), Get("back"),
                Get("countTitle"), Get("countIntro"), Get("aiTitle"), Get("aiIntro"), Get("bansTitle"), Get("bansIntro"),
                Get("easy"), Get("normal"), Get("hard"), Get("enemy"), Get("ally"), Get("next"), Get("previous"), Get("clear"), Get("maxNote"));
        });
    }

    /// <summary>정수로 해석하며 실패하면 <paramref name="fallback"/>이다.</summary>
    private static int ToInt(string? text, int fallback) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value) ? value : fallback;

    /// <summary>정수를 문자열로 만든다.</summary>
    private static string Str(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>소유자 번호(2..8)의 설정 칸(0..6)이다.</summary>
    private static int SlotOf(int owner) => Math.Clamp(owner, 2, 8) - 2;

    /// <summary>설정에서 읽는다. 없거나 범위 밖이면 AI 1명·보통·적·금지 없음이다.</summary>
    /// <param name="get">키의 저장 문자열을 돌려주며 없으면 null이나 빈 문자열이다.</param>
    public static SkirmishSettings Load(Func<string, string?> get)
    {
        ArgumentNullException.ThrowIfNull(get);
        var settings = new SkirmishSettings { AiCount = Math.Clamp(ToInt(get("skirmishAiCount"), 1), 1, MaxAi) };
        // 설정을 읽은 시점의 해금 상태를 보존해 잠긴 양끝 선택을 보통으로 해석한다. (2026-12-22 CPP1493)
        settings.Unlocks = new(ToInt(get(AiDifficulty.VeryEasyUnlockedKey), 0) != 0, ToInt(get(AiDifficulty.VeryHardUnlockedKey), 0) != 0);
        // 소유자 2..8의 난이도와 동맹을 읽는다.
        for (int owner = 2; owner <= 8; owner++)
            settings.Ai[SlotOf(owner)] = new(AiDifficulty.AvailableDifficulty(AiDifficulty.FromValue(unchecked((uint)ToInt(get($"skirmishAi{owner}Diff"), 2))), settings.Unlocks),
                ToInt(get($"skirmishAi{owner}Ally"), 0) != 0);
        // 저장된 금지 목록에서 후보에 있는 항목만 중복 없이 최대 5개 받는다.
        foreach (string type in (get("skirmishBans") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            if (settings.Bans.Count < MaxBans && Bannable.Any(item => item.Type == type) && !settings.Bans.Contains(type)) settings.Bans.Add(type);
        return settings;
    }

    /// <summary>설정에 쓴다.</summary>
    /// <param name="set">키와 값을 저장한다.</param>
    /// <param name="settings">저장할 값이다.</param>
    public static void Save(Action<string, string> set, SkirmishSettings settings)
    {
        ArgumentNullException.ThrowIfNull(set); ArgumentNullException.ThrowIfNull(settings);
        set("skirmishAiCount", Str(settings.AiCount));
        // 소유자 2..8의 난이도와 동맹을 쓴다.
        for (int owner = 2; owner <= 8; owner++)
        {
            SkirmishAi ai = settings.Ai[SlotOf(owner)];
            set($"skirmishAi{owner}Diff", Str((int)ai.Difficulty));
            set($"skirmishAi{owner}Ally", ai.Ally ? "1" : "0");
        }
        set("skirmishBans", string.Join(',', settings.Bans));
    }

    /// <summary>"Patch1101.SkirmishX(a,b)" 형식을 해석한다. 세미콜론은 쉼표와 같다.</summary>
    /// <param name="target">Tell 대상 문자열이다.</param>
    public static SkirmishTarget Parse(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var none = new SkirmishTarget(SkirmishScreen.None, []);
        string lower = target.ToLowerInvariant();
        if (!lower.StartsWith(Prefix, StringComparison.Ordinal)) return none;
        string rest = lower[Prefix.Length..], args = "";
        int open = rest.IndexOf('(');
        if (open >= 0)
        {
            int close = rest.LastIndexOf(')');
            if (close > open) args = rest[(open + 1)..close];
            rest = rest[..open];
        }
        SkirmishScreen kind = rest switch
        {
            "" => SkirmishScreen.Main, "count" => SkirmishScreen.Count, "ai" => SkirmishScreen.Ai,
            "bans" => SkirmishScreen.Bans, "set" => SkirmishScreen.Set, "start" => SkirmishScreen.Start, _ => SkirmishScreen.None,
        };
        return new(kind, args.Replace(';', ',').Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Set 동작을 적용하고 다음에 보일 화면의 Tell 대상을 돌려준다. 알 수 없는 동작은 첫 화면이다.</summary>
    /// <param name="settings">바꿀 설정이다.</param>
    /// <param name="args">동작과 인자다.</param>
    public static string Apply(SkirmishSettings settings, IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(settings); ArgumentNullException.ThrowIfNull(args);
        // 스커미시 첫 화면을 가리키는 명령 이름이다.
        const string main = "Patch1101.Skirmish";
        if (args.Count == 0) return main;
        string verb = args[0];
        if (verb == "count" && args.Count >= 2) { settings.AiCount = Math.Clamp(ToInt(args[1], settings.AiCount), 1, MaxAi); return main; }
        if (verb is "diff" or "ally" && args.Count >= 3)
        {
            int owner = Math.Clamp(ToInt(args[1], 2), 2, 8);
            SkirmishAi ai = settings.Ai[SlotOf(owner)];
            if (verb == "diff")
            {
                // 잠긴 양끝 단계는 직접 Tell이어도 선택하지 않는다. (2026-12-22 CPP1493)
                AiDifficultyLevel level = AiDifficulty.FromValue(unchecked((uint)ToInt(args[2], 2)));
                if (AiDifficulty.IsDifficultyAvailable(level, settings.Unlocks)) settings.Ai[SlotOf(owner)] = ai with { Difficulty = level };
            }
            else settings.Ai[SlotOf(owner)] = ai with { Ally = ToInt(args[2], 0) != 0 };
            return $"{main}Ai({Str(owner)})"; // 같은 AI 화면에서 이어서 고른다.
        }
        if (verb == "ban" && args.Count >= 3)
        {
            int index = Math.Max(0, ToInt(args[1], 0));
            if (index < Bannable.Length)
            {
                string type = Bannable[index].Type;
                if (!settings.Bans.Remove(type) && settings.Bans.Count < MaxBans) settings.Bans.Add(type); // 이미 금지면 해제하고 6번째는 무시한다.
            }
            return $"{main}Bans({Str(Math.Max(0, ToInt(args[2], 0)))})";
        }
        if (verb == "clearbans") { settings.Bans.Clear(); return $"{main}Bans(0)"; }
        return main;
    }

    /// <summary>문구의 {a}/{b}/{c}/{n} 자리를 값으로 바꾼다.</summary>
    private static string Fill(string text, string a = "", string b = "", string c = "", string n = "") =>
        text.Replace("{a}", a, StringComparison.Ordinal).Replace("{b}", b, StringComparison.Ordinal)
            .Replace("{c}", c, StringComparison.Ordinal).Replace("{n}", n, StringComparison.Ordinal);

    /// <summary>창 공통 머리(배경·제목·본문 시작)다.</summary>
    private static string Head(string title, string intro) => "<background=\"nsstart\">\n<h2>{H2}" + title + "</h2>\n<p>{Text}\n" + intro + "<br>\n";

    /// <summary>화면 한 장의 Tell 본문을 만든다.</summary>
    /// <param name="target">보일 화면이다.</param>
    /// <param name="settings">현재 설정이다.</param>
    /// <param name="language">원문 언어 번호다.</param>
    /// <param name="translate">유닛 이름 번역이며 없으면 영어다.</param>
    public static string Build(SkirmishTarget target, SkirmishSettings settings, uint language, Func<string, string>? translate = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Words words = WordsFor(language);
        // 동맹 여부에 맞는 편 이름을 돌려준다.
        string Side(bool ally) => ally ? words.Ally : words.Enemy;
        // 난이도의 표시 이름을 현재 언어로 돌려준다.
        string Level(AiDifficultyLevel level)
        {
            // 양끝 단계는 여섯 언어 고유 표기를 쓰고 나머지는 기존 세 단계 문구를 쓴다. (2026-12-22 CPP1493)
            string extreme = DifficultyRules.ExtremeDifficultyLabel(level, language);
            return extreme.Length != 0 ? extreme : level == AiDifficultyLevel.Easy ? words.Easy : level == AiDifficultyLevel.Hard ? words.Hard : words.Normal;
        }
        var body = new StringBuilder();
        switch (target.Kind)
        {
            case SkirmishScreen.Count:
                body.Append(Head(words.CountTitle, words.CountIntro));
                // 1..7 항목을 만들고 현재 값에 표시한다.
                for (int count = 1; count <= MaxAi; count++)
                    body.Append($"$Checked={count},Tell,Patch1101.SkirmishSet(count;{count}),{(count == settings.AiCount ? 1 : 0)},1\n");
                body.Append($"$Button={words.Back},Tell,Patch1101.Skirmish\n");
                break;
            case SkirmishScreen.Ai:
                {
                    int owner = Math.Clamp(target.Args.Count == 0 ? 2 : ToInt(target.Args[0], 2), 2, 8);
                    SkirmishAi ai = settings.Ai[SlotOf(owner)];
                    body.Append(Head(Fill(words.AiTitle, Str(owner - 1)), words.AiIntro));
                    // 해금된 다섯 단계를 표시 순서대로 만든다. 잠긴 양끝은 목록에 나타내지 않는다. (2026-12-22 CPP1493)
                    foreach (var level in new[] { AiDifficultyLevel.VeryEasy, AiDifficultyLevel.Easy, AiDifficultyLevel.Normal,
                        AiDifficultyLevel.Hard, AiDifficultyLevel.VeryHard })
                    {
                        if (!AiDifficulty.IsDifficultyAvailable(level, settings.Unlocks)) continue;
                        body.Append($"$Checked={Level(level)},Tell,Patch1101.SkirmishSet(diff;{owner};{(int)level}),{(level == ai.Difficulty ? 1 : 0)},1\n");
                    }
                    // 두 진영 항목이다.
                    foreach (bool ally in new[] { false, true })
                        body.Append($"$Checked={Side(ally)},Tell,Patch1101.SkirmishSet(ally;{owner};{(ally ? 1 : 0)}),{(ally == ai.Ally ? 1 : 0)},1\n");
                    body.Append($"$Button={words.Back},Tell,Patch1101.Skirmish\n");
                    break;
                }
            case SkirmishScreen.Bans:
                {
                    int pageCount = (Bannable.Length + BansPerPage - 1) / BansPerPage;
                    int page = Math.Min(target.Args.Count == 0 ? 0 : Math.Max(0, ToInt(target.Args[0], 0)), pageCount - 1);
                    body.Append(Head(words.BansTitle, settings.Bans.Count >= MaxBans ? words.MaxNote : words.BansIntro));
                    // 이 쪽의 항목을 만든다. 금지 상태는 선택 아이콘으로 보이고 내부 이름을 함께 쓴다.
                    for (int index = page * BansPerPage; index < Math.Min(Bannable.Length, (page + 1) * BansPerPage); index++)
                    {
                        string name = translate?.Invoke(Bannable[index].Label) ?? Bannable[index].Label;
                        body.Append($"$Checked={name} - {Bannable[index].Type},Tell,Patch1101.SkirmishSet(ban;{index};{page}),{(settings.Bans.Contains(Bannable[index].Type) ? 1 : 0)},1\n");
                    }
                    // 순서가 바뀌지 않도록 이동·해제 행도 아이콘이 꺼진 같은 종류로 만든다.
                    if (page + 1 < pageCount) body.Append($"$Checked={words.Next},Tell,Patch1101.SkirmishBans({page + 1}),0,1\n");
                    if (page > 0) body.Append($"$Checked={words.Previous},Tell,Patch1101.SkirmishBans({page - 1}),0,1\n");
                    body.Append($"$Checked={words.Clear},Tell,Patch1101.SkirmishSet(clearbans),0,1\n$Button={words.Back},Tell,Patch1101.Skirmish\n");
                    break;
                }
            default:
                body.Append(Head(words.Title, words.Intro));
                body.Append($"$Menu={Fill(words.CountLine, n: Str(settings.AiCount))},Tell,Patch1101.SkirmishCount\n");
                // 고른 수만큼 AI 줄을 만든다(소유자 2부터).
                for (int owner = 2; owner < 2 + settings.AiCount; owner++)
                {
                    SkirmishAi ai = settings.Ai[SlotOf(owner)];
                    body.Append($"$Menu={Fill(words.AiLine, Str(owner - 1), Level(ai.Difficulty), Side(ai.Ally))},Tell,Patch1101.SkirmishAi({owner})\n");
                }
                body.Append($"$Menu={Fill(words.BansLine, n: Str(settings.Bans.Count))},Tell,Patch1101.SkirmishBans(0)\n");
                body.Append($"$Button={words.Start},Tell,Patch1101.SkirmishStart\n$Button={words.Cancel},Tell,UCampaign\n");
                break;
        }
        return body.ToString();
    }

    /// <summary>설정과 난수로 시작 자료를 만든다.</summary>
    /// <param name="settings">현재 설정이다.</param>
    /// <param name="seed">섬·중앙섬 선택의 난수 씨앗이다.</param>
    /// <param name="language">원문 언어 번호다. 시작 브리핑의 제목·참가자 수·시작 단추에만 쓰며 내부 미션 이름과 난수 배치는 바꾸지 않는다.</param>
    /// <remarks>2026-12-24 2.408: cpppj CP1554처럼 설정 화면과 같은 언어 문구로 시작 브리핑을 만든다(DN-CP1554-1). 바이트는 <see cref="EncodeScript"/>로 만든다.</remarks>
    public static SkirmishLaunch BuildLaunch(SkirmishSettings settings, int seed, uint language = 0)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Words words = WordsFor(language);
        var random = new Random(seed);
        int players = Math.Clamp(settings.AiCount, 1, MaxAi) + 1;
        // 후보 표에서 참가자 수만큼 서로 다른 시작 섬을 뽑는다.
        var islands = SkirmishStartIslands.Pool.OrderBy(_ => random.Next()).Take(players).ToArray();
        // 참가자가 많을수록 링 간격이 넓은 맵을 쓴다.
        int mapSize = players <= 2 ? 1 : players <= 4 ? 2 : 3;
        // 중앙섬은 3×3 패턴 가운데서 고르고 회전·씨앗도 무작위다.
        var patterns = CanonDecoder.TerritoryPatterns();
        var big = new List<byte>();
        // 3×3 패턴 번호를 모은다.
        for (int index = 0; index < patterns.Length; index++)
            if (patterns[index].Width == 3 && patterns[index].Height == 3) big.Add((byte)index);
        byte pattern = big.Count == 0 ? (byte)0 : big[random.Next(big.Count)];
        byte[] central = [(byte)(pattern | (random.Next(4) << 6)), 0x09, 0x00, (byte)random.Next(256), 0x00, 0x00];
        var script = new StringBuilder("[Header]\nmissionType=\"Tutorial\"\n\nmissionNumber=1\nmoreGeysers=1\nrandGeysers=1\n\nmyStartMoney=5000\nmyTech=\"all\"\n");
        if (settings.Bans.Count != 0) script.Append("techAllowed=\"deny;").Append(string.Join(';', settings.Bans)).Append("\"\n");
        var owners = Enumerable.Range(2, settings.AiCount).ToArray();
        script.Append("myAllyList=\"").Append(string.Join(';', owners.Where(owner => settings.Ai[SlotOf(owner)].Ally).Select(Str))).Append("\"\ntitle=\"").Append(words.Title).Append("\"\n");
        // 각 AI의 기본 설정과 같은 편 동맹 목록을 만든다.
        foreach (int owner in owners)
        {
            bool ally = settings.Ai[SlotOf(owner)].Ally;
            // 자신과, 같은 편인 AI, 플레이어 편이면 소유자 1을 포함한다.
            var same = Enumerable.Range(1, settings.AiCount + 1).Where(other => other == owner || (other == 1 ? ally : settings.Ai[SlotOf(other)].Ally == ally));
            script.Append($"\nai{owner}Name=\"Computer #{owner - 1}\"\nai{owner}Tech=\"all\"\nai{owner}StartMoney=5000\n");
            script.Append($"ai{owner}GeyserAttachments=3\nai{owner}Collectors=6\nai{owner}StuffRefreshRate=1\nai{owner}TimeBetweenMoves=2\n");
            script.Append($"ai{owner}BridgeDrawRate=1\nai{owner}AllyList=\"{string.Join(';', same.Select(Str))}\"\n");
        }
        script.Append("\n[Options]\n\n[A.]\n<h2>").Append(words.Title).Append("</h2>\n<i>").Append(Fill(words.CountLine, n: Str(settings.AiCount)))
            .Append("</i>\n\n$Button=").Append(words.Start).Append(",DoNothing,0\n\n")
            .Append("[Succeeded][BadTeamDead]\n<h2>Victory!</h2>\n<p>\nEvery enemy has been defeated.\n$Button=Leave,MissionAbort,0\n\n")
            .Append("[Failed][GoodTeamDead]\n<h2>Defeat</h2>\n<p>\nYour team has fallen.\n$Button=Leave,MissionAbort,0\n\n[END]\n");
        return new(script.ToString(), islands, central, mapSize);
    }

    /// <summary>생성 대본 문자열을 Guide가 읽을 파일 바이트로 바꾼다.</summary>
    /// <param name="script"><see cref="BuildLaunch"/>의 대본이다.</param>
    /// <param name="language">대본을 만든 원문 언어 번호다.</param>
    /// <returns>영어(0·1)는 원본처럼 Windows-1252 바이트, 그 밖의 언어는 UTF-8 BOM과 UTF-8 바이트다.</returns>
    /// <remarks>2026-12-24 2.408: 비영어 문구를 원본 1252로 오인하지 않게 기존 UTF-8 BOM 판독 경계를 쓴다(cpppj CP1554, DN-CP1554-1).</remarks>
    public static byte[] EncodeScript(string script, uint language)
    {
        ArgumentNullException.ThrowIfNull(script);
        return language is 0 or 1 ? Encoding.Latin1.GetBytes(script) : [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(script)];
    }

    /// <summary>섬이 없는 빈 월드 fort를 만든다. Chaff·영역 표·Terr 섹션만 비우고 기술·덱 같은 나머지는 기준 fort 그대로다.</summary>
    /// <param name="baseFort">기준 fort 파일 내용이다.</param>
    /// <returns>형식이 틀리면 빈 배열이다.</returns>
    public static byte[] MakeEmptyWorldFort(ReadOnlySpan<byte> baseFort)
    {
        // 요새 파일의 구역 수, 청크당 기록 수 등 배치 값이다.
        const int sections = 35, chaff = 4, territory = 6, firstTerr = 15, territoryBytes = 120, chunkRecords = 256;
        // 청크 기록의 시작을 나타내는 표식 바이트다.
        const byte chunkMark = 99;
        if (baseFort.Length < 2 || baseFort[0] != 'F') return [];
        var bodies = new List<byte[]>();
        int position = 2;
        // 각 섹션의 [길이(자기 2바이트 포함)][본문]을 읽는다.
        while (bodies.Count < sections)
        {
            if (position + 2 > baseFort.Length) return [];
            int length = baseFort[position] | (baseFort[position + 1] << 8);
            if (length < 2 || position + length > baseFort.Length) return [];
            bodies.Add(baseFort[(position + 2)..(position + length)].ToArray());
            position += length;
        }
        var empty = new List<byte> { 2 };
        // 버전 2 뒤에 빈 청크 레코드 256개를 둔다.
        for (int chunk = 0; chunk < chunkRecords; chunk++) empty.AddRange([chunkMark, 0, 0]);
        bodies[chaff] = [.. empty];
        bodies[territory] = new byte[territoryBytes];
        // Terr 섹션은 버전만 남긴다.
        for (int index = firstTerr; index < sections; index++) bodies[index] = [2];
        var result = new List<byte> { baseFort[0], baseFort[1] };
        // 각 섹션을 [길이][본문]으로 다시 쓴다.
        foreach (byte[] body in bodies)
        {
            int length = body.Length + 2;
            result.Add((byte)length); result.Add((byte)(length >> 8)); result.AddRange(body);
        }
        return [.. result];
    }
}
