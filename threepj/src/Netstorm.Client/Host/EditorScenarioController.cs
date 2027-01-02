using System.Globalization;
using System.Text.RegularExpressions;
using Netstorm.Core.Original;

// 시나리오 편집 화면의 페이지와 입력을 nsmap 편집 모델과 맵 저장소에 연결한다. 화면 부품은 다루지 않는다.
// 근거: cpppj client/EditorScenarioController.cpp.
namespace Netstorm.Client.Host;

/// <summary>패널 한 행이다.</summary>
/// <param name="Label">표시 글자다.</param>
/// <param name="Command">누르면 넣는 명령이며 0이면 안내 줄이다.</param>
/// <param name="Parameter">명령 인자다.</param>
/// <param name="Enabled">누를 수 있는지다.</param>
public sealed record EditorScenarioRow(string Label, uint Command = 0, uint Parameter = 0, bool Enabled = true);

/// <summary>한 필드의 입력창 요청이다.</summary>
/// <param name="Title">창 제목이다.</param>
/// <param name="Initial">처음 넣을 원문 값이다.</param>
/// <param name="Maximum">NUL을 포함한 바이트 상한이다.</param>
/// <param name="Multiline">여러 줄인지다.</param>
public sealed record EditorScenarioEditRequest(string Title, string Initial, int Maximum, bool Multiline);

/// <summary>저장소에 열어 둔 맵의 문서를 복사해 고치고, 저장 전까지 보류 변경을 모은다.</summary>
/// <remarks>
/// 사용법: <see cref="Page"/>의 행을 메뉴로 보이고, 행이 보낸 명령에 따라 <see cref="Edit"/>·<see cref="Apply"/>·<see cref="Act"/>·<see cref="Inherit"/>·<see cref="Save"/>를 부른다.
/// 2026-12-19 2.323에서 9차 요구용으로 추가했고, 2026-12-31 2.519에서 언어별 파일 대신 nsmap을 고치고 메시지와 번역까지 다루도록 다시 만들었다.
/// </remarks>
public sealed partial class EditorScenarioController
{
    /// <summary>패널 명령이다. 원문 명령과 겹치지 않는 클론 확장이며, Action은 마지막으로 만든 페이지의 동작 하나를 실행한다.</summary>
    public const uint OpenCommand = 0x0300e100, PageCommand = 0x0300e101, EditCommand = 0x0300e102, SaveCommand = 0x0300e103, DiscardCommand = 0x0300e104, InheritCommand = 0x0300e105, ActionCommand = 0x0300e106;

    /// <summary>지금 페이지를 다시 보이라는 뜻이다.</summary>
    public const uint Stay = 0xffffffff;

    /// <summary>메시지 화면의 페이지 종류다. 목록, 메시지, 본문이나 버튼 한 줄, 새 메시지의 조건, 새 버튼의 동작 순서이며 아래 24비트에 번호를 둔다.</summary>
    public const uint ListPage = 0x1000000, MessagePage = 0x2000000, ItemPage = 0x3000000, ConditionPage = 0x4000000, ButtonPage = 0x5000000;

    /// <summary>마지막 페이지가 만든 입력의 첫 필드 번호다.</summary>
    private const uint Inputs = 0x100000;

    /// <summary>목록 한 화면의 행 수다. 앞뒤 이동과 추가 행을 더해도 메뉴의 40행 안에 든다.</summary>
    private const int RowsPerPage = 20;

    /// <summary>본문 입력 창의 전체 상한과 한 줄의 상한이다. 원본의 긴 브리핑도 고칠 수 있게 메시지 본문 버퍼보다 조금 작게 둔다.</summary>
    private const int TextBytes = 8000, LineBytes = 1000;

    /// <summary>AI 칸의 필드 순서다. 필드 번호는 참가자×32+순번이고 공통은 0x200+순번이다.</summary>
    private static readonly string[] AiKeys =
        ["Name", "StartMoney", "Tech", "Off", "Color", "AllyList", "Enemy", "NoTemple", "Ability", "BridgeDrawRate", "StuffRefreshRate", "TimeBetweenMoves", "GeyserAttachments", "MaxInHand", "Collectors"];

    /// <summary>마지막 페이지가 만든 입력 하나다.</summary>
    /// <param name="Request">입력 창의 제목, 처음 값, 길이다.</param>
    /// <param name="Reason">거부했을 때 보일 문구다.</param>
    /// <param name="Accept">확정한 글자를 반영하고 다음 페이지를 준다.</param>
    private sealed record Input(EditorScenarioEditRequest Request, ScenarioText Reason, Func<string, uint> Accept);

    /// <summary>열어 둔 맵과 저장을 맡는다.</summary>
    private readonly EditorMapStore _store;
    /// <summary>편집 중인 문서를 실제 설정으로 풀어 값을 보이는 함수다.</summary>
    private readonly Func<ScenarioDocument, string, string> _resolve;
    /// <summary>기술 이름 확인이다.</summary>
    private readonly Func<string, bool> _knownTechnology;
    /// <summary>로컬 플레이어 번호다. 이 번호의 AI 값은 쓰이지 않는다.</summary>
    private readonly int _localOwner;
    /// <summary>화면 문구의 언어다.</summary>
    private readonly string _screen;
    /// <summary>저장 전의 문서다.</summary>
    private NsmapEdit _edit;
    /// <summary>편집 언어로 푼 대본이다. 값 표시와 입력 검사에만 쓴다.</summary>
    private EditorScenarioModel _model;
    /// <summary>마지막 페이지의 동작이다.</summary>
    private readonly List<Func<uint>> _actions = [];
    /// <summary>마지막 페이지의 입력이다.</summary>
    private readonly List<Input> _inputs = [];

    /// <summary>열어 둔 맵의 문서를 복사한다. 파일을 쓰지 않는다.</summary>
    /// <param name="store">맵을 열어 둔 저장소다.</param>
    /// <param name="resolve">문서와 키로 실제 설정값을 푸는 함수다.</param>
    /// <param name="knownTechnology">기술 이름이 있는지 보는 함수다.</param>
    /// <param name="localOwner">로컬 플레이어 번호다.</param>
    /// <param name="language">지금 게임 언어다. 화면 문구와 처음 편집할 언어로 쓴다.</param>
    public EditorScenarioController(EditorMapStore store, Func<ScenarioDocument, string, string> resolve, Func<string, bool> knownTechnology, int localOwner, string language)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _resolve = resolve ?? throw new ArgumentNullException(nameof(resolve));
        _knownTechnology = knownTechnology ?? throw new ArgumentNullException(nameof(knownTechnology));
        _localOwner = localOwner;
        _screen = Language = language;
        Map = store.Name;
        _edit = new NsmapEdit(store.Document);
        _model = MakeModel();
    }

    /// <summary>처음 연 맵의 이름이다. 맵 전환 뒤의 늦은 입력을 거부할 때 쓴다.</summary>
    public string Map { get; }
    /// <summary>지금 편집하는 언어다.</summary>
    public string Language { get; private set; }
    /// <summary>저장하지 않은 변경이 있는지다.</summary>
    public bool Dirty => _edit.Changed;
    /// <summary>고치는 중인 문서다. 다른 이름으로 저장할 때 함께 넘긴다.</summary>
    public NsmapDocument Document => _edit.Document;

    /// <summary>고친 문서를 편집 언어로 풀어 설정 화면의 값을 만든다.</summary>
    private EditorScenarioModel MakeModel() => new(ScenarioDocument.FromText(_edit.Document.Expand(Language)), _resolve, _knownTechnology);
    /// <summary>화면 언어의 문구다.</summary>
    private string Say(ScenarioText text, string? value = null) => EditorScenarioText.Say(text, _screen, value);
    /// <summary>화면 언어의 문구에 수를 넣는다.</summary>
    private string Say(ScenarioText text, int value) => Say(text, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>문서를 고치고 page를 이어서 보인다.</summary>
    private uint Change(Action change, uint page)
    {
        change();
        _model = MakeModel();
        return page;
    }

    /// <summary>누르면 action을 실행하는 행이다.</summary>
    private EditorScenarioRow ActionRow(string label, Func<uint> action, bool enabled = true)
    {
        _actions.Add(action);
        return new(label, ActionCommand, (uint)(_actions.Count - 1), enabled);
    }

    /// <summary>누르면 입력 창을 여는 행이다.</summary>
    private EditorScenarioRow InputRow(string label, Input input)
    {
        _inputs.Add(input);
        return new(label, EditCommand, Inputs + (uint)(_inputs.Count - 1));
    }

    /// <summary>안내만 하는 행이다.</summary>
    private static EditorScenarioRow Note(string label) => new(label, 0, 0, false);

    /// <summary>한 쪽의 행 목록이다. 0 첫 화면, 1 플레이어 시작, 2 제목과 규칙, 4 언어, 10 AI 공통, 11~18 AI별, 그 밖은 메시지 화면이다.</summary>
    /// <param name="page">쪽 번호다.</param>
    /// <param name="hasPriest">그 참가자의 사제가 배치됐는지다.</param>
    /// <returns>40행을 넘지 않는 행 목록이다. 새 쪽을 만들면 앞 쪽의 동작과 입력은 버린다.</returns>
    public IReadOnlyList<EditorScenarioRow> Page(uint page, Func<int, bool> hasPriest)
    {
        ArgumentNullException.ThrowIfNull(hasPriest);
        var rows = new List<EditorScenarioRow>();
        _actions.Clear();
        _inputs.Clear();
        uint kind = page & 0xff000000, number = page & 0xffffff, back = 0;
        int message = (int)(number >> 8), item = (int)(number & 0xff);
        if (page == 0) { Home(rows, hasPriest); return rows; }
        if (page is 1 or 2)
        {
            // 1쪽은 시작 SP·기술 세 칸이고 2쪽은 나머지 일반 키다. 실효값은 보기이고 입력 초기값은 원문 값을 쓴다.
            for (uint field = 0; field < EditorScenarioModel.GeneralKeys.Length; field++)
            {
                if ((page == 1) != (field is 4 or 5 or 6)) continue;
                ScenarioFieldView view = _model.Field(Key(field));
                rows.Add(new(Key(field) + " = " + Safe(Preview(view.Effective)) + (view.Dynamic ? " [" + Say(ScenarioText.Expression) + "]" : ""), EditCommand, field));
            }
        }
        else if (page == 4) Languages(rows);
        else if (page == 10)
        {
            // 공통값을 직접 고쳐야 더해진 공통 동맹·능력을 없앨 수 있다.
            for (uint index = 0; index < AiKeys.Length; index++) rows.Add(new(Key(0x200 + index) + " = " + Safe(Preview(_model.Field(Key(0x200 + index)).Effective)), EditCommand, 0x200 + index));
            rows.Add(Note(Say(ScenarioText.CommonFirst)));
        }
        else if (page is >= 11 and <= 18)
        {
            uint owner = page - 10;
            IReadOnlyDictionary<string, ScenarioFieldView> view = _model.Ai((int)owner);
            // 비어 있는 칸은 공통값·기본값을 상속한다.
            for (uint index = 0; index < AiKeys.Length; index++)
            {
                ScenarioFieldView field = view[AiKeys[index]];
                rows.Add(new(AiKeys[index] + " = " + Safe(Preview(field.Effective)) + (string.IsNullOrEmpty(field.Raw) ? " [" + Say(ScenarioText.Inherited) + "]" : ""), EditCommand, owner * 32 + index));
            }

            rows.Add(Note(Say(ScenarioText.AllyHelp)));
            rows.Add(Note(Say(ScenarioText.KeyHelp)));
        }
        else if (kind == ListPage) MessageList(rows, (int)number);
        else if (kind == MessagePage) { MessageRows(rows, message, item); back = ListPage + (uint)(message / RowsPerPage * RowsPerPage); }
        else if (kind == ItemPage) { ItemRows(rows, message, item); back = MessagePage + (number & 0xffff00) + (uint)(item / RowsPerPage * RowsPerPage); }
        else if (kind == ConditionPage) { ConditionRows(rows, (int)number); back = number != 0 ? ConditionPage : ListPage; }
        else if (kind == ButtonPage) { ButtonRows(rows, (int)number); back = MessagePage + (number << 8); }
        else throw new ArgumentOutOfRangeException(nameof(page), "시나리오 페이지 범위");
        rows.Add(new(Say(ScenarioText.Back), PageCommand, back));
        return rows;
    }

    /// <summary>첫 화면이다. 기존 맵을 처음 저장하면 새 파일이 생긴다는 것도 알린다.</summary>
    private void Home(List<EditorScenarioRow> rows, Func<int, bool> hasPriest)
    {
        rows.Add(new(Say(ScenarioText.PlayerStart), PageCommand, 1));
        rows.Add(new(Say(ScenarioText.General), PageCommand, 2));
        rows.Add(new(Say(ScenarioText.Messages), PageCommand, ListPage));
        rows.Add(new(Say(ScenarioText.Languages) + " (" + EditorScenarioText.LanguageName(Language) + ")", PageCommand, 4));
        rows.Add(Note(Say(_store.Stored ? ScenarioText.File : ScenarioText.NotSaved, Safe(Map) + ".nsmap")));
        rows.Add(new(Say(ScenarioText.AiCommon), PageCommand, 10));
        // 참가자마다 AI 값이 있다. 로컬 참가자의 시작값은 플레이어 시작 쪽에서 고친다.
        for (int owner = 1; owner <= 8; owner++)
        {
            bool local = owner == _localOwner;
            rows.Add(new(Say(local ? ScenarioText.LocalPlayer : hasPriest(owner) ? ScenarioText.PriestPlaced : ScenarioText.PriestNeeded, owner), PageCommand, (uint)(10 + owner), !local));
        }

        rows.Add(new(Say(Dirty ? ScenarioText.SaveChanges : ScenarioText.Save), SaveCommand));
        rows.Add(new(Say(ScenarioText.Discard), DiscardCommand));
    }

    /// <summary>언어 화면이다. 편집 언어를 고르고, 기본 언어를 바꾸거나 한 언어의 번역을 지운다.</summary>
    private void Languages(List<EditorScenarioRow> rows)
    {
        string standard = _edit.Document.DefaultLanguage, language = Language;
        rows.Add(Note(Say(ScenarioText.EditingLanguage, EditorScenarioText.LanguageName(language))));
        rows.Add(Note(Say(ScenarioText.DefaultLanguage, EditorScenarioText.LanguageName(standard))));
        // 여섯 언어는 문구가 없어도 고를 수 있다. 첫 문구를 쓰면 파일에 그 언어가 생긴다.
        foreach (string name in NsmapDocument.KnownLanguages)
        {
            int missing = _edit.Missing(name);
            string note = name == standard ? Say(ScenarioText.Default) : missing != 0 ? Say(ScenarioText.Untranslated, missing) : "";
            rows.Add(ActionRow(Say(ScenarioText.EditLanguage, EditorScenarioText.LanguageName(name)) + (note.Length == 0 ? "" : " (" + note + ")"), () => Change(() => Language = name, 4)));
        }

        if (language == standard) return; // 아래 두 동작은 기본 언어에는 뜻이 없다.
        rows.Add(ActionRow(Say(ScenarioText.MakeDefault, EditorScenarioText.LanguageName(language)), () => Change(() => _edit.SetDefaultLanguage(language), 4)));
        if (_edit.Document.Texts.ContainsKey(language)) rows.Add(ActionRow(Say(ScenarioText.RemoveLanguage, EditorScenarioText.LanguageName(language)), () => Change(() => _edit.RemoveLanguage(language), 4)));
    }

    /// <summary>[ai2priestdead]처럼 AI 하나의 조건인지 본다.</summary>
    [GeneratedRegex(@"^\[ai([1-8])(priestdead|priestcaptured|templehalfdead|templedead)\]$")]
    private static partial Regex AiCondition();

    /// <summary>메시지 조건의 표시다. 원본 맵이 자주 쓰는 조건은 뜻으로, 나머지는 대본의 이름 그대로 보인다.</summary>
    private string Condition(NsmapMessage message)
    {
        string key = message.Key, raw = string.Concat(message.Sections.Select(name => "[" + name + "]"));
        if (key == "[a.]") return Say(ScenarioText.Briefing) + " " + raw;
        if (key.StartsWith("[@", StringComparison.Ordinal) && message.Sections.Count == 1) return Say(ScenarioText.After, key[2..^1]);
        if (AiCondition().Match(key) is { Success: true } ai)
        {
            ScenarioText text = ai.Groups[2].Value switch { "priestdead" => ScenarioText.PriestDead, "priestcaptured" => ScenarioText.PriestCaptured, "templehalfdead" => ScenarioText.TempleHalf, _ => ScenarioText.TempleDead };
            return Say(text, ai.Groups[1].Value) + " " + raw;
        }

        if (Victory(key)) return Say(ScenarioText.Victory) + " " + raw;
        return key.Contains("[goodteamdead]", StringComparison.Ordinal) || key.Contains("[failed]", StringComparison.Ordinal) ? Say(ScenarioText.Defeat) + " " + raw : raw;
    }

    /// <summary>승리 조건의 메시지인지다.</summary>
    private static bool Victory(string key) => key.Contains("[badteamdead]", StringComparison.Ordinal) || key.Contains("[succeeded]", StringComparison.Ordinal);

    /// <summary>본문이나 버튼 한 줄의 표시다. 번역이 없으면 표시를 붙이고, 고칠 문구가 없는 명령은 이름과 인자를 보인다.</summary>
    private string ItemLabel(NsmapMessageItem item)
    {
        if (item.Id.Length == 0) return Safe(item.Command + (item.Argument.Length == 0 ? "" : " " + item.Argument));
        string text = _edit.Text(item.Id, Language);
        return (item.Command.Length == 0 ? Say(ScenarioText.Body, Plain(text, 32)) : Say(ScenarioText.Button, Safe(Preview(text))) + " [" + Safe(item.Argument) + "]")
            + (_edit.Own(item.Id, Language) is null ? " (" + Say(ScenarioText.Untranslated, 1) + ")" : "");
    }

    /// <summary>메시지 목록이다. 본문의 앞부분을 함께 보여 같은 조건 이름이 많아도 구별되게 한다.</summary>
    private void MessageList(List<EditorScenarioRow> rows, int first)
    {
        List<NsmapMessage> messages = _edit.Messages();
        if (first >= messages.Count) first = 0;
        if (first != 0) rows.Add(new(Say(ScenarioText.Previous), PageCommand, ListPage + (uint)Math.Max(0, first - RowsPerPage)));
        // 한 화면에 보일 메시지만 만든다.
        for (int index = first; index < Math.Min(first + RowsPerPage, messages.Count); index++)
        {
            NsmapMessage message = messages[index];
            int missing = message.Items.Count(item => item.Id.Length != 0 && _edit.Own(item.Id, Language) is null);
            string body = message.Items.Where(item => item.Command.Length == 0 && item.Id.Length != 0).Select(item => Plain(_edit.Text(item.Id, Language), 20)).FirstOrDefault(text => text.Length != 0) ?? "";
            rows.Add(new(Safe(Condition(message)) + ": " + (body.Length == 0 ? Say(ScenarioText.Empty) : body) + (missing != 0 ? " (" + Say(ScenarioText.Untranslated, missing) + ")" : ""), PageCommand, MessagePage + ((uint)index << 8)));
        }

        if (first + RowsPerPage < messages.Count) rows.Add(new(Say(ScenarioText.Next), PageCommand, ListPage + (uint)(first + RowsPerPage)));
        rows.Add(new(Say(ScenarioText.AddMessage), PageCommand, ConditionPage));
    }

    /// <summary>메시지 하나의 본문과 버튼을 대본의 순서대로 보인다. 번호가 한 바이트에 드는 줄까지 고칠 수 있다.</summary>
    private void MessageRows(List<EditorScenarioRow> rows, int message, int first)
    {
        NsmapMessage target = _edit.Messages()[message];
        uint page = MessagePage + ((uint)message << 8);
        int count = Math.Min(target.Items.Count, 256);
        rows.Add(Note(Safe(Condition(target))));
        if (first >= count) first = 0;
        if (first != 0) rows.Add(new(Say(ScenarioText.Previous), PageCommand, page + (uint)Math.Max(0, first - RowsPerPage)));
        // 한 화면에 보일 줄만 만든다.
        for (int index = first; index < Math.Min(first + RowsPerPage, count); index++) rows.Add(new(ItemLabel(target.Items[index]), PageCommand, ItemPage + ((uint)message << 8) + (uint)index));
        if (first + RowsPerPage < count) rows.Add(new(Say(ScenarioText.Next), PageCommand, page + (uint)(first + RowsPerPage)));
        if (target.Items.All(item => item.Command.Length != 0)) rows.Add(ActionRow(Say(ScenarioText.AddBody), () => Change(() => _edit.AddBody(message, Language, EditorScenarioText.Say(ScenarioText.NewBody, Language)), page)));
        rows.Add(new(Say(ScenarioText.AddButton), PageCommand, ButtonPage + (uint)message));
        if (target.Key != "[a.]") rows.Add(ActionRow(Say(ScenarioText.RemoveAll), () => Change(() => _edit.RemoveMessage(message), ListPage + (uint)(message / RowsPerPage * RowsPerPage))));
    }

    /// <summary>본문이나 버튼 하나의 편집·번역 지우기·삭제다. 다른 언어를 편집할 때는 기본 문구를 함께 보여 준다.</summary>
    private void ItemRows(List<EditorScenarioRow> rows, int message, int index)
    {
        NsmapMessageItem item = _edit.Messages()[message].Items[index];
        uint page = ItemPage + ((uint)message << 8) + (uint)index;
        string id = item.Id, language = Language, standard = _edit.Document.DefaultLanguage, name = EditorScenarioText.LanguageName(language);
        rows.Add(Note(ItemLabel(item)));
        if (id.Length != 0)
        {
            bool body = item.Command.Length == 0;
            rows.Add(InputRow(Say(ScenarioText.EditText) + " (" + name + ")", new(new(Say(ScenarioText.EditText) + ": " + name, _edit.Text(id, language), body ? TextBytes : NsmapDocument.LabelBytes, body),
                ScenarioText.Rejected, value => Change(() => _edit.SetText(id, language, value), page))));
            if (language != standard)
            {
                rows.Add(Note(Say(ScenarioText.BaseText, EditorScenarioText.LanguageName(standard))));
                string text = _edit.Text(id, standard);
                // 앞의 여덟 줄이면 무엇을 번역하는지 알 수 있다.
                foreach (string line in text.Length == 0 ? [] : (text.EndsWith('\n') ? text[..^1] : text).Split('\n').Take(8)) rows.Add(Note("  " + Safe(Preview(line, 56))));
                if (_edit.Own(id, language) is not null) rows.Add(ActionRow(Say(ScenarioText.ClearTranslation), () => Change(() => _edit.SetText(id, language, ""), page)));
            }
        }

        rows.Add(ActionRow(Say(ScenarioText.RemoveAll), () => Change(() => _edit.RemoveItem(message, index), MessagePage + ((uint)message << 8))));
    }

    /// <summary>새 메시지의 조건을 고른다. 이미 있는 조건은 고를 수 없다. owner가 있으면 그 AI의 네 조건이다.</summary>
    private void ConditionRows(List<EditorScenarioRow> rows, int owner)
    {
        var used = _edit.Messages().Select(message => message.Key).ToHashSet(StringComparer.Ordinal);
        void Add(string label, params string[] sections) => rows.Add(ActionRow(label, () => CreateMessage(sections), !used.Contains(NsmapDocument.SectionKey(sections)))); // 같은 조건이 있으면 눌리지 않는 행으로 보인다.
        if (owner != 0)
        {
            string name = "Ai" + owner.ToString(CultureInfo.InvariantCulture);
            Add(Say(ScenarioText.PriestDead, owner), name + "PriestDead");
            Add(Say(ScenarioText.PriestCaptured, owner), name + "PriestCaptured");
            Add(Say(ScenarioText.TempleHalf, owner), name + "TempleHalfDead");
            Add(Say(ScenarioText.TempleDead, owner), name + "TempleDead");
            return;
        }

        Add(Say(ScenarioText.Victory), "Succeeded", "BadTeamDead");
        Add(Say(ScenarioText.Defeat), "Failed", "GoodTeamDead");
        rows.Add(InputRow(Say(ScenarioText.Seconds), new(new(Say(ScenarioText.Seconds), "60", 8, false), ScenarioText.Invalid, value =>
            uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out uint seconds) && seconds != 0 ? CreateMessage("@" + seconds.ToString(CultureInfo.InvariantCulture)) : throw new ArgumentException("초는 1 이상의 정수여야 합니다"))));
        rows.Add(InputRow(Say(ScenarioText.Named), new(new(Say(ScenarioText.MessageName), "", 40, false), ScenarioText.Invalid, value =>
            value.Length != 0 && value.All(letter => char.IsAsciiLetterOrDigit(letter) || letter == '_') ? CreateMessage(value) : throw new ArgumentException("메시지 이름은 영문과 숫자만 씁니다"))));
        // AI마다 네 조건이 있어 다음 화면에서 고른다.
        for (int player = 2; player <= 8; player++) if (player != _localOwner) rows.Add(new("AI " + player.ToString(CultureInfo.InvariantCulture) + "...", PageCommand, ConditionPage + (uint)player));
    }

    /// <summary>새 버튼의 동작을 고른다. 인자가 필요하면 먼저 입력받는다. 원본처럼 승리 메시지에서 나갈 때만 MissionAbort에 1을 쓴다.</summary>
    private void ButtonRows(List<EditorScenarioRow> rows, int message)
    {
        List<NsmapMessage> messages = _edit.Messages();
        bool victory = Victory(messages[message].Key);
        rows.Add(ActionRow(Say(ScenarioText.Continue), () => CreateButton(message, ScenarioText.Continue, "DoNothing", "0")));
        rows.Add(ActionRow(Say(ScenarioText.Knowledge), () => CreateButton(message, ScenarioText.Knowledge, "ShowTechnology", "55")));
        rows.Add(ActionRow(Say(ScenarioText.Leave), () => CreateButton(message, ScenarioText.Leave, "MissionAbort", victory ? "1" : "0")));
        rows.Add(InputRow(Say(ScenarioText.NextMission), new(new(Say(ScenarioText.MissionName), "", 64, false), ScenarioText.Invalid, value => CreateButton(message, ScenarioText.NextMission, "MissionBegin", value))));
        rows.Add(Note(Say(ScenarioText.OpenMessage) + ":"));
        // 이름 하나로 부를 수 있는 다른 메시지만 고를 수 있다.
        foreach (NsmapMessage other in messages.Where((other, index) => index != message && other.Sections.Count == 1 && other.Sections[0].AsSpan().IndexOfAny(" @$,") < 0).Take(RowsPerPage))
            rows.Add(ActionRow("  " + Safe(Condition(other)), () => CreateButton(message, ScenarioText.Continue, "Tell", other.Sections[0])));
    }

    /// <summary>기본 본문과 버튼으로 메시지를 만들고 그 화면을 준다. 승리와 패배는 미션을 나가는 버튼, 나머지는 창을 닫는 버튼으로 시작한다.</summary>
    private uint CreateMessage(params string[] sections)
    {
        string key = NsmapDocument.SectionKey(sections);
        bool victory = key == "[succeeded][badteamdead]", end = victory || key == "[failed][goodteamdead]";
        string body = end ? "<h2>" + EditorScenarioText.Say(victory ? ScenarioText.Victory : ScenarioText.Defeat, Language) + "</h2>" : EditorScenarioText.Say(ScenarioText.NewBody, Language);
        int index = _edit.AddMessage(sections, Language, body, EditorScenarioText.Say(end ? ScenarioText.Leave : ScenarioText.Continue, Language), end ? "MissionAbort" : "DoNothing", victory ? "1" : "0");
        _model = MakeModel();
        return MessagePage + ((uint)index << 8);
    }

    /// <summary>기본 문구로 버튼을 만들고 메시지 화면을 준다.</summary>
    private uint CreateButton(int message, ScenarioText label, string command, string argument) =>
        Change(() => _edit.AddButton(message, Language, EditorScenarioText.Say(label, Language), command, argument), MessagePage + ((uint)message << 8));

    /// <summary>필드의 입력창 제목·원문 값·상한을 만든다. 창에 다 들어가지 않는 값은 자르지 않고 거부한다.</summary>
    /// <param name="field">필드 번호다. 고정 번호는 설정의 원문 값을, 나머지는 마지막 쪽이 만든 입력을 준다.</param>
    /// <returns>입력창 요청이다.</returns>
    public EditorScenarioEditRequest Edit(uint field)
    {
        EditorScenarioEditRequest request;
        if (field >= Inputs) request = _inputs[checked((int)(field - Inputs))].Request;
        else
        {
            string key = Key(field);
            int maximum = key.EndsWith("Name", StringComparison.Ordinal) ? 30 : key == "title" ? 240 : 512;
            request = new(key + (key.StartsWith("ai", StringComparison.Ordinal) ? " / " + Say(ScenarioText.EmptyInherits) : ""), _model.Document.Raw(key) ?? "", maximum, false);
        }

        return Fits(request.Initial, request.Maximum) ? request : throw new ScenarioTooLongException(Say(ScenarioText.TooLong));
    }

    /// <summary>입력 창에 넣을 수 있는 크기인지 본다. 한 줄도 창이 그릴 수 있는 바이트 안에 들어야 한다.</summary>
    private static bool Fits(string text, int maximum) => ExtendedText.EncodeDisplayText(text).Length < maximum && text.Split('\n').All(line => ExtendedText.EncodeDisplayText(line).Length <= LineBytes);

    /// <summary>입력한 값을 검사해 보류 문서에 반영한다. 거부 이유는 화면 언어의 문구로 던진다.</summary>
    /// <param name="field">필드 번호다.</param>
    /// <param name="value">입력값이다. 그대로 확인한 원문의 치환식은 글자로 바꾸지 않는다.</param>
    /// <returns>이어서 보일 쪽이다. 고정 필드는 <see cref="Stay"/>다.</returns>
    public uint Apply(uint field, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        EditorScenarioEditRequest request = Edit(field);
        Input? input = field >= Inputs ? _inputs[checked((int)(field - Inputs))] : null;
        try
        {
            if (!Fits(value, request.Maximum)) throw new ScenarioTooLongException("시나리오 입력 BYTE 상한 초과");
            if (input is not null) return input.Accept(value);
            if (value == request.Initial) return Stay;
            MakeModel().Set(Key(field), value); // 기술·색·숫자 같은 값의 검사는 기존 모델이 맡는다.
            return Change(() => _edit.SetSetting(Key(field), value, Language), Stay);
        }
        catch (ScenarioTooLongException) { throw new ScenarioTooLongException(Say(ScenarioText.TooLong)); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or InvalidDataException) { throw new ArgumentException(Say(input?.Reason ?? ScenarioText.Invalid), error); }
    }

    /// <summary>마지막 쪽의 동작을 실행한다.</summary>
    /// <param name="action">행이 보낸 번호다.</param>
    /// <returns>이어서 보일 쪽이다.</returns>
    public uint Act(uint action) => _actions[checked((int)action)]();

    /// <summary>AI 칸을 빈 값으로 두어 상속하게 한다. 공통의 가산 관계는 제거하지 않는다.</summary>
    /// <param name="field">AI 필드 번호다.</param>
    public void Inherit(uint field)
    {
        string key = Key(field);
        if (!key.StartsWith("ai", StringComparison.Ordinal)) throw new ArgumentException("AI override만 상속할 수 있습니다", nameof(field));
        Change(() => _edit.SetSetting(key, "", Language), Stay);
    }

    /// <summary>지금 지도와 함께 저장한다. 저장이 끝난 뒤에만 바뀐 내용이 없는 상태가 된다.</summary>
    public void Save()
    {
        _store.SaveScenario(_edit.Document);
        _edit = new NsmapEdit(_store.Document);
    }

    /// <summary>필드 번호를 저장 키로 바꾼다.</summary>
    private static string Key(uint field)
    {
        if (field < EditorScenarioModel.GeneralKeys.Length) return EditorScenarioModel.GeneralKeys[field];
        if (field >= 0x200 && field < 0x200 + AiKeys.Length) return "ai" + AiKeys[field - 0x200];
        uint owner = field / 32, index = field % 32;
        if (owner is >= 1 and <= 8 && index < AiKeys.Length) return "ai" + owner.ToString(CultureInfo.InvariantCulture) + AiKeys[index];
        throw new ArgumentOutOfRangeException(nameof(field), "시나리오 UI 필드 ID 범위");
    }

    /// <summary>긴 값은 앞부분만 보인다. 표시할 수 없는 글자가 있으면 물음표로 준다.</summary>
    private static string Preview(string text, int limit = 24)
    {
        try { _ = ExtendedText.EncodeDisplayText(text); }
        catch (ArgumentException) { return "?"; }
        if (text.Length <= limit) return text;
        return text[..(char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit)] + "...";
    }

    /// <summary>태그와 ~[그림] 표시를 찾는다.</summary>
    [GeneratedRegex(@"~\[[^\]]*\]")]
    private static partial Regex PictureMark();

    /// <summary>끝나지 않은 것까지 포함한 &lt;태그&gt;를 찾는다.</summary>
    [GeneratedRegex(@"<[^>]*(?:>|$)")]
    private static partial Regex Tag();

    /// <summary>본문에서 태그를 빼고 앞부분만 보인다.</summary>
    private static string Plain(string text, int limit) => Preview(Safe(Tag().Replace(PictureMark().Replace(text, ""), " ")).TrimStart(' '), limit);

    /// <summary>메뉴 서식 글자를 공백으로 바꾼다.</summary>
    private static string Safe(string value) => value.Replace('~', ' ').Replace('\r', ' ').Replace('\n', ' ');
}
