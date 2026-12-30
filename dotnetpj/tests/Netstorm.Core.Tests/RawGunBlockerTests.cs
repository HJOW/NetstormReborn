// 원본 별도 장애물 수집·통지의 후보 순서/교차 판정/재통지를 검사한다.
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawGunBlockerTests, BlockerScene 형식이 있다.
namespace Netstorm.Core.Tests;

// 장애물 검색 본체를 검사하는 클래스다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.
// 근거: cpppj o/RawGunBlocker.h/.cpp의 RawGunBlocker다.
public sealed class RawGunBlockerTests
{
    /// <summary>풀·해시·타입·표적·프로세스·후크를 같은 실제 풀로 잇는 장면이다.</summary>
    private sealed class BlockerScene
    {
        /// <summary>실제 풀이다. 기본 판본은 Patch1078이다.</summary>
        public readonly RawSidPool Pool = new(32768);

        /// <summary>네 단계 실제 공간 해시다.</summary>
        public readonly RawSquidHash Hash = new();

        /// <summary>같은 실제 188 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();

        /// <summary>현재 사거리/높이 확장 표다.</summary>
        public readonly GunTargetType[] TargetTypes = Enumerable.Range(0, 188).Select(_ => new GunTargetType()).ToArray();

        /// <summary>그림 없는 188 SHP 자리다. 장애물 경로는 발자국만 읽는다.</summary>
        public readonly List<SquidDisplayShape> Shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToList();

        /// <summary>표적 동맹 조회다. 친군 사격 허용으로 진단 분기를 건너뛴다.</summary>
        public readonly GunTargetState TargetState = new() { FriendlyFire = new RawCheckingFlag(true) };

        /// <summary>수집 boss/동맹의 현재 값이다. 친군 사격 허용으로 동맹 검사를 건너뛴다.</summary>
        public readonly GunProcessState Process = new() { FriendlyFire = new RawCheckingFlag(true) };

        /// <summary>수집 사거리와 스톤 타워 번호다.</summary>
        public readonly GunBlockerState State = new() { CannonRange = 2f, ArcherRange = 10f };

        /// <summary>현재 표적/방향/포구/재지정 경계다.</summary>
        public readonly GunBlockerHooks Hooks = new();

        /// <summary>기록한 재지정 (Gun, 장애물) 쌍이다.</summary>
        public readonly List<(ushort Gun, ushort Blocker)> Retargets = new();

        /// <summary>같은 실제 총 표적 월드다.</summary>
        public readonly RawGunTarget Targeting;

        /// <summary>같은 실제 장애물 검색 본체다.</summary>
        public readonly RawGunBlocker Blocker;

        /// <summary>빈 해시·널 표적·왼쪽 포구로 장면을 준비한다.</summary>
        public BlockerScene()
        {
            Targeting = new RawGunTarget(Pool, Hash, Types, TargetTypes, Shapes, TargetState);
            Hooks.CurrentTarget = _ => null;
            Hooks.Mode = _ => 0u;
            Hooks.Muzzle = _ => new RawPathPoint(46f, 49f);
            Hooks.SetTarget = (gun, blocker) => Retargets.Add((gun.Value, blocker.Value));
            Blocker = new RawGunBlocker(Pool, Hash, Types, TargetTypes, Targeting, Process, State, Hooks);
        }

        /// <summary>슬롯을 비우고 쓸 수 있게 돌려준다.</summary>
        /// <param name="sid">준비할 SID 값이다.</param>
        /// <returns>쓸 수 있는 슬롯 바이트다.</returns>
        public Span<byte> Slot(int sid)
        {
            Span<byte> raw = Pool.RawSlot(sid);
            raw.Clear();
            return raw;
        }
    }

    /// <summary>수집 후보 TYPE 번호를 고른다. 발사기 통과는 group 0이다.</summary>
    private const int Candidate = 10;

    /// <summary>기존 표적 TYPE 번호를 고른다.</summary>
    private const int Current = 11;

    /// <summary>스톤 타워 TYPE 번호를 고른다. 발자국 3×3으로 수집 상자를 넓힌다.</summary>
    private const int Stone = 78;

    /// <summary>후보 슬롯을 실제 풀·해시에 배치한다.</summary>
    /// <param name="scene">쓸 장면이다.</param>
    /// <param name="sid">배치할 SID 값이다.</param>
    /// <param name="type">쓸 TYPE 번호다.</param>
    /// <param name="x">쓸 X 좌표다.</param>
    /// <param name="y">쓸 Y 좌표다.</param>
    /// <param name="owner">쓸 소유자다.</param>
    private static void Place(BlockerScene scene, int sid, int type, float x, float y, byte owner)
    {
        Span<byte> raw = scene.Slot(sid);
        raw[10] = (byte)type;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y);
        raw[34] = owner;
        scene.Hash.Select(1);
        scene.Hash.At((int)x / 2, (int)y / 2) = unchecked((ushort)sid);
    }

    /// <summary>수집 기하(상자·중점·포구·기존 표적)를 원문 교차가 성립하게 준비한다.</summary>
    /// <param name="scene">쓸 장면이다.</param>
    private static void PlaceGeometry(BlockerScene scene)
    {
        scene.Types[Stone].FootX = 3;
        scene.Types[Stone].FootY = 3;
        scene.Types[Candidate].Group = 0;
        scene.Types[Candidate].FootX = 1;
        scene.Types[Candidate].FootY = 1;
        scene.Types[Current].Group = 0;
        scene.Types[Current].FootX = 1;
        scene.Types[Current].FootY = 1;
        Place(scene, 3, Candidate, 52f, 50f, 2);
        Span<byte> raw = scene.Slot(5);
        raw[10] = (byte)Current;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 54f);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 49f);
        raw[34] = 1;
        scene.Hooks.CurrentTarget = _ => new Sid(5);
    }

    /// <summary>빈 해시는 후보 없이 빈 목록으로 끝난다.</summary>
    [Fact]
    public void CollectReturnsEmptyWithEmptyHash()
    {
        var scene = new BlockerScene();
        Assert.Empty(scene.Blocker.Collect(2u, new RawPathPoint(50f, 50f)));
    }

    /// <summary>범위 밖 소유자·음수 용량·빠진 후크는 명시 거부한다.</summary>
    [Fact]
    public void CollectRejectsOutOfRangeContext()
    {
        var scene = new BlockerScene();
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Blocker.Collect(9u, new RawPathPoint(50f, 50f)));
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Blocker.Collect(2u, new RawPathPoint(50f, 50f), -1));
        scene.Hooks.CurrentTarget = null;
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Blocker.Collect(2u, new RawPathPoint(50f, 50f)));
    }

    /// <summary>가까운 발사기 후보를 기존 먼 표적보다 먼저 모은다.</summary>
    [Fact]
    public void CollectFindsNearerArcherTarget()
    {
        var scene = new BlockerScene();
        PlaceGeometry(scene);
        List<uint> found = scene.Blocker.Collect(2u, new RawPathPoint(50f, 50f));
        Assert.Single(found);
        Assert.Equal(3u, found[0]);
    }

    /// <summary>매립 비트가 선 후보는 발사기·캐논 통과 모두에서 제외한다.</summary>
    [Fact]
    public void CollectSkipsBuriedCandidate()
    {
        var scene = new BlockerScene();
        PlaceGeometry(scene);
        scene.Pool.RawSlot(3)[40] = 1;
        Assert.Empty(scene.Blocker.Collect(2u, new RawPathPoint(50f, 50f)));
    }

    /// <summary>풀·표 누락과 판본·개수·스톤 번호 불일치는 생성 단계에서 거부한다.</summary>
    [Fact]
    public void ConstructorRejectsMissingPoolAndMismatchedTables()
    {
        var scene = new BlockerScene();
        Assert.Throws<ArgumentNullException>(() => new RawGunBlocker(null!, scene.Hash, scene.Types, scene.TargetTypes, scene.Targeting, scene.Process, scene.State, scene.Hooks));
        var old = new RawSidPool(32768, true, null, OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawGunBlocker(old, scene.Hash, scene.Types, scene.TargetTypes, scene.Targeting, scene.Process, scene.State, scene.Hooks));
        Assert.Throws<ArgumentException>(() => new RawGunBlocker(scene.Pool, scene.Hash, scene.Types[..100], scene.TargetTypes, scene.Targeting, scene.Process, scene.State, scene.Hooks));
        var badStone = new GunBlockerState { CannonRange = 2f, ArcherRange = 10f, StoneTowerType = 188u };
        Assert.Throws<ArgumentException>(() => new RawGunBlocker(scene.Pool, scene.Hash, scene.Types, scene.TargetTypes, scene.Targeting, scene.Process, badStone, scene.Hooks));
    }

    /// <summary>boss가 아니면 수집해도 재지정하지 않는다.</summary>
    [Fact]
    public void NotifySkipsWhenNotBoss()
    {
        var scene = new BlockerScene();
        PlaceGeometry(scene);
        scene.Process.Boss = false;
        Span<byte> raw = scene.Slot(7);
        raw[10] = (byte)Stone;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 50f);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 50f);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(34, 4), 2u);
        scene.Blocker.Notify(new Sid(7));
        Assert.Empty(scene.Retargets);
    }

    /// <summary>boss 통지는 모은 Gun의 기존 표적을 새 장애물로 바꾼다.</summary>
    [Fact]
    public void NotifyRetargetsCollectedGun()
    {
        var scene = new BlockerScene();
        PlaceGeometry(scene);
        Span<byte> raw = scene.Slot(7);
        raw[10] = (byte)Stone;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 50f);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 50f);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(34, 4), 2u);
        scene.Blocker.Notify(new Sid(7));
        Assert.Single(scene.Retargets);
        Assert.Equal((3, 7), scene.Retargets[0]);
    }
}
