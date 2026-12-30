using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawNuggetRegularTests, Log 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>너겟 정기(cpp RawNuggetRegular)의 사건·왕복 프레임·낙하 분기를 고정한다. 2026-12-20 2.337에서 추가했다.</summary>
public sealed class RawNuggetRegularTests
{
    /// <summary>기록한 효과 호출이다.</summary>
    private sealed class Log
    {
        /// <summary>호출 순서대로의 효과 이름과 인자다.</summary>
        public List<string> Entries { get; } = [];
    }

    /// <summary>좌표 (10.0, 20.0)의 너겟 하나와 모든 효과를 기록하는 본체를 만든다.</summary>
    private static (RawSidPool Pool, int Sid, byte[] Spots, Log Log, RawNuggetRegular Body) Build(bool boss = true)
    {
        var pool = new RawSidPool(24000, false, null, OriginalEdition.Patch1078);
        int sid = pool.Allocate(SidAllocation.Client);
        Span<byte> raw = pool.AllocatedBytes(sid);
        raw.Fill(0);
        BinaryPrimitives.WriteUInt32LittleEndian(raw, RawNuggetRegular.NuggetVtable);
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 10.0f);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20.0f);
        var spots = new byte[65536];
        var log = new Log();
        var body = new RawNuggetRegular(pool, spots, () => boss, new NuggetRegularHooks
        {
            SetFrame = (s, frame) => { log.Entries.Add($"frame {frame}"); BinaryPrimitives.WriteInt32LittleEndian(pool.AllocatedBytes(s)[36..], frame); },
            Refresh = _ => log.Entries.Add("refresh"),
            Allocate = () => { log.Entries.Add("allocate"); return true; },
            RandomInteger = (low, high) => { log.Entries.Add($"random {low} {high}"); return 5; },
            Construct = (_, ev, delay) => log.Entries.Add($"construct {ev} {delay}"),
            Destroy = (_, flags) => log.Entries.Add($"destroy {flags:x}"),
            Unpop = (_, _) => log.Entries.Add("unpop"),
            Pop = (_, x, y, flags) => log.Entries.Add($"pop {x} {y} {flags:x}"),
            Damageable = (_, ev, count, payload) => { log.Entries.Add($"damageable {ev} {count}"); return payload; },
            FrameCount = _ => 3,
        });
        return (pool, sid, spots, log, body);
    }

    /// <summary>count 0은 효과 없이 지연을 돌려주고, 늘어남은 한 칸 뒤 갱신하며 끝 프레임에서 반대 사건을 예약한다.</summary>
    [Fact]
    public void GrowStepsFramesAndSchedulesShrinkAtTheEnd()
    {
        var (_, sid, _, log, body) = Build();
        Assert.Equal(0.5f, body.Handle(sid, 1, 0, 0.5f));
        Assert.Empty(log.Entries);
        Assert.Equal(0.1f, body.Handle(sid, 1, 1, 0.5f));
        Assert.Equal(0.1f, body.Handle(sid, 1, 2, 0.5f));
        Assert.Equal(0.0f, body.Handle(sid, 1, 3, 0.5f));
        Assert.Equal(["frame 1", "refresh", "frame 2", "refresh", "allocate", "random 2 8", "construct 0 5"], log.Entries);
    }

    /// <summary>줄어듦은 갱신 없이 한 칸 내리고 프레임 0에서 늘어남을 예약한다. 사건 2는 삭제다.</summary>
    [Fact]
    public void ShrinkAndExpire()
    {
        var (pool, sid, _, log, body) = Build();
        BinaryPrimitives.WriteInt32LittleEndian(pool.AllocatedBytes(sid)[36..], 1);
        Assert.Equal(0.1f, body.Handle(sid, 0, 1, 0.5f));
        Assert.Equal(0.0f, body.Handle(sid, 0, 2, 0.5f));
        Assert.Equal(-1.0f, body.Handle(sid, 2, 1, 0.5f));
        Assert.Equal(["frame 0", "allocate", "random 2 8", "construct 1 5", "destroy 100000"], log.Entries);
    }

    /// <summary>발밑에 지지가 없으면 가속하며 떨어지고 100회를 넘으면 권한이 있을 때 삭제한다. 지지가 있으면 Damageable로 넘긴다.</summary>
    [Fact]
    public void FallsOnlyWithoutSupport()
    {
        var (_, sid, spots, log, body) = Build();
        Assert.True(body.CanFall(sid));
        Assert.Equal(0.05f, body.Handle(sid, 3, 2, 0.5f));
        // y = (2*0.5+1)*0.0625 + 20
        Assert.Equal(["unpop", "pop 10 20.125 40"], log.Entries);
        log.Entries.Clear();
        Assert.Equal(-1.0f, body.Handle(sid, 3, 101, 0.5f));
        Assert.Equal(["destroy 0"], log.Entries);
        log.Entries.Clear();
        spots[(20 << 8) + 10] = 2;
        Assert.False(body.CanFall(sid));
        Assert.Equal(0.5f, body.Handle(sid, 3, 2, 0.5f));
        Assert.Equal(["damageable 3 2"], log.Entries);
    }
}
