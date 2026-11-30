using Netstorm.Core.Original;

// 기존 Fort checkpoint의 동기 범위와 정상 복귀를 최종 적재 공개와 구별한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession의 한 번 checkpoint와 부분 실패 보존이다.</summary>
public sealed partial class HostSession
{
    /// <summary>실패한 checkpoint도 같은 Session에서 다시 실행하지 않는 래치다.</summary>
    private bool _editorCheckpointStarted;
    /// <summary>파일/World/저장 자식이 실행 중인 동기 범위다.</summary>
    private bool _editorCheckpointRunning;
    /// <summary>004b743b까지 정상 복귀한 값이며 NativeLoaded를 뜻하지 않는다.</summary>
    private bool _editorCheckpointReady;
    /// <summary>현재 실제 checkpoint 동기 범위를 읽는다.</summary>
    public bool EditorCheckpointRunning => _editorCheckpointRunning;
    /// <summary>후반 UI가 소비할 실제 checkpoint 정상 복귀를 읽는다.</summary>
    public bool EditorCheckpointReady => _editorCheckpointReady;

    /// <summary>원문 파일부터 EditorPlayers까지 한 번 실행한다. 예외는 동기 범위만 닫고 앞선 효과를 보존한다.</summary>
    public bool InstallExistingEditorCheckpoint(ExistingEditorFortHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); RequireEditorFileLifetime();
        if (_surfaceStorage is null || !OwnerMode.Fort || OwnerMode.Battle || OwnerMode.Challenge
            || _editorPrefixUiInstalling || _editorCheckpointStarted || _editorWorldLoadStarted)
            throw new InvalidOperationException("지연 Fort checkpoint의 같은 실제 Session/한 번 설치 계약");
        _editorCheckpointStarted = true; _editorCheckpointRunning = true;
        try
        {
            bool result = RawExistingEditorInstallOuter.InstallExistingEditorFort(hooks);
            if (result) _editorCheckpointReady = true;
            return result;
        }
        finally { _editorCheckpointRunning = false; }
    }

    /// <summary>실제 현재 모드/억제 깊이를 빌려 중심 요청 직후 같은 화면 Commit을 동기 실행한다.</summary>
    public void ResetEditorCheckpointCamera(IReadOnlyList<OriginalTypeRecord> types, int width, int height, Action commit)
    {
        ArgumentNullException.ThrowIfNull(commit); RequireEditorFileLifetime();
        if (!_editorCheckpointRunning || !_editorWorldLoaded) throw new InvalidOperationException("Fort checkpoint World 뒤 실제 카메라 필요");
        var state = new CameraHomeState
        {
            LocalPlayer = MissionPlayer.BattleOwner, Fort = OwnerMode.Fort, Battle = OwnerMode.Battle,
            Challenge = OwnerMode.Challenge, Width = width, Height = height,
        };
        new RawCameraHome(Pool, types, state, (x, y) =>
        {
            CameraWorldRedraw.Value = unchecked(CameraWorldRedraw.Value + 1);
            Gameplay.Camera.RequestCenter(x, y, width, height, LocalState.MetaRebuild);
            commit();
        }, new()
        {
            SuppressionDepth = () => _islandLoadingDepth.Value, SetSuppressionDepth = SetWorldLoadingDepth,
            ContentPreview = sid => RawSquidSelection.StartContentPreview(Pool, sid, _islandLoadingDepth.Value,
                (parent, @event, payload) => { _ = PlayerProcesses.AddRegular(parent, @event, payload); },
                () => throw new InvalidOperationException("Fort 카메라 내용물 표시의 실제 Form 진단")),
        }).Reset();
    }
}
