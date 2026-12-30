using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawConnectionHealthTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>연결 건강 감시(cpp RawConnectionHealth)의 하트비트 간격과 무응답 판정을 고정한다. 2026-12-20 2.349에서 추가했다.</summary>
public sealed class RawConnectionHealthTests
{
    /// <summary>한 번의 감시에 필요한 현재 값과 효과 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>연결 상태 검사에 넘기는 현재 단계 값이다.</summary>
        public uint Phase = 14;
        /// <summary>서버 쪽인지 나타내는 값이다.</summary>
        public bool Server = true;
        /// <summary>게임 종료 시각과 현재 실제 시각(초)이다.</summary>
        public double End, Wall = 100;
        /// <summary>플레이어 9명의 180바이트 기록이다.</summary>
        public readonly byte[] Players = new byte[9 * 180];
        /// <summary>연결별 마지막 프레임 번호와 시각(초) 값이다.</summary>
        public readonly uint[] Frames = new uint[22], Seconds = new uint[22];
        /// <summary>호출된 장치의 순서를 적는 기록이다.</summary>
        public readonly List<string> Log = [];

        /// <summary>현재 값으로 감시를 한 번 실행한다.</summary>
        public bool Poll() => RawConnectionHealth.Poll(new ConnectionHealthGlobals
        {
            Phase = () => Phase, PhaseReconnect = () => 0, HeartbeatEnd = () => End, SetHeartbeatEnd = value => End = value,
            Server = () => Server, LocalOwner = () => 1, AutoRestart = () => 6,
            Activity = new ConnectionActivityTables(Frames, Seconds), Players = () => Players,
        }, new ConnectionHealthHooks
        {
            ConnectionExists = _ => true, WallSeconds = () => Wall, FrameWallSeconds = () => Wall, FrameNumber = () => 1000,
            SendHeartbeat = broadcast => Log.Add($"beat {broadcast}"), BattleFinished = () => false,
            Status = (kind, player) => Log.Add($"status {kind} {player}"), SaveServerFailure = () => Log.Add("save"),
        });
    }

    /// <summary>전투 상태 14가 아니면 1초 뒤로 미루기만 한다. 서버는 하트비트를 3초마다 방송하고 15초 넘게 조용한 참가자를 안내한다.</summary>
    [Fact]
    public void ServerBeatsAndReportsQuietPlayer()
    {
        var scene = new Scene { Phase = 8 };
        Assert.False(scene.Poll());
        Assert.Equal(101, scene.End);
        Assert.Empty(scene.Log);
        scene.Phase = 14;
        scene.Wall = 200;
        scene.Players[2 * 180 + 0x50] = 1;
        scene.Frames[2] = 5;
        scene.Seconds[2] = 184;
        Assert.False(scene.Poll());
        Assert.Equal(["beat True", "status 2 2"], scene.Log);
        Assert.Equal(203, scene.End);
    }

    /// <summary>참가자는 10초 간격으로 서버에 보내고, 서버가 8초 넘게 조용하면 안내, 20초를 넘으면 장애를 저장한다.</summary>
    [Fact]
    public void ClientWarnsThenSavesWhenServerIsSilent()
    {
        var scene = new Scene { Server = false, Wall = 100 };
        scene.Frames[9] = 5;
        scene.Seconds[9] = 91;
        Assert.False(scene.Poll());
        Assert.Equal(["beat False", "status 1 0"], scene.Log);
        Assert.Equal(110, scene.End);
        scene.Log.Clear();
        scene.Seconds[9] = 79;
        Assert.True(scene.Poll());
        Assert.Equal(["status 1 0", "save"], scene.Log);
    }
}
