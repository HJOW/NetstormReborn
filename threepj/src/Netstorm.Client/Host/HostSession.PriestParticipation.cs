using Netstorm.Core.Original;

// Login/카메라/참여 소비자가 실제 Game과 같은 장기 사제 조회/상태를 사용한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession의 Find/RefreshPriestParticipation Native 호출 부모다.</summary>
public sealed partial class HostSession
{
    /// <summary>미설치/반납을 거부하고 같은 실제 목록/9DWORD/풀의 장기 본체만 빌린다.</summary>
    private RawPriestParticipation CurrentPriestParticipation()
    {
        RequireWorldEffectLifetime(); RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("사제 참여의 실제 Native 저장소 필요");
        RawPriestParticipation body = storage.PriestParticipation();
        if (!ReferenceEquals(body.Pool, Pool) || !ReferenceEquals(body.Priests.GetPriests(), PriestState.Priests.GetPriests())
            || !ReferenceEquals(body.Priests.GetOwnerState(), PriestState.Priests.GetOwnerState())) throw new InvalidOperationException("사제 참여의 같은 실제 풀/목록/9DWORD 필요");
        return body;
    }
    /// <summary>현재 같은 World의 live/Carrier/Altar 참여 대상을 조회한다.</summary>
    public uint FindPriestParticipation(uint owner) => CurrentPriestParticipation().Find(owner);
    /// <summary>현재 같은 World의 참여 결과를 실제 공유9DWORD에 반영한다.</summary>
    public void RefreshPriestParticipation(uint owner) => CurrentPriestParticipation().Refresh(owner);
}
