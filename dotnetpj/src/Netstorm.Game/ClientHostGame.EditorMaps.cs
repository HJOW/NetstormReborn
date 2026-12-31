using System.Net;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;

// 편집 맵 저장소(nsmap)를 실제 Game의 저장·안내·사용자 제작 캠페인에 연결한다. 근거: cpppj client/UberScenario.inc·UberGump.cpp.
namespace Netstorm.Client.Host;

/// <summary>22차 새 맵 포맷의 저장, 안내 창, 사용자 제작 미션 시작이다.</summary>
/// <remarks>2026-12-31 2.518에서 추가했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>파일이 손상되었다고 알릴 오류 이름이다.</summary>
    private static readonly HashSet<string> DamagedMapCodes = ["tooLarge", "badJson", "badFormat", "badField", "badMap", "badId", "badScript"];

    /// <summary>다음 화면에서 보일 맵 저장 알림이다.</summary>
    private string _mapNotice = "";

    /// <summary>지금 미션이 사용자 제작 캠페인의 nsmap이면 참이다. 다음 미션은 파일을 새로 고른다.</summary>
    private bool _userMapMission;

    /// <summary>저장소에 편집 상태와 알림을 연결한다.</summary>
    /// <param name="editor">편집 선택기다.</param>
    private void BindNativeEditorMaps(HostEditorSelection editor)
    {
        editor.Maps.Editing = () => _gameplay.World.Editor != 0;
        editor.Maps.Log = text => ErrorLog.Note("nsmap: " + text);
        editor.Maps.Merged = issues =>
        {
            // 옮기지 못한 언어를 한 번 알리고 구역은 진단 기록에 남긴다.
            foreach (NsmapMergeIssue issue in issues) ErrorLog.Note($"nsmap merge: {issue.Language} {issue.Section} #{issue.Occurrence} {issue.Reason}");
            _mapNotice = EditorScenarioText.Say(ScenarioText.Merged, editor.Maps.Language, string.Join(", ", issues.Select(issue => EditorScenarioText.LanguageName(issue.Language)).Distinct()));
        };
        editor.MapRefused = (name, error) => ShowMapNotice(MapErrorText(name, error));
        editor.MapOpening = () => _mapList?.Close();
    }

    /// <summary>메인 메뉴 Edit의 맵 목록 창이다. 처음 열 때 만든다.</summary>
    private HostMapListWindow? _mapList;

    /// <summary>메인 메뉴에서 맵 목록 Tell을 검색과 페이지 버튼이 있는 전용 창으로 연다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>전용 창으로 열었으면 참이다. 멀티플레이 저장 요새 목록과 미션 안에서 대본이 여는 목록은 원래 창을 쓴다.</returns>
    /// <remarks>근거: cpppj UberGump::OpenMapList. 2027-01-01 2.522(DN-MAPLIST-1)에서 추가했다.</remarks>
    private bool DispatchMapListTell(string target)
    {
        if (!string.Equals(target, "LoadEditable", StringComparison.OrdinalIgnoreCase) || _missionSession is not null || _editor is not { State.Mode: not 0 } editor) return false;
        _mapList ??= new HostMapListWindow(_mainMenu!, _htmlWindows!, _htmlText!, _textEntry!, _htmlMenus!, _driver.Screen, () => _menuDirty = true);
        _mapList.Close(); _htmlWindows!.RequestCloseAll(); _htmlWindows.KeepOnBlank = node => _mapList.IsOpen && node is MapListWindowNode or SaveFortNameDialogNode; // 손상 안내나 이름 안내를 닫아도 뒤의 창이 남는다.
        _mapList.Show(new MapListWindowContext
        {
            Maps = editor.ReadMapRows(), Language = editor.Maps.Language, Store = text => _scriptStrings.Store(text),
            CreateMap = () => _driver.Input.PushCommand(0x02000079, 0, 0), // 원래 버튼(LOADLOADFORT)이 예약하던 새 맵 이름 창 명령이다. 이름을 취소하면 이 목록으로 돌아온다.
        });
        return true;
    }

    /// <summary>저장·열기 실패를 사용자가 할 일을 알 수 있는 화면 언어의 문장으로 바꾼다.</summary>
    /// <param name="name">맵 이름이다.</param>
    /// <param name="error">저장소나 파일 장치의 오류다.</param>
    private string MapErrorText(string name, Exception error)
    {
        string language = _editor?.Maps.Language ?? "english", file = name + ".nsmap";
        return (error as NsmapException)?.Code switch
        {
            "newerVersion" => EditorScenarioText.Say(ScenarioText.Newer, language, file),
            "changedOutside" => EditorScenarioText.Say(ScenarioText.Changed, language),
            "nameTaken" => EditorScenarioText.Say(ScenarioText.NameTaken, language),
            { } code when DamagedMapCodes.Contains(code) => EditorScenarioText.Say(ScenarioText.Damaged, language, file) + " (" + code + ")", // 제작자가 원인을 찾을 수 있게 이름을 함께 보인다.
            _ => EditorScenarioText.Say(ScenarioText.SaveFailed, language, error.Message),
        };
    }

    /// <summary>맵 파일에 대한 설명을 확인 버튼이 있는 창으로 보인다. 메인 메뉴와 편집 화면에서 같은 창을 쓴다.</summary>
    /// <param name="text">화면 언어의 문장이다. 태그·색 표시·치환식으로 읽힐 글자는 빼거나 바꾼다.</param>
    private void ShowMapNotice(string text)
    {
        ErrorLog.Note("nsmap notice: " + text);
        string plain = string.Concat(text.Where(letter => letter is not ('~' or '$' or '`' or '{' or '}')));
        _menuInput?.ShowNotice($"<p>{WebUtility.HtmlEncode(plain)}\n$Button={TranslateOuter("OK")},Tell,Blank\n");
        _menuDirty = true;
    }

    /// <summary>저장하면서 미뤄 둔 알림이 있으면 창으로 보인다. 화면을 바꾸는 저장에서는 바뀐 화면에서 부른다.</summary>
    private void FlushMapNotice()
    {
        if (_mapNotice.Length == 0) return;
        string text = _mapNotice;
        _mapNotice = "";
        ShowMapNotice(text);
    }

    /// <summary>편집 화면이 다 열렸음을 저장소에 알린다. 일반 Fort에서는 아무 일도 하지 않는다.</summary>
    private void FinishNativeEditorMapOpening()
    {
        if (_gameplay.World.Editor == 0 || _editor is not { Maps.Active: true } editor) return;
        try { editor.Maps.FinishOpening(); }
        catch (Exception error) when (error is NsmapException or IOException or UnauthorizedAccessException) { _mapNotice = MapErrorText(editor.Maps.Name, error); }
    }

    /// <summary>지금 지도를 받아 둔 뒤 보류한 시나리오와 함께 nsmap 한 파일로 쓴다.</summary>
    /// <returns>저장했으면 참이다. 저장하지 못하면 이유를 창으로 알리고 거짓을 준다.</returns>
    private bool SaveNativeEditorMap()
    {
        var editor = _editor ?? throw new InvalidOperationException("맵 저장의 편집 작업본 없음");
        SnapshotNativeCurrent(true);
        try
        {
            editor.Maps.ThrowFailure();
            if (_scenario is { Dirty: true } scenario && scenario.Map == editor.Maps.Name) scenario.Save();
            else editor.Maps.Save();
            return true;
        }
        catch (Exception error) when (error is NsmapException or IOException or UnauthorizedAccessException)
        {
            ShowMapNotice(MapErrorText(editor.Maps.Active ? editor.Maps.Name : "", error));
            return false;
        }
    }

    /// <summary>편집을 끝내고 메인 메뉴로 돌아간다. 저장하지 못하면 편집 화면에 남아 고친 내용을 잃지 않는다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <returns>SaveGoMain 명령을 소비했으면 참이다.</returns>
    private bool DispatchNativeEditorSaveGoMain(InputEvent input)
    {
        if ((input.Code & 0x03ffffff) != EditorSaveGoMain.Command) return false;
        if ((input.Code & InputCode.Release) == 0 && input.Y != 0 && !SaveNativeEditorMap()) return true;
        return EditorSaveGoMain.Dispatch(input, _localState.State.Next, () => { }); // 지도는 위에서 이미 저장했다.
    }

    /// <summary>사용자 제작 캠페인의 nsmap 미션을 시작한다. 공식 미션은 같은 이름의 nsmap이 있어도 바꾸지 않는다.</summary>
    /// <param name="input">메뉴 입력 사건이다.</param>
    /// <returns>시작했거나 이유를 알리고 명령을 소비했으면 참이다.</returns>
    /// <remarks>nsmap 미션 다음의 다른 미션도 여기서 시작해 앞 미션의 읽기 함수를 물려받지 않게 한다.</remarks>
    private bool BeginNativeUserMap(InputEvent input)
    {
        if ((input.Code & 0x03ffffff) != GuideMissionTransitions.BeginCommand || (input.Code & InputCode.Release) != 0 || input.Y <= 100) return false;
        if (_startup is not { } startup || _editor is not { Maps.Active: false } editor || _nativeGuideOwner is not { } owner || startup.Configuration.Reader is not { } files) return false;
        string name = _scriptStrings.Resolve(unchecked((uint)input.Y));
        if (name.Length == 0 || KeepIslandStages.IsMission(name) || string.Equals(name, SkirmishSetup.MissionName, StringComparison.OrdinalIgnoreCase)) return false;
        bool stored = !OfficialMissions.Contains(name) && editor.Maps.HasMission(name);
        if (!stored && !_userMapMission) return false;
        Func<string, byte[]?> reader = files;
        try
        {
            if (stored) { editor.Maps.Check(name); reader = editor.Maps.MissionReader(files); }
            if (MissingFortNotice.Find(startup.Configuration, name, reader) is { } fort)
            {
                ErrorLog.Note("맵 파일이 없어 미션을 시작하지 않음: " + name + " (" + fort + ".fort)");
                _menuInput?.ShowNotice(MissingFortNotice.Body(ClientSurfaceGlobals.RootLanguageNumber(startup.Configuration.Configuration.Get("currentLanguage")), fort));
                return true;
            }
        }
        catch (NsmapException error) { ShowMapNotice(MapErrorText(name, error)); return true; } // 손상된 파일이면 지금 화면을 그대로 둔다.

        if (owner.Runtime is not null) EndMods("replace");
        _userMapMission = stored;
        owner.Begin(name, demo: 0, mode: 0, source: reader);
        _menuDirty = true;
        return true;
    }
}
