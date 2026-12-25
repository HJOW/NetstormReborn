using System.Globalization;
using Netstorm.Core.Original;

// 편집 화면의 시나리오 패널이 쓰는 쪽·필드·저장 규칙이다. 근거: cpppj client/EditorScenarioController.cpp.
namespace Netstorm.Client.Host;

/// <summary>패널 한 행이다.</summary>
/// <param name="Label">표시 글자다.</param>
/// <param name="Command">누르면 넣는 명령이며 0이면 안내 줄이다.</param>
/// <param name="Parameter">명령 인자다.</param>
/// <param name="Enabled">누를 수 있는지다.</param>
public sealed record EditorScenarioRow(string Label, uint Command, uint Parameter = 0, bool Enabled = true);

/// <summary>한 필드의 입력창 요청이다.</summary>
/// <param name="Title">창 제목이다.</param>
/// <param name="Initial">처음 넣을 원문 값이다.</param>
/// <param name="Maximum">NUL을 포함한 바이트 상한이다.</param>
/// <param name="Multiline">여러 줄인지다.</param>
public sealed record EditorScenarioEditRequest(string Title, string Initial, int Maximum, bool Multiline);

/// <summary>현재 맵의 시나리오 문서를 소유하고 저장 전까지 보류 변경을 모은다.</summary>
/// <remarks>2026-12-19 2.323에서 9차 요구용으로 추가했다.</remarks>
public sealed class EditorScenarioController
{
    /// <summary>패널을 여는 명령이다. 이 아래 여섯 값은 원문 명령과 겹치지 않는 클론 확장이다.</summary>
    public const uint OpenCommand = 0x0300e100, PageCommand = 0x0300e101, EditCommand = 0x0300e102, SaveCommand = 0x0300e103, DiscardCommand = 0x0300e104, InheritCommand = 0x0300e105;

    /// <summary>AI 칸의 필드 순서다. 필드 번호는 참가자×32+순번이고 공통은 0x200+순번이다.</summary>
    private static readonly string[] Ai =
        ["Name", "StartMoney", "Tech", "Off", "Color", "AllyList", "Enemy", "NoTemple", "Ability", "BridgeDrawRate", "StuffRefreshRate", "TimeBetweenMoves", "GeyserAttachments", "MaxInHand", "Collectors"];

    /// <summary>첫 [A.] 브리핑의 필드 번호다.</summary>
    private const uint Briefing = 0x1000;

    /// <summary>파일 장치다.</summary>
    private readonly EditorScenarioFiles _files;

    /// <summary>설정 치환 장치다.</summary>
    private readonly Func<ScenarioDocument, string, string> _resolve;

    /// <summary>기술 이름 확인이다.</summary>
    private readonly Func<string, bool> _knownTechnology;

    /// <summary>로컬 플레이어 번호다. 이 번호의 AI 값은 쓰이지 않는다.</summary>
    private readonly int _localOwner;

    /// <summary>저장 대상과 기준 내용이다.</summary>
    private readonly EditorScenarioOpened _opened;

    /// <summary>보류 중인 편집 모델이다.</summary>
    private EditorScenarioModel _model;

    /// <summary>현재 맵 문서를 연다. 열기만으로 파일을 쓰지 않는다.</summary>
    public EditorScenarioController(EditorScenarioFiles files, string map, Func<string, bool> knownTechnology, int localOwner)
    {
        _files = files ?? throw new ArgumentNullException(nameof(files));
        _knownTechnology = knownTechnology ?? throw new ArgumentNullException(nameof(knownTechnology));
        _localOwner = localOwner;
        _resolve = files.ResolveField;
        _opened = files.Open(map);
        _model = new EditorScenarioModel(ScenarioDocument.FromBytes(_opened.Document.Serialize()), _resolve, knownTechnology);
    }

    /// <summary>맵 이름이다.</summary>
    public string Map => _opened.Map;

    /// <summary>새 문서이거나 고친 내용이 있는지다.</summary>
    public bool Dirty => _opened.Baseline is null || _model.Document.Changed;

    /// <summary>한 쪽의 행 목록이다. 0 전체, 1 로컬 시작값, 2 일반, 3 브리핑, 10 AI 공통, 11~18 AI다.</summary>
    /// <param name="page">쪽 번호다.</param>
    /// <param name="hasPriest">그 참가자의 사제가 배치됐는지다.</param>
    /// <returns>행 목록이다.</returns>
    public IReadOnlyList<EditorScenarioRow> Page(uint page, Func<int, bool> hasPriest)
    {
        ArgumentNullException.ThrowIfNull(hasPriest);
        var rows = new List<EditorScenarioRow>();
        if (page == 0)
        {
            rows.Add(new("Player start / 시작 SP·기술", PageCommand, 1));
            rows.Add(new("General / 제목·규칙", PageCommand, 2));
            rows.Add(new("Briefing / 브리핑", PageCommand, 3));
            rows.Add(new("File / 저장 대상: " + Safe(Preview(_opened.Path)), 0, 0, false));
            rows.Add(new("AI common / 공통 상속값", PageCommand, 10));
            // 참가자 2~8의 AI 값이다. 로컬 참가자의 시작값은 Player 쪽에서 고친다.
            for (int owner = 1; owner <= 8; owner++)
            {
                bool local = owner == _localOwner;
                string label = local ? $"Player {owner} / 로컬 시작값은 Player에서 편집"
                    : $"AI {owner}" + (hasPriest(owner) ? " / 사제 배치 있음" : " / 사제 배치 필요");
                rows.Add(new(label, PageCommand, (uint)(10 + owner), !local));
            }

            rows.Add(new(Dirty ? "Save changes / 변경 저장" : "Save / 저장", SaveCommand));
            rows.Add(new("Discard / 취소", DiscardCommand));
            return rows;
        }

        if (page == 3)
        {
            rows.Add(new("Edit first [A.] briefing / 첫 브리핑 편집", EditCommand, Briefing));
            rows.Add(new("다른 이벤트/승리 대본은 보존합니다", 0, 0, false));
        }
        else if (page is 1 or 2)
        {
            // 1쪽은 시작 SP·기술 세 칸이고 2쪽은 나머지 일반 키다.
            for (uint field = 0; field < EditorScenarioModel.GeneralKeys.Length; field++)
            {
                if ((page == 1) != (field is 4 or 5 or 6)) continue;
                ScenarioFieldView view = _model.Field(Key(field));
                rows.Add(new(Key(field) + " = " + Safe(Preview(view.Effective)) + (view.Dynamic ? " [식]" : ""), EditCommand, field));
            }
        }
        else if (page == 10)
        {
            // 공통값을 직접 고쳐야 더해진 공통 동맹·능력을 없앨 수 있다.
            for (uint index = 0; index < Ai.Length; index++)
            {
                uint id = 0x200 + index;
                rows.Add(new(Key(id) + " = " + Safe(Preview(_model.Field(Key(id)).Effective)), EditCommand, id));
            }

            rows.Add(new("공통값은 모든 AI에 먼저 적용됩니다", 0, 0, false));
        }
        else if (page is >= 11 and <= 18)
        {
            uint owner = page - 10;
            IReadOnlyDictionary<string, ScenarioFieldView> view = _model.Ai((int)owner);
            // 비어 있는 칸은 공통값·기본값을 상속한다.
            for (uint index = 0; index < Ai.Length; index++)
            {
                ScenarioFieldView field = view[Ai[index]];
                rows.Add(new(Ai[index] + " = " + Safe(Preview(field.Effective)) + (string.IsNullOrEmpty(field.Raw) ? " [상속]" : ""), EditCommand, owner * 32 + index));
            }

            rows.Add(new("AllyList: AI가 볼 동맹 owner; 1은 로컬", 0, 0, false));
            rows.Add(new("능력/적/테크는 기존 영문 키 목록입니다", 0, 0, false));
        }
        else throw new ArgumentOutOfRangeException(nameof(page), "시나리오 페이지 범위");

        rows.Add(new("Back / 이전", PageCommand, 0));
        return rows;
    }

    /// <summary>필드의 입력창 제목·원문 값·상한을 만든다. 긴 원문은 자르지 않고 거부한다.</summary>
    /// <param name="field">필드 번호다.</param>
    /// <returns>입력창 요청이다.</returns>
    public EditorScenarioEditRequest Edit(uint field)
    {
        EditorScenarioEditRequest request;
        if (field == Briefing)
            request = new("Briefing [A.] / HTML·$Button 대본", _model.Document.Section("A.") ?? "", 1000, true);
        else
        {
            string key = Key(field);
            int maximum = key.EndsWith("Name", StringComparison.Ordinal) ? 30 : key == "title" ? 240 : 512;
            request = new(key + " / 빈 AI 값은 상속", _model.Document.Raw(key) ?? "", maximum, false);
        }

        if (ExtendedText.EncodeDisplayText(request.Initial).Length >= request.Maximum)
            throw new InvalidOperationException("기존 시나리오 값이 입력창 상한을 넘습니다. 원문은 보존됩니다");
        return request;
    }

    /// <summary>입력한 값을 검증해 보류 문서에 반영한다.</summary>
    /// <param name="field">필드 번호다.</param>
    /// <param name="value">입력값이다.</param>
    public void Apply(uint field, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        EditorScenarioEditRequest request = Edit(field);
        // 그대로 확인한 원문의 치환식은 글자로 바꾸지 않는다.
        if (value == request.Initial) return;
        byte[] bytes = ExtendedText.EncodeDisplayText(value);
        if (bytes.Length >= request.Maximum) throw new InvalidOperationException("시나리오 입력 BYTE 상한 초과");
        if (field == Briefing) _model.SetBriefing(value);
        else _model.Set(Key(field), value);
    }

    /// <summary>AI 칸을 빈 값으로 두어 상속하게 한다.</summary>
    /// <param name="field">AI 필드 번호다.</param>
    public void Inherit(uint field)
    {
        string key = Key(field);
        if (!key.StartsWith("ai", StringComparison.Ordinal)) throw new ArgumentException("AI override만 상속할 수 있습니다", nameof(field));
        _model.Set(key, "");
    }

    /// <summary>저장에 성공하면 새 내용을 기준으로 잡는다.</summary>
    /// <param name="explicitSave">사용자가 Save를 눌렀는지다.</param>
    public void Save(bool explicitSave)
    {
        _files.Save(_opened, _model.Document, explicitSave);
        _model = new EditorScenarioModel(ScenarioDocument.FromBytes(_opened.Document.Serialize()), _resolve, _knownTechnology);
    }

    /// <summary>필드 번호를 저장 키로 바꾼다.</summary>
    private static string Key(uint field)
    {
        if (field < EditorScenarioModel.GeneralKeys.Length) return EditorScenarioModel.GeneralKeys[field];
        if (field >= 0x200 && field < 0x200 + Ai.Length) return "ai" + Ai[field - 0x200];
        uint owner = field / 32, index = field % 32;
        if (owner is >= 1 and <= 8 && index < Ai.Length) return "ai" + owner.ToString(CultureInfo.InvariantCulture) + Ai[index];
        throw new ArgumentOutOfRangeException(nameof(field), "시나리오 UI 필드 ID 범위");
    }

    /// <summary>긴 값은 앞 24글자만 보인다. 표시할 수 없는 글자가 있으면 안내한다.</summary>
    private static string Preview(string text)
    {
        try
        {
            _ = ExtendedText.EncodeDisplayText(text);
            return text.Length <= 24 ? text : text[..24] + "...";
        }
        catch (ArgumentException)
        {
            return "(표시 미지원 원문 보존)";
        }
    }

    /// <summary>메뉴 서식 글자를 공백으로 바꾼다.</summary>
    private static string Safe(string value) => value.Replace('~', ' ').Replace('\r', ' ').Replace('\n', ' ');
}
