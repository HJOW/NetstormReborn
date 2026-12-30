// 모드 경계에서 쓰는 작은 JSON 값이다. System.Text.Json은 짝 없는 \uD800 이스케이프를 거절하므로 따로 둔다.
using System.Globalization;
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModJsonKind, ModJson, Reader 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>JSON 값의 종류다. 정수 표기와 실수 표기를 구분해 보존한다.</summary>
public enum ModJsonKind
{
    /// <summary>null이다.</summary>
    Null,
    /// <summary>참/거짓이다.</summary>
    Bool,
    /// <summary>64비트 정수다.</summary>
    Integer,
    /// <summary>배정밀도 실수다.</summary>
    Real,
    /// <summary>UTF-16 문자열이다.</summary>
    String,
    /// <summary>순서 있는 배열이다.</summary>
    Array,
    /// <summary>키를 사전순으로 쓰는 객체다.</summary>
    Object,
}

/// <summary>
/// 파싱·조립·직렬화를 하는 JSON 값이다. 읽기는 종류가 달라도 예외를 던지지 않고 기본값을 돌려준다.
/// 사용법: <c>ModJson.Object().Set("id", "a").Dump()</c>, <c>ModJson.Parse(text)?["id"].AsString()</c>.
/// </summary>
/// <remarks>2026-12-25 MOD-2(2.454)에서 cpppj <c>platform/Json</c>과 <c>ScriptJson</c>의 규칙을 옮겼다. 객체와 배열은 참조로 공유되므로 따로 고치려면 <see cref="Clone"/>한다.</remarks>
public sealed class ModJson
{
    /// <summary>손상된 입력이 스택을 소모하지 못하게 하는 중첩 한도다.</summary>
    private const int MaxDepth = 64;
    /// <summary>없는 키를 읽을 때 돌려주는 null이다. 이 값에는 쓰지 않는다.</summary>
    private static readonly ModJson Missing = new();
    /// <summary>빈 배열 읽기에 쓰는 공유 목록이다.</summary>
    private static readonly List<ModJson> NoItems = [];
    /// <summary>빈 객체 읽기에 쓰는 공유 사전이다.</summary>
    private static readonly SortedDictionary<string, ModJson> NoMembers = new(StringComparer.Ordinal);
    /// <summary>Bool(0/1)과 Integer의 값이다.</summary>
    private readonly long _integer;
    /// <summary>Real의 값이다.</summary>
    private readonly double _real;
    /// <summary>String의 값이다.</summary>
    private readonly string? _text;
    /// <summary>Array의 항목이다.</summary>
    private readonly List<ModJson>? _items;
    /// <summary>Object의 멤버다.</summary>
    private readonly SortedDictionary<string, ModJson>? _members;

    /// <summary>null 값을 만든다.</summary>
    public ModJson() { }
    /// <summary>종류와 정수/실수/문자열 값을 정한다.</summary>
    private ModJson(ModJsonKind kind, long integer = 0, double real = 0, string? text = null) { Kind = kind; _integer = integer; _real = real; _text = text; }
    /// <summary>배열을 만든다.</summary>
    private ModJson(List<ModJson> items) { Kind = ModJsonKind.Array; _items = items; }
    /// <summary>객체를 만든다.</summary>
    private ModJson(SortedDictionary<string, ModJson> members) { Kind = ModJsonKind.Object; _members = members; }

    /// <summary>값의 종류다.</summary>
    public ModJsonKind Kind { get; }
    /// <summary>null인지다.</summary>
    public bool IsNull => Kind == ModJsonKind.Null;
    /// <summary>객체인지다.</summary>
    public bool IsObject => Kind == ModJsonKind.Object;
    /// <summary>배열인지다.</summary>
    public bool IsArray => Kind == ModJsonKind.Array;
    /// <summary>문자열인지다.</summary>
    public bool IsString => Kind == ModJsonKind.String;
    /// <summary>정수 또는 실수인지다.</summary>
    public bool IsNumber => Kind is ModJsonKind.Integer or ModJsonKind.Real;
    /// <summary>참/거짓 값인지다.</summary>
    public bool IsBool => Kind == ModJsonKind.Bool;

    /// <summary>빈 배열을 만든다.</summary>
    public static ModJson Array() => new(new List<ModJson>());
    /// <summary>주어진 항목을 담은 배열을 만든다.</summary>
    /// <param name="items">차례대로 담을 값이다.</param>
    public static ModJson Array(IEnumerable<ModJson> items) => new([.. items]);
    /// <summary>빈 객체를 만든다.</summary>
    public static ModJson Object() => new(new SortedDictionary<string, ModJson>(StringComparer.Ordinal));
    /// <summary>문자열을 JSON 값으로 쓴다. C# null은 JSON null이다.</summary>
    public static implicit operator ModJson(string? value) => value is null ? new ModJson() : new ModJson(ModJsonKind.String, text: value);
    /// <summary>참/거짓을 JSON 값으로 쓴다.</summary>
    public static implicit operator ModJson(bool value) => new(ModJsonKind.Bool, value ? 1 : 0);
    /// <summary>정수를 JSON 값으로 쓴다.</summary>
    public static implicit operator ModJson(long value) => new(ModJsonKind.Integer, value);
    /// <summary>실수를 JSON 값으로 쓴다. 유한하지 않은 값은 받지 않는다.</summary>
    public static implicit operator ModJson(double value) => double.IsFinite(value) ? new ModJson(ModJsonKind.Real, real: value) : throw new ArgumentOutOfRangeException(nameof(value), "JSON은 유한한 수만 담을 수 있습니다.");

    /// <summary>문자열을 읽는다. 문자열이 아니면 fallback이다.</summary>
    public string AsString(string fallback = "") => _text ?? fallback;
    /// <summary>정수를 읽는다. 실수는 소수를 버린다. 수가 아니면 fallback이다.</summary>
    public long AsInt(long fallback = 0) => Kind == ModJsonKind.Integer ? _integer : Kind == ModJsonKind.Real ? (long)_real : fallback;
    /// <summary>실수를 읽는다. 수가 아니면 fallback이다.</summary>
    public double AsDouble(double fallback = 0) => Kind == ModJsonKind.Real ? _real : Kind == ModJsonKind.Integer ? _integer : fallback;
    /// <summary>참/거짓을 읽는다. 다른 종류면 fallback이다.</summary>
    public bool AsBool(bool fallback = false) => Kind == ModJsonKind.Bool ? _integer != 0 : fallback;
    /// <summary>배열 항목이다. 배열이 아니면 비어 있다.</summary>
    public IReadOnlyList<ModJson> Items => _items ?? NoItems;
    /// <summary>객체 멤버다. 키 사전순이며 객체가 아니면 비어 있다.</summary>
    public IReadOnlyDictionary<string, ModJson> Members => _members ?? NoMembers;
    /// <summary>객체 멤버를 읽는다. 없으면 null 값이다.</summary>
    /// <param name="key">찾을 키다.</param>
    public ModJson this[string key] => _members is not null && _members.TryGetValue(key, out ModJson? value) ? value : Missing;
    /// <summary>객체에 키가 있는지다.</summary>
    public bool Has(string key) => _members?.ContainsKey(key) ?? false;
    /// <summary>객체 멤버를 쓰고 자신을 돌려준다.</summary>
    /// <exception cref="InvalidOperationException">객체가 아니다.</exception>
    public ModJson Set(string key, ModJson value)
    {
        (_members ?? throw new InvalidOperationException("JSON 객체가 아닙니다."))[key] = value;
        return this;
    }
    /// <summary>배열 끝에 값을 더하고 자신을 돌려준다.</summary>
    /// <exception cref="InvalidOperationException">배열이 아니다.</exception>
    public ModJson Push(ModJson value)
    {
        (_items ?? throw new InvalidOperationException("JSON 배열이 아닙니다.")).Add(value);
        return this;
    }
    /// <summary>안쪽 배열과 객체까지 새로 만든 사본이다.</summary>
    public ModJson Clone()
    {
        if (_items is not null) return Array(_items.Select(item => item.Clone()));
        if (_members is null) return this;
        ModJson copy = Object();
        // 멤버마다 안쪽 값도 따로 복사한다.
        foreach ((string key, ModJson value) in _members) copy.Set(key, value.Clone());
        return copy;
    }

    /// <summary>공백 없는 JSON으로 쓴다. 비ASCII는 그대로 두고 제어 문자와 짝 없는 서로게이트만 이스케이프한다.</summary>
    public string Dump()
    {
        var output = new StringBuilder();
        Write(output);
        return output.ToString();
    }
    /// <summary>이 값과 안쪽 값을 차례로 쓴다.</summary>
    private void Write(StringBuilder output)
    {
        switch (Kind)
        {
            case ModJsonKind.Null: output.Append("null"); break;
            case ModJsonKind.Bool: output.Append(_integer != 0 ? "true" : "false"); break;
            case ModJsonKind.Integer: output.Append(_integer.ToString(CultureInfo.InvariantCulture)); break;
            case ModJsonKind.Real: output.Append(_real.ToString("R", CultureInfo.InvariantCulture).Replace('E', 'e')); break;
            case ModJsonKind.String: WriteString(output, _text!); break;
            case ModJsonKind.Array:
                output.Append('[');
                // 항목 순서를 그대로 쓴다.
                for (int index = 0; index < _items!.Count; index++)
                {
                    if (index != 0) output.Append(',');
                    _items[index].Write(output);
                }
                output.Append(']');
                break;
            default:
                output.Append('{');
                bool first = true;
                // 키 사전순으로 써 같은 값이면 같은 문자열이 되게 한다.
                foreach ((string key, ModJson value) in _members!)
                {
                    if (!first) output.Append(',');
                    first = false;
                    WriteString(output, key);
                    output.Append(':');
                    value.Write(output);
                }
                output.Append('}');
                break;
        }
    }
    /// <summary>문자열 하나를 따옴표와 이스케이프를 더해 쓴다.</summary>
    private static void WriteString(StringBuilder output, string text)
    {
        output.Append('"');
        // 코드 단위를 하나씩 보며 JSON에 그대로 둘 수 없는 것만 바꾼다.
        for (int index = 0; index < text.Length; index++)
        {
            char unit = text[index];
            switch (unit)
            {
                case '"': output.Append("\\\""); break;
                case '\\': output.Append("\\\\"); break;
                case '\n': output.Append("\\n"); break;
                case '\r': output.Append("\\r"); break;
                case '\t': output.Append("\\t"); break;
                case '\b': output.Append("\\b"); break;
                case '\f': output.Append("\\f"); break;
                default:
                    if (char.IsHighSurrogate(unit) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1])) output.Append(unit).Append(text[++index]);
                    else if (unit < 0x20 || char.IsSurrogate(unit)) ModText.AppendEscape(output, unit);
                    else output.Append(unit);
                    break;
            }
        }
        output.Append('"');
    }

    /// <summary>일반 JSON을 읽는다. 문법 오류·뒤따르는 글자·짝 없는 서로게이트 이스케이프가 있으면 null이다.</summary>
    /// <param name="text">JSON 원문이다.</param>
    public static ModJson? Parse(string text) => new Reader(text, false).Read();
    /// <summary>엔진의 JSON.stringify 출력을 읽는다. 짝 없는 서로게이트 이스케이프도 코드 단위 그대로 보존한다.</summary>
    /// <param name="text">엔진 출력이다.</param>
    public static ModJson? ParseScript(string text) => new Reader(text, true).Read();

    /// <summary>위치 하나로 앞에서부터 읽는 재귀 하강 파서다.</summary>
    /// <param name="text">읽을 원문이다.</param><param name="loneSurrogates">짝 없는 이스케이프를 받아들일지다.</param>
    private sealed class Reader(string text, bool loneSurrogates)
    {
        /// <summary>다음에 읽을 위치다.</summary>
        private int _at;
        /// <summary>값 하나와 뒤쪽 공백만 있는지 확인한다.</summary>
        public ModJson? Read()
        {
            ModJson? value = Value(0);
            Whitespace();
            return _at == text.Length ? value : null;
        }
        /// <summary>토큰 사이 공백을 건너뛴다.</summary>
        // 공백과 줄바꿈 글자를 지나 읽기 위치를 옮긴다.
        private void Whitespace() { while (_at < text.Length && text[_at] is ' ' or '\t' or '\n' or '\r') _at++; }
        /// <summary>공백 뒤의 기대 글자 하나를 소비한다.</summary>
        private bool Take(char expected)
        {
            Whitespace();
            if (_at >= text.Length || text[_at] != expected) return false;
            _at++;
            return true;
        }
        /// <summary>낱말 하나를 그대로 소비한다.</summary>
        private bool Literal(string word)
        {
            if (string.CompareOrdinal(text, _at, word, 0, word.Length) != 0) return false;
            _at += word.Length;
            return true;
        }
        /// <summary>네 자리 16진수를 읽는다. 실패하면 음수다.</summary>
        private int Hex4()
        {
            if (_at + 4 > text.Length) return -1;
            int value = 0;
            // 네 자리를 위에서부터 더한다.
            for (int count = 0; count < 4; count++)
            {
                char digit = text[_at++];
                if (!char.IsAsciiHexDigit(digit)) return -1;
                value = value << 4 | Convert.ToInt32(digit.ToString(), 16);
            }
            return value;
        }
        /// <summary>따옴표로 둘러싼 문자열을 읽는다. 실패하면 null이다.</summary>
        private string? String()
        {
            if (!Take('"')) return null;
            var output = new StringBuilder();
            // 닫는 따옴표까지 글자와 이스케이프를 하나씩 푼다.
            while (_at < text.Length)
            {
                char unit = text[_at++];
                if (unit == '"') return output.ToString();
                if (unit < 0x20) return null;
                if (unit != '\\') { output.Append(unit); continue; }
                if (_at >= text.Length) return null;
                char escape = text[_at++];
                switch (escape)
                {
                    case '"' or '\\' or '/': output.Append(escape); break;
                    case 'b': output.Append('\b'); break;
                    case 'f': output.Append('\f'); break;
                    case 'n': output.Append('\n'); break;
                    case 'r': output.Append('\r'); break;
                    case 't': output.Append('\t'); break;
                    case 'u':
                        int code = Hex4();
                        if (code < 0) return null;
                        if (!loneSurrogates && char.IsSurrogate((char)code))
                        {
                            // 일반 JSON은 짝이 맞는 이스케이프만 받는다.
                            if (!char.IsHighSurrogate((char)code) || !Literal("\\u")) return null;
                            int low = Hex4();
                            if (low < 0 || !char.IsLowSurrogate((char)low)) return null;
                            output.Append((char)code).Append((char)low);
                            break;
                        }
                        output.Append((char)code);
                        break;
                    default: return null;
                }
            }
            return null;
        }
        /// <summary>수를 읽는다. 정수 표기면 정수, 아니면 유한한 실수다.</summary>
        private ModJson? Number()
        {
            int begin = _at;
            bool real = false;
            if (_at < text.Length && text[_at] == '-') _at++;
            // 숫자와 소수점/지수 글자를 모은다.
            for (; _at < text.Length; _at++)
            {
                char digit = text[_at];
                if (char.IsAsciiDigit(digit)) continue;
                if (digit is not ('.' or 'e' or 'E' or '+' or '-')) break;
                real = true;
            }
            ReadOnlySpan<char> token = text.AsSpan(begin, _at - begin);
            if (!real && long.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long integer)) return integer;
            return double.TryParse(token, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value) ? value : null;
        }
        /// <summary>값 하나를 읽는다.</summary>
        /// <param name="depth">현재 중첩 깊이다.</param>
        private ModJson? Value(int depth)
        {
            if (depth > MaxDepth) return null;
            Whitespace();
            if (_at >= text.Length) return null;
            switch (text[_at])
            {
                case '{':
                    _at++;
                    ModJson members = Object();
                    if (Take('}')) return members;
                    // 키와 값의 쌍을 쉼표로 이어 읽는다.
                    while (true)
                    {
                        string? key = String();
                        if (key is null || !Take(':') || Value(depth + 1) is not { } value) return null;
                        members.Set(key, value);
                        if (Take(',')) continue;
                        return Take('}') ? members : null;
                    }
                case '[':
                    _at++;
                    ModJson items = Array();
                    if (Take(']')) return items;
                    // 항목을 쉼표로 이어 읽는다.
                    while (true)
                    {
                        if (Value(depth + 1) is not { } value) return null;
                        items.Push(value);
                        if (Take(',')) continue;
                        return Take(']') ? items : null;
                    }
                case '"': return String() is { } content ? (ModJson)content : null;
                case 't': return Literal("true") ? (ModJson)true : null;
                case 'f': return Literal("false") ? (ModJson)false : null;
                case 'n': return Literal("null") ? new ModJson() : null;
                default: return Number();
            }
        }
    }
}
