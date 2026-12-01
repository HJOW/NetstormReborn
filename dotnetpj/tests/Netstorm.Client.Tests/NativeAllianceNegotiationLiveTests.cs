using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 Player 기록과 고정 Carrier F의 동맹 요청·파기 연결을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 세션의 동맹 협상과 실제 대여를 검사한다.</summary>
public sealed class NativeAllianceNegotiationLiveTests
{
    /// <summary>고정 수신이 같은 패킷을 방송하고 현재 Player 동맹과 안내를 갱신한다.</summary>
    [Fact]
    public void FixedAllianceNegotiationUsesCurrentPlayerAndPacket()
    {
        var game = new ClientGameplayGlobals(); var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux);
        var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(), sharedGameplay: game, pool: storage.Pool);
        try
        {
            var participation = new RawPlayerParticipation(OriginalEdition.Patch1078, session.PlayerRecords, session.Alliances, session.HiddenPlayers, new(), new());
            BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x2c), 123u);
            var sent = new List<byte[]>(); var tells = new List<string>(); var notices = new List<(uint, uint, uint)>();
            session.BindFixedAlliancePackets(participation, new()
            {
                Boss = () => true, Broadcast = packet => sent.Add(packet.ToArray()), IgnoredSubscriber = id => { Assert.Equal(123u, id); return false; },
                Tell = tells.Add, Status = (kind, first, second) => notices.Add((kind, first, second)),
            });
            using var runtime = HostMissionRuntime.Create(session, storage);
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
            NativeCarrierPacketReceivers.Install(dispatch, game, storage); using var lease = dispatch.Registrations.BindSession(session);
            NativeCarrierPacketReceivers.Bind(dispatch, 0x77); NativeCarrierPacketReceivers.Bind(dispatch, 0x79);
            byte[] request = [1, 0x50, 6, 0, 2, 1]; dispatch.SnapshotReceiver(0x77)!.Invoke(99, null, request);
            Assert.Equal(request, Assert.Single(sent)); Assert.StartsWith("AllianceRequested(", Assert.Single(tells));
            participation.AddAlly(2, 3); participation.AddAlly(3, 2); byte[] broken = [1, 0x60, 6, 0, 2, 3];
            dispatch.SnapshotReceiver(0x79)!.Invoke(99, null, broken); Assert.Equal(0u, session.Alliances[2 * 9 + 3]); Assert.Equal(0u, session.Alliances[3 * 9 + 2]);
            Assert.Equal(broken, sent[1]); Assert.Equal((8u, 2u, 3u), Assert.Single(notices)); Assert.False(game.RuntimeCallActive(session));
            lease.Detach(); runtime.Dispose(); Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x77, 99, null, request));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
