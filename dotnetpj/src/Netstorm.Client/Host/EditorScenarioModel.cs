using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 원문 설정 소비자의 상속값과 사용자 편집값을 구별하는 시나리오 모델이다. 근거: cpppj client/EditorScenarioModel.cpp.
namespace Netstorm.Client.Host;

/// <summary>한 설정 칸의 원문 값과 실제 적용 값이다.</summary>
/// <param name="Raw">이 키의 첫 정의다. 없으면 null이다.</param>
/// <param name="Effective">Config 치환과 소비자 계산을 거친 값이다.</param>
/// <param name="Dynamic">원문에 치환식이 있는지다.</param>
public sealed record ScenarioFieldView(string? Raw, string Effective, bool Dynamic);

/// <summary>지원하는 키만 검증해 바꾸고 나머지 원문은 <see cref="ScenarioDocument"/>에 보존한다. 게임 상태는 바꾸지 않는다.</summary>
/// <remarks>2026-12-19 2.323에서 9차 요구용으로 추가했다.</remarks>
public sealed class EditorScenarioModel
{
    /// <summary>원문 AI 색 이름 순서다.</summary>
    public static readonly string[] Colors = ["none", "blue", "red", "white", "green", "purple", "yellow", "lightblue", "orange"];

    /// <summary>원문 AI 능력 이름 13개다.</summary>
    public static readonly string[] Abilities =
    [
        "FOCUS_ON_THINGS_THAT_ATTACK_BUILDINGS", "BUILD_BLOCKERS_WHEN_BUILDINGS_HARMED", "ATTACH_TO_ENEMY_ISLAND",
        "STOP_COLLECTING_FROM_DANGEROUS_GEYSERS", "COLLECT_STORM_POWER", "ENCIRCLE_ENEMY_ISLAND", "CONCENTRATE_FIRE",
        "REPEAT_SUCCESSFUL_DROPS", "CAPTURE_ENEMY_PRIEST", "BUILD_DAIS", "SACRIFICE_ENEMY_PRIEST", "USE_PRIEST_TO_COLLECT", "BUILD_BRIDGES",
    ];

    /// <summary>실제 AI 설정이 읽는 키 뒷부분이다.</summary>
    private static readonly string[] AiSuffixes =
        ["Name", "Tech", "BridgeDrawRate", "StuffRefreshRate", "TimeBetweenMoves", "StartMoney", "GeyserAttachments", "MaxInHand", "Collectors", "Enemy", "NoTemple", "Off", "Color", "AllyList", "Ability"];

    /// <summary>편집 화면이 지원하는 일반 키다.</summary>
    public static readonly string[] GeneralKeys =
        ["title", "missionType", "missionNumber", "tutorialNumber", "myStartMoney", "myTech", "techAllowed", "moreGeysers", "denySalvage", "denyAscend", "allowAnyCapture", "randGeysers"];

    /// <summary>문서를 함께 놓고 키의 치환값을 계산한다.</summary>
    private readonly Func<ScenarioDocument, string, string> _resolve;

    /// <summary>바꾸는 기술 이름이 실제 타입 표에 있는지 확인한다.</summary>
    private readonly Func<string, bool> _knownTechnology;

    /// <summary>편집 중인 문서다.</summary>
    public ScenarioDocument Document { get; }

    /// <summary>문서와 치환·기술 확인 장치를 받는다.</summary>
    /// <param name="document">편집 문서다.</param>
    /// <param name="resolve">문서와 키를 받아 현재 설정으로 치환한 값을 돌려준다.</param>
    /// <param name="knownTechnology">기술 이름 확인이다.</param>
    public EditorScenarioModel(ScenarioDocument document, Func<ScenarioDocument, string, string> resolve, Func<string, bool> knownTechnology)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
        _resolve = resolve ?? throw new ArgumentNullException(nameof(resolve));
        _knownTechnology = knownTechnology ?? throw new ArgumentNullException(nameof(knownTechnology));
    }

    /// <summary>한 키의 원문 값과 적용 값이다.</summary>
    /// <param name="key">일반 키나 ai·aiN 키다.</param>
    /// <returns>표시용 값이다.</returns>
    public ScenarioFieldView Field(string key)
    {
        string canonical = Describe(key).Canonical;
        string? raw = Document.Raw(canonical);
        return new ScenarioFieldView(raw, _resolve(Document, canonical), raw is not null && IsDynamic(raw));
    }

    /// <summary>기본값 → 공통 ai* → aiN*를 실제 AI 설정 본문에 적용한 결과다.</summary>
    /// <param name="owner">1~8이다.</param>
    /// <returns>키 뒷부분별 원문 값과 적용 값이다.</returns>
    public IReadOnlyDictionary<string, ScenarioFieldView> Ai(int owner)
    {
        CheckOwner(owner);
        var hooks = new MissionAiSettingsHooks
        {
            Get = key =>
            {
                string text = _resolve(Document, key);
                byte[] bytes = key.EndsWith("name", StringComparison.OrdinalIgnoreCase) ? ExtendedText.EncodeDisplayText(text) : OriginalText.EncodeWindows1252(text);
                return Encoding.Latin1.GetString(bytes);
            },
            ParseFloat = text => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : 0,
            UnknownAbilityAssertion = static _ => { },
            UnknownAbilityLog = static _ => { },
        };
        var settings = new RawMissionAiSettings(OriginalEdition.Patch1078, new MissionAiSettingsState(), hooks);
        byte[] raw = new byte[RawMissionAiSettings.Size];
        settings.Prepare(raw, owner);
        var view = new Dictionary<string, ScenarioFieldView>(StringComparer.Ordinal);
        // 필드의 원문 값은 이 참가자 키를 읽고 적용 값은 설정 본문에서 읽는다.
        foreach (string suffix in AiSuffixes)
        {
            string key = "ai" + owner.ToString(CultureInfo.InvariantCulture) + suffix;
            string? own = Document.Raw(key);
            view[suffix] = new ScenarioFieldView(own, Effective(raw, suffix), own is not null && IsDynamic(own));
        }

        return view;
    }

    /// <summary>바꾸는 값만 검증해 문서에 반영한다. 빈 값은 상속을 뜻하며 검증하지 않는다.</summary>
    /// <param name="key">지원하는 키다.</param>
    /// <param name="value">새 값이다.</param>
    /// <returns>본문이 바뀌었으면 참이다.</returns>
    /// <exception cref="ArgumentException">값이 그 키의 범위를 벗어나면 던진다.</exception>
    public bool Set(string key, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        (string canonical, string suffix) = Describe(key);
        string name = suffix.Length == 0 ? canonical : suffix;
        if (value.Length != 0)
        {
            if (name is "myTech" or "Tech" or "techAllowed") CheckTechnology(value, name == "techAllowed");
            else if (name == "Color")
            {
                if (!Colors.Contains(value, StringComparer.OrdinalIgnoreCase)) throw new ArgumentException("등록되지 않은 AI 색입니다");
            }
            else if (name is "Ability" or "AllyList") CheckList(value, name == "AllyList");
            else if (name == "Name")
            {
                if (ExtendedText.EncodeDisplayText(value).Length > 29) throw new ArgumentException("AI 이름은 29BYTE 이하여야 합니다");
            }
            else if (name is "BridgeDrawRate" or "StuffRefreshRate" or "TimeBetweenMoves")
            {
                if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float rate) || !float.IsFinite(rate))
                    throw new ArgumentException("AI 주기는 숫자여야 합니다");
            }
            else if (name == "missionType")
            {
                if (!value.Equals("Tutorial", StringComparison.OrdinalIgnoreCase) && !value.Equals("Battle", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("미션 유형은 Tutorial 또는 Battle이어야 합니다");
            }
            else if (name != "title") CheckInteger(value);
        }

        return Document.SetLiteral(canonical, value);
    }

    /// <summary>첫 [A.] 섹션을 브리핑으로 저장한다.</summary>
    /// <param name="value">브리핑 본문이다.</param>
    /// <returns>본문이 바뀌었으면 참이다.</returns>
    public bool SetBriefing(string value) => Document.SetSection("A.", value);

    /// <summary>지원하는 키를 원문 철자로 바꾼다.</summary>
    /// <param name="key">확인할 키다.</param>
    /// <returns>원문 철자와 AI 키 뒷부분(일반 키면 빈 문자열)이다.</returns>
    private static (string Canonical, string Suffix) Describe(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        // 일반 키는 대소문자만 무시한다.
        foreach (string ordinary in GeneralKeys)
            if (ordinary.Equals(key, StringComparison.OrdinalIgnoreCase)) return (ordinary, "");
        if (key.StartsWith("ai", StringComparison.OrdinalIgnoreCase))
        {
            string rest = key[2..];
            string owner = "";
            if (rest.Length != 0 && char.IsAsciiDigit(rest[0]))
            {
                CheckOwner(rest[0] - '0');
                owner = rest[..1];
                rest = rest[1..];
            }

            // ai 뒤의 이름은 실제 설정이 읽는 것만 받는다.
            foreach (string suffix in AiSuffixes)
                if (suffix.Equals(rest, StringComparison.OrdinalIgnoreCase)) return ("ai" + owner + suffix, suffix);
        }

        throw new ArgumentException("편집을 지원하지 않는 시나리오 키입니다: " + key, nameof(key));
    }

    /// <summary>참가자 번호는 1~8이다.</summary>
    private static void CheckOwner(int owner)
    {
        if (owner is < 1 or > 8) throw new ArgumentOutOfRangeException(nameof(owner), "시나리오 owner는 1~8이어야 합니다");
    }

    /// <summary>백틱으로 보호하지 않은 여는 중괄호가 있으면 치환식이다.</summary>
    private static bool IsDynamic(string value)
    {
        // 백틱 다음 한 글자는 치환 문법으로 보지 않는다.
        for (int index = 0; index < value.Length; index++)
        {
            if (value[index] == '`' && index + 1 < value.Length) index++;
            else if (value[index] == '{') return true;
        }

        return false;
    }

    /// <summary>새 수치는 32비트 정수여야 한다.</summary>
    private static void CheckInteger(string value)
    {
        if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
            throw new ArgumentException("정수를 입력해야 합니다: " + value);
    }

    /// <summary>기술 목록의 이름을 실제 타입 표와 대조한다.</summary>
    private void CheckTechnology(string value, bool allowed)
    {
        // 목록 항목을 하나씩 확인한다. 빈 항목은 뒤를 읽지 않게 하므로 거부한다.
        foreach (string item in value.Split(';'))
        {
            if (item.Length == 0) throw new ArgumentException("기술 목록에 빈 항목이 있습니다");
            bool keyword = item.Equals("all", StringComparison.OrdinalIgnoreCase)
                || allowed && (item.Equals("allow", StringComparison.OrdinalIgnoreCase) || item.Equals("deny", StringComparison.OrdinalIgnoreCase));
            if (!keyword && !_knownTechnology(item)) throw new ArgumentException("알 수 없는 기술 이름입니다: " + item);
        }
    }

    /// <summary>동맹 번호 목록과 능력 목록을 확인한다.</summary>
    private static void CheckList(string value, bool allies)
    {
        string[] items = value.Split(';');
        if (items.Length > 10) throw new ArgumentException("목록은 10항목 이하여야 합니다");
        // 항목마다 범위를 확인한다.
        foreach (string item in items)
        {
            if (item.Length == 0) throw new ArgumentException("목록에 빈 항목이 있습니다");
            if (allies)
            {
                CheckInteger(item);
                CheckOwner(ConfigNumbers.ParseLong(item));
            }
            else if (!Abilities.Contains(item.TrimStart('!'), StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("등록되지 않은 AI 능력입니다: " + item);
        }
    }

    /// <summary>600바이트 설정에서 한 키의 적용 값을 읽는다.</summary>
    private static string Effective(byte[] raw, string suffix)
    {
        // at 위치의 32비트 정수를 문자열로 바꾼다.
        static string Number(byte[] bytes, int at) => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(at)).ToString(CultureInfo.InvariantCulture);
        // at 위치의 실수를 소수점 6자리 문자열로 바꾼다.
        static string Rate(byte[] bytes, int at) => BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(at)).ToString("F6", CultureInfo.InvariantCulture);
        // at 위치부터 NUL까지의 바이트를 표시 문자열로 해독한다.
        static string Line(byte[] bytes, int at)
        {
            int end = Array.IndexOf(bytes, (byte)0, at);
            return ExtendedText.DecodeDisplayText(bytes.AsSpan(at, (end < 0 ? bytes.Length : end) - at));
        }

        return suffix switch
        {
            "Name" => Line(raw, 0),
            "Tech" => Line(raw, 0x1e),
            "BridgeDrawRate" => Rate(raw, 0x220),
            "StuffRefreshRate" => Rate(raw, 0x224),
            "TimeBetweenMoves" => Rate(raw, 0x228),
            "StartMoney" => Number(raw, 0x22c),
            "GeyserAttachments" => Number(raw, 0x230),
            "Collectors" => Number(raw, 0x234),
            "MaxInHand" => Number(raw, 0x238),
            "AllyList" => Number(raw, 0x23c),
            "Enemy" => Number(raw, 0x240),
            "NoTemple" => Number(raw, 0x244),
            "Ability" => Number(raw, 0x248),
            "Color" => Colors.ElementAtOrDefault(BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x250))) ?? "",
            "Off" => Number(raw, 0x254),
            _ => throw new ArgumentOutOfRangeException(nameof(suffix)),
        };
    }
}
