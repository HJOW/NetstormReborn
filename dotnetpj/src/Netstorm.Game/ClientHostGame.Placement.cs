// checkpoint 뒤 실제 게임 배치가 같은 실제 Session의 건설 배치 본체를 사용하도록 준비한다.
namespace Netstorm.Client.Host;

// 기존 Editor의 실제 게임 배치 장치를 준비한다. 농지 전용 파이프라인으로 대신하지 않는다. 2026-12-02 H-1f1b23에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>정상 완료된 checkpoint의 같은 세션에 실제 게임 배치 본체를 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 Placement 단계에서 원문 위치(여섯 중 다섯째)에 호출한다. 취소·배치 본체는 같은 실제 Native 공장·HP·소유자·SP와 공간을 쓰고, 비용·환불·안내는 실제 게임 전송·메뉴 장치를 쓴다. 선행 Builder 단계가 미리 준비한 취소·배치는 다시 만들지 않고 같은 owner임을 확인한 뒤 빌린다. 전체 게임 배치 파이프라인도 같은 장기 owner에서 준비한다. 2026-12-02 H-1f1b23에서 추가됐다.</remarks>
    public void PrepareNativePlacementWorld()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("배치 준비의 실제 Session 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_gameplay.RequireSession(), session)
            || !session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException("배치 준비의 같은 완료 checkpoint와 Runtime 필요");
        ClientConstructionGlobals owner = _surfaceGlobals.Construction;
        if (!session.ConstructionFailureWorldReady) session.BuildConstructionFailureWorldDevices(owner);
        else if (!ReferenceEquals(session.WorldConstructionFailure, owner.FailureWorld())) throw new ArgumentException("배치 준비의 같은 실제 Client owner 필요");
        if (!session.ConstructionPlaceWorldReady) session.BuildConstructionPlaceWorldDevices(owner, NativeConstructionFinancial());
        // 농지 전용 파이프라인이 아닌 실제 게임 배치 파이프라인을 같은 장기 owner에서 준비한다.
        _ = owner.PlacementPipeline();
    }
}
