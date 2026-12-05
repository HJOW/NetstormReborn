using Netstorm.Client.Host;
using Netstorm.Core.Display;

// 전체화면 가장자리 스크롤의 제품 적용 경계다.
namespace Netstorm.Client.Input;

/// <summary>
/// 원문004d65de~004d67ad의 가장자리 스크롤 판정·가속을 실제 Session 카메라 목표에 적용한다.
/// 사용법: 제품 프레임이 현재 커서·화면·옵션을 <see cref="EdgeScrollInput"/>로 만들고 이 클래스의 정적
/// <see cref="Apply"/>에 같은 <see cref="EdgeScrollController"/>와 경과 시간을 넘기면, 이동량이 0이 아닐 때만
/// <see cref="HostSession.RequestCameraDelta"/>로 현재 목표를 갱신하고 참을 돌려준다.
/// 2026-12-05 R5-5a에서 구 실행기 제거(D2) 뒤 끊긴 가장자리 스크롤의 제품 결선을 복원하려고 추가했다.
/// 근거: docs/exe/edge-scroll.md의 "이동량 = 자른(속도 × 방향)을 카메라 객체 497e00에 넘긴다"와
/// cpppj RawCameraPan.RequestCameraDelta(497e00)다. 컨트롤러 자체 판정/속도 곡선은 기존 2026-09-29 구현을 그대로 쓴다.
/// </summary>
public static class NativeEdgeScroll
{
    /// <summary>
    /// 이번 프레임의 이동량을 실제 카메라 목표에 적용한다.
    /// </summary>
    /// <param name="controller">가속 시간을 이어 가는 같은 장기 컨트롤러다. 호출 사이에 값을 새로 만들지 않는다.</param>
    /// <param name="session">현재 미션 Session이며 같은 실제 Renderer 목표와 재구성 수를 빌린다.</param>
    /// <param name="screenHeight">원문497e00이 목표 y 보정에 쓰는 현재 화면 높이다. 지도 영역 높이가 아니다.</param>
    /// <param name="input">현재 커서·화면·옵션·버튼·팝업 상태다.</param>
    /// <param name="deltaSeconds">지난 프레임 이후 경과 초이며 음수는 0으로 본다.</param>
    /// <returns>실제 이동 요청을 했으면 참이다. 조건 불충족이나 자른 이동량0은 거짓이다.</returns>
    public static bool Apply(EdgeScrollController controller, HostSession session, int screenHeight, in EdgeScrollInput input, double deltaSeconds)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(session);
        // 원문은 double 이동량을 정수로 자른 뒤 카메라 목표에 넘긴다. 음수도 0 방향으로 자른다.
        (double x, double y) = controller.Update(input, deltaSeconds);
        int dx = (int)Math.Truncate(x), dy = (int)Math.Truncate(y);
        if (dx == 0 && dy == 0) return false;
        session.RequestCameraDelta(dx, dy, screenHeight);
        return true;
    }
}
