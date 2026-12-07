using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 전체화면에서 커서가 화면 끝에 닿으면 같은 실제 카메라 목표를 옮긴다.
namespace Netstorm.Client.Host;

/// <summary>
/// AGENTS.md의 전체화면 가장자리 스크롤 요구를 제품 프레임에 연결한다.
/// 사용법: <see cref="Update"/>가 마우스 상태를 갱신한 뒤 미션 Session이 있으면 매 프레임
/// <see cref="ApplyNativeEdgeScrollFrame"/>을 부르고, 여기서 옵션·전체화면·커서·가속을 <see cref="EdgeScrollInput"/>으로
/// 조립해 <see cref="NativeEdgeScroll.Apply"/>로 카메라 목표를 갱신한다.
/// 2026-12-05 R5-5a에서 추가했다. 구 실행기 제거(D2) 뒤 <see cref="Netstorm.Core.Display.EdgeScrollController"/>와
/// 원문 RequestCameraDelta(497e00)는 있었지만 제품 루프 호출자가 없었으므로 같은 실제 장치로 잇는다.
/// 근거: docs/exe/edge-scroll.md(속도 곡선·1픽셀 가장자리·전체화면 한정·팝업/드래그 제외).
/// </summary>
public sealed partial class ClientHostGame
{
    /// <summary>가속 시간을 프레임 사이에 이어 가는 같은 장기 컨트롤러다. 설정 변경은 매 프레임 MaxSpeed만 갱신한다.</summary>
    private readonly EdgeScrollController _edgeScroll = new();

    /// <summary>
    /// 현재 포인터·화면·옵션으로 가장자리 스크롤을 한 프레임 진행한다.
    /// </summary>
    /// <param name="session">현재 미션 Session이며 같은 실제 카메라 목표를 빌린다.</param>
    /// <param name="gameTime">경과 시간을 얻는 현재 프레임 시각이다.</param>
    /// <remarks>
    /// 전체화면 여부는 현재 화면 플래그의 FullScreen만 본다. DN 창 모드는 테두리가 있으므로 원문의 "창 테두리 오프셋 0"
    /// 조건을 만족하지 않는다. 위쪽 가장자리 예외는 현재 ESC 게임 메뉴가 상단에 상주하지 않으므로 막지 않고,
    /// 모달/팝업은 현재 공통 트리의 대화 수로 판정한다. 이동량은 <see cref="NativeEdgeScroll"/>가 정수로 자른다.
    /// </remarks>
    private void ApplyNativeEdgeScrollFrame(HostSession session, GameTime gameTime)
    {
        HostStartupScene? startup = _startup;
        if (startup is null) return;
        // 원문 setup.cfg 기본값은 켜짐 1이며 없는 설정 파일에서도 같은 기본을 쓴다.
        int enabled = 1, speed = EdgeScrollController.DefaultMaxSpeed;
        startup.Configuration.ReadInt("edgeScroll", ref enabled);
        startup.Configuration.ReadInt("edgeScrollSpeed", ref speed);
        _edgeScroll.MaxSpeed = speed;
        Rectangle client = Window.ClientBounds;
        MouseState mouse = Mouse.GetState();
        KeyboardState keyboard = Keyboard.GetState();
        var input = new EdgeScrollInput(
            mouse.X, mouse.Y, Math.Max(1, client.Width), Math.Max(1, client.Height),
            enabled != 0, (_driver.Screen.Flags & ScreenMode.FullScreen) != 0,
            mouse.LeftButton == ButtonState.Pressed && !_longPressPump.HidesLeft,
            keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift),
            (_mainMenu?.Tree.LifeState.CurrentDialog ?? 0) != 0,
            // 현재 제품에는 상단에 상주하는 원문 게임 메뉴 막대가 없으므로 위쪽 스크롤을 막지 않는다.
            false);
        // 처음 프레임의 긴 적체가 화면을 크게 뛰게 하지 않도록 실제 원문 한 프레임 안쪽으로 제한한다.
        double seconds = Math.Clamp(gameTime.ElapsedGameTime.TotalSeconds, 0, 0.1);
        _ = NativeEdgeScroll.Apply(_edgeScroll, session, _driver.Screen.Height, input, seconds);
    }
}
