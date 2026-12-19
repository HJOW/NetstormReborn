using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 대본의 시작 화면 지정 명령을 현재 미션 카메라에 연결한다. 2026-12-20 2.328에서 추가했다.
// 받는 곳이 없어 $ViewSpot을 쓰는 미션(Run For It! 등)이 다른 섬을 비추며 시작했다.
namespace Netstorm.Client.Host;

/// <summary>대본 ViewSpot 명령의 게임 쪽 처리다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>ViewSpot 명령이면 문자열 좌표를 읽어 카메라를 즉시 옮긴다.</summary>
    /// <param name="input">입력 사건이다. Y에 문자열 토큰이 있다.</param>
    /// <returns>명령을 소비했으면 참이다.</returns>
    /// <remarks>근거: cpppj src/client/UberGump.cpp는 모드 관문 없이 뗌만 거르고 433ad0에 문자열을 넘긴다.</remarks>
    private bool DispatchNativeViewSpot(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != RawCameraHome.ViewSpotCommand) return false;
        if ((input.Code & InputCode.Release) != 0 || _missionSession is not { } session) return true;
        ViewSpotPoint spot = RawCameraHome.ParseViewSpot(_scriptStrings.Resolve(unchecked((uint)input.Y)));
        // Init 단계에서는 카메라의 지도 영역이 아직 없을 수 있어 먼저 설정한다.
        ConfigureMissionCameraViewport(session);
        session.Gameplay.Camera.RequestCenter(spot.X, spot.Y, _driver.Screen.Width, _driver.Screen.Height, session.LocalState.MetaRebuild);
        session.CommitCameraNow();
        PublishNativeCameraWorldView(session);
        return true;
    }
}
