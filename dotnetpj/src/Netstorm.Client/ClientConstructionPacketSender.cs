using Netstorm.Core.Original;
using Netstorm.Net;

// 건설 환불과 취소를 현재 Client 연결의 실제 가변 패킷 송신으로 전달한다.
namespace Netstorm.Client;

/// <summary>원문 건설의 6c·2f 패킷과 대상 연결을 같은 Client 수명으로 묶는다.</summary>
public static class ClientConstructionPacketSender
{
    /// <summary>현재 실제 서버 채널9에 로컬 건설 요청을 보낸다.</summary>
    public static void SendRequest(ClientGameplayGlobals game, ClientSurfaceGlobals surface, ClientConnectionGlobals connections, uint destination, byte[] packet)
    {
        if (destination != 9) throw new ArgumentOutOfRangeException(nameof(destination), "건설 요청의 서버 채널 오류");
        ArgumentNullException.ThrowIfNull(packet); Send(game, surface, connections, destination, packet);
    }
    /// <summary>현재 Player 대상에 실제 환불 패킷을 보낸다.</summary>
    public static void SendMoney(ClientGameplayGlobals game, ClientSurfaceGlobals surface, ClientConnectionGlobals connections, uint player, ConstructionMoneyNotice notice)
        => Send(game, surface, connections, player, RawConstructionFailurePackets.WriteMoney(notice));

    /// <summary>현재 Player 대상에 실제 배치 취소 패킷을 보낸다.</summary>
    public static void SendReject(ClientGameplayGlobals game, ClientSurfaceGlobals surface, ClientConnectionGlobals connections, uint player, ConstructionRejectNotice notice)
        => Send(game, surface, connections, player, RawConstructionFailurePackets.WriteReject(notice));

    /// <summary>원문 70h 예약을 한 번 만들고 대상 또는 나머지 Player에게 같은 가변 패킷을 보낸다.</summary>
    public static void SendTell(ClientGameplayGlobals game, ClientSurfaceGlobals surface, ClientConnectionGlobals connections, uint player, ReadOnlyMemory<byte> section, bool others)
    {
        ArgumentNullException.ThrowIfNull(surface);
        byte[] packet = RawRemoteTellPacket.Write(section, surface.Storage.AssertDisplay, others ? 0x4fbu : 0x4efu);
        if (!others) { Send(game, surface, connections, player, packet); return; }
        // 앞 대상의 관찰기가 바꾼 같은 패킷을 다음 현재 대상에도 전달한다.
        for (uint recipient = 1; recipient < 9; recipient++) if (recipient != player) Send(game, surface, connections, recipient, packet);
    }

    /// <summary>같은 실제 Source를 호출 동안 유지하고 현재 Player 및 Registry 관문을 통과한다.</summary>
    private static void Send(ClientGameplayGlobals game, ClientSurfaceGlobals surface, ClientConnectionGlobals connections, uint player, byte[] packet)
    {
        ArgumentNullException.ThrowIfNull(game); ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(connections);
        if (!ReferenceEquals(surface.Gameplay, game) || !ReferenceEquals(connections.LocalState.Gameplay, game))
            throw new ArgumentException("건설 송신의 같은 Client 소유자 필요");
        var registry = connections.Registry; var slots = registry.Cleanup().Transceivers;
        uint token = player < slots.Length ? slots[player] : 0;
        using NativeBattleSource? source = token == 0 ? null : connections.PacketSources.Resolve(registry.Node(token))
            ?? throw new InvalidOperationException("건설 송신의 실제 Source 수명 미공개");
        _ = registry.SendMutableNative(unchecked((int)player), packet, game.PlayerRecords.Records, surface.Storage.AssertDisplay);
    }
}
