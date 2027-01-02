// 원문 UberGump의 AI/간헐천 일반 명령을 현재 미션 Session에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>
/// R4-5d의 자연 입력 꼬리다. 메뉴 입력이 Guide/Gump/편집 뒤·정지 앞에서 세 명령을 현재 Session에 전달하게 한다.
/// 사용법은 제품 시작에서 `_menuInput` 조립 뒤 <see cref="BindNativeAiUtilityCommand"/>을 한 번 부르는 것이다.
/// 2026-12-05 1.790에서 cpppj UberGump.cpp 1624~1628행의 aiCommands 조립을 DN Game에 옮겼다.
/// 미션 Session이 없으면 아무 명령도 소비하지 않으며 실제 AI 메모리 쓰기는 기존 HostSession 본체가 맡는다.
/// </summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 메뉴 입력의 AI/간헐천 명령을 같은 Game의 현재 Session으로 보낸다.</summary>
    public void BindNativeAiUtilityCommand() =>
        (_menuInput ?? throw new InvalidOperationException("AI 일반 명령의 실제 메뉴 입력 없음")).AiUtilityCommand =
            input => _missionSession?.DispatchAiUtilityCommand(input) == true;
}
