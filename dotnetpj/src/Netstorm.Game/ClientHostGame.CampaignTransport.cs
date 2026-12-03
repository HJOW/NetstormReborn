using Netstorm.Net;

// 제품 Game의 현재 장기 소유자를 실제 내부 미션 수송에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Game의 복합 수송 생성과 분배기 설치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Player·시계·Registry를 사용하는 내부 수송을 만들거나 같은 수송에 재결합한다.</summary>
    public CompositeMissionTransport CreateNativeCampaignTransport(MissionNetwork? existing = null)
    {
        return ClientCampaignTransport.Make(_gameplay, _connections, _surfaceGlobals, _chatWindowGlobals,
            ReceiveNativePacketChat, _surfaceGlobals.Storage.AssertDisplay, NativeConnectionActivityHooks(), _challenge,
            CompositeTransportRole.InternalMission, _clientClock.Clock, () => _clock.Milliseconds,
            (outgoing, connection, packet, length) => PacketRecordOwner.Write(outgoing, connection, packet, length), existing,
            installCurrentDefaults: InstallClientPacketDefaults);
    }

    /// <summary>현재 Game의 세션에 실제 내부 수송을 생성하거나 재결합해 같은 런타임 수명으로 대여한다.</summary>
    public CompositeMissionTransport BindNativeCampaignTransport(HostSession session, HostMissionRuntime runtime, MissionNetwork? existing = null)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(runtime);
        if (!ReferenceEquals(session.Gameplay, _gameplay) || !ReferenceEquals(session.Connections, _connections)
            || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool) || !ReferenceEquals(runtime.Session, session)
            || !ReferenceEquals(runtime.Storage, _surfaceGlobals.Storage))
            throw new ArgumentException("현재 Game·Session·Runtime의 실제 소유자 불일치");
        var transport = CreateNativeCampaignTransport(existing);
        try { session.BindCampaignTransport(transport, runtime); return transport; }
        catch { if (existing?.Composite is null) transport.Dispose(); throw; }
    }
}
