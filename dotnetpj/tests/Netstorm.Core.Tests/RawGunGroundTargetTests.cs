// 원본 별도 지상 검색의 후보 순서/Depend 필터/좌표 보정을 검사한다.
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawGunGroundTargetTests, GroundScene 형식이 있다.
namespace Netstorm.Core.Tests;

// 지상 검색 본체를 검사하는 클래스다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.
// 근거: cpppj o/RawGunGroundTarget.h/.cpp의 RawGunGroundTarget이다.
public sealed class RawGunGroundTargetTests
{
    /// <summary>풀·해시·타입·표적·상태·전역을 같은 실제 풀로 잇는 장면이다.</summary>
    private sealed class GroundScene
    {
        /// <summary>실제 풀이다. 기본 판본은 Patch1078이다.</summary>
        public readonly RawSidPool Pool = new(32768);

        /// <summary>네 단계 실제 공간 해시다.</summary>
        public readonly RawSquidHash Hash = new();

        /// <summary>같은 실제 188 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();

        /// <summary>현재 사거리/높이 확장 표다.</summary>
        public readonly GunTargetType[] TargetTypes = Enumerable.Range(0, 188).Select(_ => new GunTargetType()).ToArray();

        /// <summary>그림 없는 188 SHP 자리다. 지상 경로는 발자국만 읽는다.</summary>
        public readonly List<SquidDisplayShape> Shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToList();

        /// <summary>현재 friendlyFire와 Player 동맹 조회다. 친군 사격 허용으로 진단 분기를 건너뛴다.</summary>
        public readonly GunTargetState State = new() { FriendlyFire = new RawCheckingFlag(true) };

        /// <summary>원문 각 조회 위치에서 다시 읽는 현재값이다.</summary>
        public readonly GunGroundTargetGlobals Globals = new()
        {
            ExcludedType = () => 72u,
            DependType = () => 1u,
            Checking = new RawCheckingFlag(),
            Metamap = () => false,
            Boss = () => true,
        };

        /// <summary>기록한 원본 진단이다.</summary>
        public readonly List<string> Assertions = new();

        /// <summary>같은 실제 총 표적 월드다.</summary>
        public readonly RawGunTarget Targeting;

        /// <summary>같은 실제 지상 검색 본체다.</summary>
        public readonly RawGunGroundTarget Ground;

        /// <summary>빈 해시·무부호 대상으로 장면을 준비한다.</summary>
        public GroundScene()
        {
            Globals.Assertion = (text, line) => Assertions.Add(text + ":" + line);
            Targeting = new RawGunTarget(Pool, Hash, Types, TargetTypes, Shapes, State);
            Ground = new RawGunGroundTarget(Pool, Hash, Types, TargetTypes, Targeting, State, Globals);
        }

        /// <summary>슬롯을 비우고 종속 head를 끊는다.</summary>
        /// <param name="sid">준비할 SID 값이다.</param>
        /// <returns>쓸 수 있는 슬롯 바이트다.</returns>
        public Span<byte> Slot(int sid)
        {
            Span<byte> raw = Pool.RawSlot(sid);
            raw.Clear();
            return raw;
        }
    }

    /// <summary>총기 group TYPE 번호를 고른다. 지상 검색은 group을 보지 않는다.</summary>
    private const int Gun = 40;

    /// <summary>후보 TYPE 번호를 고른다.</summary>
    private const int Candidate = 41;

    /// <summary>빈 해시는 후보 없이 빈 SID로 끝난다.</summary>
    [Fact]
    public void FindReturnsZeroWithEmptyHash()
    {
        var scene = new GroundScene();
        scene.TargetTypes[Gun].Range = 10f;
        Assert.Equal(new Sid(0), scene.Ground.Find(50f, 50f, Gun, 2u));
        Assert.Empty(scene.Assertions);
    }

    /// <summary>범위 문맥·소유자·좌표가 벗어나면 명시 거부한다.</summary>
    [Fact]
    public void FindRejectsOutOfRangeContext()
    {
        var scene = new GroundScene();
        scene.TargetTypes[Gun].Range = 10f;
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Ground.Find(50f, 50f, 188u, 2u));
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Ground.Find(50f, 50f, Gun, 9u));
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Ground.Find(float.NaN, 50f, Gun, 2u));
    }

    /// <summary>가장 가까운 지상 후보를 고르고 0/0을 쓰지 않는다.</summary>
    [Fact]
    public void FindSelectsClosestGroundTarget()
    {
        var scene = new GroundScene();
        scene.TargetTypes[Gun].Range = 10f;
        scene.Types[Gun].Group = 3;
        scene.Types[Candidate].Flags1 |= 0x10u;
        Span<byte> raw = scene.Slot(3);
        raw[10] = Candidate;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 55f);
        BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 55f);
        raw[34] = 2;
        scene.Hash.Select(1);
        scene.Hash.At(27, 27) = 3;
        Assert.Equal(new Sid(3), scene.Ground.Find(50f, 50f, Gun, 2u));
        Assert.Empty(scene.Assertions);
    }

    /// <summary>비행 후보는 지상 검색에서 제외한다.</summary>
    [Fact]
    public void MayTargetRejectsAirborne()
    {
        var scene = new GroundScene();
        scene.Types[Candidate].Flags1 |= 0x10u;
        scene.Types[Candidate].Flags2 |= 0x120000u;
        Span<byte> raw = scene.Slot(3);
        raw[10] = Candidate;
        var query = new GunTargetQuery { X = 50f, Y = 50f, CenterX = 49.5f, CenterY = 49.5f, Type = (uint)Gun, Direction = 0, Owner = 2u, Frame = 0 };
        Assert.False(scene.Ground.MayTarget(query, 3));
    }

    /// <summary>보행 운반자는 제외 TYPE이면 지상 검색에서 제외한다.</summary>
    [Fact]
    public void MayTargetWalkerExcludedTypeRejects()
    {
        var scene = new GroundScene();
        scene.Types[Candidate].Flags1 |= 0x10u;
        scene.Types[Candidate].Flags2 |= 0x10000u;
        Span<byte> raw = scene.Slot(3);
        raw[10] = Candidate;
        var query = new GunTargetQuery { X = 50f, Y = 50f, CenterX = 49.5f, CenterY = 49.5f, Type = 72u, Direction = 0, Owner = 2u, Frame = 0 };
        Assert.False(scene.Ground.MayTarget(query, 3));
    }

    /// <summary>보행 운반자는 Depend 일치이면 지상 검색에서 제외한다.</summary>
    [Fact]
    public void MayTargetWalkerDependRejects()
    {
        var scene = new GroundScene();
        scene.Types[Candidate].Flags1 |= 0x10u;
        scene.Types[Candidate].Flags2 |= 0x10000u;
        Span<byte> raw = scene.Slot(4);
        raw[10] = Candidate;
        BinaryPrimitives.WriteUInt16LittleEndian(raw.Slice(6, 2), 5);
        Span<byte> child = scene.Slot(5);
        child[10] = 1;
        var query = new GunTargetQuery { X = 50f, Y = 50f, CenterX = 49.5f, CenterY = 49.5f, Type = (uint)Gun, Direction = 0, Owner = 2u, Frame = 0 };
        Assert.False(scene.Ground.MayTarget(query, 4));
    }

    /// <summary>풀·표 누락과 판본·개수 불일치는 생성 단계에서 거부한다.</summary>
    [Fact]
    public void ConstructorRejectsMissingPoolAndMismatchedTables()
    {
        var scene = new GroundScene();
        Assert.Throws<ArgumentNullException>(() => new RawGunGroundTarget(null!, scene.Hash, scene.Types, scene.TargetTypes, scene.Targeting, scene.State, scene.Globals));
        var old = new RawSidPool(32768, true, null, OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawGunGroundTarget(old, scene.Hash, scene.Types, scene.TargetTypes, scene.Targeting, scene.State, scene.Globals));
        Assert.Throws<ArgumentException>(() => new RawGunGroundTarget(scene.Pool, scene.Hash, scene.Types[..100], scene.TargetTypes, scene.Targeting, scene.State, scene.Globals));
    }
}
