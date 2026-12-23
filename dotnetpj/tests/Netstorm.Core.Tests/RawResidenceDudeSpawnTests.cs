using Netstorm.Core.Original;

// 거주 구역 주민 Dude 생성(00450a90)의 관문 순서와 장치 호출을 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>cpppj RunResidenceDudeSpawn과 같은 Fort·인구·공급원·플래그 관문과 생성/작업 예약을 검사한다(2026-12-24 DN 2.414, R6-04).</summary>
public sealed class RawResidenceDudeSpawnTests
{
    /// <summary>개수만 정한 실제 목록을 만든다.</summary>
    private static RawPostPopList List(uint count) => new() { Count = count };

    /// <summary>거주 구역 하나와 그 소유자를 가진 풀을 만든다.</summary>
    private static (RawSidPool Pool, int Residence) Scene(byte owner = 3, byte flags = 0)
    {
        var pool = new RawSidPool(32768, true); int residence = pool.Allocate();
        Span<byte> raw = pool.AllocatedBytes(residence); raw[11] = flags; raw[34] = owner;
        return (pool, residence);
    }

    /// <summary>호출 순서를 기록하는 장치다. born은 생성기가 돌려줄 Dude SID다.</summary>
    private static ResidenceDudeHooks Hooks(List<string> calls, int born) => new()
    {
        Entrance = source => { calls.Add("entrance:" + source); return (10.5f, 20.25f); },
        Spawn = (x, y, owner) => { calls.Add($"spawn:{x}:{y}:{owner}"); return born; },
        Task = (sid, ev, delay) => calls.Add($"task:{sid}:0x{ev:x}:{delay}"),
        Assertion = () => calls.Add("assert"),
    };

    /// <summary>Fort에서 Dude가 공급원보다 적으면 입구에 소유자의 Dude를 만들고 작업 0x5102를 지연 0으로 예약한다.</summary>
    [Fact]
    public void SpawnsAtEntranceAndSchedulesTask()
    {
        var (pool, residence) = Scene(); int born = pool.Allocate(); var calls = new List<string>();
        RawResidenceDudeSpawn.Run(pool, true, List(1), List(2), residence, Hooks(calls, born));
        Assert.Equal([$"entrance:{residence}", "spawn:10.5:20.25:3", $"task:{born}:0x5102:0"], calls);
    }

    /// <summary>Fort 밖, 인구가 공급원 이상, 거주 구역 플래그1이면 아무 장치도 부르지 않는다.</summary>
    [Fact]
    public void GatesStopBeforeAnyDevice()
    {
        var (pool, residence) = Scene(); var calls = new List<string>();
        RawResidenceDudeSpawn.Run(pool, false, List(0), List(5), residence, Hooks(calls, 0));
        RawResidenceDudeSpawn.Run(pool, true, List(5), List(5), residence, Hooks(calls, 0));
        RawResidenceDudeSpawn.Run(pool, true, List(6), List(5), residence, Hooks(calls, 0));
        var (blocked, blockedResidence) = Scene(flags: 1);
        RawResidenceDudeSpawn.Run(blocked, true, List(0), List(5), blockedResidence, Hooks(calls, 0));
        Assert.Empty(calls);
    }

    /// <summary>생성 실패(0)나 놓이지 않은(플래그 1·2) Dude에는 작업을 예약하지 않는다.</summary>
    [Fact]
    public void NoTaskWithoutPlacedDude()
    {
        var (pool, residence) = Scene(); var calls = new List<string>();
        RawResidenceDudeSpawn.Run(pool, true, List(0), List(1), residence, Hooks(calls, 0));
        int lifted = pool.Allocate(); pool.AllocatedBytes(lifted)[11] = 2;
        RawResidenceDudeSpawn.Run(pool, true, List(0), List(1), residence, Hooks(calls, lifted));
        Assert.DoesNotContain(calls, call => call.StartsWith("task:", StringComparison.Ordinal));
        Assert.Equal(2, calls.Count(call => call.StartsWith("spawn:", StringComparison.Ordinal)));
    }

    /// <summary>10.72(CD)판 풀은 패치판 본문이 아니므로 거부한다.</summary>
    [Fact]
    public void RejectsCdEdition()
    {
        var pool = new RawSidPool(32768, true, edition: OriginalEdition.Cd1072);
        Assert.Throws<InvalidOperationException>(() => RawResidenceDudeSpawn.Run(pool, true, List(0), List(1), 5, new ResidenceDudeHooks()));
    }
}
