// 실제 장기 사제 목록/9DWORD와 현재 역할을 동일 참여 본체에 한 번 결합한다.
namespace Netstorm.Core.Original;

/// <summary>RawSurfaceDaisDeletion.cpp의 Native PriestParticipation 소유 경계다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>짧은 Session보다 오래 사는 실제 참여 조회기다.</summary>
    private RawPriestParticipation? _priestParticipation;
    /// <summary>Native의 같은 목록/표/Carrier/타입 주소만 빌리며 조회 자체는 Find/Refresh를 실행하지 않는다.</summary>
    public RawPriestParticipation PriestParticipation()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("장기 사제 참여의 Native 판본 계약");
        if (_priestParticipation is null)
        {
            _priestDeletionState.SharedPriests = SidLists.Priests; _priestDeletionState.SharedOwnerState = PriestOwnerState;
            RawGameAuxState roles = GameAux();
            _priestParticipation = new(Pool, Hash, Types, _priestDeletionState, CarrierPre(), new() { PriestType = roles.PriestTypeBox, AltarType = roles.AltarTypeBox, DaisType = roles.DaisTypeBox });
        }
        return _priestParticipation;
    }
}
