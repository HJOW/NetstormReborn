using Netstorm.Core.Original;

// 현재 Game의 이름/파일/World/저장/UI를 원문 checkpoint 순서에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>UberEditor.inc의 실제 Fort checkpoint 장치 조립이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 준비 Session의 지연 checkpoint를 한 번 실행한다. 후반 UI/State 확정/최종 적재는 호출자가 담당한다.</summary>
    public bool InstallNativeExistingEditorCheckpoint(HostSession session)
    {
        RequireNativeEditorFileSession(session);
        var startup = _startup ?? throw new InvalidOperationException("Fort checkpoint 실제 Config 없음");
        var editor = _editor ?? throw new InvalidOperationException("Fort checkpoint 실제 목록/파일 없음");
        var names = _stateResources.FortNames;
        return session.InstallExistingEditorCheckpoint(new()
        {
            CurrentName = names.Current, PendingName = names.Pending,
            Compare = (first, second) => string.CompareOrdinal(FoldNativeEditorName(first), FoldNativeEditorName(second)),
            InMission = () => session.BridgeState.Mission ? 1u : 0u, MissionName = name => editor.Catalog.Kind(name),
            CloseGuide = ReleaseNativeGuideMissionData, SetName = name => SelectNativeEditorFortName(session, name),
            DefaultName = () => FortCurrentNameDevices.SelectConfiguredNewFort(startup.Configuration, name => SelectNativeEditorFortName(session, name)),
            File = () => InstallNativeEditorFortFile(session),
            RequestMission = () => throw new InvalidOperationException("Fort checkpoint의 Guide/State7 미션 요청 부모 미연결(H-3)"),
            World = () => LoadNativeExistingEditorWorld(session, checked((int)session.EditorAlternate)),
            Owner = () => _gameplay.Player.TemplateOwner,
            Deck = owner => session.ReadExistingFortDeck(owner, _stateResources.FortTypeConversion),
            Priests = () => PrepareNativeExistingFortPriests(session),
            Camera = () =>
            {
                int beforeX = _gameplay.Camera.RendererView.Pixels[0], beforeY = _gameplay.Camera.RendererView.Pixels[1];
                ConfigureMissionCameraViewport(session);
                session.ResetEditorCheckpointCamera(_surfaceGlobals.Storage.Types, _driver.Screen.Width, _driver.Screen.Height, session.CommitCameraNow);
                if (beforeX != _gameplay.Camera.RendererView.Pixels[0] || beforeY != _gameplay.Camera.RendererView.Pixels[1])
                {
                    PublishNativeCameraWorldView(session);
                    _menuDirty = true;
                }
            },
            Production = RefreshNativeProduction,
            CoreWrite = owner => CreateNativeFortSnapshot().CoreData(owner, _spGlobals, _stateResources.FortCoreSeed),
            Snapshot = SnapshotNativeFort, State = owner => session.CurrentPlayerTemplateState(owner).Span,
            Notify = NotifyNativeFort, StartupStateCheck = () => { _ = CheckNativeStartupState(); },
            Editor = () => _gameplay.World.Editor, SetConfig = (key, value) => { _ = startup.Configuration.Set(key, value); },
            EditorPlayers = () => InstallNativeExistingEditorPlayers(session),
            Outside = branch => throw new InvalidOperationException("Fort checkpoint 외의 실제 설치 분기:" + branch),
        });
    }
}
