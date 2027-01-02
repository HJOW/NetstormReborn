using System.Text;
using Netstorm.Core.Original;

// nsmap 문서의 설정·언어·메시지·버튼을 고치는 편집 모델이다. 화면과 파일을 다루지 않는다. 근거: cpppj client/NsmapEdit.cpp.
namespace Netstorm.Client.Host;

/// <summary>입력한 글자가 게임의 버퍼나 입력 창보다 길 때 던진다. 화면은 다른 거부와 구별해 "너무 깁니다"를 보인다.</summary>
/// <param name="message">기록에 남길 설명이다.</param>
/// <remarks>2026-12-31 2.519에서 추가했다.</remarks>
public sealed class ScenarioTooLongException(string message) : ArgumentException(message);

/// <summary>메시지 안의 한 줄이다. 본문 덩어리나 명령 하나를 나타낸다.</summary>
/// <param name="Command">비어 있으면 본문, 아니면 Button·Menu·Timeout 같은 명령 이름이다.</param>
/// <param name="Id">문구 ID다. 시간처럼 번역할 문구가 없는 명령은 비어 있다.</param>
/// <param name="Argument">문구 뒤의 인자다. "MissionAbort,1"처럼 앞의 쉼표를 뺀다.</param>
/// <param name="First">이 줄을 이루는 첫 대본 조각의 번호다.</param>
/// <param name="Last">마지막 조각의 다음 번호다.</param>
public sealed record NsmapMessageItem(string Command, string Id, string Argument, int First, int Last);

/// <summary>조건 하나에 딸린 메시지다.</summary>
/// <param name="Sections">[Succeeded][BadTeamDead]의 이름들이다. 원래 대소문자를 지킨다.</param>
/// <param name="Key">비교용 소문자 이름이다.</param>
/// <param name="Items">나온 순서의 본문과 명령이다.</param>
/// <param name="First">구역 머리의 조각 번호다.</param>
/// <param name="Last">다음 구역 앞의 조각 번호다.</param>
public sealed record NsmapMessage(IReadOnlyList<string> Sections, string Key, IReadOnlyList<NsmapMessageItem> Items, int First, int Last);

/// <summary>문서 하나를 고친다. 잘못된 입력은 <see cref="ArgumentException"/>으로 거부하고 문서를 바꾸지 않는다.</summary>
/// <remarks>대본을 조각으로 나눠 고친 곳만 바꾸고 나머지 글자는 그대로 둔다. 2026-12-31 2.519에서 추가했다.</remarks>
public sealed class NsmapEdit
{
    /// <summary>ScenarioDocument가 따옴표와 위치를 정한 뒤 문구 표시로 바꿀 임시 값이다.</summary>
    private const string Placeholder = "NsmapTextPlaceholder";

    /// <summary>마지막으로 저장한 내용의 바이트다. 바뀌었는지 볼 때 쓴다.</summary>
    private byte[] _accepted;

    /// <summary>문서를 복사해 소유한다.</summary>
    /// <param name="document">고칠 문서다. 이 객체는 바꾸지 않는다.</param>
    public NsmapEdit(NsmapDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Document = document.Clone();
        _accepted = Document.Encode();
    }

    /// <summary>지금까지 고친 문서다. 받은 쪽은 고치지 않아야 한다.</summary>
    public NsmapDocument Document { get; private set; }

    /// <summary>처음 문서나 마지막 <see cref="Accept"/> 뒤와 다른지다.</summary>
    public bool Changed => !Document.Encode().AsSpan().SequenceEqual(_accepted);

    /// <summary>저장이 끝난 상태를 새 기준으로 삼는다.</summary>
    public void Accept() => _accepted = Document.Encode();

    /// <summary>문구 표시를 만든다.</summary>
    private static string Mark(string id) => "{t:" + id + "}";

    /// <summary>범위 안의 조각을 순서대로 이어 대본으로 만든다.</summary>
    private static string Join(List<NsmapToken> tokens, int first, int last) => string.Concat(tokens.Skip(first).Take(last - first).Select(token => token.Text));

    /// <summary>언어의 문구 표다. 없으면 만든다.</summary>
    private static Dictionary<string, string> Table(NsmapDocument document, string language)
    {
        if (!document.Texts.TryGetValue(language, out var table)) document.Texts[language] = table = new(StringComparer.Ordinal);
        return table;
    }

    /// <summary>글자에 NUL이나 짝이 없는 대리 문자가 있으면 거부한다.</summary>
    private static void CheckText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Contains('\0', StringComparison.Ordinal) || text.EnumerateRunes().Any(rune => rune == Rune.ReplacementChar) && !text.Contains('\ufffd', StringComparison.Ordinal)) throw new ArgumentException("문구에 쓸 수 없는 문자가 있습니다", nameof(text));
    }

    /// <summary>명령 이름이나 인자로 쓸 수 있는 글자인지 확인한다. 원본 해석기는 빈칸과 '$'에서 인자를 끊는다.</summary>
    private static void CheckArgument(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length == 0 || value.AsSpan().IndexOfAny(" \t\r\n$,{}") >= 0) throw new ArgumentException("버튼 동작의 인자에 쓸 수 없는 문자가 있습니다", nameof(value));
    }

    /// <summary>새로 입력하는 버튼 문구는 원본 버퍼 80바이트 안에 들어야 한다.</summary>
    private static void CheckLabel(string value) { if (NsmapDocument.DisplayBytes(value) >= NsmapDocument.LabelBytes) throw new ScenarioTooLongException("버튼 문구가 너무 깁니다"); }

    /// <summary>고친 문구에 오류가 없을 때만 문서를 바꾸고, 자리가 없어진 문구를 모든 언어에서 지운다. 원래 있던 다른 문제로는 막지 않는다.</summary>
    /// <param name="next">바꿀 문서다.</param>
    /// <param name="touched">이번에 고친 문구 ID다.</param>
    private void Commit(NsmapDocument next, params string[] touched)
    {
        var used = NsmapDocument.Marks(next.Scenario).ToHashSet(StringComparer.Ordinal);
        // 이번 편집으로 자리가 없어진 문구다.
        foreach (string id in NsmapDocument.Marks(Document.Scenario).Where(id => !used.Contains(id)))
            foreach (var table in next.Texts.Values) table.Remove(id); // 언어마다 지운다.
        if (next.Inspect().Find(issue => issue.Error && touched.Contains(issue.Where)) is { } issue) throw new ArgumentException("문구를 쓸 수 없습니다: " + issue.Code);
        Document = next;
    }

    /// <summary>prefix 뒤에 1부터 번호를 붙여 어느 언어에서도 쓰지 않은 ID를 만든다. 지운 문구의 번호는 다시 쓸 수 있다.</summary>
    private string NewId(string prefix)
    {
        var marks = NsmapDocument.Marks(Document.Scenario).ToHashSet(StringComparer.Ordinal);
        // 비어 있는 번호까지 센다.
        for (int number = 1; ; number++)
        {
            string id = prefix + number;
            if (!marks.Contains(id) && !Document.Texts.Values.Any(table => table.ContainsKey(id))) return id;
        }
    }

    /// <summary>새 문구를 기본 언어에 넣고, 다른 언어로 편집 중이면 그 언어에도 같은 글자로 넣는다.</summary>
    private static void AddText(NsmapDocument document, string id, string language, string value)
    {
        CheckText(value);
        string text = NsmapDocument.NormalizeNewlines(value);
        Table(document, document.DefaultLanguage)[id] = text;
        Table(document, language)[id] = text;
    }

    /// <summary>설정 하나를 사용자가 입력한 글자로 바꾼다. 제목과 AI 이름은 그 언어의 문구로, 나머지는 공통 대본의 값으로 저장한다.</summary>
    /// <param name="key">설정 키다.</param>
    /// <param name="value">입력한 글자다.</param>
    /// <param name="language">편집하는 언어다.</param>
    public void SetSetting(string key, string value, string language)
    {
        ArgumentNullException.ThrowIfNull(key);
        CheckText(value);
        NsmapDocument next = Document.Clone();
        ScenarioDocument script = ScenarioDocument.FromText(next.Scenario);
        string lower = key.ToLowerInvariant();
        bool name = lower == "title" || (lower.StartsWith("ai", StringComparison.Ordinal) && lower.EndsWith("name", StringComparison.Ordinal));
        if (!name || value.Length == 0)
        {
            script.SetLiteral(key, value);
            next.Scenario = script.Text;
            Commit(next);
            return;
        }

        if (value.AsSpan().IndexOfAny('\r', '\n') >= 0) throw new ArgumentException("이름에는 줄바꿈을 넣을 수 없습니다", nameof(value));
        if (value[^1] == '`') throw new ArgumentException("이름은 ` 문자로 끝날 수 없습니다", nameof(value));
        // 대본의 특수문자 세 개를 보호해 입력한 글자 그대로 나오게 한다.
        string text = string.Concat(value.Select(letter => letter is '`' or '"' or '{' ? "`" + letter : letter.ToString())), raw = script.Raw(key) ?? "";
        List<string> marks = NsmapDocument.Marks(raw);
        bool single = marks.Count == 1 && raw == Mark(marks[0]);
        string start = lower == "title" ? "title" : lower[..^4] + ".name";
        string id = single ? marks[0] : NsmapDocument.Marks(next.Scenario).Contains(start) || Table(next, next.DefaultLanguage).ContainsKey(start) ? NewId(start + "-") : start;
        script.SetLiteral(key, Placeholder);
        next.Scenario = script.Text.Replace(Placeholder, Mark(id), StringComparison.Ordinal); // 원래 따옴표가 없던 값도 따옴표로 감싸 //가 든 이름이 잘리지 않게 한다.
        if (single) Table(next, language)[id] = text;
        else AddText(next, id, language, text);
        Commit(next, id);
    }

    /// <summary>대본에 있으나 그 언어로 번역하지 않은 문구 수다. 같은 문구가 여러 곳에 있어도 한 번만 센다.</summary>
    /// <param name="language">볼 언어다.</param>
    /// <returns>빠진 문구 수다.</returns>
    public int Missing(string language) => NsmapDocument.Marks(Document.Scenario).Distinct().Count(id => Own(id, language) is null);

    /// <summary>기본 언어를 바꾼다. 빠진 번역은 지금 기본 언어의 문구로 채우고 이미 번역한 문구는 바꾸지 않는다.</summary>
    /// <param name="language">여섯 언어 가운데 하나다.</param>
    public void SetDefaultLanguage(string language)
    {
        if (!NsmapDocument.KnownLanguages.Contains(language)) throw new ArgumentException("기본 언어로 쓸 수 없는 언어입니다", nameof(language));
        NsmapDocument next = Document.Clone();
        var table = Table(next, language);
        foreach (var (id, text) in Document.Texts[Document.DefaultLanguage]) table.TryAdd(id, text); // 없는 문구만 가져온다.
        next.DefaultLanguage = language;
        Commit(next);
    }

    /// <summary>한 언어의 번역을 모두 지운다. 기본 언어는 거부한다.</summary>
    /// <param name="language">지울 언어다.</param>
    public void RemoveLanguage(string language)
    {
        if (language == Document.DefaultLanguage) throw new ArgumentException("기본 언어는 지울 수 없습니다", nameof(language));
        NsmapDocument next = Document.Clone();
        next.Texts.Remove(language);
        Document = next;
    }

    /// <summary>그 언어에 직접 적힌 문구다.</summary>
    /// <param name="id">문구 ID다.</param>
    /// <param name="language">볼 언어다.</param>
    /// <returns>없으면 null이다.</returns>
    public string? Own(string id, string language) => Document.Texts.GetValueOrDefault(language)?.GetValueOrDefault(id);

    /// <summary>화면에 나올 문구다. 번역이 없으면 기본 언어, 그것도 없으면 ID다.</summary>
    /// <param name="id">문구 ID다.</param>
    /// <param name="language">볼 언어다.</param>
    /// <returns>문구다.</returns>
    public string Text(string id, string language) => Own(id, language) ?? Own(id, Document.DefaultLanguage) ?? id;

    /// <summary>문구를 바꾼다. 빈 값은 번역을 지우며 기본 언어에서는 거부한다.</summary>
    /// <param name="id">문구 ID다.</param>
    /// <param name="language">편집하는 언어다.</param>
    /// <param name="value">입력한 글자다.</param>
    public void SetText(string id, string language, string value)
    {
        if (!NsmapDocument.ValidId(id)) throw new ArgumentException("문구 ID가 잘못되었습니다", nameof(id));
        CheckText(value);
        NsmapDocument next = Document.Clone();
        var table = Table(next, language);
        if (value.Length == 0)
        {
            if (language == next.DefaultLanguage) throw new ArgumentException("기본 언어의 문구는 비울 수 없습니다", nameof(value));
            table.Remove(id);
            Commit(next);
            return;
        }

        string text = NsmapDocument.NormalizeNewlines(value);
        if (text.Contains("{t:", StringComparison.Ordinal)) throw new ArgumentException("문구에 {t: 를 넣을 수 없습니다", nameof(value));
        if (NsmapDocument.Tokenize(next.Scenario).Any(token => token.Kind == NsmapPiece.Label && NsmapDocument.Marks(token.Text).Contains(id))) CheckLabel(text); // 버튼 자리에 쓰는 문구만 길이를 본다.
        table[id] = text;
        Commit(next, id);
    }

    /// <summary>[END]와 설정을 뺀 모든 메시지다.</summary>
    /// <returns>대본에 나온 순서의 메시지다.</returns>
    public List<NsmapMessage> Messages()
    {
        List<NsmapToken> tokens = NsmapDocument.Tokenize(Document.Scenario);
        var result = new List<NsmapMessage>();
        // 구역 머리마다 다음 구역 앞까지를 한 메시지로 묶는다.
        for (int index = 0; index < tokens.Count; index++)
        {
            if (tokens[index].Kind != NsmapPiece.Section) continue;
            string key = NsmapDocument.SectionKey(tokens[index].Sections);
            if (NotMessage(key)) continue;
            int last = tokens.FindIndex(index + 1, token => token.Kind == NsmapPiece.Section);
            if (last < 0) last = tokens.Count;
            var items = new List<NsmapMessageItem>();
            // 본문과 명령을 줄 단위로 묶는다.
            for (int at = index + 1; at < last; at++)
            {
                NsmapToken token = tokens[at];
                if (token.Kind == NsmapPiece.Body) items.Add(new("", Only(token.Text), "", at, at + 1));
                else if (token.Kind == NsmapPiece.Command) items.Add(new(token.Name, "", "", at, at + 1));
                else if (token.Kind == NsmapPiece.Label) items[^1] = items[^1] with { Id = Only(token.Text), Last = at + 1 };
                else if (token.Kind == NsmapPiece.Tail) items[^1] = items[^1] with { Argument = token.Text.TrimStart(' ', '\t', ',').TrimEnd(' ', '\t'), Last = at + 1 }; // 앞의 쉼표와 뒤의 공백은 보이지 않게 한다.
            }

            result.Add(new(tokens[index].Sections, key, items, index, last));
        }

        return result;

        // 조각 전체가 문구 하나일 때만 고칠 수 있다.
        static string Only(string text) => NsmapDocument.Marks(text) is [var id] && text == Mark(id) ? id : "";
    }

    /// <summary>메시지가 아닌 구역의 비교용 이름인지다.</summary>
    private static bool NotMessage(string key) => key is "[header]" or "[options]" or "[end]";

    /// <summary>본문과 버튼 하나가 있는 메시지를 [END] 앞에 더한다. 같은 조건이 있으면 거부한다.</summary>
    /// <param name="sections">조건 이름들이다.</param>
    /// <param name="language">편집하는 언어다.</param>
    /// <param name="body">본문이다.</param>
    /// <param name="label">버튼 문구다.</param>
    /// <param name="command">버튼 동작의 명령이다.</param>
    /// <param name="argument">명령 인자다.</param>
    /// <returns>만든 메시지의 번호다.</returns>
    public int AddMessage(IReadOnlyList<string> sections, string language, string body, string label, string command, string argument)
    {
        ArgumentNullException.ThrowIfNull(sections);
        if (sections.Count == 0) throw new ArgumentException("메시지 조건이 비었습니다", nameof(sections));
        // 원본 구역 이름은 1252 글자만 읽는다.
        foreach (string name in sections)
            if (name.Length is 0 or > 60 || name.AsSpan().IndexOfAny("[]{}\r\n$") >= 0 || NsmapDocument.DisplayBytes(name) != name.Length) throw new ArgumentException("메시지 이름에 쓸 수 없는 문자가 있습니다", nameof(sections));
        string key = NsmapDocument.SectionKey(sections);
        if (NotMessage(key)) throw new ArgumentException("설정 구역 이름은 쓸 수 없습니다", nameof(sections));
        if (Messages().Any(message => message.Key == key)) throw new ArgumentException("같은 조건의 메시지가 이미 있습니다", nameof(sections)); // 원본은 같은 이름 가운데 첫 구역만 쓴다.
        CheckArgument(command);
        CheckArgument(argument);
        CheckLabel(label);
        string slug = NsmapDocument.SectionSlug(sections), text = NewId(slug + ".body"), button = NewId(slug + ".button");
        List<NsmapToken> tokens = NsmapDocument.Tokenize(Document.Scenario);
        int at = tokens.FindIndex(token => token.Kind == NsmapPiece.Section && NsmapDocument.SectionKey(token.Sections) == "[end]"); // [END] 뒤는 원본이 읽지 않는 자리로 쓴다.
        if (at < 0) at = tokens.Count;
        NsmapDocument next = Document.Clone();
        string before = Join(tokens, 0, at);
        if (before.Length != 0 && !before.EndsWith('\n')) before += "\n";
        next.Scenario = before + string.Concat(sections.Select(name => "[" + name + "]")) + "\n" + Mark(text) + "\n$Button=" + Mark(button) + "," + command + "," + argument + "\n\n" + Join(tokens, at, tokens.Count);
        AddText(next, text, language, body);
        AddText(next, button, language, label);
        Commit(next, text, button);
        return Messages().FindIndex(message => message.Key == key);
    }

    /// <summary>메시지와 모든 언어의 문구를 지운다. 첫 브리핑 [A.]는 거부한다.</summary>
    /// <param name="message">메시지 번호다.</param>
    public void RemoveMessage(int message)
    {
        NsmapMessage target = Messages()[message];
        if (target.Key == "[a.]") throw new ArgumentException("첫 브리핑은 지울 수 없습니다", nameof(message));
        Replace(target.First, target.Last, "");
    }

    /// <summary>조각 범위를 글자로 바꾼다.</summary>
    private void Replace(int first, int last, string text)
    {
        List<NsmapToken> tokens = NsmapDocument.Tokenize(Document.Scenario);
        NsmapDocument next = Document.Clone();
        next.Scenario = Join(tokens, 0, first) + text + Join(tokens, last, tokens.Count);
        Commit(next);
    }

    /// <summary>본문이 없는 메시지의 구역 머리 바로 다음 줄에 본문을 더한다.</summary>
    /// <param name="message">메시지 번호다.</param>
    /// <param name="language">편집하는 언어다.</param>
    /// <param name="text">본문이다.</param>
    public void AddBody(int message, string language, string text)
    {
        NsmapMessage target = Messages()[message];
        if (target.Items.Any(item => item.Command.Length == 0)) throw new ArgumentException("본문이 이미 있습니다", nameof(message));
        List<NsmapToken> tokens = NsmapDocument.Tokenize(Document.Scenario);
        string id = NewId(NsmapDocument.SectionSlug(target.Sections) + ".body"), head = Join(tokens, 0, target.First + 1);
        if (!head.EndsWith('\n')) head += "\n";
        NsmapDocument next = Document.Clone();
        next.Scenario = head + Mark(id) + "\n" + Join(tokens, target.First + 1, tokens.Count);
        AddText(next, id, language, text);
        Commit(next, id);
    }

    /// <summary>메시지의 마지막 내용 다음 줄에 버튼을 더하고, 뒤의 빈 줄은 그대로 둔다.</summary>
    /// <param name="message">메시지 번호다.</param>
    /// <param name="language">편집하는 언어다.</param>
    /// <param name="label">버튼 문구다.</param>
    /// <param name="command">버튼 동작의 명령이다.</param>
    /// <param name="argument">명령 인자다.</param>
    public void AddButton(int message, string language, string label, string command, string argument)
    {
        CheckArgument(command);
        CheckArgument(argument);
        CheckLabel(label);
        NsmapMessage target = Messages()[message];
        List<NsmapToken> tokens = NsmapDocument.Tokenize(Document.Scenario);
        string id = NewId(NsmapDocument.SectionSlug(target.Sections) + ".button"), content = Join(tokens, target.First, target.Last), kept = content.TrimEnd(' ', '\t', '\n'), rest = content[kept.Length..];
        NsmapDocument next = Document.Clone();
        next.Scenario = Join(tokens, 0, target.First) + kept + "\n$Button=" + Mark(id) + "," + command + "," + argument + (rest.Length == 0 ? "\n" : rest) + Join(tokens, target.Last, tokens.Count);
        AddText(next, id, language, label);
        Commit(next, id);
    }

    /// <summary>본문이나 명령 한 줄과 그 문구를 지운다. 줄이 비게 되면 그 줄바꿈도 함께 지운다.</summary>
    /// <param name="message">메시지 번호다.</param>
    /// <param name="item">줄 번호다.</param>
    public void RemoveItem(int message, int item)
    {
        NsmapMessageItem target = Messages()[message].Items[item];
        List<NsmapToken> tokens = NsmapDocument.Tokenize(Document.Scenario);
        string before = Join(tokens, 0, target.First).TrimEnd(' ', '\t');
        bool alone = (before.Length == 0 || before[^1] == '\n') && target.Last < tokens.Count && tokens[target.Last].Text.StartsWith('\n'); // 앞이 줄의 시작이고 뒤가 바로 줄 끝일 때만이다.
        Replace(target.First, target.Last + (alone ? 1 : 0), alone ? tokens[target.Last].Text[1..] : "");
    }
}
