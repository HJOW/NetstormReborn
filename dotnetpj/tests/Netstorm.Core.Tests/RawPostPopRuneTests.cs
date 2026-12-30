// 룬 후처리 몸체 등록·조회·분배를 실제 풀에서 대조한다.
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawPostPopRuneTests 형식이 있다.
namespace Netstorm.Core.Tests;

// 룬 후처리 등록을 검사하는 클래스다. 2026-12-13 2.026에서 R4-4 잔여 연결 룬 가상 후처리 몸체 복원용으로 추가했다.
// 근거: cpppj o/SquidPostPop.cpp의 SetRunePostPop 상당 분배와 src/client/RawCampaignRitual.inc 15행의 runePostPop 조립이다.
public sealed class RawPostPopRuneTests
{
    /// <summary>실제 풀의 슬롯 수다. 2026-12-13 2.026에서 추가했다.</summary>
    private const int PoolCapacity = 24000;

    /// <summary>값을 리틀 엔디언으로 슬롯에 쓴다. 2026-12-13 2.026에서 추가했다.</summary>
    /// <param name="bytes">대상 슬롯 바이트다.</param>
    /// <param name="offset">쓰기 시작 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    private static void Put(Span<byte> bytes, int offset, uint value)
    {
        // 낮은 바이트부터 네 바이트를 쓴다.
        for (int i = 0; i < 4; i++)
        {
            bytes[offset + i] = (byte)(value >> (i * 8));
        }
    }

    /// <summary>같은 풀·표·상태의 공통 후처리와 룬 후처리 몸체를 만든다. 2026-12-13 2.026에서 추가했다.</summary>
    private static (RawSidPool Pool, RawPostPop Common, RawRunePostPop Rune, int Sid) BuildScene()
    {
        var pool = new RawSidPool(PoolCapacity, false, null, OriginalEdition.Patch1078);
        OriginalTypeRecord[] types = EmptyTypes();
        var hash = new RawSquidHash();
        var books = new RawPostPopState();
        var common = new RawPostPop(pool, types, books);
        var rune = new RawRunePostPop(pool, hash, types, new RunePostPopState(), common, new RunePostPopHooks
        {
            ReserveRegular = () => true,
            AddRegular = (_, _, _) => { },
            StartConstruction = (_, _) => throw new InvalidOperationException("호출되면 안 된다"),
        });
        int sid = pool.Allocate(SidAllocation.Client);
        Span<byte> raw = pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, 0x005075d8u);
        raw[RawSidPool.TypeOffset] = 166;
        return (pool, common, rune, sid);
    }

    /// <summary>빈 타입 기록 188개를 만든다. 2026-12-13 2.026에서 추가했다.</summary>
    private static OriginalTypeRecord[] EmptyTypes()
    {
        var types = new OriginalTypeRecord[188];
        // 모든 타입 기록을 빈 값으로 채우는 반복문이다.
        for (int i = 0; i < types.Length; ++i)
        {
            types[i] = new OriginalTypeRecord();
        }

        return types;
    }

    /// <summary>등록 전에는 조회가 거짓이고 등록 뒤에는 참이다. 2026-12-13 2.026에서 추가했다.</summary>
    [Fact]
    public void SetRunePostPopBindsHandles()
    {
        (RawSidPool _, RawPostPop common, RawRunePostPop rune, int sid) = BuildScene();
        Assert.False(common.HandlesRune(sid));
        Assert.False(common.HandlesDerived(sid));
        common.SetRunePostPop(rune);
        Assert.True(common.HandlesRune(sid));
        Assert.True(common.HandlesDerived(sid));
    }

    /// <summary>다른 풀 몸체는 거부하고 null은 등록을 해제한다. 2026-12-13 2.026에서 추가했다.</summary>
    [Fact]
    public void SetRunePostPopRejectsForeignPool()
    {
        (RawSidPool _, RawPostPop common, RawRunePostPop _, int sid) = BuildScene();
        var foreignPool = new RawSidPool(PoolCapacity, false, null, OriginalEdition.Patch1078);
        var foreignBase = new RawPostPop(foreignPool, EmptyTypes(), new RawPostPopState());
        var foreign = new RawRunePostPop(foreignPool, new RawSquidHash(), EmptyTypes(), new RunePostPopState(), foreignBase, new RunePostPopHooks());
        Assert.Throws<ArgumentException>(() => common.SetRunePostPop(foreign));
        Assert.False(common.HandlesRune(sid));
        common.SetRunePostPop(null);
        Assert.False(common.HandlesDerived(sid));
    }

    /// <summary>룬 가상표가 아니면 조회가 거짓이다. 2026-12-13 2.026에서 추가했다.</summary>
    [Fact]
    public void HandlesRuneRejectsOtherVtables()
    {
        (RawSidPool pool, RawPostPop common, RawRunePostPop rune, _) = BuildScene();
        int other = pool.Allocate(SidAllocation.Client);
        Span<byte> raw = pool.AllocatedBytes(other);
        raw.Fill(0);
        Put(raw, 0, 0x00507950u);
        raw[RawSidPool.TypeOffset] = 165;
        common.SetRunePostPop(rune);
        Assert.False(common.HandlesRune(other));
    }
}
