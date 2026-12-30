// 자산 Handle 분기·피해 연쇄·건설 재시도를 실제 슬롯으로 대조한다.
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawAssetRegularTests 형식이 있다.
namespace Netstorm.Core.Tests;

// 자산 정기를 검사하는 클래스다. 2026-12-13 2.023에서 R4-4 Damageable 전체 몸체용으로 추가했다.
// 근거: cpppj o/RawAssetRegular.h/.cpp다.
public sealed class RawAssetRegularTests
{
    /// <summary>실제 풀의 슬롯 수다. 2026-12-13 2.023에서 추가했다.</summary>
    private const int PoolCapacity = 24000;

    /// <summary>값을 리틀 엔디언으로 슬롯에 쓴다. 2026-12-13 2.023에서 추가했다.</summary>
    /// <param name="bytes">대상 슬롯 바이트다.</param>
    /// <param name="offset">쓰기 시작 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    /// <param name="width">쓰는 너비다.</param>
    private static void Put(Span<byte> bytes, int offset, uint value, int width = 4)
    {
        // 낮은 바이트부터 폭만큼 쓴다.
        for (int i = 0; i < width; i++)
        {
            bytes[offset + i] = (byte)(value >> (i * 8));
        }
    }

    /// <summary>같은 풀·표·장치를 공유하는 자산 장면을 만든다. 2026-12-13 2.023에서 추가했다.</summary>
    /// <returns>풀·해시·표·프레임·원소·지정기·진행기·난수·신전 목록·상태·갈고리 묶음이다.</returns>
    private static (RawSidPool Pool, RawSquidHash Hash, OriginalTypeRecord[] Types, List<RiftTypeFrames> Frames, int[] Elements, SquidFrame Setter, RawFrameAdvance Advance, GameRandom Random, AssetPostPopState Assets, AssetRegularState State, AssetRegularHooks Hooks) BuildScene()
    {
        var pool = new RawSidPool(PoolCapacity, false, null, OriginalEdition.Patch1078);
        var types = new OriginalTypeRecord[188];
        // 모든 타입 기록을 빈 값으로 채우는 반복문이다.
        for (int i = 0; i < types.Length; ++i)
        {
            types[i] = new OriginalTypeRecord();
        }

        var frames = new List<RiftTypeFrames>(188);
        // 모든 타입 번호마다 빈 코드 표를 넣는 반복문이다.
        for (int i = 0; i < 188; ++i)
        {
            frames.Add(new RiftTypeFrames([]));
        }

        int[] elements = new int[188];
        var setter = new SquidFrame(pool, types, new SquidFrameHooks
        {
            FrameSize = (_, _) => [0f, 0f],
            Update = (_, _) => { },
            Unpop = (_, _) => { },
            Pop = (_, _, _, _) => { },
        });
        var advance = new RawFrameAdvance(pool, frames, setter);
        return (pool, new RawSquidHash(), types, frames, elements, setter, advance, new GameRandom(0u), new AssetPostPopState(), new AssetRegularState(), new AssetRegularHooks());
    }

    /// <summary>같은 풀·표·장치로 자산 본체를 만든다. 2026-12-13 2.023에서 추가했다.</summary>
    private static RawAssetRegular Make(
        RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements,
        SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks)
    {
        return new RawAssetRegular(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
    }

    /// <summary>같은 가상 표·타입의 부모 슬롯을 만든다. 2026-12-13 2.023에서 추가했다.</summary>
    private static int PrepareSid(RawSidPool pool, uint vtable, byte type)
    {
        int sid = pool.Allocate(SidAllocation.Client);
        Span<byte> raw = pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, vtable);
        raw[RawSidPool.TypeOffset] = type;
        return sid;
    }

    /// <summary>네 가상 표가 종류 1·2·3·4로 갈리고 모르는 표는 0으로 둔다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void KindMapsFourVtables()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        Assert.Equal(1u, body.Kind(PrepareSid(pool, 0x0050f540u, 89)));
        Assert.Equal(2u, body.Kind(PrepareSid(pool, 0x0050da88u, 90)));
        Assert.Equal(3u, body.Kind(PrepareSid(pool, 0x005196f0u, 91)));
        Assert.Equal(4u, body.Kind(PrepareSid(pool, 0x00509148u, 92)));
        Assert.Equal(0u, body.Kind(PrepareSid(pool, 0x00507950u, 93)));
        Assert.True(body.Handles(PrepareSid(pool, 0x00509210u, 94)));
        Assert.False(body.Handles(PrepareSid(pool, 0x00507950u, 95)));
    }

    /// <summary>잘못된 타입은 외부 효과보다 먼저 거부한다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void HandleRejectsBadTypeFirst()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        int sid = PrepareSid(pool, 0x0050f540u, 200);
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Handle(sid, 0, 0, 0.1f));
    }

    /// <summary>미복원 부모는 fallback이 책임지고 없으면 예외다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void HandlerFallsBackForUnknownVtable()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        int sid = PrepareSid(pool, 0x00507950u, 93);
        Assert.Equal(0.7f, body.Handler((_, _, _, _) => 0.7f)(sid, 9, 0, 0.7f));
        Assert.Throws<ArgumentException>(() => body.Handler()(sid, 9, 0, 0.7f));
    }

    /// <summary>지정되지 않은 사건은 payload를 그대로 돌려준다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void DamageableHandlePassesOrdinaryPayloadThrough()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        int sid = PrepareSid(pool, 0x0050da88u, 90);
        Assert.Equal(0.7f, body.DamageableHandle(sid, 9, 0, 0.7f));
    }

    /// <summary>피해 사건은 지면·HP를 같은 순서로 호출하고 0을 돌려준다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void DamageEventCallsGroundAndHitPointsInOrder()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        int sid = PrepareSid(pool, 0x0050da88u, 90);
        Put(pool.AllocatedBytes(sid), 14, BitConverter.SingleToUInt32Bits(50.5f));
        Put(pool.AllocatedBytes(sid), 18, BitConverter.SingleToUInt32Bits(60.5f));
        var calls = new List<string>();
        float groundX = 0, groundY = 0;
        hooks.DamageGround = (x, y) => { calls.Add("ground"); groundX = x; groundY = y; };
        int hitSid = 0;
        uint hitCount = 0;
        int hitSource = 0;
        hooks.HitPoints = (hit, count, source, _) => { calls.Add("hit"); hitSid = hit; hitCount = count; hitSource = source; return 1; };
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        Assert.Equal(0.0f, body.DamageableHandle(sid, 6699, unchecked((uint)((7 << 16) | 5)), 0.7f));
        Assert.Equal(["ground", "hit"], calls);
        Assert.Equal(50.5f, groundX);
        Assert.Equal(60.5f, groundY);
        Assert.Equal(sid, hitSid);
        Assert.Equal(5u, hitCount);
        Assert.Equal(7, hitSource);
    }

    /// <summary>HP 0·비대피 genus는 -1을 돌려준다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void DamageZeroHitPointsWithoutShelterReturnsMinusOne()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        int sid = PrepareSid(pool, 0x0050da88u, 90);
        types[90].Flags2 = 0;
        hooks.DamageGround = (_, _) => { };
        hooks.HitPoints = (_, _, _, _) => 0;
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        Assert.Equal(-1.0f, body.DamageableHandle(sid, 6699, 0, 0.7f));
    }

    /// <summary>건설 사건은 abstract 표시·미부착 때 실제 건설 시작을 요구한다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void ConstructionEventStartsAbstractWhenNothingAttached()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        int sid = PrepareSid(pool, 0x00509148u, 92);
        pool.RawSlot(sid)[40] = 1;
        int foundSid = 0;
        hooks.FindAttached = (target, _) => { foundSid = target; return 0; };
        int startedSid = 0;
        hooks.StartConstruction = (target, _) => { startedSid = target; };
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        Assert.Equal(0.0f, body.DamageableHandle(sid, 6700, 0, 0.7f));
        Assert.Equal(sid, foundSid);
        Assert.Equal(sid, startedSid);
    }

    /// <summary>간헐천 사건 0은 표시를 두 번 갱신하고 Damageable로 넘긴다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void GeyserEventZeroUpdatesDisplayTwice()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        int sid = PrepareSid(pool, 0x0050da88u, 90);
        types[90].Cost = 100;
        Put(pool.AllocatedBytes(sid), 12, 100, 2);
        Put(pool.AllocatedBytes(sid), 36, 0);
        int updates = 0;
        hooks.DisplayUpdate = (_, _) => updates++;
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        float result = body.Handle(sid, 0, 0, 0.5f);
        Assert.Equal(2, updates);
        Assert.Equal(BitConverter.UInt32BitsToSingle(0x3cf5c28fu), result);
        Assert.Equal(1u, Read(pool.Slot(sid), 36));
    }

    /// <summary>신전 사건 1은 평상 모드에서 한 번 진행하고 payload를 돌려준다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void VortexEventOneAdvancesOnceInNormalMode()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        int sid = PrepareSid(pool, 0x005196f0u, 91);
        int advanced = 0;
        int delta = 0;
        hooks.DamageGround = (_, _) => throw new InvalidOperationException("호출되면 안 된다");
        hooks.HitPoints = (_, _, _, _) => throw new InvalidOperationException("호출되면 안 된다");
        float result = RawAssetRegular.RunVortexRegular(pool, frames, state, new AssetRegularHooks(), new VortexRegularDevices
        {
            Frame = (_, _, _) => throw new InvalidOperationException("호출되면 안 된다"),
            Advance = (_, step, _) => { advanced++; delta = step; },
            Random = _ => throw new InvalidOperationException("호출되면 안 된다"),
        }, (parent, @event, count, payload) => 0.5f, sid, 1, 0, 0.7f);
        Assert.Equal(1, advanced);
        Assert.Equal(1, delta);
        Assert.Equal(0.7f, result);
    }

    /// <summary>공장 사건 4·개수 양수는 0을 돌려준다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void FactoryEventFourWithCountReturnsZero()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        int sid = PrepareSid(pool, 0x00509148u, 92);
        Put(pool.AllocatedBytes(sid), 11, 0, 1);
        Put(pool.AllocatedBytes(sid), 36, 10u);
        Assert.Equal(0.0f, body.Handle(sid, 4, 3, 0.7f));
    }

    /// <summary>거주 구역 사건 2는 미연결 주민 몸체에서 멈춘다. 2026-12-13 2.023에서 추가했다.</summary>
    [Fact]
    public void ResidenceEventTwoNeedsDudeBody()
    {
        (RawSidPool pool, RawSquidHash hash, OriginalTypeRecord[] types, List<RiftTypeFrames> frames, int[] elements, SquidFrame setter, RawFrameAdvance advance, GameRandom random, AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks) = BuildScene();
        RawAssetRegular body = Make(pool, hash, types, frames, elements, setter, advance, random, assets, state, hooks);
        int sid = PrepareSid(pool, 0x0050f540u, 89);
        Assert.Throws<InvalidOperationException>(() => body.Handle(sid, 2, 0, 0.7f));
    }

    /// <summary>정렬되지 않은 little endian 값을 현재 슬롯에서 읽는다. 2026-12-13 2.023에서 추가했다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int offset, int width = 4)
    {
        uint value = 0;
        // 현재 필드의 지정 바이트만 조합한다.
        for (int index = 0; index < width; index++)
        {
            value |= (uint)raw[offset + index] << (index * 8);
        }

        return value;
    }
}
