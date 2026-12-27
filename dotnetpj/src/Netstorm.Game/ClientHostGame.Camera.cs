using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 지도 영역의 매 프레임 카메라 목표 적용을 제품 루프에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 화면·Renderer·커서 장치로 미션 카메라를 매 프레임 적용한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>제품 진입 경로의 세션 카메라 장치를 실제 화면·Renderer 장치와 연결한다.</summary>
    /// <param name="session">미션 세션이다.</param>
    /// <remarks>2026-11-26 1.062에서 R5-1용으로 추가했다. 근거: cpppj UberGumpCamera.cpp의 CommitCameraNow·ApplyCameraFrame 결선이다. 뒤집기는 매 프레임 출력에 맡기고 배경 시차는 비DIB에서만 요구한다. 1.064에서 Pan·저장 조립을 뺐다. 매 프레임 포인터 폴링이 미조립 Pan의 명시 실패에 닿아 활성 창 미션 실행이 깨졌으므로 Commit·Present만 조립한다. Pan 폴링·저장 키는 R6에서 실제 장치로 잇는다.</remarks>
    private void BindMissionCameraDevices(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.BuildCameraFrameDevices(
            new RawCameraCommitHooks
            {
                Scroll = (x, y, width, height, dx, dy) => _driver.Screen.Scroll(x, y, width, height, dx, dy),
                ScrollBackground = (_, _, _, _, _, _) => throw new InvalidOperationException("비DIB 배경 시차 장치 미연결(R5)"),
                AddDirty = (rect, flags) => NativeRenderer.Invalidate(rect, flags),
                AddBackgroundDirty = rect => NativeRenderer.Invalidate(rect),
                RedrawRoots = () => _menuDirty = true,
                // 하드웨어는 OS가 유지하고 소프트웨어는 같은 프레임 끝에 현재 포인터로 합성한다.
                UpdateMouse = _ => { },
            },
            new RawCameraPresentHooks
            {
                // DN은 Draw에서 매 프레임 출력하므로 뒤집기는 빈 동작이다.
                Flip = () => { },
            },
            NativeSavedCameraHooks(session));
    }

    /// <summary>숫자 키의 화면 저장(Shift+숫자)·불러오기 장치를 현재 Session에 묶는다.</summary>
    /// <param name="session">미션 세션이다.</param>
    /// <returns>정지·언어·선택음·지도 중심·즉시 이동 장치다.</returns>
    /// <remarks>근거: cpppj UberGump.cpp의 savedCamera 장치다. 저장 좌표는 Client가 시작할 때 한 번 비우고 미션 사이에 유지한다.
    /// 2026-12-23 DN 2.389(DN-ZIP-02)에서 배포 ZIP의 숫자 키가 동작하지 않아 이었다.</remarks>
    private SavedCameraKeyHooks NativeSavedCameraHooks(HostSession session) => new()
    {
        Paused = () => _clientClock.Clock.IsPaused(),
        Language = () => unchecked((int)ClientSurfaceGlobals.RootLanguageNumber(_startup?.Configuration.Configuration.Get("currentLanguage") ?? "english")),
        Sound = () => _missionAudio?.PlayGlobal("select.wav"),
        Capture = () =>
        {
            ConfigureMissionCameraViewport(session);
            ScreenRect map = NativeMapView();
            return RawSavedCameraKey.CaptureSavedCameraCenter(session.Gameplay.Camera.RendererView, [map.Left, map.Top, map.Right, map.Bottom]);
        },
        Center = CenterNativeViewPoint,
    };

    /// <summary>실제 지도 영역 전역으로 같은 세션 카메라의 목표·현재값을 적용한다.</summary>
    /// <param name="session">미션 세션이다.</param>
    /// <remarks>2026-11-26 1.062에서 R5-1용으로 추가했다. 근거: cpppj UberGumpCamera.cpp의 ApplyCameraFrame이다. 전체 viewport 대체 없이 실제 지도 영역을 쓴다.</remarks>
    private void ApplyMissionCameraFrame(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        ClientCameraGlobals camera = session.Gameplay.Camera;
        int[] before = [(int)camera.RendererView.Pixels[0], (int)camera.RendererView.Pixels[1]];
        uint zoom = camera.RendererView.Zoom;
        ConfigureMissionCameraViewport(session);
        session.PresentCameraNow(session.Gameplay.PatchDiagnostic.Value);
        // 변경된 실제 화면을 표면·입자·위치 음향에 먼저 전달한다.
        if (before[0] != camera.RendererView.Pixels[0] || before[1] != camera.RendererView.Pixels[1] || zoom != camera.RendererView.Zoom)
        {
            PublishNativeCameraWorldView(session);
            _menuDirty = true;
        }
    }

    /// <summary>현재 지도 영역과 같은 Session의 표면·효과·음향 뷰를 원문 순서로 갱신한다.</summary>
    private void PublishNativeCameraWorldView(HostSession session)
    {
        if (!ReferenceEquals(_missionSession, session)) throw new InvalidOperationException("카메라 뷰의 실제 미션 Session 불일치");
        // 메타는 같은 표면을 쓰지만 일반 미션의 연소·효과 Session은 갖지 않는다.
        if (_surfaceGlobals.Storage.OwnerMode.Challenge) { PublishNativeMetaCameraWorldView(session); return; }
        var burning = _missionBurning ?? throw new InvalidOperationException("카메라 뷰의 실제 입자 장치 미연결");
        var audio = _missionAudio ?? throw new InvalidOperationException("카메라 뷰의 실제 음향 장치 미연결");
        HostCameraWorldView.Publish(_surfaceGlobals, session, NativeMapView(), () => NativeRenderer, burning.BindCurrentView, audio.SetView);
    }

    /// <summary>현재 카메라 사본과 현재 지도 영역으로 위치 소리의 기준을 만든다.</summary>
    /// <returns>메뉴를 만들기 전에는 화면 전체, 그 뒤에는 HUD가 정한 지도 영역이다.</returns>
    /// <remarks>사용법은 소리 재생기가 좌우와 음량을 계산할 때마다 부른다. 2026-12-27 2.485 DN-EXP-S-06에서 추가했다.</remarks>
    private Netstorm.Client.Audio.SoundView CurrentNativeSoundView()
    {
        var pixels = _gameplay.Camera.Snapshot.Pixels;
        ScreenRect map = _mainMenu is null ? new(0, 0, _driver.Screen.Width, _driver.Screen.Height) : NativeMapView();
        return new(pixels[0], pixels[1], map.Left, map.Top, map.Right, map.Bottom);
    }

    /// <summary>프레임/동기 checkpoint가 같은 실제 지도 영역과 현재 포인터로 Commit 입력을 준비한다.</summary>
    private void ConfigureMissionCameraViewport(HostSession session)
    {
        ScreenRect map = NativeMapView();
        var viewport = new RawCameraCommitViewport(map.Left, map.Top, map.Right - map.Left, map.Bottom - map.Top);
        ClientCameraGlobals camera = session.Gameplay.Camera;
        session.CameraViewport = new RawCameraCommitGlobals(_driver.Screen.Flags, camera.Denominator.Current,
            _driver.Screen.Width, _driver.Screen.Height, viewport, map,
            new ScreenPoint(session.Gameplay.Selection.MouseX.Value, session.Gameplay.Selection.MouseY.Value));
    }
}
