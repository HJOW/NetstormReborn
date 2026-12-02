// 실제 Game의 Editor 설치 UI가 checkpoint 뒤 여섯 준비를 원문 위치에서 부르도록 연결한다.
using Netstorm.Client.Input;

namespace Netstorm.Client.Host;

// Editor 설치 UI의 실제 여섯 준비 연결을 담는 네임스페이스다.

// 제품 Editor 설치 UI의 실제 Game 준비 부모다. 2026-12-02 H-1f1b21b3에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>Editor UI 설치 범위에서 같은 월드의 전체 HUD와 미니맵 알림을 연결한다.</summary>
    /// <param name="session">체크포인트를 마친 같은 Game 소유 Session이다.</param>
    /// <remarks>사용법은 여섯 준비가 끝난 뒤 `WithEditorInstallUi`의 UI callback에서 호출한다. 원문의 전체 HUD 교체·크기 배치·팔레트·현재 미니맵 World 대여 순서를 따른다. 이후 화면 크기/월드 팔레트와 tail은 호출자가 처리한다.</remarks>
    public void InstallNativeEditorHud(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        RequireNativeEditorFileSession(session);
        if (!session.EditorUiInstalling) throw new InvalidOperationException("Editor HUD의 실제 UI 설치 범위 필요");
        if (!NativeUberRoot.Current()) ReplaceNativeUberRoot();
        NativeUberRoot.Reflow();
        var production = _missionProduction ?? throw new InvalidOperationException("Editor HUD의 실제 생산 창 없음");
        production.SetPalette(_driver.Screen.LogicalPalette, ColorSortInput.Logical.Span, ColorSortInput.Maps);
        if (NativeMinimap.RootToken != 0)
        {
            NativeMinimap.SetPalette(_driver.Screen.Colors());
            // 일반 Fort의 첫 월드 대여는 원문 HUD 모드3을 먼저 적용하며 편집 모드는 유지한다.
            if (_gameplay.World.Editor == 0)
            {
                var tree = (_mainMenu ?? throw new InvalidOperationException("Editor HUD의 실제 메뉴 트리 없음")).Tree;
                _ = NativeUberRoot.Handle(tree.Create.Entries[0], 0x0200003d, 3, 0);
            }
            NativeMinimap.BindStorageExecutors();
            session.BindMinimapNotifications(NativeMinimap);
        }
    }

    /// <summary>현재 HUD 지도 영역과 화면 팔레트로 편집 월드의 실제 수집·표시 장치를 준비한다.</summary>
    /// <param name="session">같은 UI 설치 범위의 실제 편집 Session이다.</param>
    /// <remarks>사용법은 `InstallNativeEditorHud` 뒤 UI callback에서 호출한다. 현재 카메라와 지도 영역을 연소·월드 수집에 빌리고 실제 화면·자산·색표로 표시기를 만든다. 카메라 목표나 현재 좌표를 재설정하지 않는다.</remarks>
    public void PrepareNativeEditorWorldDrawing(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        RequireNativeEditorFileSession(session);
        if (!session.EditorUiInstalling || CurrentNativeMissionHud() is null)
            throw new InvalidOperationException("Editor 월드 표시의 실제 UI 설치 범위와 HUD 필요");
        if (_worldPrelude is not null || _worldShapesDb is not null || _worldSprites is not null)
            throw new InvalidOperationException("Editor 월드 표시 중복 설치");
        var map = NativeMapView();
        ConfigureMissionCameraViewport(session);
        (_missionBurning ?? throw new InvalidOperationException("Editor 월드 표시의 실제 연소 장치 없음"))
            .BindCurrentView(new(map.Left, map.Top, map.Right, map.Bottom));
        var storage = _surfaceGlobals.Storage;
        session.BuildWorldDrawingDevices(storage.Hash, storage.Pool, storage.Types, storage.Shapes,
            NativeMapView, _driver.Screen.Width, _driver.Screen.Height);
        var assets = AssetTables;
        BindMissionWorldDrawing(assets.ShapeImage, session, assets.Definitions);
    }

    /// <summary>여섯 준비를 같은 실제 Game의 checkpoint 뒤 장치에 연결한다.</summary>
    /// <param name="others">기존 호출 계약을 확인할 장치 묶음이다. 제품 준비는 이 묶음의 대리 장치를 실행하지 않는다.</param>
    /// <returns>원문 순서에서 각각 실제 Game 준비를 부르는 여섯 장치다.</returns>
    /// <remarks>사용법은 Editor 설치 UI 흐름에서 `session.WithEditorInstallUi`에 전달하기 전에 호출한다. Devastation의 트리즌은 여기서 설치하며 다른 주문 장치는 현재 세션 생성 시 준비한다. 2026-12-02 H-1f3a에서 첫 단계를 연결했다.</remarks>
    public HostEditorUiPreparationHooks BuildNativeEditorInstallUiDevices(HostEditorUiPreparationHooks others)
    {
        ArgumentNullException.ThrowIfNull(others);
        return new HostEditorUiPreparationHooks
        {
            Devastation = () => PrepareNativeDevastationWorld(), CarrierDrop = () => PrepareNativeCarrierDropWorld(), PriestPrayer = () => PrepareNativePriestPrayerWorld(),
            Builder = () => PrepareNativeBuilderWorld(), Placement = () => PrepareNativePlacementWorld(), Cursor = () => PrepareNativeCursorWorld(),
        };
    }

    /// <summary>같은 실제 Game 소유 설치 전 Session에서 여섯 준비와 Editor 설치 UI를 실행한다.</summary>
    /// <param name="session">같은 실제 Game 소유 설치 전 Session이다.</param>
    /// <param name="owner">같은 실제 State owner다.</param>
    /// <param name="input">같은 실제 입력 큐다.</param>
    /// <param name="effects">같은 실제 tail 효과다.</param>
    /// <param name="others">기존 호출 계약을 확인할 장치 묶음이다.</param>
    /// <param name="prepareUi">실제 UI 준비 본체다.</param>
    /// <remarks>사용법은 Editor 설치 UI 흐름에서 파일/checkpoint 뒤 호출한다. 부분 실패 접두는 Session 관문을 따른다. Devastation의 나머지 선행 장치 설치 위치와 여섯 준비 합동 복귀는 별도 확인이 필요하다.</remarks>
    public void InstallNativeEditorInstallUi(HostSession session, ClientLocalStateGlobals owner, InputQueue input, ExistingEditorAfterCheckpointEffects effects, HostEditorUiPreparationHooks others, Action prepareUi)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(effects); ArgumentNullException.ThrowIfNull(others); ArgumentNullException.ThrowIfNull(prepareUi);
        RequireNativeEditorFileSession(session);
        session.WithEditorInstallUi(owner, input, effects, BuildNativeEditorInstallUiDevices(others), prepareUi);
    }
}
