using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 아크 스파이어의 공간 검색·연쇄 빔·주기 처리 본체를 실제 풀과 경계로 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>원본 149 타입의 +X/+Y 검색·연쇄 피해·프레임 전진·Damageable 종단을 확인한다.</summary>
public sealed class RawArcSpireTests
{
    /// <summary>188 타입/프레임·지면·동맹·편집 상자를 공유하는 검사 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 50바이트 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>현재 188 타입 기록이다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 188 프레임 표다.</summary>
        public readonly RiftTypeFrames[] Frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        /// <summary>현재 65536 지면 표다.</summary>
        public readonly byte[] Spots = new byte[65536];
        /// <summary>현재 81칸 동맹 표다.</summary>
        public readonly uint[] Alliances = new uint[81];
        /// <summary>현재 편집 상자다.</summary>
        public readonly UIntBox Editor = new();
        /// <summary>위치·타입 검색 결과다.</summary>
        public Sid Found;
        /// <summary>검색 영역을 확인하는 소비자다.</summary>
        public Action<SquidSearchArea, Action<Sid>>? Iterate;
        /// <summary>발생한 빔 순서다.</summary>
        public readonly List<(Sid Source, Sid Target)> Beams = [];
        /// <summary>발생한 피해 순서다.</summary>
        public readonly List<(Sid Target, int Damage, byte Owner, Sid Source)> Damages = [];
        /// <summary>발생한 프레임 설정 순서다.</summary>
        public readonly List<(Sid Parent, int Frame, uint Flags)> FramesSet = [];
        /// <summary>Damageable 호출 수와 마지막 반환 값이다.</summary>
        public int DamageableCalls;
        /// <summary>현재 범위 hook 반환 값이다.</summary>
        public float Range = 8;
        /// <summary>현재 초당 피해 hook 반환 값이다.</summary>
        public float Rate = 20;
        /// <summary>실제 검사 대상 본체다.</summary>
        public readonly RawArcSpire Spire;

        /// <summary>실제 풀/표/상자와 기록 장치로 본체를 만든다.</summary>
        public Scene()
        {
            Types[149].Range = Range; Types[149].DamagePerSecond = Rate; Types[133].Flags1 = 0x10;
            Frames[149] = new([new((byte)'A', 0, 0, 0), new((byte)'B', 0, 1, 0), new((byte)'C', 0, 2, 0), new((byte)'D', 0, 3, 0)]);
            Alliances[1 * 9 + 1] = 1;
            Spire = new(Pool, Types, Frames, Spots, Alliances, Editor, new ArcSpireHooks
            {
                Range = _ => Range, DamageRate = _ => Rate, Find = (_, _, _) => Found,
                Iterate = (area, consume) => Iterate?.Invoke(area, consume),
                Beam = (source, target) => Beams.Add((source, target)),
                Damage = (target, damage, owner, source) => Damages.Add((target, damage, owner, source)),
                SetFrame = (parent, frame, flags) => FramesSet.Add((parent, frame, flags)),
                Damageable = (_, _, _, payload) => { ++DamageableCalls; return payload; },
            });
        }

        /// <summary>지정 TYPE·소유자·좌표의 실제 슬롯을 만든다.</summary>
        public int Create(byte type, byte owner, float x, float y, byte extra = 0)
        {
            int sid = Pool.Allocate(SidAllocation.Client); Span<byte> raw = Pool.AllocatedBytes(sid);
            raw[10] = type; raw[11] = 0; raw[34] = owner; raw[40] = extra;
            BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(14, 4), x);
            BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(18, 4), y);
            return sid;
        }
    }

    /// <summary>같은 치수가 아니면 첫 정기 호출 전에 거부한다.</summary>
    [Fact]
    public void ConstructorValidatesSharedAssetDimensions()
    {
        var s = new Scene();
        Assert.Throws<ArgumentException>(() => new RawArcSpire(s.Pool, s.Types, s.Frames, new byte[10], s.Alliances, s.Editor, new ArcSpireHooks()));
        Assert.Throws<ArgumentException>(() => new RawArcSpire(s.Pool, s.Types, s.Frames, s.Spots, new uint[10], s.Editor, new ArcSpireHooks()));
    }

    /// <summary>가로 벽·동맹 이웃·적 후보의 연쇄 빔과 피해·Damageable 반환을 원문 순서로 실행한다.</summary>
    [Fact]
    public void AttackCollectsAllyAtVerticalWallThenChainsBeamThroughEnemy()
    {
        var s = new Scene(); int parent = s.Create(149, 1, 10, 10), ally = s.Create(149, 1, 12, 10), enemy = s.Create(133, 2, 11, 10);
        s.Spots[10 * 256 + 12] = 1; s.Found = new Sid((ushort)ally);
        var areaSeen = new List<SquidSearchArea>();
        s.Iterate = (area, consume) => { areaSeen.Add(area); consume(new Sid((ushort)enemy)); };
        float result = s.Spire.Handle(new Sid((ushort)parent), 0, 1, 0.5f);
        Assert.Equal(0.5f, result); Assert.Equal(1, s.DamageableCalls);
        Assert.Equal([(new Sid((ushort)parent), new Sid((ushort)enemy)), (new Sid((ushort)enemy), new Sid((ushort)ally))], s.Beams);
        Assert.Equal([(new Sid((ushort)enemy), 10, (byte)1, new Sid((ushort)parent))], s.Damages);
        Assert.Equal([new SquidSearchArea(8, 8, 12, 10)], areaSeen);
        Assert.Empty(s.FramesSet);
    }

    /// <summary>배율 장치가 있으면 가로와 세로의 이웃마다 피해와 거리를 따로 정하고, 닿지 않는 이웃은 지나쳐 더 먼 칸을 찾는다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
    [Fact]
    public void LinkChoosesDamageAndRangeForEachNeighbour()
    {
        var s = new Scene(); int parent = s.Create(149, 1, 10, 10), right = s.Create(149, 1, 12, 10), below = s.Create(149, 1, 10, 14), enemy = s.Create(133, 2, 11, 10), far = s.Create(149, 1, 18, 10);
        s.Spots[10 * 256 + 12] = 1; s.Spots[14 * 256 + 10] = 1; s.Spots[10 * 256 + 18] = 1; s.Iterate = (_, consume) => consume(new Sid((ushort)enemy));
        var links = new Dictionary<int, ArcSpireLink>(); var spire = new RawArcSpire(s.Pool, s.Types, s.Frames, s.Spots, s.Alliances, s.Editor, new ArcSpireHooks
        {
            Range = _ => 8, DamageRate = _ => 20, Find = (x, y, _) => new Sid((ushort)(x == 12 ? right : x == 18 ? far : below)), Iterate = (area, consume) => s.Iterate(area, consume),
            Beam = (source, target) => s.Beams.Add((source, target)), Damage = (target, damage, owner, source) => s.Damages.Add((target, damage, owner, source)), Damageable = (_, _, _, payload) => payload,
            Link = (_, other) => links.TryGetValue(other.Value, out ArcSpireLink link) ? link : null,
        });
        links[parent] = new(1.2, 1.45); links[right] = new(1.1, 1.1); links[below] = new(1.2, 1.45); spire.Attack(new Sid((ushort)parent), 1);
        Assert.Equal([22, 29], s.Damages.Select(item => item.Damage)); // 가로 110%, 세로 145%다.
        // 가까운 이웃이 그 레벨로는 닿지 않으면 더 먼 이웃을 찾는다. 8칸의 120%인 9칸 안쪽이라 8칸 떨어진 스파이어와 이어진다.
        s.Damages.Clear(); s.Beams.Clear(); links[right] = new(0.2, 1); links[far] = new(1.2, 1.2); spire.Attack(new Sid((ushort)parent), 1);
        Assert.Equal([24, 29], s.Damages.Select(item => item.Damage)); Assert.Equal(new Sid((ushort)far), s.Beams[1].Target);
        // 장치가 없는 다른 미션에서는 원본 계산 그대로이고, 8칸 떨어진 이웃에는 닿지 않는다.
        links.Clear(); s.Damages.Clear(); spire.Attack(new Sid((ushort)parent), 1); Assert.Equal([20, 20], s.Damages.Select(item => item.Damage));
    }

    /// <summary>편집 모드에서는 피해는 건너뛰지만 연쇄 빔은 유지한다.</summary>
    [Fact]
    public void EditorSkipsDamageButKeepsBeams()
    {
        var s = new Scene(); int parent = s.Create(149, 1, 10, 10), ally = s.Create(149, 1, 12, 10), enemy = s.Create(133, 2, 11, 10);
        s.Spots[10 * 256 + 12] = 1; s.Found = new Sid((ushort)ally); s.Editor.Value = 1;
        s.Iterate = (_, consume) => consume(new Sid((ushort)enemy));
        s.Spire.Attack(new Sid((ushort)parent), 1.5f);
        Assert.Empty(s.Damages); Assert.Equal(2, s.Beams.Count);
    }

    /// <summary>사건 1은 뒤집힌 프레임을 설정하고 범위를 넘거나 비활성 비트가 켜지면 건너뛴다.</summary>
    [Fact]
    public void EventOneSetsDescendingFrameAndRequiresDamageableOnlyInRange()
    {
        var s = new Scene(); int parent = s.Create(149, 1, 10, 10);
        float result = s.Spire.Handle(new Sid((ushort)parent), 1, 2, 0.25f);
        Assert.Equal(0.25f, result); Assert.Equal(1, s.DamageableCalls);
        Assert.Equal([(new Sid((ushort)parent), 1, 0u)], s.FramesSet);
        Assert.Equal(0f, s.Spire.Handle(new Sid((ushort)parent), 1, 4, 0.25f));
        Assert.Equal(1, s.DamageableCalls);
        // +40 bit0x20이 켜지면 공격/프레임을 건너뛰고 공통 Damageable만 실행한다.
        int passive = s.Create(149, 1, 10, 10, 0x20);
        Assert.Equal(0.75f, s.Spire.Handle(new Sid((ushort)passive), 0, 1, 0.75f));
        Assert.Equal(2, s.DamageableCalls); Assert.Single(s.FramesSet); Assert.Empty(s.Beams);
    }

    /// <summary>동일 좌표에 없거나 아군인 후보는 Collect에서 거절한다.</summary>
    [Fact]
    public void CollectRejectsWrongPositionOrAlliedTarget()
    {
        var s = new Scene(); int parent = s.Create(149, 1, 10, 10), ally = s.Create(149, 1, 12, 10);
        var buffer = new Sid[1]; uint count = 0;
        s.Found = new Sid((ushort)ally);
        Assert.False(s.Spire.Collect(new Sid((ushort)parent), buffer, ref count, 13, 10, 149)); Assert.Equal(0u, count);
        s.Found = new Sid((ushort)ally);
        Assert.True(s.Spire.Collect(new Sid((ushort)parent), buffer, ref count, 12, 10, 149)); Assert.Equal(1u, count);
        s.Pool.AllocatedBytes(ally)[34] = 2;
        Assert.False(s.Spire.Collect(new Sid((ushort)parent), buffer, ref count, 12, 10, 149));
    }
}
