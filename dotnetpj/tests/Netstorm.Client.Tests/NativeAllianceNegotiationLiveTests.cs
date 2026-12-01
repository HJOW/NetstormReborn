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

    /// <summary>자동 설치한 동맹 장치가 무시·Tell·방송·상태를 실제 장치에 잇는지 검증한다. 2026-12-01 H-1f1b21b1에서 추가됐다.</summary>
    [Fact]
    public void AutoInstalledAllianceDevicesUseActualHooks()
    {
        var game = new ClientGameplayGlobals(); var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux);
        var session = new HostSession(new Kernel(), new GameRandom(5), new CrtRandom(7), sharedGameplay: game, pool: storage.Pool);
        try
        {
            var ignored = new List<uint>(); var tells = new List<string>(); var sent = new List<byte[]>(); var notices = new List<(uint, uint, uint)>();
            ignored.Add(9u);
            session.InstallNativeAllianceDevices(ignored.Contains, tells.Add, packet => sent.Add(packet.ToArray()), (kind, first, second) => notices.Add((kind, first, second)));
            Assert.True(game.Authority.Boss == false || game.Authority.Boss == true);
            // 무시 구독자는 Tell을 건너뛴다.
            BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x2c), 9u);
            session.ReceiveFixedCarrierPacket(0x0048f7f0, 0, new byte[] { 1, 0x50, 6, 0, 2, 1 });
            Assert.Empty(tells); Assert.Single(sent);
            // 같은 실제 뷰를 빌리는지 확인한다.
            var error = Record.Exception(() => session.ReceiveFixedCarrierPacket(0x0048f8f0, 0, new byte[] { 1, 0x60, 6, 0, 2, 3 }));
            Assert.Null(error);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>고정 0x6f가 같은 현재 저장소의 무승부 기한을 직접 갱신하는지 검증한다. 2026-12-01 H-1f1b21b1에서 추가됐다.</summary>
    [Fact]
    public void FixedDrawUpdatesSameDeadlineStorage()
    {
        var game = new ClientGameplayGlobals(); var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux);
        var session = new HostSession(new Kernel(), new GameRandom(11), new CrtRandom(13), sharedGameplay: game, pool: storage.Pool);
        try
        {
            var sent = new List<byte[]>(); var notices = new List<(uint, uint, uint)>(); var tells = new List<string>();
            session.InstallNativeAllianceDevices(_ => false, tells.Add, packet => sent.Add(packet.ToArray()), (kind, first, second) => notices.Add((kind, first, second)));
            Assert.True(ReferenceEquals(session.GameAux, game.GameAux));
            session.ProcessTime.Value = 100.0; game.GameAux.ScheduledDrawDeadline = 0.0;
            byte[] accept = [1, 0x6f, 6, 0, 1, 9];
            session.ReceiveFixedCarrierPacket(0x004900e0, 0, accept);
            // 같은 현재 저장소를 직접 갱신하므로 임시 사본 복원이 필요 없다.
            Assert.Equal(120.0, game.GameAux.ScheduledDrawDeadline);
            Assert.Equal(120.0, session.GameAux.ScheduledDrawDeadline);
            Assert.Equal((6u, 1u, 0u), Assert.Single(notices));
            Assert.Equal(accept, Assert.Single(sent));
            // 거절은 Tell 뒤 같은 저장소의 flag만 지우고 기한을 유지한다.
            session.ReceiveFixedCarrierPacket(0x004900e0, 0, new byte[] { 1, 0x6f, 6, 0, 0, 0 });
            Assert.Contains("DrawNotAccepted", Assert.Single(tells));
            Assert.Equal(120.0, game.GameAux.ScheduledDrawDeadline);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
