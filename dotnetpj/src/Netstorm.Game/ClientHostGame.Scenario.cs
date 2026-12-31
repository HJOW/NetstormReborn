using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 편집 화면의 Edit ▸ Scenario... 패널을 실제 메뉴·입력창에 잇는다. 근거: cpppj client/UberScenario.inc.
namespace Netstorm.Client.Host;

/// <summary>9차 요구의 시나리오 편집(시작 SP·기술·참가자·동맹·브리핑) 화면이다.</summary>
/// <remarks>2026-12-19 2.323에서 추가했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>현재 맵의 보류 시나리오다. 맵이 바뀌거나 버리면 null이다.</summary>
    private EditorScenarioController? _scenario;

    /// <summary>열린 패널 토큰과 보고 있는 쪽이다.</summary>
    private uint _scenarioToken, _scenarioPage;

    /// <summary>시나리오 명령을 처리한다. 편집 화면의 ESC는 패널과 보류 변경을 버린다.</summary>
    /// <param name="input">일반 입력이다.</param>
    /// <returns>소비했으면 참이다.</returns>
    public bool DispatchNativeScenario(InputEvent input)
    {
        uint code = input.Code & 0x03ffffffu;
        if (_scenarioToken != 0 && code == 0x1b)
        {
            if ((input.Code & InputCode.Release) == 0) CloseScenario(true);
            return true;
        }

        if (code < EditorScenarioController.OpenCommand || code > EditorScenarioController.ActionCommand) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        if (_gameplay.World.Editor == 0 || _missionSession is null) return true;
        try
        {
            uint argument = unchecked((uint)input.Y);
            if (code == EditorScenarioController.OpenCommand) ShowScenarioPage(0);
            else if (code == EditorScenarioController.PageCommand) ShowScenarioPage(argument);
            else if (code == EditorScenarioController.EditCommand) EditScenarioField(argument);
            else if (code == EditorScenarioController.SaveCommand)
            {
                if (_scenario is null) throw new InvalidOperationException("저장할 Scenario 문서 없음");
                if (!SaveNativeEditorMap()) return true;
                CloseScenario(true);
                FlushMapNotice();
            }
            else if (code == EditorScenarioController.DiscardCommand) CloseScenario(true);
            else if (code == EditorScenarioController.ActionCommand) ShowScenarioPage((_scenario ?? throw new InvalidOperationException("동작을 실행할 Scenario 문서 없음")).Act(argument));
            else
            {
                (_scenario ?? throw new InvalidOperationException("상속할 Scenario 문서 없음")).Inherit(argument);
                ShowScenarioPage(_scenarioPage);
            }
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // 잘못된 값·파일 충돌은 게임을 끝내지 않고 안내한다.
            ShowScenarioError(error.Message);
        }

        return true;
    }

    /// <summary>패널을 닫는다.</summary>
    /// <param name="discard">보류 변경도 버리는지다.</param>
    private void CloseScenario(bool discard)
    {
        if (_scenarioToken != 0 && _mainMenu?.Tree.Node(_scenarioToken) is not null) _mainMenu.Tree.Lifetime.Kill(_scenarioToken);
        _scenarioToken = 0;
        if (discard) { _scenario = null; _scenarioPage = 0; }
        _menuDirty = true;
    }

    /// <summary>한 쪽을 화면 가운데 메뉴로 연다. 처음 열 때만 현재 맵 문서를 읽는다.</summary>
    private void ShowScenarioPage(uint page)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("Scenario의 현재 편집 세션 없음");
        var startup = _startup ?? throw new InvalidOperationException("Scenario의 시작 설정 없음");
        var editor = _editor ?? throw new InvalidOperationException("Scenario의 편집 작업본 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("Scenario의 메뉴 장치 없음");
        string current = _stateResources.FortNames.Current();
        if (_scenario is null || _scenario.Map != current)
        {
            RiftTypeTable types = AssetTables.TypeTable;
            if (!editor.Maps.Active) throw new InvalidOperationException("시나리오를 고칠 편집 맵이 열려 있지 않습니다");
            _scenario = new EditorScenarioController(editor.Maps, new EditorScenarioFiles(startup.Configuration).ResolveField,
                name => types.Find(name) >= 0, checked((int)session.MissionPlayer.BattleOwner), editor.Maps.Language);
        }

        CloseScenario(false);
        _scenarioPage = page;
        IReadOnlyList<EditorScenarioRow> rows = _scenario.Page(page, owner => session.FindPriestParticipation((uint)owner) != 0);
        menus.SetPalette(_driver.Screen.Colors());
        uint token = 0;
        menus.OpenAttached(() =>
        {
            menus.Widgets.BeginFancy();
            menus.Controls.AddTitle(ExtendedText.EncodeDisplayText(EditorScenarioText.Say(ScenarioText.Scenario, editor.Maps.Language) + ": " + current));
            // 안내 줄은 명령 0이며 누를 수 없다.
            foreach (EditorScenarioRow row in rows)
                menus.Controls.AddText(ExtendedText.EncodeDisplayText(row.Label), row.Command, row.Parameter, true, row.Enabled, false);
            token = menus.Menu.TakeCurrent();
            var node = menus.Tree.Node(token) ?? throw new InvalidOperationException("Scenario 메뉴 노드 없음");
            menus.Widgets.Attach(token, (_driver.Screen.Width - node.BaseWidth) * .5f, (_driver.Screen.Height - node.BaseHeight) * .5f,
                menus.Tree.Create.Collection.Root, 0);
            return token;
        }, () => _menuDirty = true);
        _scenarioToken = token;
    }

    /// <summary>필드의 입력창을 연다. 확정하면 보류 문서에 반영하고 같은 쪽으로 돌아온다.</summary>
    private void EditScenarioField(uint field)
    {
        EditorScenarioController controller = _scenario ?? throw new InvalidOperationException("Scenario 편집 문서 없음");
        HostSaveFortDialog dialog = _saveFortDialog ?? throw new InvalidOperationException("Scenario 입력창 장치 없음");
        EditorScenarioEditRequest request = controller.Edit(field);
        CloseScenario(false);
        _htmlMenus?.RequestClosePopups(() => _menuDirty = true);
        uint page = _scenarioPage;
        dialog.ShowScenarioInput(GameMenuCompatibility.FontBytes(request.Title), request.Initial, request.Maximum, request.Multiline, new SaveFortDialogContext
        {
            EditorMultiline = request.Multiline,
            EditorAccept = text =>
            {
                try
                {
                    if (!ReferenceEquals(_scenario, controller) || _stateResources.FortNames.Current() != controller.Map)
                        throw new InvalidOperationException("맵 전환 뒤의 Scenario 입력은 적용할 수 없습니다");
                    uint next = controller.Apply(field, ExtendedText.DecodeDisplayText(System.Text.Encoding.Latin1.GetBytes(text)));
                    _driver.Input.PushCommand(EditorScenarioController.PageCommand, 0, unchecked((int)(next == EditorScenarioController.Stay ? page : next))); // 새 메시지를 만든 입력은 그 메시지 화면으로 이어진다.
                    return true;
                }
                catch (Exception error) when (error is ArgumentException or InvalidOperationException)
                {
                    // 잘못된 값은 입력창을 그대로 두고 안내한다.
                    ShowScenarioError(error.Message);
                    return false;
                }
            },
            EditorCancel = () => _driver.Input.PushCommand(EditorScenarioController.PageCommand, 0, unchecked((int)page)),
        });
        _menuDirty = true;
    }

    /// <summary>시나리오 편집의 거부 사유를 오류 기록과 채팅 줄에 남긴다.</summary>
    private void ShowScenarioError(string message)
    {
        ErrorLog.Note("Scenario: " + message);
        WriteNativeDiagnosticLog(29, "Scenario: " + message + "\n");
        _menuDirty = true;
    }
}
