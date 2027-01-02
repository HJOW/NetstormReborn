using Netstorm.Net;

// 실제 Session과 현재 Runtime이 같은 복합 수송을 대여한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Session의 실제 수송 대여 및 명시 반납 경계다.</summary>
public sealed partial class HostSession
{
    /// <summary>이번 Session이 소유한 같은 실제 수송 서비스다.</summary>
    private CampaignTransportServices? _campaignTransport;
    /// <summary>현재 Session이 실제 수송 서비스를 대여 중인지 조회한다. 미연결 시 예외 없이 거짓을 돌려준다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 제품 프레임 패킷 폴링 진입 판정을 위해 추가했다.</remarks>
    public bool HasCampaignTransport => _campaignTransport is not null;
    /// <summary>연결된 실제 서비스만 빌린다.</summary>
    public CampaignTransportServices CampaignTransport => _campaignTransport ?? throw new InvalidOperationException("현재 Session의 실제 수송 미연결");
    /// <summary>적재 전 같은 현재 Runtime과 Registry의 수송을 단일 Session에 연결한다.</summary>
    public void BindCampaignTransport(CompositeMissionTransport transport, HostMissionRuntime runtime)
    {
        ArgumentNullException.ThrowIfNull(transport); ArgumentNullException.ThrowIfNull(runtime);
        if (_campaignTransport is not null || NativeLoaded || EditorWorldLoading || EditorWorldLoaded || PlayerRecordViewsReleased)
            throw new InvalidOperationException("현재 Session의 수송 대여 시점 또는 중복 오류");
        if (runtime.Released || !ReferenceEquals(runtime.Session, this) || !ReferenceEquals(runtime.Storage.Pool, Pool)
            || !ReferenceEquals(Gameplay.RequireSession(), this) || !ReferenceEquals(transport.Registry, Connections.Registry))
            throw new ArgumentException("현재 Session·Runtime·수송 Registry 불일치");
        _campaignTransport = new CampaignTransportServices(transport, runtime);
    }
    /// <summary>현재 Session의 등록을 복구하고 동일 수송 대여를 반납한다.</summary>
    public void DetachCampaignTransport()
    {
        _campaignTransport?.Dispose(); _campaignTransport = null;
    }
}
