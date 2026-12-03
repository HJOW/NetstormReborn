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
}
