using Netstorm.Core.Original;

// 장기 Dude의 큰 이동/출입구만 현재 실제 Session과 전체 Runtime에 연결한다.
namespace Netstorm.Client;

/// <summary>장기 본문이 짧은 Session을 소유하지 않는 실제 현재 함수 공개다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>Storage가 약하게 빌리는 같은 Client 수명의 묶음이다.</summary>
    private RawSurfaceDudeBindings? _nativeDudeBindings;
    /// <summary>첫 장치 설치에서 현재 조회/대여만 결합하며 게임 값은 쓰지 않는다.</summary>
    public void BindNativeDudeDevices()
    {
        if (_nativeDudeBindings is not null) return;
        var bindings = new RawSurfaceDudeBindings
        {
            Pin = () => Gameplay.PinCurrentRuntime(Gameplay.RequireSession()), MovementType = type => Gameplay.RequireSession().PriestWorld.MovementProcessType(type),
            Entrance = sid => { var point = Gameplay.RequireSession().WorldDudeNotice.ResidencePoint(sid); return new(point.X, point.Y); },
            Move = (sid, point, quickly) => Gameplay.RequireSession().WorldDudeNotice.Move(sid, (point.X, point.Y), quickly),
        };
        Storage.BindDudeRuntime(bindings); _nativeDudeBindings = bindings;
    }
}
