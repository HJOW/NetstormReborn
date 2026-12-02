// checkpoint 뒤 같은 실제 Editor Session에 Devastation의 트리즌 장치를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Editor 설치 UI의 실제 Devastation 준비를 제공한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>완료된 checkpoint의 같은 실제 Session에 트리즌 본체를 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 첫 준비 단계에서 호출한다. 다른 주문 장치는 현재 Session factory가 선행 준비하며 이 단계는 별도 소유자나 대리 장치를 만들지 않는다.</remarks>
    public void PrepareNativeDevastationWorld()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("Devastation 준비의 실제 Session 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_gameplay.RequireSession(), session)
            || !session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException("Devastation 준비의 같은 완료 checkpoint와 Runtime 필요");
        session.BuildBombTreasonWorldDevices();
    }
}
