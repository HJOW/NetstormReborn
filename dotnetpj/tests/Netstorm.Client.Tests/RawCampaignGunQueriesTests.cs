using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using SidAllocation = Netstorm.Core.Simulation.SidAllocation;

// 캠페인 Gun 조회 훅이 현재 mode/target/hit/state와 raw 8DWORD 문맥을 그대로 읽는지 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>RawCampaignGunQueries와 공통 Gun 소유자 검사 본체의 단위 검사다.</summary>
public sealed class RawCampaignGunQueriesTests
{
    /// <summary>188 TYPE과 실제 Pool/Hash/World를 가진 검사 장면이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>현재 자산 저장소다.</summary>
        internal RawSurfaceStorage Storage { get; }
        /// <summary>현재 World/Core다.</summary>
        internal RawSurfaceWorld World { get; }
        /// <summary>현재 Pool/Hash/타입을 빌리는 코어다.</summary>
        internal RawWorldCore Core { get; }
        /// <summary>현재 GunProcess 상태다.</summary>
        internal GunProcessState State { get; } = new() { Now = 12.5, Checking = new(true) };
        /// <summary>현재 공격 방향 getter다.</summary>
        internal RawGunMode Mode { get; }
        /// <summary>현재 목표 탐색 본체다.</summary>
        internal RawGunTarget Target { get; }
        /// <summary>현재 피해 시각 갱신 본체다.</summary>
        internal RawGunHit Hit { get; }
        /// <summary>TYPE별 발사 간격 float 표다.</summary>
        internal float[] Intervals { get; } = Enumerable.Repeat(1.5f, 188).ToArray();
        /// <summary>현재 표시 시각 갱신을 관찰하는 횟수다.</summary>
        internal int RangeRefreshes { get; private set; }

        /// <summary>원문 10.78 188 TYPE 표본과 빈 해시로 장면을 만든다.</summary>
        internal Scene()
        {
            var types = Enumerable.Range(0, 188).Select(i => new OriginalTypeRecord
            {
                ConstructorAddress = OriginalConstructors.Address(i), FootX = i == 140 ? 2 : 1, FootY = i == 140 ? 4 : 1, Group = i == 128 ? 1 : 0,
            }).ToArray();
            var frames = types.Select(_ => new RiftTypeFrames([])).ToArray();
            frames[140] = new RiftTypeFrames([new RiftFrameCode(78, (byte)'A', 0, 0)]);
            var shapes = types.Select(_ => new SquidDisplayShape()).ToArray();
            Storage = new(OriginalEdition.Patch1078, types, frames, shapes);
            World = new(OriginalEdition.Patch1078, Storage.Types, 97, Storage, frames);
            Core = World.Core();
            Mode = new(Core.Pool, Core.Frames, new UIntBox { Value = 140 });
            Target = new(Core.Pool, Core.Hash, Core.Types, types.Select(_ => new GunTargetType { Range = 10f }).ToArray(), Core.Shapes,
                new GunTargetState { FriendlyFire = new(true), Checking = new(false) });
            Hit = new(Core.Pool, Core.Types, types.Select(_ => new GunHitType()).ToArray(), new GunHitHooks { NotifySurface = _ => RangeRefreshes++ });
        }

        /// <summary>현재 풀에서 Client SID를 할당하고 주요 필드를 채운다.</summary>
        internal int Slot(byte type, byte owner, int frame = 0)
        {
            int sid = Core.Pool.Allocate(SidAllocation.Client);
            Span<byte> raw = Core.Pool.AllocatedBytes(sid);
            raw.Clear(); raw[10] = type; raw[34] = owner;
            BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], unchecked((uint)frame));
            return sid;
        }

        /// <summary>World/Pool을 반납한다.</summary>
        public void Dispose()
        {
            Core.Kernel.DrainOwnedForShutdown();
            World.Dispose();
        }
    }

    /// <summary>각 훅이 호출 시점의 현재 값을 읽고 원본 hooks 사본을 보존하는지 확인한다.</summary>
    [Fact]
    public void HooksBindCurrentQueryStateAndPreserveSourceHooks()
    {
        using var scene = new Scene();
        int parent = scene.Slot(70, 1); int wind = scene.Slot(140, 2); int cannon = scene.Slot(128, 1);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Core.Pool.AllocatedBytes(wind).Slice(14, 4), BitConverter.SingleToUInt32Bits(12.5f));
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Core.Pool.AllocatedBytes(wind).Slice(18, 4), BitConverter.SingleToUInt32Bits(34.5f));
        scene.Core.Pool.AllocatedBytes(wind)[40] = 8;
        var source = new GunProcessHooks { CheckForms = _ => throw new InvalidOperationException("원본 훅을 덮어쓰면 안 됨") };
        GunProcessHooks hooks = RawCampaignGunQueries.MakeHooks(scene.Core, scene.Mode, scene.Target, scene.Hit, scene.State, scene.Intervals, source);
        Assert.NotSame(source, hooks); Assert.NotNull(source.CheckForms);

        // CheckForms는 현재 부모/자식 체인을 검사한다.
        hooks.CheckForms!((ushort)parent);
        Assert.Throws<InvalidOperationException>(() => hooks.CheckForms!((ushort)scene.Slot(69, 1)));
        // TargetingMode는 mode.Get의 현재 graph 값을 그대로 읽는다.
        Assert.Equal(4u, hooks.TargetingMode!((ushort)wind, 99));
        // FindTarget은 현재 target.FindTarget을 호출하며 빈 해시에서는 0을 돌려준다.
        Assert.Equal(0, hooks.FindTarget!(50f, 60f, 71u, 0u, (byte)1));
        // RefreshRange는 현재 hit.SetTime과 현재 시각 표시 갱신을 호출한다.
        hooks.RefreshRange!((ushort)cannon);
        Assert.Equal(12.5, scene.Hit.Time((ushort)cannon)); Assert.Equal(1, scene.RangeRefreshes);
        // ShotContext는 현재 raw 좌표/중심/TYPE/방향/owner/프레임 8DWORD를 만든다.
        uint[] words = hooks.ShotContext!((ushort)wind);
        Assert.Equal(new[]
        {
            BitConverter.SingleToUInt32Bits(12.5f), BitConverter.SingleToUInt32Bits(34.5f),
            BitConverter.SingleToUInt32Bits(11.5f), BitConverter.SingleToUInt32Bits(32.5f),
            140u, 4u, 2u, 0u,
        }, words);
        // FiringInterval은 현재 TYPE별 float 표를 double로 읽는다.
        Assert.Equal(1.5, hooks.FiringInterval!((ushort)wind));
        Assert.Throws<ArgumentException>(() => RawCampaignGunQueries.MakeHooks(scene.Core, scene.Mode, scene.Target, scene.Hit, scene.State, scene.Intervals[..187], new()));
        // ValidateIslandOwners는 checking이 켜져도 불일치가 없으면 통과한다.
        scene.Core.Hash.Cell(0, 10, 12) = (ushort)parent;
        hooks.ValidateIslandOwners!((ushort)parent);
    }

    /// <summary>공통 Gun 섬 소유자 검사는 checking/noIsland/owner에 따라 원문 줄 0xad를 보고한다.</summary>
    [Fact]
    public void IslandOwnerDiagnosticUsesStoredFootprintAndCurrentChecking()
    {
        using var scene = new Scene();
        int parent = scene.Slot(70, 1); int noIsland = scene.Slot(157, 2); int sameOwner = scene.Slot(157, 1);
        BinaryPrimitives.WriteSingleLittleEndian(scene.Core.Pool.AllocatedBytes(noIsland)[14..], 10f);
        BinaryPrimitives.WriteSingleLittleEndian(scene.Core.Pool.AllocatedBytes(noIsland)[18..], 12f);
        BinaryPrimitives.WriteSingleLittleEndian(scene.Core.Pool.AllocatedBytes(sameOwner)[14..], 10f);
        BinaryPrimitives.WriteSingleLittleEndian(scene.Core.Pool.AllocatedBytes(sameOwner)[18..], 12f);
        var footprint = new SquidFootprint(10f, 12f, 10f, 12f);
        var seen = new List<uint>();
        // checking이 꺼져 있으면 finder를 소비하지 않는다.
        RawCheckingDiagnostics.DiagnoseRawGunIslandOwners(scene.Core.Pool, scene.Core.Hash, scene.Core.Types, parent, footprint, new RawCheckingFlag(false), 157, seen.Add);
        Assert.Empty(seen);
        // 현재 해시의 모든 단계 셀에 noIsland를 두면 owner 불일치가 0xad로 보고된다.
        for (int level = 0; level < RawSquidHash.Levels; level++) scene.Core.Hash.Cell(level, 10, 12) = (ushort)noIsland;
        RawCheckingDiagnostics.DiagnoseRawGunIslandOwners(scene.Core.Pool, scene.Core.Hash, scene.Core.Types, parent, footprint, new RawCheckingFlag(true), 157, seen.Add);
        Assert.Equal(new uint[] { 0xad }, seen);
        // 같은 owner면 통과하고, 진단 장치가 없는 불일치는 원문 명시 예외다.
        for (int level = 0; level < RawSquidHash.Levels; level++) scene.Core.Hash.Cell(level, 10, 12) = (ushort)sameOwner;
        RawCheckingDiagnostics.DiagnoseRawGunIslandOwners(scene.Core.Pool, scene.Core.Hash, scene.Core.Types, parent, footprint, new RawCheckingFlag(true), 157, seen.Add);
        Assert.Single(seen);
        // 지점의 모든 해시 단계에 섬이 아닌 객체를 걸어 진단 실패를 만든다.
        for (int level = 0; level < RawSquidHash.Levels; level++) scene.Core.Hash.Cell(level, 10, 12) = (ushort)noIsland;
        Assert.Throws<InvalidOperationException>(() => RawCheckingDiagnostics.DiagnoseRawGunIslandOwners(scene.Core.Pool, scene.Core.Hash, scene.Core.Types, parent, footprint, new RawCheckingFlag(true), 157));
    }
}
