using System.Text;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 시나리오의 원문 바이트와 수정하지 않은 대본을 보존하는 편집 문서다. 근거: cpppj client/ScenarioDocument.cpp.
namespace Netstorm.Client.Host;

/// <summary>대본 전체를 다시 쓰지 않고 Config가 읽는 첫 키의 값 구간이나 지정 섹션 본문만 바꾼다. 파일은 읽고 쓰지 않는다.</summary>
/// <remarks>2026-12-19 2.323에서 9차 요구(편집 화면의 시나리오 수정)용으로 추가했다.</remarks>
public sealed class ScenarioDocument
{
    /// <summary>UTF-8 BOM이다. 새 파일과 수정한 파일은 BOM이 붙은 UTF-8로 저장한다.</summary>
    private static readonly byte[] Bom = [0xef, 0xbb, 0xbf];

    /// <summary>바꾸지 않았을 때 그대로 돌려줄 입력 바이트다.</summary>
    private readonly byte[] _originalBytes;

    /// <summary>변경 여부를 비교할 최초 본문이다.</summary>
    private readonly string _originalText;

    /// <summary>수정을 반영한 현재 본문이다.</summary>
    private string _text;

    /// <summary>입력 바이트와 해석한 본문을 함께 보관한다.</summary>
    private ScenarioDocument(byte[] bytes, string text)
    {
        _originalBytes = bytes;
        _originalText = text;
        _text = text;
    }

    /// <summary>현재 본문이다.</summary>
    public string Text => _text;

    /// <summary>최초 본문과 다른지다.</summary>
    public bool Changed => !string.Equals(_text, _originalText, StringComparison.Ordinal);

    /// <summary>원본 CP1252·UTF-8 BOM·XOR Config 바이트를 읽는다.</summary>
    /// <param name="bytes">파일 내용이다.</param>
    /// <returns>편집 문서다.</returns>
    /// <exception cref="InvalidDataException">NUL이 있거나 암호 서명이 손상됐으면 던진다.</exception>
    public static ScenarioDocument FromBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        byte[] plain = (byte[])bytes.Clone();
        bool encoded = plain.Length >= 3 && plain[0] == 0 && plain[2] == 0;
        ReadOnlySpan<byte> signature = "mQdsT"u8;
        if (encoded)
        {
            XorCipher.Apply(plain);
            if (!plain.AsSpan().StartsWith(signature)) throw new InvalidDataException("시나리오 암호 Config 서명이 손상되었습니다");
        }

        if (Array.IndexOf(plain, (byte)0) >= 0) throw new InvalidDataException("시나리오 문서에 NUL 바이트가 있습니다");
        int skip = plain.AsSpan().StartsWith(signature) ? signature.Length : 0;
        ReadOnlySpan<byte> body = plain.AsSpan(skip);
        // BOM이 없는 원본은 CP1252다. UTF-8을 추측해 원문 바이트의 뜻을 바꾸지 않는다.
        // BOM이 있는데 UTF-8이 아니면 다른 글자로 바꾸지 않고 거부한다(2026-12-31 2.517, cpppj와 같다).
        string text;
        try { text = (skip != 0 ? "mQdsT" : "") + (body.StartsWith(Bom) ? new UTF8Encoding(false, true).GetString(body[3..]) : OriginalText.DecodeWindows1252(body)); }
        catch (DecoderFallbackException error) { throw new InvalidDataException("시나리오의 UTF-8이 손상되었습니다", error); }

        return new ScenarioDocument((byte[])bytes.Clone(), text);
    }

    /// <summary>글자로 된 대본을 문서로 만든다.</summary>
    /// <param name="text">대본 전체다.</param>
    /// <returns>바꾸지 않은 상태의 문서다.</returns>
    /// <remarks>nsmap에서 푼 대본을 편집 모델에 넘기려고 2026-12-31 2.517에서 추가했다.</remarks>
    public static ScenarioDocument FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return FromBytes([.. Bom, .. Encoding.UTF8.GetBytes(text)]);
    }

    /// <summary>새 사용자 맵의 최소 Tutorial 대본을 만든다. 시작 SP 5000과 기술 all만 명시하고 사제·AI·승패 조건은 만들지 않는다.</summary>
    /// <param name="map">맵 이름이다.</param>
    /// <returns>새 문서다.</returns>
    public static ScenarioDocument CreateDefault(string map) => FromBytes(EditorScenarioFiles.CreateDefaultEnglish(map));

    /// <summary>Config와 같은 첫 일치 키의 따옴표를 벗긴 원문 값이다. 치환하지 않는다.</summary>
    /// <param name="key">설정 키다.</param>
    /// <returns>키가 없으면 null이다.</returns>
    public string? Raw(string key) => Netstorm.Core.Original.ConfigText.GetRawFrom(_text, key);

    /// <summary>글자를 Config 문법에서 보호해 첫 값 구간만 바꾼다. 없는 키는 Header 끝에 넣는다.</summary>
    /// <param name="key">설정 키다.</param>
    /// <param name="value">넣을 글자다. 줄바꿈은 넣을 수 없다.</param>
    /// <returns>본문이 바뀌었으면 참이다.</returns>
    public bool SetLiteral(string key, string value)
    {
        CheckKey(key);
        ArgumentNullException.ThrowIfNull(value);
        string escaped = EscapeLiteral(value);
        int? found = Netstorm.Core.Original.ConfigText.FindKeyIn(_text, key);
        if (found is int at)
        {
            int first = _text.IndexOf('=', at);
            // Config처럼 연속한 '='와 값 앞 공백은 남긴다.
            while (first < _text.Length && (_text[first] == '=' || Blank(_text[first]))) first++;
            int end = first;
            bool quoted = false;
            char previous = '\0';
            // 따옴표·직전 백틱·주석 판정으로 값의 끝을 찾는다.
            for (; end < _text.Length; end++)
            {
                char current = _text[end];
                if (current is '\r' or '\n' || (!quoted && current == '/' && end + 1 < _text.Length && _text[end + 1] == '/')) break;
                if (current == '"' && previous != '`') quoted = !quoted;
                previous = current;
            }

            if (quoted) throw new InvalidDataException("수정할 시나리오 필드의 따옴표가 닫히지 않았습니다");
            // 주석 앞의 공백은 바꾸는 범위에서 뺀다.
            while (end > first && Blank(_text[end - 1])) end--;
            if ((Raw(key) ?? "").TrimEnd(' ', '\t') == escaped) return false;
            _text = string.Concat(_text.AsSpan(0, first), Quote(escaped), _text.AsSpan(end));
            return true;
        }

        int insertion = InsertionPoint(_text);
        string newline = Newline(_text);
        string prefix = insertion > 0 && _text[insertion - 1] != '\n' ? newline : "";
        _text = _text.Insert(insertion, prefix + key + "=" + Quote(escaped) + newline);
        return true;
    }

    /// <summary>원문 Config와 같은 첫 섹션 본문이다.</summary>
    /// <param name="name">섹션 이름이다.</param>
    /// <returns>섹션이 없으면 null이다.</returns>
    public string? Section(string name)
    {
        using var config = new Config(new ConfigRegistry(), "scenario");
        config.Assign(_text);
        return config.Section(name);
    }

    /// <summary>지정한 섹션 본문만 바꾼다. 없으면 [END] 앞에 만든다.</summary>
    /// <param name="name">섹션 이름이다.</param>
    /// <param name="body">새 본문이다. '['로 시작하는 줄은 넣을 수 없다.</param>
    /// <returns>본문이 바뀌었으면 참이다.</returns>
    public bool SetSection(string name, string body)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(body);
        if (name.AsSpan().IndexOfAny("[]\r\n") >= 0) throw new ArgumentException("시나리오 섹션 이름 범위", nameof(name));
        // 사용자가 본문에 새 섹션 줄을 넣지 못하게 한다.
        for (int at = 0; at < body.Length; at++)
            if (body[at] == '[' && (at == 0 || body[at - 1] is '\n' or '\r'))
                throw new ArgumentException("브리핑 본문에 새 섹션 행을 넣을 수 없습니다", nameof(body));
        string header = "[" + name + "]";
        string newline = Newline(_text);
        string replacement = body.Length != 0 && body[^1] != '\n' ? body + newline : body;
        if (Config.FindSection(_text, 0, header) is int start)
        {
            int end = start;
            // 다음 줄 첫 '['까지가 이 섹션 본문이다.
            while (end < _text.Length && !(_text[end] == '[' && end > 0 && _text[end - 1] is '\n' or '\r')) end++;
            if (_text[start..end] == replacement) return false;
            _text = string.Concat(_text.AsSpan(0, start), replacement, _text.AsSpan(end));
            return true;
        }

        int insertion = _text.Length;
        int mark = _text.IndexOf("[end]", StringComparison.OrdinalIgnoreCase);
        // 줄 첫머리의 [END]를 찾아 그 앞에 넣는다.
        while (mark >= 0)
        {
            if (mark == 0 || _text[mark - 1] is '\n' or '\r') { insertion = mark; break; }
            mark = _text.IndexOf("[end]", mark + 1, StringComparison.OrdinalIgnoreCase);
        }

        string prefix = insertion > 0 && _text[insertion - 1] != '\n' ? newline : "";
        _text = _text.Insert(insertion, prefix + header + newline + replacement);
        return true;
    }

    /// <summary>저장할 바이트다. 바꾸지 않았으면 입력 그대로고 바꿨으면 BOM이 붙은 UTF-8이다.</summary>
    /// <returns>파일 내용이다.</returns>
    public byte[] Serialize() => Changed ? [.. Bom, .. Encoding.UTF8.GetBytes(_text)] : (byte[])_originalBytes.Clone();

    /// <summary>Config가 키·값 주위에서 건너뛰는 공백이다.</summary>
    private static bool Blank(char value) => value is ' ' or '\t';

    /// <summary>영문자·숫자·밑줄만 키로 받는다. 줄이나 섹션을 넣는 입력을 거부한다.</summary>
    private static void CheckKey(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        // 한 글자씩 허용 범위를 확인한다.
        foreach (char value in key)
            if (!char.IsAsciiLetterOrDigit(value) && value != '_')
                throw new ArgumentException("시나리오 설정 키에 지원하지 않는 문자가 있습니다", nameof(key));
    }

    /// <summary>백틱·따옴표·여는 중괄호를 원문 escape로 보호한다.</summary>
    private static string EscapeLiteral(string value)
    {
        var result = new StringBuilder(value.Length);
        // 줄바꿈은 거부하고 보호할 글자 앞에 백틱을 붙인다.
        foreach (char current in value)
        {
            if (current is '\r' or '\n' or '\0') throw new ArgumentException("시나리오 필드에는 줄바꿈을 넣을 수 없습니다", nameof(value));
            if (current is '`' or '"' or '{') result.Append('`');
            result.Append(current);
        }

        return result.ToString();
    }

    /// <summary>끝의 백틱은 닫는 따옴표 밖에 둔다.</summary>
    private static string Quote(string value)
    {
        int end = value.Length;
        // 마지막 따옴표 앞에서 escape로 읽힐 백틱을 밖으로 옮긴다.
        while (end > 0 && value[end - 1] == '`') end--;
        return "\"" + value[..end] + "\"" + value[end..];
    }

    /// <summary>문서의 첫 줄바꿈 방식을 새 줄에 쓴다.</summary>
    private static string Newline(string text)
    {
        int lf = text.IndexOf('\n');
        return lf > 0 && text[lf - 1] == '\r' ? "\r\n" : "\n";
    }

    /// <summary>새 키를 넣을 Header 끝 또는 첫 섹션 앞이다.</summary>
    private static int InsertionPoint(string text)
    {
        int line = 0;
        bool header = false;
        // 줄 단위로 섹션 머리를 찾는다.
        while (true)
        {
            int start = line;
            // 줄 앞의 공백을 건너뛰고 구역 머리글 '['인지 확인할 시작 위치를 찾는다.
            while (start < text.Length && Blank(text[start])) start++;
            int end = text.IndexOf('\n', start);
            if (end < 0) end = text.Length;
            string section = text[start..end].TrimEnd('\r', ' ', '\t');
            if (section.Length != 0 && section[0] == '[')
            {
                if (header || !section.Equals("[header]", StringComparison.OrdinalIgnoreCase)) return line;
                header = true;
            }

            if (end == text.Length) return text.Length;
            line = end + 1;
        }
    }
}
