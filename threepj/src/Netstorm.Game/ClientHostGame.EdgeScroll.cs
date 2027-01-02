using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 전체화면 가장자리 스크롤과 Alt·가운데 버튼 화면 이동을 같은 실제 카메라 목표에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>
/// 포인터로 카메라를 옮기는 두 원문 본체의 제품 결선이다.
/// 사용법: <see cref="PollNativeEdgeScroll"/>은 포인터 통지 앞에서, <see cref="PollNativeCameraPan"/>은 커서 갱신 뒤 큐 처리 앞에서 프레임마다 한 번 부른다.
/// 미션·LAN·편집·메타가 같은 현재 세션 카메라를 쓴다. 근거: cpppj UberGumpCamera.cpp의 PollEdgeScroll, UberGump.cpp의 PollCameraPan이다.
/// 2026-12-05 R5-5a에서 가장자리 스크롤을 추가했고, 2026-12-27 DN 2.483(DN-EXP-I-02·I-04·I-05)에서 원문 본체로 바꾸고 화면 이동을 이었다.
/// </summary>
public sealed partial class ClientHostGame
{
    /// <summary>가장자리에 닿은 시각을 프레임 사이에 이어 간다.</summary>
    private readonly RawEdgeScrollState _edgeScroll = new();

    /// <summary>입력 설정 하나를 현재 설정에서 읽는다.</summary>
    /// <param name="key">설정 이름이다.</param><param name="fallback">설정이 없을 때의 원문 처음 값이다.</param>
    private int NativeInputOption(string key, int fallback) { _startup?.Configuration.ReadInt(key, ref fallback); return fallback; }

    /// <summary>떠 있는 일반 팝업을 닫고 다시 그리게 한다.</summary>
    private void CloseNativePopups() => _htmlMenus?.RequestClosePopups(() => _menuDirty = true);

    /// <summary>현재 포인터가 전체화면 끝에 닿았으면 카메라 목표를 옮긴다.</summary>
    /// <param name="session">현재 미션·편집·메타 세션이다.</param>
    /// <param name="pointer">이번 프레임의 Alt 폴링 사건이며 논리 좌표를 싣는다.</param>
    private void PollNativeEdgeScroll(HostSession session, InputEvent pointer)
    {
        // 없는 설정은 원문 실행 파일의 처음 값(켜짐·20픽셀)을 쓴다.
        int enabled = NativeInputOption("edgeScroll", 1), speed = NativeInputOption("edgeScrollSpeed", 20);
        var menus = _htmlMenus;
        if (menus is null) return;
        // 비활성 창은 바깥 포인터로 배경 카메라를 옮기지 않는다.
        _ = RawEdgeScroll.Process(_edgeScroll, new(enabled != 0 && IsActive, (_driver.Screen.Flags & ScreenMode.FullScreen) == 0,
            menus.Tree.LifeState.CurrentDialog, NativeGameMenuSerial, _driver.Screen.Width, _driver.Screen.Height,
            pointer.X, pointer.Y, speed, _clientClock.Clock.WallSeconds(_clock.Milliseconds)), new()
        {
            Poll = Poll, Menu = menus.ReferenceLiveSerial, BlockingPopup = menus.HasOpenPopup, ClosePopups = CloseNativePopups,
            Request = (dx, dy) => { (dx, dy) = TurnCameraDelta(dx, dy); session.RequestCameraDelta(dx, dy, _driver.Screen.Height); },
        });
    }

    /// <summary>Alt나 가운데 버튼을 누르고 있으면 지도 중심에서 포인터까지의 방향으로 카메라 목표를 옮긴다.</summary>
    /// <param name="pointer">이번 프레임의 Alt 폴링 사건이다.</param>
    /// <returns>이동 전용 프레임이라 입력 큐의 일반 명령을 버려야 하면 참이다.</returns>
    private bool PollNativeCameraPan(InputEvent pointer)
    {
        HostSession? session = _missionSession; var menus = _htmlMenus;
        if (session is null || menus is null || _nativeLoadingActive || session.PlayerRecordViewsReleased || _localState.IsMovieUpdateLocked) return false;
        return RawCameraPan.ProcessCameraPan(pointer, new()
        {
            Poll = Poll,
            Globals = () =>
            {
                ScreenRect map = NativeMapView();
                // 전체화면은 논리 화면을 확대하므로 논리 크기를, 창은 실제 클라이언트 크기를 쓴다.
                bool full = (_driver.Screen.Flags & ScreenMode.FullScreen) != 0; var client = Window.ClientBounds;
                return new()
                {
                    ScrollWhileMouseOut = NativeInputOption("scrollWhileMouseOut", 1), Dialog = unchecked((int)menus.Tree.LifeState.CurrentDialog), Active = IsActive ? 1 : 0,
                    ClientWidth = full ? _driver.Screen.Width : client.Width, ClientHeight = full ? _driver.Screen.Height : client.Height,
                    ViewX = map.Left, ViewY = map.Top, ViewWidth = map.Right - map.Left, ViewHeight = map.Bottom - map.Top,
                };
            },
            ClosePopups = CloseNativePopups,
            Request = (dx, dy) => { (dx, dy) = TurnCameraDelta(dx, dy); session.RequestCameraDelta(dx, dy, _driver.Screen.Height); },
        });
    }
}
