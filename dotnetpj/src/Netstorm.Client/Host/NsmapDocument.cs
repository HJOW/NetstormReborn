using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;

// 커스텀 맵 새 포맷 nsmap의 읽기·쓰기·문구 바꾸기·기존 맵 변환이다. 파일과 게임 상태를 다루지 않는다.
// 규칙은 docs/nsmap-contract-20261231.md, 공통 표본은 shared/nsmap이다. 근거: cpppj client/NsmapDocument.cpp.
namespace Netstorm.Client.Host;

/// <summary>nsmap 파일을 열거나 저장할 수 없는 이유다.</summary>
/// <remarks>2026-12-31 2.517에서 추가했다.</remarks>
public sealed class NsmapException : Exception
{
    /// <summary>세 판본이 함께 쓰는 이름과 로그용 설명을 묶는다.</summary>
    /// <param name="code">tooLarge, badJson, badFormat, newerVersion, badField, badMap, badId, badScript 또는 저장소의 changedOutside, nameTaken이다.</param>
    /// <param name="message">로그에 남길 설명이다.</param>
    public NsmapException(string code, string message) : base(code + ": " + message) => Code = code;

    /// <summary>화면 문구를 고를 때 쓰는 짧은 이름이다.</summary>
    public string Code { get; }
}

/// <summary>대본을 나눈 조각의 종류다. 조각을 순서대로 이으면 원래 대본과 같다.</summary>
public enum NsmapPiece
{
    /// <summary>구역 머리 줄이다.</summary>
    Section,
    /// <summary>설정이나 여백이다.</summary>
    Raw,
    /// <summary>제목·AI 이름 값이다.</summary>
    Name,
    /// <summary>본문이다.</summary>
    Body,
    /// <summary>명령의 앞부분이다. <c>$Button=</c>까지다.</summary>
    Command,
    /// <summary>명령의 화면 문구다.</summary>
    Label,
    /// <summary>명령의 나머지 인자다.</summary>
    Tail,
}

/// <summary>대본의 한 조각이다.</summary>
/// <param name="Kind">종류다.</param>
/// <param name="Text">대본에 있는 글자 그대로다.</param>
/// <param name="Name">이름 값의 소문자 키 또는 명령 이름이다. 없으면 비어 있다.</param>
/// <param name="Sections">구역 머리의 이름들이다. 다른 조각에서는 비어 있다.</param>
public sealed record NsmapToken(NsmapPiece Kind, string Text, string Name, IReadOnlyList<string> Sections);

/// <summary>저장하기 전 검사에서 찾은 문제다.</summary>
/// <param name="Error">참이면 저장을 거부할 문제, 거짓이면 알리기만 할 문제다.</param>
/// <param name="Code">badLabel처럼 세 판본이 함께 쓰는 이름이다.</param>
/// <param name="Language">문제가 있는 언어다. 언어와 관계없으면 비어 있다.</param>
/// <param name="Where">문구 ID나 구역 이름이다.</param>
public sealed record NsmapIssue(bool Error, string Code, string Language, string Where);

/// <summary>기존 언어별 파일을 합칠 때 옮기지 못한 구역이다.</summary>
/// <param name="Language">옮기지 못한 언어다.</param>
/// <param name="Section">[succeeded][badteamdead]처럼 소문자로 쓴 구역 이름이다.</param>
/// <param name="Occurrence">같은 이름의 구역 가운데 몇 번째인지다. 1부터 센다.</param>
/// <param name="Reason">settings, layout, missing, extra 가운데 하나다.</param>
public sealed record NsmapMergeIssue(string Language, string Section, int Occurrence, string Reason);

/// <summary>기존 맵을 합친 결과다.</summary>
/// <param name="Document">저장할 새 문서다.</param>
/// <param name="Issues">비어 있으면 모든 언어를 그대로 합쳤다.</param>
public sealed record NsmapConversion(NsmapDocument Document, IReadOnlyList<NsmapMergeIssue> Issues);

/// <summary>읽은 nsmap 파일 하나다. 읽기는 <see cref="Decode"/>, 쓰기는 <see cref="Encode"/>, 대본 풀기는 <see cref="Expand"/>를 쓴다.</summary>
/// <remarks>2026-12-31 2.517에서 추가했다. 저장 바이트가 cpppj·elecpj와 같다.</remarks>
public sealed class NsmapDocument
{
    /// <summary>게임이 지원하는 여섯 언어다. 파일에 쓰는 순서와 변환할 때 찾는 순서로 쓴다.</summary>
    public static readonly IReadOnlyList<string> KnownLanguages = ["english", "korean", "japanese", "german", "french", "spanish"];

    /// <summary>열 수 있는 파일의 최대 크기다. 받은 맵이 메모리를 과하게 쓰지 못하게 한다.</summary>
    public const int MaximumBytes = 4 * 1024 * 1024;

    /// <summary>원본 대본 해석기의 버튼 문구와 메시지 본문 버퍼다. 끝의 NUL을 포함한다.</summary>
    public const int LabelBytes = 80, SectionBytes = 8192;

    /// <summary><c>.fort</c>가 이름을 붙여 쓰는 구역 수다.</summary>
    public const int FortSections = 35;

    /// <summary>파일 식별자와 문구 표시의 앞부분이다.</summary>
    private const string Format = "netstorm-map", Mark = "{t:";

    /// <summary>지금 쓰는 형식 번호다.</summary>
    private const int Version = 1;

    /// <summary>손상된 파일이 스택을 고갈시키지 못하게 하는 중첩 한도다. 최상위를 한 단계로 센다.</summary>
    private const int MaximumDepth = 65;

    /// <summary>원본 대본 해석기가 찾는 명령이다. 대소문자를 구별하며 긴 이름을 먼저 비교한다.</summary>
    private static readonly string[] Commands = ["ButtonInstant", "Button", "Menu", "Checked", "Timeout", "OnExit", "Key", "Input", "Zsend"];

    /// <summary>이 판본이 아는 최상위 항목이다.</summary>
    private static readonly HashSet<string> RootKeys = ["format", "formatVersion", "defaultLanguage", "map", "scenario", "texts"];

    /// <summary>Windows-1252의 0x80~0x9f가 나타내는 글자다.</summary>
    private static readonly HashSet<int> Special1252 =
        [0x20ac, 0x81, 0x201a, 0x192, 0x201e, 0x2026, 0x2020, 0x2021, 0x2c6, 0x2030, 0x160, 0x2039, 0x152, 0x8d, 0x17d, 0x8f, 0x90, 0x2018, 0x2019, 0x201c, 0x201d, 0x2022, 0x2013, 0x2014, 0x2dc, 0x2122, 0x161, 0x203a, 0x153, 0x9d, 0x17e, 0x178];

    /// <summary>잘못된 바이트를 바꾸지 않고 거부하는 UTF-8이다.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>번역이 없을 때 쓰는 언어다.</summary>
    public string DefaultLanguage { get; set; } = "english";

    /// <summary><c>.fort</c> 전체 바이트다.</summary>
    public byte[] Fort { get; set; } = [];

    /// <summary>LF로 이은 공통 대본이다. 문구 자리에는 {t:ID}가 있다.</summary>
    public string Scenario { get; set; } = "";

    /// <summary>언어별 문구다(언어 → ID → LF로 맞춘 문구). 모르는 언어도 보존한다.</summary>
    public Dictionary<string, Dictionary<string, string>> Texts { get; init; } = new(StringComparer.Ordinal);

    /// <summary>최상위의 모르는 항목이다. 저장할 때 그대로 쓴다.</summary>
    public IReadOnlyDictionary<string, JsonElement> Extra { get; init; } = new Dictionary<string, JsonElement>();

    /// <summary>map 안의 모르는 항목이다. 저장할 때 그대로 쓴다.</summary>
    public IReadOnlyDictionary<string, JsonElement> MapExtra { get; init; } = new Dictionary<string, JsonElement>();

    /// <summary>문구 표를 새로 만든 복사본이다. 지도와 모르는 항목은 함께 쓴다.</summary>
    /// <returns>고쳐도 이 문서가 바뀌지 않는 문서다.</returns>
    public NsmapDocument Clone() => new()
    {
        DefaultLanguage = DefaultLanguage, Fort = Fort, Scenario = Scenario, Extra = Extra, MapExtra = MapExtra,
        Texts = Texts.ToDictionary(entry => entry.Key, entry => new Dictionary<string, string>(entry.Value, StringComparer.Ordinal), StringComparer.Ordinal),
    };

    /// <summary>UTF-8 바이트 순서와 같은 비교다. 대리쌍 글자를 다른 모든 글자보다 뒤에 둔다.</summary>
    /// <param name="left">앞 글자다.</param>
    /// <param name="right">뒤 글자다.</param>
    /// <returns>음수, 0, 양수다.</returns>
    public static int Compare(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        // 처음 다른 자리의 글자를 비교한다.
        for (int at = 0; at < left.Length && at < right.Length; at++)
        {
            char first = left[at], second = right[at];
            if (first == second) continue;
            return char.IsSurrogate(first) == char.IsSurrogate(second) ? first - second : char.IsSurrogate(first) ? 1 : -1;
        }

        return left.Length - right.Length;
    }

    /// <summary>항목을 이름순으로 준다.</summary>
    private static IEnumerable<KeyValuePair<string, T>> Sorted<T>(IEnumerable<KeyValuePair<string, T>> entries) =>
        entries.OrderBy(entry => entry.Key, Comparer<string>.Create(Compare));

    /// <summary>영문 대문자만 소문자로 바꾼다. 다른 언어의 글자는 건드리지 않는다.</summary>
    private static string Lower(string text) => string.Create(text.Length, text, (span, source) =>
    {
        // 글자마다 A~Z만 바꾼다.
        for (int at = 0; at < span.Length; at++) span[at] = source[at] is >= 'A' and <= 'Z' ? (char)(source[at] + 32) : source[at];
    });

    /// <summary>공백과 탭인지 본다.</summary>
    private static bool Blank(char value) => value is ' ' or '\t';

    /// <summary>at부터 공백과 탭을 건너뛴 자리를 준다.</summary>
    private static int SkipBlanks(string text, int at)
    {
        // 공백이 아닌 글자나 끝까지 옮긴다.
        while (at < text.Length && Blank(text[at])) at++;
        return at;
    }

    /// <summary>지정한 글자를 모두 뺀다.</summary>
    private static string Without(string text, string characters) => string.Concat(text.Where(value => !characters.Contains(value)));

    /// <summary>text[at]부터 value인지 본다.</summary>
    private static bool StartsAt(string text, int at, string value) => at <= text.Length && string.CompareOrdinal(text, at, value, 0, value.Length) == 0;

    /// <summary>언어 이름은 소문자 영문 2~20자다.</summary>
    private static bool ValidLanguage(string? name) => name is { Length: >= 2 and <= 20 } && name.All(value => value is >= 'a' and <= 'z');

    /// <summary>첫 인자가 화면 문구인 명령이면 문구 ID에 쓰는 이름을, 아니면 null을 준다.</summary>
    private static string? LabelNoun(string command) => command switch { "Button" or "ButtonInstant" => "button", "Menu" => "menu", "Checked" => "checked", "Input" => "input", _ => null };

    /// <summary>from부터 첫 명령을 찾는다. 이름 뒤에 공백과 '='가 와야 명령이다.</summary>
    /// <returns>'$'의 위치, '=' 뒤 공백 다음의 위치, 명령 이름이다. 없으면 null이다.</returns>
    private static (int Begin, int End, string Name)? FindCommand(string text, int from)
    {
        // '$'마다 아홉 이름을 비교한다.
        for (int at = text.IndexOf('$', from); at >= 0; at = text.IndexOf('$', at + 1))
        {
            // 긴 이름을 먼저 비교한다.
            foreach (string name in Commands)
            {
                if (!StartsAt(text, at + 1, name)) continue;
                int end = SkipBlanks(text, at + 1 + name.Length);
                if (end >= text.Length || text[end] != '=') continue;
                return (at, SkipBlanks(text, end + 1), name);
            }
        }

        return null;
    }

    /// <summary>줄 전체가 [..][..] 모양이고 뒤에 주석만 있을 수 있는지 본다.</summary>
    private static bool FullSection(string line)
    {
        int at = SkipBlanks(line, 0), count = 0;
        // 이어진 구역 이름을 센다.
        while (at < line.Length && line[at] == '[')
        {
            int close = line.IndexOf(']', at);
            if (close < 0) return false;
            at = SkipBlanks(line, close + 1);
            count++;
        }

        return count != 0 && (at == line.Length || StartsAt(line, at, "//"));
    }

    /// <summary>줄이 구역 머리면 이름들을, 아니면 null을 준다. 첫 글자가 '['이거나 줄 전체가 구역 모양이어야 한다.</summary>
    private static List<string>? SectionNames(string line)
    {
        if (!line.StartsWith('[') && !FullSection(line)) return null;
        var names = new List<string>();
        // '['마다 다음 ']'나 줄 끝까지가 이름이다.
        for (int at = line.IndexOf('['); at >= 0;)
        {
            int close = line.IndexOf(']', at + 1);
            if (close < 0) close = line.Length;
            names.Add(line[(at + 1)..close]);
            at = close < line.Length ? line.IndexOf('[', close) : -1;
        }

        return names;
    }

    /// <summary>줄 앞의 title·aiName·ai1Name~ai8Name 키를 찾아 소문자 키와 '=' 다음 위치를 준다.</summary>
    private static (string Key, int End)? NameKey(string line)
    {
        int begin = SkipBlanks(line, 0), end = begin;
        // 키 글자를 모은다.
        while (end < line.Length && char.IsAsciiLetterOrDigit(line[end])) end++;
        string key = Lower(line[begin..end]);
        bool known = key is "title" or "ainame" || (key.Length == 7 && key.StartsWith("ai", StringComparison.Ordinal) && key[2] is >= '1' and <= '8' && key.EndsWith("name", StringComparison.Ordinal));
        end = SkipBlanks(line, end);
        return known && end < line.Length && line[end] == '=' ? (key, end + 1) : null;
    }

    /// <summary>보호하지 않은 따옴표가 있는지 본다.</summary>
    private static bool HasPlainQuote(string text)
    {
        // `" 는 글자로 쓴 따옴표라 건너뛴다.
        for (int at = 0; at < text.Length; at++)
        {
            if (text[at] == '`' && at + 1 < text.Length && text[at + 1] == '"') at++;
            else if (text[at] == '"') return true;
        }

        return false;
    }

    /// <summary>설정 줄에서 이름 값의 글자 범위를 구한다. 따옴표가 섞였거나 값이 없으면 null이다.</summary>
    private static (int Begin, int End)? NameSpan(string line, int begin)
    {
        // 원본처럼 이어진 '='와 공백을 건너뛴다.
        while (begin < line.Length && (line[begin] == '=' || Blank(line[begin]))) begin++;
        int end = begin;
        bool quoted = false;
        char previous = '\0';
        // 따옴표 밖의 주석 앞까지가 값이다.
        for (; end < line.Length; end++)
        {
            if (!quoted && StartsAt(line, end, "//")) break;
            if (line[end] == '"' && previous != '`') quoted = !quoted;
            previous = line[end];
        }

        if (quoted) return null;
        // 뒤쪽 공백은 값이 아니다.
        while (end > begin && Blank(line[end - 1])) end--;
        if (end - begin >= 2 && line[begin] == '"' && line[end - 1] == '"') { begin++; end--; }
        string value = line[begin..end];
        return value.Length == 0 || HasPlainQuote(value) || value[^1] == '`' ? null : (begin, end);
    }

    /// <summary>text[at]에서 시작하는 올바른 문구 표시의 ID를 준다. 아니면 null이다.</summary>
    private static string? MarkAt(string text, int at)
    {
        int close = text.IndexOf('}', at);
        if (close < 0) return null;
        string id = text[(at + Mark.Length)..close];
        return ValidId(id) ? id : null;
    }

    /// <summary>문구 표시를 replace가 준 글자로 한 번만 바꾼다. 바꾼 글자 안은 다시 바꾸지 않는다.</summary>
    private static string ReplaceMarks(string text, Func<string, string> replace)
    {
        var result = new StringBuilder(text.Length);
        int at = 0;
        // 표시마다 앞 글자를 옮기고 문구를 붙인다.
        for (int found = text.IndexOf(Mark, StringComparison.Ordinal); found >= 0; found = text.IndexOf(Mark, at, StringComparison.Ordinal))
        {
            result.Append(text, at, found - at);
            if (MarkAt(text, found) is string id) { result.Append(replace(id)); at = found + Mark.Length + id.Length + 1; }
            else { result.Append(Mark); at = found + Mark.Length; }
        }

        return result.Append(text, at, text.Length - at).ToString();
    }

    /// <summary><c>{t:</c>로 시작하는 것이 모두 올바른지 확인한다.</summary>
    private static void CheckMarks(string text, string where)
    {
        // 잘린 표시와 문법에 맞지 않는 ID를 거부한다.
        for (int at = text.IndexOf(Mark, StringComparison.Ordinal); at >= 0; at = text.IndexOf(Mark, at + 1, StringComparison.Ordinal))
            if (MarkAt(text, at) is null) throw new NsmapException("badId", where + "의 문구 표시가 잘못되었습니다");
    }

    /// <summary>문구 ID 문법에 맞는지다. 소문자 영문이나 숫자로 시작하는 64자까지의 이름이다.</summary>
    /// <param name="id">확인할 ID다.</param>
    /// <returns>맞으면 참이다.</returns>
    public static bool ValidId(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        static bool Plain(char value) => value is >= 'a' and <= 'z' or >= '0' and <= '9';
        return id.Length is > 0 and <= 64 && Plain(id[0]) && id.All(value => Plain(value) || value is '.' or '_' or '-');
    }

    /// <summary>CRLF와 CR을 LF로 맞춘다. 다른 글자는 그대로 둔다.</summary>
    /// <param name="text">대본이나 문구다.</param>
    /// <returns>LF만 있는 글자다.</returns>
    public static string NormalizeNewlines(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }

    /// <summary>게임 글꼴 바이트 수다. Windows-1252로 쓸 수 있는 글자는 한 바이트, 나머지는 확장 표시 네 바이트다.</summary>
    /// <param name="text">셀 글자다.</param>
    /// <returns>바이트 수다.</returns>
    public static int DisplayBytes(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        int total = 0;
        // 글자마다 크기를 더한다.
        foreach (Rune rune in text.EnumerateRunes()) total += rune.Value < 0x80 || rune.Value is >= 0xa0 and <= 0xff || Special1252.Contains(rune.Value) ? 1 : 4;
        return total;
    }

    /// <summary>글자 안의 {t:ID}에서 ID를 나온 순서대로 뽑는다. 되풀이되면 되풀이해 준다.</summary>
    /// <param name="text">대본이나 조각이다.</param>
    /// <returns>ID 목록이다.</returns>
    public static List<string> Marks(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var result = new List<string>();
        _ = ReplaceMarks(text, id => { result.Add(id); return ""; });
        return result;
    }

    /// <summary>구역 이름들을 [succeeded][badteamdead] 모양의 비교용 이름으로 만든다.</summary>
    /// <param name="sections">구역 이름들이다.</param>
    /// <returns>공백을 빼고 소문자로 쓴 이름이다.</returns>
    public static string SectionKey(IEnumerable<string> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        return string.Concat(sections.Select(name => "[" + Lower(Without(name, " \t")) + "]"));
    }

    /// <summary>구역 이름들로 문구 ID의 앞부분을 만든다. [@300]은 at300, 글자·숫자·밑줄이 아닌 것은 '-'로 쓴다.</summary>
    /// <param name="sections">구역 이름들이다.</param>
    /// <returns>40자까지의 이름이다.</returns>
    public static string SectionSlug(IEnumerable<string> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        var parts = new List<string>();
        // 구역 이름마다 ID에 쓸 수 있는 글자만 남긴다.
        foreach (string section in sections)
        {
            string name = Lower(section.Trim(' ', '\t'));
            if (name.StartsWith('@')) name = "at" + name[1..];
            var part = new StringBuilder();
            // 이어진 다른 글자는 '-' 하나로 줄인다.
            foreach (char value in name)
            {
                if (value is >= 'a' and <= 'z' or >= '0' and <= '9' or '_') part.Append(value);
                else if (part.Length == 0 || part[^1] != '-') part.Append('-');
            }

            string plain = part.ToString().Trim('-', '_');
            if (plain.Length != 0) parts.Add(plain);
        }

        string result = string.Join('-', parts);
        result = (result.Length > 40 ? result[..40] : result).TrimEnd('-', '_');
        return result.Length == 0 ? "s" : result;
    }

    /// <summary>LF 대본을 조각으로 나눈다. 줄 단위로 구역 머리와 설정을 가르고, 모은 본문은 명령 단위로 다시 나눈다.</summary>
    /// <param name="text">LF 대본이다.</param>
    /// <returns>나온 순서의 조각이다.</returns>
    public static List<NsmapToken> Tokenize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var result = new List<NsmapToken>();
        var body = new StringBuilder();
        bool settings = true;
        // 줄바꿈은 그 줄에 붙여 둔다.
        for (int at = 0; at < text.Length;)
        {
            int feed = text.IndexOf('\n', at), end = feed < 0 ? text.Length : feed + 1;
            string line = text[at..end], plain = text[at..(feed < 0 ? end : feed)];
            at = end;
            if (SectionNames(plain) is { } names)
            {
                Flush();
                string single = names.Count == 1 ? Lower(names[0].Trim(' ', '\t')) : "";
                settings = single is "header" or "options";
                result.Add(new(NsmapPiece.Section, line, "", names));
            }
            else if (!settings) body.Append(line);
            else if (NameKey(plain) is var (key, from) && NameSpan(plain, from) is var (first, last))
            {
                Put(NsmapPiece.Raw, line[..first]);
                Put(NsmapPiece.Name, line[first..last], key);
                Put(NsmapPiece.Raw, line[last..]);
            }
            else Put(NsmapPiece.Raw, line);
        }

        Flush();
        return result;

        // 빈 조각은 만들지 않는다.
        void Put(NsmapPiece kind, string value, string name = "") { if (value.Length != 0) result.Add(new(kind, value, name, [])); }

        // 모은 본문을 비우면서 조각으로 만든다.
        void Flush()
        {
            string block = body.ToString();
            body.Clear();
            // 명령 앞의 본문과 명령을 번갈아 꺼낸다.
            for (int at = 0; at < block.Length;)
            {
                var found = FindCommand(block, at);
                string piece = block[at..(found?.Begin ?? block.Length)], core = piece.Trim(' ', '\t', '\n');
                if (core.Length == 0) Put(NsmapPiece.Raw, piece);
                else
                {
                    int left = piece.Length - piece.TrimStart(' ', '\t', '\n').Length;
                    Put(NsmapPiece.Raw, piece[..left]);
                    Put(NsmapPiece.Body, core);
                    Put(NsmapPiece.Raw, piece[(left + core.Length)..]);
                }

                if (found is not var (begin, stop, command)) break;
                int end = block.IndexOfAny(['\n', '$'], stop);
                if (end < 0) end = block.Length;
                string span = block[stop..end];
                int comma = span.IndexOf(',');
                string label = comma < 0 ? "" : span[..comma].TrimEnd(' ', '\t'); // 쉼표 앞 공백은 문구가 아니다.
                Put(NsmapPiece.Command, block[begin..stop], command);
                if (label.Length == 0 || LabelNoun(command) is null || label[0] is '*' or '@' or '#' or '%') label = ""; // 목록 이름과 숫자 인자는 대본에 남긴다.
                Put(NsmapPiece.Label, label, command);
                Put(NsmapPiece.Tail, span[label.Length..], command);
                at = end;
            }
        }
    }

    /// <summary>지도로 읽을 수 있는 바이트인지 구역 길이만 확인한다. 원본 일부에는 이름 있는 구역 뒤에 남는 바이트가 있다.</summary>
    /// <param name="fort">지도 바이트다.</param>
    /// <exception cref="NsmapException">읽을 수 없으면 badMap이다.</exception>
    public static void CheckFort(ReadOnlySpan<byte> fort)
    {
        if (fort.Length < 4 || fort[0] != 0x46) throw new NsmapException("badMap", "지도의 첫 바이트가 다르거나 너무 짧습니다");
        int at = 2;
        // 이름이 있는 구역만 확인한다.
        for (int index = 0; index < FortSections; index++)
        {
            if (at == fort.Length && index != 0) break;
            int length = at + 2 <= fort.Length ? fort[at] | fort[at + 1] << 8 : 0;
            if (length < 2 || at + length > fort.Length) throw new NsmapException("badMap", "지도 구역 " + index + "의 길이가 잘못되었습니다");
            at += length;
        }
    }

    /// <summary>JSON 문자열 값을 꺼낸다. NUL은 게임 문자열로 쓸 수 없어 거부한다.</summary>
    private static string TextOf(JsonElement value, string where)
    {
        if (value.ValueKind != JsonValueKind.String) throw new NsmapException("badField", where + "가 문자열이 아닙니다");
        string text = value.GetString()!;
        return text.Contains('\0', StringComparison.Ordinal) ? throw new NsmapException("badField", where + "에 쓸 수 없는 문자가 있습니다") : text;
    }

    /// <summary>모든 문자열이 올바른지와 수가 유한한지를 훑는다. 짝이 없는 대리 문자는 읽는 순간 예외가 난다.</summary>
    private static void Validate(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.String) _ = value.GetString();
        else if (value.ValueKind == JsonValueKind.Number && !double.IsFinite(value.GetDouble())) throw new FormatException("JSON 숫자가 너무 큽니다");
        else if (value.ValueKind == JsonValueKind.Array) { foreach (JsonElement item in value.EnumerateArray()) Validate(item); } // 항목마다 확인한다.
        else if (value.ValueKind == JsonValueKind.Object) { foreach (JsonProperty item in value.EnumerateObject()) { _ = item.Name; Validate(item.Value); } } // 이름과 값을 확인한다.
    }

    /// <summary>객체의 항목을 표로 만든다. 같은 이름이 되풀이되면 마지막 값을 쓴다.</summary>
    private static Dictionary<string, JsonElement> Members(JsonElement value)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (JsonProperty item in value.EnumerateObject()) result[item.Name] = item.Value; // 뒤에 나온 값이 앞의 값을 대신한다.
        return result;
    }

    /// <summary>정규 Base64만 받아 바이트로 바꾼다. 공백과 남는 비트는 거부한다.</summary>
    private static byte[] DecodeBase64(string text)
    {
        byte[] result = new byte[text.Length / 4 * 3];
        // 다시 써서 같은 글자가 나와야 공백이나 남는 비트가 없는 정규 표기다.
        if (text.Length == 0 || !Convert.TryFromBase64String(text, result, out int written) || Convert.ToBase64String(result.AsSpan(0, written)) != text) throw new NsmapException("badMap", "지도 Base64 오류");
        return result[..written];
    }

    /// <summary>파일 바이트를 읽는다. 필수 항목과 문법을 확인하고, 모르는 항목은 그대로 보관한다.</summary>
    /// <param name="bytes">파일 내용이다.</param>
    /// <returns>읽은 문서다.</returns>
    /// <exception cref="NsmapException">구조가 잘못되면 정해 둔 코드로 던진다.</exception>
    public static NsmapDocument Decode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaximumBytes) throw new NsmapException("tooLarge", "파일이 4MB를 넘습니다");
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xef, 0xbb, 0xbf])) bytes = bytes[3..];
        JsonElement json;
        try
        {
            string source = StrictUtf8.GetString(bytes);
            using JsonDocument parsed = JsonDocument.Parse(source, new JsonDocumentOptions { MaxDepth = MaximumDepth });
            json = parsed.RootElement.Clone();
            Validate(json);
        }
        catch (Exception error) when (error is DecoderFallbackException or JsonException or InvalidOperationException or FormatException) { throw new NsmapException("badJson", error.Message); }

        if (json.ValueKind != JsonValueKind.Object) throw new NsmapException("badJson", "JSON 객체로 읽을 수 없습니다");
        Dictionary<string, JsonElement> root = Members(json);
        if (StringOf(root, "format") != Format) throw new NsmapException("badFormat", "nsmap 파일이 아닙니다");
        double version = root.TryGetValue("formatVersion", out JsonElement number) && number.ValueKind == JsonValueKind.Number ? number.GetDouble() : 0;
        if (version < 1 || Math.Floor(version) != version) throw new NsmapException("badFormat", "형식 번호가 없습니다");
        if (version > Version) throw new NsmapException("newerVersion", "새 버전에서 만든 맵입니다");
        string? defaultLanguage = StringOf(root, "defaultLanguage");
        if (!ValidLanguage(defaultLanguage)) throw new NsmapException("badField", "defaultLanguage가 없습니다");
        Dictionary<string, JsonElement> map = root.TryGetValue("map", out JsonElement box) && box.ValueKind == JsonValueKind.Object ? Members(box) : [];
        if (StringOf(map, "encoding") != "base64" || StringOf(map, "data") is not string data) throw new NsmapException("badField", "map이 없거나 모르는 방식입니다");
        byte[] fort = DecodeBase64(data);
        CheckFort(fort);
        if (!root.TryGetValue("scenario", out JsonElement lines) || lines.ValueKind != JsonValueKind.Array || lines.GetArrayLength() == 0) throw new NsmapException("badField", "scenario가 없습니다");
        var script = new List<string>();
        // 한 항목이 한 줄이어야 구역 판정이 판본마다 같다.
        foreach (JsonElement item in lines.EnumerateArray())
        {
            string where = "scenario " + (script.Count + 1) + "번째 줄", line = TextOf(item, where);
            if (line.AsSpan().IndexOfAny('\r', '\n') >= 0) throw new NsmapException("badField", where + "에 줄바꿈이 있습니다");
            script.Add(line);
        }

        string scenario = string.Join('\n', script);
        CheckMarks(scenario, "scenario");
        if (!root.TryGetValue("texts", out JsonElement texts) || texts.ValueKind != JsonValueKind.Object || !Members(texts).ContainsKey(defaultLanguage!)) throw new NsmapException("badField", "texts에 기본 언어가 없습니다");
        var document = new NsmapDocument
        {
            DefaultLanguage = defaultLanguage!, Fort = fort, Scenario = scenario,
            Extra = root.Where(entry => !RootKeys.Contains(entry.Key)).ToDictionary(StringComparer.Ordinal), // 새 버전이 더한 항목을 잃지 않는다.
            MapExtra = map.Where(entry => entry.Key is not ("encoding" or "data")).ToDictionary(StringComparer.Ordinal),
        };
        // 모르는 언어도 문법만 맞으면 보존한다.
        foreach (var (language, table) in Sorted(Members(texts)))
        {
            if (!ValidLanguage(language) || table.ValueKind != JsonValueKind.Object) throw new NsmapException("badField", "texts의 언어 " + language + "가 잘못되었습니다");
            var target = document.Texts[language] = new Dictionary<string, string>(StringComparer.Ordinal);
            // 문구마다 ID와 내용을 확인한다.
            foreach (var (id, value) in Sorted(Members(table)))
            {
                if (!ValidId(id)) throw new NsmapException("badId", "문구 ID " + id + "가 잘못되었습니다");
                string text = NormalizeNewlines(TextOf(value, language + "/" + id));
                if (text.Contains(Mark, StringComparison.Ordinal)) throw new NsmapException("badId", language + "/" + id + " 안에 문구 표시가 있습니다");
                target[id] = text;
            }
        }

        return document;

        // 문자열 항목이면 값을, 아니면 null을 준다.
        static string? StringOf(Dictionary<string, JsonElement> members, string name) => members.TryGetValue(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    /// <summary>문자열을 JSON으로 쓴다. 한글은 그대로 두고 따옴표·역슬래시·제어 문자만 바꾼다.</summary>
    private static void WriteString(StringBuilder output, string text)
    {
        output.Append('"');
        // 글자마다 바꿀 것인지 본다.
        foreach (char value in text)
        {
            _ = value switch
            {
                '"' => output.Append("\\\""), '\\' => output.Append("\\\\"), '\n' => output.Append("\\n"), '\r' => output.Append("\\r"), '\t' => output.Append("\\t"), '\b' => output.Append("\\b"), '\f' => output.Append("\\f"),
                < ' ' => output.Append("\\u").Append(((int)value).ToString("x4", CultureInfo.InvariantCulture)),
                _ => output.Append(value),
            };
        }

        output.Append('"');
    }

    /// <summary>줄을 바꾸고 깊이만큼 두 칸씩 들여 쓴다.</summary>
    private static StringBuilder Indent(StringBuilder output, int depth) => output.Append('\n').Append(' ', depth * 2);

    /// <summary>숫자를 cpppj와 같은 표기로 쓴다. 64비트 정수는 그대로, 나머지는 가장 짧은 실수 표기다.</summary>
    private static string NumberText(JsonElement value)
    {
        string raw = value.GetRawText();
        if (raw.All(letter => char.IsAsciiDigit(letter) || letter == '-') && BigInteger.Parse(raw, CultureInfo.InvariantCulture) is var integer && integer >= long.MinValue && integer <= long.MaxValue) return integer.ToString(CultureInfo.InvariantCulture);
        double number = value.GetDouble();
        if (number == 0) return double.IsNegative(number) ? "-0" : "0";
        // 가장 짧은 유효 숫자와 지수를 얻어 두 표기를 만든다.
        string shortest = Math.Abs(number).ToString("R", CultureInfo.InvariantCulture);
        int mark = shortest.IndexOf('E', StringComparison.Ordinal), power = mark < 0 ? 0 : int.Parse(shortest[(mark + 1)..], CultureInfo.InvariantCulture);
        string mantissa = mark < 0 ? shortest : shortest[..mark];
        int point = mantissa.IndexOf('.', StringComparison.Ordinal);
        string digits = mantissa.Replace(".", "", StringComparison.Ordinal);
        int exponent = (point < 0 ? mantissa.Length : point) - 1 + power;
        int zeros = digits.Length - digits.TrimStart('0').Length;
        digits = digits.TrimStart('0').TrimEnd('0');
        exponent -= zeros;
        string sign = double.IsNegative(number) ? "-" : "", scientific = digits[..1] + (digits.Length > 1 ? "." + digits[1..] : "") + "e" + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
        string plain = exponent < 0 ? "0." + new string('0', -exponent - 1) + digits : digits.Length <= exponent + 1 ? digits.PadRight(exponent + 1, '0') : digits[..(exponent + 1)] + "." + digits[(exponent + 1)..];
        return sign + (plain.Length <= scientific.Length ? plain : scientific);
    }

    /// <summary>모르는 항목을 들여쓰기 두 칸의 JSON으로 쓴다. 객체의 키는 이름순이다.</summary>
    private static void WriteValue(StringBuilder output, JsonElement value, int depth)
    {
        bool first = true;
        if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() != 0)
        {
            output.Append('[');
            // 배열은 원래 순서를 지킨다.
            foreach (JsonElement item in value.EnumerateArray()) { if (!first) output.Append(','); first = false; Indent(output, depth + 1); WriteValue(output, item, depth + 1); }
            Indent(output, depth).Append(']');
        }
        else if (value.ValueKind == JsonValueKind.Object && value.EnumerateObject().Any())
        {
            output.Append('{');
            // 이름순으로 쓴다.
            foreach (var (key, item) in Sorted(Members(value))) { if (!first) output.Append(','); first = false; Indent(output, depth + 1); WriteString(output, key); output.Append(": "); WriteValue(output, item, depth + 1); }
            Indent(output, depth).Append('}');
        }
        else if (value.ValueKind == JsonValueKind.String) WriteString(output, value.GetString()!);
        else output.Append(value.ValueKind switch { JsonValueKind.Number => NumberText(value), JsonValueKind.True => "true", JsonValueKind.False => "false", JsonValueKind.Array => "[]", JsonValueKind.Object => "{}", _ => "null" });
    }

    /// <summary>최상위나 map 안에 모르는 항목을 이름순으로 이어 쓴다.</summary>
    private static void WriteExtra(StringBuilder output, IReadOnlyDictionary<string, JsonElement> extra, int depth)
    {
        // 아는 항목 뒤에 이름순으로 둔다.
        foreach (var (key, value) in Sorted(extra)) { output.Append(','); Indent(output, depth); WriteString(output, key); output.Append(": "); WriteValue(output, value, depth); }
    }

    /// <summary>세 판본이 같은 바이트를 쓰는 저장 형식으로 만든다. 항목 순서와 서식이 고정이며 검사는 하지 않는다.</summary>
    /// <returns>파일에 쓸 바이트다.</returns>
    public byte[] Encode()
    {
        var output = new StringBuilder("{\n  \"format\": \"" + Format + "\",\n  \"formatVersion\": 1,\n  \"defaultLanguage\": ");
        WriteString(output, DefaultLanguage);
        output.Append(",\n  \"map\": {\n    \"encoding\": \"base64\",\n    \"data\": \"").Append(Convert.ToBase64String(Fort)).Append('"');
        WriteExtra(output, MapExtra, 2);
        output.Append("\n  },\n  \"scenario\": [");
        bool first = true;
        // 대본을 한 줄씩 쓴다.
        foreach (string line in Scenario.Split('\n')) { if (!first) output.Append(','); first = false; Indent(output, 2); WriteString(output, line); }
        output.Append("\n  ],\n  \"texts\": {");
        List<string> used = Marks(Scenario).Distinct().ToList(); // 처음 나오는 순서다.
        var known = used.ToHashSet(StringComparer.Ordinal);
        first = true;
        // 기본 언어, 정해진 순서, 모르는 언어의 이름순으로 표가 있는 언어만 쓴다.
        foreach (string language in Languages().Where(Texts.ContainsKey))
        {
            Dictionary<string, string> table = Texts[language];
            if (!first) output.Append(',');
            first = false;
            Indent(output, 2);
            WriteString(output, language);
            output.Append(": {");
            bool empty = true;
            // 대본에 나오는 순서로 쓰고, 쓰지 않는 문구는 뒤에 이름순으로 둔다.
            foreach (var (id, text) in used.Where(table.ContainsKey).Select(id => KeyValuePair.Create(id, table[id])).Concat(Sorted(table).Where(entry => !known.Contains(entry.Key))))
            {
                if (!empty) output.Append(',');
                empty = false;
                Indent(output, 3);
                WriteString(output, id);
                output.Append(": ");
                WriteString(output, text);
            }

            if (!empty) Indent(output, 2);
            output.Append('}');
        }

        if (!first) Indent(output, 1);
        output.Append('}');
        WriteExtra(output, Extra, 1);
        return StrictUtf8.GetBytes(output.Append("\n}\n").ToString());
    }

    /// <summary>기본 언어, 표가 있는 여섯 언어, 그 밖의 언어 순서다.</summary>
    /// <returns>언어 이름이다. 기본 언어는 표가 없어도 들어간다.</returns>
    public IEnumerable<string> Languages() =>
        new[] { DefaultLanguage }.Concat(KnownLanguages.Where(Texts.ContainsKey)).Concat(Sorted(Texts).Select(entry => entry.Key)).Distinct();

    /// <summary>문구를 넣은 LF 대본이다. 없는 번역은 기본 언어, 그것도 없으면 ID로 쓴다.</summary>
    /// <param name="language">풀 언어다.</param>
    /// <returns>게임 규칙으로 읽을 대본이다.</returns>
    public string Expand(string language)
    {
        Dictionary<string, string>? current = Texts.GetValueOrDefault(language), fallback = Texts.GetValueOrDefault(DefaultLanguage);
        return ReplaceMarks(Scenario, id => current?.GetValueOrDefault(id) ?? fallback?.GetValueOrDefault(id) ?? id);
    }

    /// <summary>게임 로더에 넘길 BOM·UTF-8·CRLF 대본 바이트다. 원본 해석기의 줄 판정은 LF와 CRLF에서 같다.</summary>
    /// <param name="language">풀 언어다.</param>
    /// <returns>대본 파일과 같은 바이트다.</returns>
    public byte[] ScriptBytes(string language) => [0xef, 0xbb, 0xbf, .. StrictUtf8.GetBytes(Expand(language).Replace("\n", "\r\n", StringComparison.Ordinal))];

    /// <summary>본문 안의 &lt;$명령&gt;과 링크를 나온 순서로 모은다.</summary>
    private static List<string> InlineCommands(string text)
    {
        var result = new List<string>();
        // 앞에서부터 겹치지 않게 찾는다.
        for (int at = 0; at < text.Length;)
        {
            if (StartsAt(text, at, "<$") && text.IndexOf('>', at + 2) is >= 0 and var close) { result.Add(text[at..(close + 1)]); at = close + 1; continue; }
            if (at + 4 <= text.Length && text.AsSpan(at, 4).Equals("href", StringComparison.OrdinalIgnoreCase))
            {
                int end = SkipBlanks(text, at + 4);
                if (end < text.Length && text[end] == '=') { end = text.IndexOf('>', end); if (end < 0) end = text.Length; result.Add(text[at..end]); at = end; continue; }
            }

            at++;
        }

        return result;
    }

    /// <summary>본문 문구가 대본의 구조를 바꾸는지 본다. 구역 머리나 명령이 있으면 참이다.</summary>
    private static bool BreaksStructure(string text) => FindCommand(text, 0) is not null || text.Split('\n').Any(line => line.StartsWith('[') || FullSection(line));

    /// <summary>저장하기 전의 검사다. error가 하나라도 있으면 저장하지 않는다.</summary>
    /// <returns>오류 먼저, 이름순으로 정렬한 목록이다.</returns>
    public List<NsmapIssue> Inspect()
    {
        var issues = new List<NsmapIssue>();
        var places = new Dictionary<string, HashSet<NsmapPiece>>(StringComparer.Ordinal); // 한 ID가 여러 자리에 있을 수 있다.
        // 표시가 놓인 조각의 종류를 모은다.
        foreach (NsmapToken token in Tokenize(Scenario))
        {
            NsmapPiece place = token.Kind switch { NsmapPiece.Raw or NsmapPiece.Name => NsmapPiece.Name, NsmapPiece.Section or NsmapPiece.Body => token.Kind, _ => NsmapPiece.Label };
            foreach (string id in Marks(token.Text)) { if (!places.TryGetValue(id, out var kinds)) places[id] = kinds = []; kinds.Add(place); } // 조각 안의 표시마다 더한다.
        }

        Dictionary<string, string> fallback = Texts.GetValueOrDefault(DefaultLanguage) ?? [];
        // 대본에 있는 문구마다 모든 언어를 확인한다.
        foreach (var (id, place) in places)
        {
            if (place.Contains(NsmapPiece.Section)) issues.Add(new(true, "badPlace", "", id));
            if (!fallback.ContainsKey(id)) issues.Add(new(true, "missingText", DefaultLanguage, id));
            // 번역이 없으면 기본 언어로 나오므로 알리기만 한다.
            foreach (var (language, table) in Texts)
            {
                if (!table.TryGetValue(id, out string? text)) { if (language != DefaultLanguage) issues.Add(new(false, "untranslated", language, id)); continue; }
                if (place.Contains(NsmapPiece.Label) && (text.AsSpan().IndexOfAny(',', '\n', '$') >= 0 || text.Trim(' ', '\t').Length == 0)) issues.Add(new(true, "badLabel", language, id));
                if (place.Contains(NsmapPiece.Label) && DisplayBytes(text) >= LabelBytes) issues.Add(new(false, "longLabel", language, id));
                if (place.Contains(NsmapPiece.Name) && (text.Contains('\n', StringComparison.Ordinal) || HasPlainQuote(text) || text.EndsWith('`'))) issues.Add(new(true, "badName", language, id));
                if (!place.Contains(NsmapPiece.Body)) continue;
                if (BreaksStructure(text)) issues.Add(new(true, "badBody", language, id));
                if (fallback.TryGetValue(id, out string? original) && !InlineCommands(text).SequenceEqual(InlineCommands(original))) issues.Add(new(false, "inlineCommand", language, id));
            }
        }

        // 쓰지 않는 문구와 너무 긴 구역을 알린다.
        foreach (var (language, table) in Texts)
        {
            issues.AddRange(table.Keys.Where(id => !places.ContainsKey(id)).Select(id => new NsmapIssue(false, "unusedText", language, id)));
            string name = "";
            int size = 0;
            // 구역이 끝날 때마다 표시 바이트 합을 확인한다.
            foreach (NsmapToken token in Tokenize(Expand(language)).Append(new(NsmapPiece.Section, "", "", [])))
            {
                if (token.Kind != NsmapPiece.Section) { size += DisplayBytes(token.Text); continue; }
                if (size >= SectionBytes && name is not ("[header]" or "[options]")) issues.Add(new(false, "longSection", language, name));
                name = SectionKey(token.Sections);
                size = 0;
            }
        }

        var order = Comparer<string>.Create(Compare);
        return issues.OrderByDescending(issue => issue.Error).ThenBy(issue => issue.Code, order).ThenBy(issue => issue.Language, order).ThenBy(issue => issue.Where, order).ToList();
    }

    /// <summary>구역 하나의 비교 자료다. 언어끼리 같은 구역인지 볼 때만 쓴다.</summary>
    /// <param name="Name">비교용 구역 이름이다. 첫 구역 앞은 비어 있다.</param>
    /// <param name="Occurrence">같은 이름 가운데 몇 번째인지다.</param>
    private sealed record SectionShape(string Name, int Occurrence)
    {
        /// <summary>문구를 T로 바꾼 명령과 설정이다.</summary>
        public List<string> Shape { get; } = [];
        /// <summary>이 구역의 문구 ID를 나온 순서로 둔다.</summary>
        public List<string> Ids { get; } = [];
        /// <summary>메시지가 아닌 설정 구역인지다.</summary>
        public bool Settings => Name is "" or "[header]" or "[options]";
    }

    /// <summary>설정 조각에서 주석과 공백을 빼고 소문자로 만든다. 이름 값 줄의 따옴표와 키만 남으면 빈 값이다.</summary>
    private static string SettingShape(string text)
    {
        // 줄마다 "//" 뒤를 뺀다.
        string shape = Lower(Without(string.Concat(text.Split('\n').Select(line => line.IndexOf("//", StringComparison.Ordinal) is >= 0 and var at ? line[..at] : line)), " \t\f\v"));
        if (shape.All(value => value == '"')) return "";
        return NameKey(shape) is var (_, end) && shape[end..].TrimStart('=') is "" or "\"" ? "" : shape;
    }

    /// <summary>대본을 공통 뼈대와 문구로 나눈다.</summary>
    private static (string Scenario, Dictionary<string, string> Texts, List<SectionShape> Sections) Split(string text)
    {
        if (text.Contains(Mark, StringComparison.Ordinal)) throw new NsmapException("badId", "대본에 이미 문구 표시와 같은 글자가 있습니다");
        var scenario = new StringBuilder();
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        var sections = new List<SectionShape> { new("", 0) };
        var slugs = new HashSet<string>(StringComparer.Ordinal);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        string prefix = "s";
        // 조각을 차례로 이어 뼈대를 만든다.
        foreach (NsmapToken token in Tokenize(text))
        {
            SectionShape section = sections[^1];
            if (token.Kind == NsmapPiece.Section)
            {
                string name = SectionKey(token.Sections), start = SectionSlug(token.Sections);
                sections.Add(new(name, sections.Count(item => item.Name == name) + (name.Length == 0 ? 0 : 1)));
                prefix = start;
                for (int number = 2; !slugs.Add(prefix); number++) prefix = start + "-" + number; // 같은 이름의 구역이 또 나오면 번호를 붙인다.
                counts.Clear();
                scenario.Append(token.Text);
            }
            else if (token.Kind == NsmapPiece.Name)
            {
                Add(section, token.Name == "title" ? "title" : token.Name[..^4] + ".name", token.Text);
                section.Shape.Add(token.Name + "=T");
            }
            else if (token.Kind is NsmapPiece.Body or NsmapPiece.Label)
            {
                string noun = token.Kind == NsmapPiece.Body ? "body" : LabelNoun(token.Name)!;
                counts[noun] = counts.GetValueOrDefault(noun) + 1;
                Add(section, prefix + "." + noun + counts[noun], token.Text);
                section.Shape.Add("T");
            }
            else
            {
                scenario.Append(token.Text);
                string shape = token.Kind == NsmapPiece.Raw && section.Settings ? SettingShape(token.Text) : Lower(Without(token.Text, " \t\n"));
                if (shape.Length != 0) section.Shape.Add(shape);
            }
        }

        foreach (SectionShape section in sections) if (section.Settings) section.Shape.Sort(Compare); // 설정은 순서가 달라도 같은 것으로 본다.
        return (scenario.ToString(), texts, sections);

        // 문구를 표에 넣고 대본에는 표시를 쓴다. 이미 쓴 ID면 뒤에 번호를 붙인다.
        void Add(SectionShape section, string identity, string value)
        {
            string id = identity;
            for (int number = 2; !texts.TryAdd(id, value); number++) id = identity + "-" + number; // 같은 이름의 설정이 두 번 나올 때만 돈다.
            section.Ids.Add(id);
            scenario.Append(Mark).Append(id).Append('}');
        }
    }

    /// <summary>지도와 언어별 LF 대본을 합친다. 영어, current, 나머지 순서로 기준을 고르고, 다른 언어는 모양이 같은 구역의 문구만 가져온다.</summary>
    /// <param name="fort">지도 바이트다.</param>
    /// <param name="scripts">언어 → LF 대본이다.</param>
    /// <param name="current">지금 게임 언어다.</param>
    /// <returns>새 문서와 옮기지 못한 구역이다.</returns>
    public static NsmapConversion Merge(byte[] fort, IReadOnlyDictionary<string, string> scripts, string current = "english")
    {
        ArgumentNullException.ThrowIfNull(fort);
        ArgumentNullException.ThrowIfNull(scripts);
        CheckFort(fort);
        List<string> order = new[] { "english", current }.Concat(KnownLanguages).Distinct().Where(scripts.ContainsKey).ToList();
        if (order.Count == 0) throw new NsmapException("badScript", "합칠 대본이 없습니다");
        var basis = Split(scripts[order[0]]);
        var issues = new List<NsmapMergeIssue>();
        var document = new NsmapDocument { DefaultLanguage = order[0], Fort = (byte[])fort.Clone(), Scenario = basis.Scenario };
        document.Texts[order[0]] = basis.Texts;
        // 기준이 아닌 언어를 하나씩 합친다.
        foreach (string language in order.Skip(1))
        {
            var other = Split(scripts[language]);
            var table = new Dictionary<string, string>(StringComparer.Ordinal);
            void Report(SectionShape section, string reason) => issues.Add(new(language, section.Name.Length == 0 ? "[]" : section.Name, section.Occurrence, reason));
            // 기준 언어의 구역 순서를 따른다.
            foreach (SectionShape mine in basis.Sections)
            {
                if (Find(other.Sections, mine) is not { } theirs) { if (mine.Shape.Count != 0) Report(mine, "missing"); continue; }
                if (!mine.Shape.SequenceEqual(theirs.Shape)) { Report(mine, mine.Settings ? "settings" : "layout"); if (!mine.Settings) continue; }
                if (mine.Settings) { foreach (string id in theirs.Ids.Where(mine.Ids.Contains)) table[id] = other.Texts[id]; } // 이름은 값이 달라도 키로 짝을 짓는다.
                else foreach (var (id, source) in mine.Ids.Zip(theirs.Ids)) table[id] = other.Texts[source]; // 메시지는 순서로 짝을 짓는다.
            }

            foreach (SectionShape section in other.Sections) if (Find(basis.Sections, section) is null && section.Shape.Count != 0) Report(section, "extra"); // 기준 언어에 없는 구역은 옮길 자리가 없다.
            if (table.Any(entry => basis.Texts[entry.Key] != entry.Value)) document.Texts[language] = table; // 기준 언어와 모두 같은 사본은 넣지 않는다.
        }

        return new(document, issues);

        // 같은 이름과 순번의 구역을 찾는다.
        static SectionShape? Find(List<SectionShape> sections, SectionShape key) => sections.Find(section => section.Name == key.Name && section.Occurrence == key.Occurrence);
    }

    /// <summary>기존 언어별 파일의 바이트를 LF 대본으로 바꾼다. 암호화된 원본과 Windows-1252도 읽는다.</summary>
    /// <param name="bytes">대본 파일 내용이다.</param>
    /// <returns>LF 대본이다. 암호화 서명은 빼고 준다.</returns>
    /// <exception cref="NsmapException">읽을 수 없으면 badScript다.</exception>
    public static string LegacyScript(byte[] bytes)
    {
        try
        {
            string text = ScenarioDocument.FromBytes(bytes).Text;
            return NormalizeNewlines(text.StartsWith("mQdsT", StringComparison.Ordinal) ? text[5..] : text);
        }
        catch (InvalidDataException error) { throw new NsmapException("badScript", error.Message); }
    }

    /// <summary>원본 목록이 "손상"으로 표시하는 빈 지도다. 손상된 nsmap의 이름을 목록에 남길 때와 새 맵의 임시 지도로만 쓴다.</summary>
    /// <returns>구역 35개가 있는 새 바이트다.</returns>
    public static byte[] DamagedFort()
    {
        var result = new List<byte> { 0x46, 0 };
        // 소유자(6바이트)와 상태(28바이트) 구역만 최소 길이로 채운다.
        for (int index = 0; index < FortSections; index++)
        {
            byte[] body = new byte[index switch { 0 => 6, 1 => 28, _ => 0 }];
            if (index == 1) { body[0] = 1; body[17] = 2; } // 첫 바이트의 1은 손상 표시, 17번째의 2는 편집할 수 있는 단독 맵이다.
            result.Add((byte)(body.Length + 2));
            result.Add(0);
            result.AddRange(body);
        }

        return [.. result];
    }
}
