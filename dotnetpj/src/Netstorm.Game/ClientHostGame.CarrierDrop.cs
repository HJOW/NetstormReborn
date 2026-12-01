using Netstorm.Core.Original;

// checkpoint 뒤 건설 확정과 운반물 배치가 같은 실제 Game Session을 사용하도록 준비한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Editor의 실제 건설 요청과 운반물 투하 장치를 준비한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>정상 완료된 checkpoint의 같은 세션에 건설 확정·요청과 CarrierDrop을 순서대로 설치한다.</summary>
    /// <remarks>선택·비용 창·회피 및 재생 객체는 별도 실제 UI/재생 단계에서 연결한다.</remarks>
    public void PrepareNativeCarrierDropWorld()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("운반물 준비의 실제 Session 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_gameplay.RequireSession(), session)
            || !session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException("운반물 준비의 같은 완료 checkpoint와 Runtime 필요");

        // 건설 통지의 실제 owner를 공유하고 요청 전에 확정 본체를 설치한다.
        session.BuildConstructionConfirmWorldDevices(_surfaceGlobals.Construction, new ConstructionReplayEffects());
        session.BuildConstructionRequestWorldDevices(_surfaceGlobals.Construction);
        session.BuildConstructionCommandWorldDevices();
        // 서버의 주문 명령은 같은 실제 입력 큐로 보내며 나머지 UI 효과는 선택될 때까지 명시 경계로 둔다.
        session.BuildCarrierDropWorldDevices(new CarrierDropPresentation
        {
            Queue = (command, type, flags) => _driver.Input.PushCommand(command, unchecked((int)type), unchecked((int)flags)),
        });
    }
}
