using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 전투방의 현재 Master·연결·캐시 재조회 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>NativeMetaConnectedState.cpp의 State33 본체를 검사한다.</summary>
public sealed class ClientMetaPeerStateTests
{
    /// <summary>서로 구분되는 현재 상태와 실제 CS·Player를 준비한다.</summary>
    private static (ClientMetaConnectedGlobals Globals, ClientChallengeGlobals Challenge, PlayerWorldState Player) Scene()
    {
        var state = new LocalMissionStateStorage { Current = new byte[144], Next = new byte[144] }; state.Next.Span.Fill(0xa5);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 33);
        var globals = new ClientMetaConnectedGlobals { State = state, MetadataMode = new(), Connected = new(), Notified = new() { Value = 1 },
            PeerIndex = new(), PeerValue = new(), Battle = new(), Seat = new(), GamePort = new() { Value = 6799 } };
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        return (globals, challenge, new PlayerWorldState { PlayerKnown = 1, BattleOwner = 1 });
    }

    /// <summary>서버 PC의 방장이 127.0.0.1로 알려지면 다른 PC의 참가자는 서버 주소로 접속한다.</summary>
    /// <param name="address">참가자 기록의 주소다.</param>
    /// <param name="server">서버 연결(11)의 IPv4다. 빈칸이면 연결 전이다.</param>
    /// <param name="expected">접속할 주소다.</param>
    /// <remarks>2026-12-28 2.493 두 컴퓨터 메타 전투에서 추가했다.</remarks>
    [Theory]
    [InlineData("127.0.0.1\0\0", "172.30.1.2", "172.30.1.2")]
    [InlineData("127.0.0.1", "127.0.0.1", "127.0.0.1")]
    [InlineData("127.0.0.1", "", "127.0.0.1")]
    [InlineData("127.0.0.10", "172.30.1.2", "127.0.0.10")]
    [InlineData("192.168.0.7", "172.30.1.2", "192.168.0.7")]
    public void LoopbackMasterUsesServerAddress(string address, string server, string expected)
    {
        byte[] record = new byte[20];
        if (server.Length != 0) { record[0] = 2; System.Net.IPAddress.Parse(server).GetAddressBytes().CopyTo(record, 4); }
        Assert.Equal(expected, ClientMetaPeerState.ReachableMaster(address, record));
    }

    /// <summary>Challenge 연결이 끊기면 번역과 표시 뒤 다음 상태3만 쓴다.</summary>
    [Fact]
    public void LostChallengePreservesActualProgressOrder()
    {
        var (g, challenge, player) = Scene(); var calls = new List<string>();
        var hooks = new ClientMetaPeerHooks { Open = id => { Assert.Equal(11u, id); calls.Add("open"); return false; },
            Translate = text => { calls.Add("translate"); return text; }, Progress = _ => calls.Add("progress") };
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaPeerState.Run(g, challenge, player, hooks));
        Assert.Equal(["open", "translate", "progress"], calls); Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
        Assert.Equal(0xa5, g.State.Next.Span[4]);
    }

    /// <summary>자기 참가자가 아직 알려지지 않으면 다음 상태나 게임 연결을 건드리지 않는다.</summary>
    [Fact]
    public void UnknownPlayerDoesNotScheduleOrClose()
    {
        var (g, challenge, player) = Scene(); player.PlayerKnown = 0;
        _ = ClientMetaPeerState.Run(g, challenge, player, new() { Open = _ => true });
        Assert.Equal(0xa5a5a5a5u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
    }

    /// <summary>전투가 없으면 대기 연결과1~9를 닫은 뒤 같은 캐시를 초기화한다.</summary>
    [Fact]
    public void NoBattleClosesPeersBeforeCacheInvalidation()
    {
        var (g, challenge, player) = Scene(); var calls = new List<uint>();
        var hooks = new ClientMetaPeerHooks { Open = _ => true, ClosePending = () => calls.Add(0), CloseConnection = id => { Assert.Equal(0u, g.PeerIndex.Value); calls.Add(id); } };
        _ = ClientMetaPeerState.Run(g, challenge, player, hooks);
        Assert.Equal(Enumerable.Range(0, 10).Select(value => (uint)value), calls);
        Assert.Equal(uint.MaxValue, g.PeerIndex.Value); Assert.Equal(uint.MaxValue, g.PeerValue.Value);
        Assert.Equal(uint.MaxValue, g.Battle.Value); Assert.Equal(uint.MaxValue, g.Seat.Value); Assert.Equal(0u, g.Notified.Value);
        Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
    }

    /// <summary>닫기 callback이 바꾼 현재 포트와 Master 주소를 재조회하고 음수 상태도 로그인한다.</summary>
    [Fact]
    public void ChangedPeerReadsCurrentAddressAfterCloseAndNotifiesOnNegativeStatus()
    {
        var (g, challenge, player) = Scene(); var own = challenge.Participant(1); var master = challenge.Participant(2); var battle = challenge.Battle(1);
        BinaryPrimitives.WriteUInt32LittleEndian(own.Span[0xa4..], 1); BinaryPrimitives.WriteUInt32LittleEndian(own.Span[0xa8..], 3);
        BinaryPrimitives.WriteUInt32LittleEndian(battle.Span[0x38..], 2); master.Span[0x64] = 4;
        BinaryPrimitives.WriteUInt32LittleEndian(master.Span[0xa8..], 5); master.Span[0x1a0] = 11;
        var calls = new List<string>();
        var hooks = new ClientMetaPeerHooks
        {
            Open = id => { calls.Add("open" + id); return id == 11; }, ClosePending = () => calls.Add("pending"),
            CloseConnection = id => { calls.Add("close" + id); if (id == 9) { g.GamePort.Value = 7001; challenge.Participant(2).Span[0x1a0] = 42; } },
            Connect = (id, address, port) => { Assert.Equal(9u, id); Assert.Equal(7001u, port); Assert.Equal(42, address.Span[0]); calls.Add("connect"); },
            Status = id => { Assert.Equal(9u, id); calls.Add("status"); return -1; },
            SendLogin = () => { Assert.Equal(1u, g.Notified.Value); calls.Add("login"); },
        };
        Assert.Equal(2, ClientMetaPeerState.FindMaster(challenge, 1)); _ = ClientMetaPeerState.Run(g, challenge, player, hooks);
        Assert.Equal(["open11", "pending", "close1", "close2", "close3", "close4", "close5", "close6", "close7", "close8", "close9", "connect", "open9", "connect", "status", "login"], calls);
        Assert.Equal(2u, g.PeerIndex.Value); Assert.Equal(5u, g.PeerValue.Value); Assert.Equal(1u, g.Battle.Value); Assert.Equal(3u, g.Seat.Value);
        Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
    }

    /// <summary>Master가 없으면(-1) 연결 정리와 캐시 갱신 뒤 참가자 주소를 읽지 않고 다음33을 예약한다(CPP1549 11.01 의도적 차이, 2.407).</summary>
    [Fact]
    public void MissingMasterClosesPeersAndWaitsWithoutReadingParticipant()
    {
        var (g, challenge, player) = Scene(); BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(1).Span[0xa4..], 1); var calls = new List<uint>();
        var hooks = new ClientMetaPeerHooks { Open = _ => true, ClosePending = () => calls.Add(0), CloseConnection = id => calls.Add(id),
            Connect = (_, _, _) => throw new InvalidOperationException("master 부재에 접속하면 안 됨"), NotifyMaster = () => throw new InvalidOperationException("master 부재에 자기 master 통지 없음") };
        Assert.Equal(LocalMissionParentResult.Commit, ClientMetaPeerState.Run(g, challenge, player, hooks));
        Assert.Equal(Enumerable.Range(0, 10).Select(value => (uint)value), calls); Assert.Equal(uint.MaxValue, g.PeerIndex.Value);
        Assert.Equal(uint.MaxValue, g.PeerValue.Value); Assert.Equal(1u, g.Battle.Value); Assert.Equal(0u, g.Notified.Value);
        Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
        // 같은 부재가 이어지면 캐시가 같아 다시 닫지 않고 대기한다.
        calls.Clear(); _ = ClientMetaPeerState.Run(g, challenge, player, hooks);
        Assert.Empty(calls); Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(g.State.Next.Span));
    }

    /// <summary>master 부재 대기 뒤 새 master가 생기면 기존 원격 로그인 경로로 접속한다(CPP1549 복구, 2.407).</summary>
    [Fact]
    public void MissingMasterRecoversWhenNewMasterAppears()
    {
        var (g, challenge, player) = Scene(); var own = challenge.Participant(1); var battle = challenge.Battle(1);
        BinaryPrimitives.WriteUInt32LittleEndian(own.Span[0xa4..], 1); BinaryPrimitives.WriteUInt32LittleEndian(own.Span[0xa8..], 3);
        var connects = new List<uint>();
        var hooks = new ClientMetaPeerHooks { Open = id => id == 11, ClosePending = () => { }, CloseConnection = _ => { },
            Connect = (id, _, _) => connects.Add(id), Status = _ => 0, SendLogin = () => { } };
        _ = ClientMetaPeerState.Run(g, challenge, player, hooks); Assert.Empty(connects);
        var master = challenge.Participant(2); BinaryPrimitives.WriteUInt32LittleEndian(battle.Span[0x38..], 2); master.Span[0x64] = 4;
        BinaryPrimitives.WriteUInt32LittleEndian(master.Span[0xa8..], 5);
        _ = ClientMetaPeerState.Run(g, challenge, player, hooks);
        Assert.Equal(2u, g.PeerIndex.Value); Assert.NotEmpty(connects); Assert.All(connects, id => Assert.Equal(9u, id));
    }
}
