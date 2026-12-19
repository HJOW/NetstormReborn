using Netstorm.Client.Input;

// 편집 모드의 Test Battle(0x020000c2) 시작과 편집 복귀를 같은 Game의 저장·Guide·편집 선택에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj <c>client/EditorTestBattle.cpp</c>와 <c>UberGump.cpp</c>의 c2 분기에 대응한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>원본 005429fc에 저장된 Test Battle·Return to Editing 공통 명령이다.</summary>
    private const uint EditorTestBattleCommand = 0x020000c2u;

    /// <summary>y가 0이면 현재 지도를 저장하고 시험 전투를 시작하며, 0이 아니면 시험 전투를 닫고 같은 지도의 편집으로 돌아간다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <returns>Test Battle 명령을 소비했으면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배의 SaveGoMain 옆에서 호출한다. 저장 → 영어 시나리오 확보 → 같은 작업본을 읽는 Guide 시작 순서이며,
    /// 대본과 요새는 편집 작업본(없으면 원본)을 읽고 현재 언어 대본이 없으면 영어를 읽는다.
    /// 편집 모드의 Test Battle이 아무 일도 하지 않던 빈칸을 채우려고 2026-12-19 2.296에서 추가했다.</remarks>
    private bool DispatchNativeEditorTestBattle(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != EditorTestBattleCommand) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        var owner = _nativeGuideOwner ?? throw new InvalidOperationException("Test Battle의 실제 Guide owner 미연결");
        var editor = _editor ?? throw new InvalidOperationException("Test Battle의 실제 편집 선택 없음");
        var startup = _startup ?? throw new InvalidOperationException("Test Battle의 실제 설정 없음");
        if (input.Y == 0)
        {
            SnapshotNativeCurrent(true);
            SavePendingScenario(_stateResources.FortNames.Current()); // 저장하지 않은 시나리오 편집을 시험 전에 저장한다(2.323).
            EnsureNativeEditorEnglish();
            string map = _stateResources.FortNames.Current();
            EditorScenarioPaths paths = new EditorScenarioFiles(editor.Workspace, startup.Configuration).ResolvePaths(map);
            // 편집 작업본을 먼저 읽고, 현재 언어 대본이 없으면 영어 대본을 읽는다.
            byte[]? ReadForTest(string path) => editor.Workspace.Read(path)
                ?? (string.Equals(path, paths.Requested, StringComparison.OrdinalIgnoreCase) ? editor.Workspace.Read(paths.English) : null);
            // mode 1은 Game 메뉴가 Return to Editing을 보이는 편집 시험 표식이다.
            owner.Begin(map, demo: 0, mode: 1, source: ReadForTest);
        }
        else
        {
            // 원문 CloseGuideMission은 현재 미션을 해제해 미션 연결을 비운다. 남으면 편집 State1 설치가 거부된다.
            if (owner.Runtime is not null) owner.Release();
            ReleaseNativeGuideMissionData();
            _surfaceGlobals.Storage.Links.Mission = false;
            editor.PrepareReturnFromTestBattle();
        }
        _menuDirty = true;
        return true;
    }
}
