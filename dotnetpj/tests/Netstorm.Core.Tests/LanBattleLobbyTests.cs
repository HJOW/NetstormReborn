using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 LanBattleLobbyTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>루프백 TCP로 LAN 대기실의 명단·시작·거부·이탈을 검사한다. 2026-12-23 DN 2.396에서 추가했다.</summary>
public sealed class LanBattleLobbyTests
{
    /// <summary>게임 자료 대신 주는 Player 9칸이다.</summary>
    private static readonly byte[] Players = new byte[9 * 180];

    /// <summary>현재 비어 있는 루프백 포트를 고른다.</summary>
    private static uint FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    /// <summary>벽 시각을 주는 대기실 하나를 만든다.</summary>
    private static LanBattleLobby Create(Func<double>? now = null)
    {
        var watch = Stopwatch.StartNew();
        return new LanBattleLobby(now ?? (() => watch.Elapsed.TotalSeconds), () => Players);
    }

    /// <summary>조건이 참이 될 때까지 모든 대기실을 돌린다. 5초를 넘기면 실패한다.</summary>
    private static void Drive(Func<bool> done, params LanBattleLobby[] lobbies)
    {
        var watch = Stopwatch.StartNew();
        // 비동기 접속과 수신이 여러 Poll에 걸리므로 반복한다.
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), "LAN 대기실 진행 시간 초과: "
                + string.Join(" / ", lobbies.Select(lobby => lobby.Error + " " + lobby.Participants.Count)));
            // 각 대기실의 송수신을 한 번씩 진행한다.
            foreach (LanBattleLobby lobby in lobbies) lobby.Poll();
            Thread.Sleep(5);
        }
    }

    /// <summary>두 참가자가 들어온 명단이 모두 같고, 시작하면 셋 다 같은 전투 식별자·경로를 받는다.</summary>
    [Fact]
    public void RosterAndStartAgreeOnAllThreePeers()
    {
        uint port = FreePort();
        using var host = Create();
        using var first = Create();
        using var second = Create();
        host.Host(11, "Alpha"u8, port, 6799, 0x1234);
        first.Join(22, "Beta"u8, "127.0.0.1", port, 6801);
        Drive(() => host.Participants.Count == 2 && first.Participants.Count == 2, host, first);
        second.Join(33, "Gamma"u8, "127.0.0.1", port, 6802);
        Drive(() => host.Participants.Count == 3 && first.Participants.Count == 3 && second.Participants.Count == 3, host, first, second);
        Assert.Equal(new byte[] { 0, 1, 2 }, second.Participants.Select(participant => participant.Slot).ToArray());
        Assert.Equal("Beta", Encoding.ASCII.GetString(second.Participants[1].Name));
        Assert.Equal("127.0.0.1:6801", second.Participants[1].Address);
        Assert.Null(host.TakeBattle());

        host.Start();
        LanLobbyBattle? hostBattle = null, firstBattle = null, secondBattle = null;
        Drive(() =>
        {
            hostBattle ??= host.TakeBattle();
            firstBattle ??= first.TakeBattle();
            secondBattle ??= second.TakeBattle();
            return hostBattle is not null && firstBattle is not null && secondBattle is not null;
        }, host, first, second);

        Assert.True(hostBattle!.Host);
        Assert.False(firstBattle!.Host);
        Assert.Equal(0x1234u, secondBattle!.BattleId);
        Assert.Equal(6799u, firstBattle.GamePort);
        Assert.Equal(127, firstBattle.ServerAddress[4]);
        Assert.Equal(1, firstBattle.ServerAddress[7]);
        Assert.Equal(0x1a, hostBattle.Zone[1]);
        Assert.Equal(15 + 3 * 71, hostBattle.Zone.Length);
        // 세 쪽의 광고 포트 목록이 같다.
        foreach (LanLobbyBattle battle in new[] { hostBattle, firstBattle, secondBattle })
            Assert.Equal(new LanBattleRoute[] { new(11, 6799), new(22, 6801), new(33, 6802) }, battle.Routes.Entries);
    }

    /// <summary>같은 Fort ID는 사유를 받고 거부되며 주최 명단은 그대로다.</summary>
    [Fact]
    public void DuplicateFortIdIsRejectedWithReason()
    {
        uint port = FreePort();
        using var host = Create();
        using var same = Create();
        host.Host(11, "Alpha"u8, port, 6799, 7);
        same.Join(11, "Copy"u8, "127.0.0.1", port, 6801);
        Drive(() => same.Failed, host, same);
        Assert.Equal("동일한 Fort ID가 이미 참가했습니다.", same.Error);
        Assert.Single(host.Participants);
        Assert.False(host.Failed);
    }

    /// <summary>대기 중에 나간 참가자는 주최와 남은 참가자 명단에서 빠지고 다시 들어올 수 있다.</summary>
    [Fact]
    public void LeavingBeforeStartRemovesTheParticipantAndAllowsRejoin()
    {
        uint port = FreePort();
        using var host = Create();
        using var stay = Create();
        var leave = Create();
        host.Host(11, "Alpha"u8, port, 6799, 7);
        stay.Join(22, "Beta"u8, "127.0.0.1", port, 6801);
        Drive(() => host.Participants.Count == 2, host, stay);
        leave.Join(33, "Gamma"u8, "127.0.0.1", port, 6802);
        Drive(() => host.Participants.Count == 3 && stay.Participants.Count == 3, host, stay, leave);
        leave.Dispose();
        Drive(() => host.Participants.Count == 2 && stay.Participants.Count == 2, host, stay);
        using var again = Create();
        again.Join(33, "Gamma"u8, "127.0.0.1", port, 6802);
        Drive(() => host.Participants.Count == 3 && again.Participants.Count == 3, host, stay, again);
        Assert.Equal((byte)2, again.Participants[2].Slot);
    }

    /// <summary>주최가 닫으면 참가자는 연결 끊김으로 실패한다.</summary>
    [Fact]
    public void ClosingTheHostFailsTheClient()
    {
        uint port = FreePort();
        var host = Create();
        using var client = Create();
        host.Host(11, "Alpha"u8, port, 6799, 7);
        client.Join(22, "Beta"u8, "127.0.0.1", port, 6801);
        Drive(() => client.Participants.Count == 2, host, client);
        host.Dispose();
        Drive(() => client.Failed, client);
        Assert.Null(client.TakeBattle());
    }

    /// <summary>아무도 없는 주소의 접속은 30초 시간 초과나 끊김 문장으로 끝난다.</summary>
    [Fact]
    public void JoiningNothingFails()
    {
        double now = 100;
        using var client = Create(() => now);
        client.Join(22, "Beta"u8, "127.0.0.1", FreePort(), 6801);
        var watch = Stopwatch.StartNew();
        // 접속 거부가 늦게 오는 OS에서는 벽 시각을 넘겨 시간 초과로 끝낸다.
        while (!client.Failed && watch.Elapsed < TimeSpan.FromSeconds(5))
        {
            client.Poll();
            now += 0.5;
            Thread.Sleep(5);
        }

        Assert.True(client.Failed);
    }

    /// <summary>이름·포트·ID 범위는 소켓을 열기 전에 거부한다.</summary>
    [Fact]
    public void InvalidArgumentsAreRejectedBeforeOpening()
    {
        using var lobby = Create();
        Assert.Throws<ArgumentException>(() => lobby.Host(1, ""u8, 6800, 6799, 1));
        Assert.Throws<ArgumentException>(() => lobby.Host(1, new byte[32], 6800, 6799, 1));
        Assert.Throws<ArgumentException>(() => lobby.Host(0, "A"u8, 6800, 6799, 1));
        Assert.Throws<ArgumentException>(() => lobby.Host(1, "A"u8, 6799, 6799, 1));
        Assert.Throws<ArgumentException>(() => lobby.Join(1, "A"u8, "8.8.8.8", 6800, 6799));
    }

    /// <summary>광고 경로는 중복·범위 밖을 거부하고 없는 ID에는 원래 포트를 돌려준다.</summary>
    [Fact]
    public void RoutesValidateAndResolve()
    {
        var routes = new LanBattleRoutes([(9, 6801), (3, 6802)]);
        Assert.Equal([3u, 9u], routes.Entries.Select(route => route.Subscriber).ToArray());
        Assert.Equal(6801u, routes.Resolve(9, 1));
        Assert.Equal(0xffffffffu, routes.Resolve(4, 0xffffffff));
        Assert.Throws<ArgumentException>(() => new LanBattleRoutes([(1, 1), (1, 2)]));
        Assert.Throws<ArgumentException>(() => new LanBattleRoutes([(0, 1)]));
        Assert.Throws<ArgumentException>(() => new LanBattleRoutes([(1, 65536)]));
    }
}
