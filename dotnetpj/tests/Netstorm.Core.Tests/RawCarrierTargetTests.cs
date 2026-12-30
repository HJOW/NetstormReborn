// AI 운반 대상의 실제 접근/간헐천 이동/귀환 명령 순서를 검사한다.
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawCarrierTargetTests, CarrierTargetScene 형식이 있다.
namespace Netstorm.Core.Tests;

// 운반 대상 본체를 검사하는 클래스다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.
// 근거: cpppj o/RawCarrierTarget.h/.cpp의 RawCarrierTarget다.
public sealed class RawCarrierTargetTests
{
    /// <summary>풀·타입·Player·기하·전역·기록 갈래를 같은 실제 본체에 잇는 장면이다.</summary>
    private sealed class CarrierTargetScene
    {
        /// <summary>실제 풀이다. 기본 판본은 Patch1078이다.</summary>
        public readonly RawSidPool Pool = new(32768);

        /// <summary>같은 실제 188 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();

        /// <summary>현재 Player AI 포인터다. 9개 Player의 0xb4 stride다.</summary>
        public readonly byte[] Players = new byte[9 * 0xb4];

        /// <summary>같은 실제 접근점 기하다.</summary>
        public readonly RawBoardTarget Board = new(new BoardTargetState());

        /// <summary>현재 권한이다.</summary>
        public bool BossValue = true;

        /// <summary>기록한 경로 시작 요청이다.</summary>
        public readonly List<RawPathStartRequest> Starts = new();

        /// <summary>선택한 시작 갈래 결과다. 순서대로 꺼낸다.</summary>
        public readonly Queue<ulong> StartResults = new();

        /// <summary>기록한 발자국 조회 대상이다.</summary>
        public readonly List<int> Footprints = new();

        /// <summary>돌려줄 발자국이다.</summary>
        public SquidFootprint Footprint = new(100f, 200f, 140f, 240f);

        /// <summary>돌려줄 귀환 후보다.</summary>
        public Sid ReturnTarget = new(0);

        /// <summary>선택한 실제 하위다.</summary>
        public CarrierTargetHooks Hooks = new();

        /// <summary>같은 풀·TYPE·Player·기하에 기록 갈래를 연결한다.</summary>
        public CarrierTargetScene()
        {
            Hooks.Footprint = target =>
            {
                Footprints.Add(target.Value);
                return Footprint;
            };
            Hooks.Start = request =>
            {
                Starts.Add(request);
                return StartResults.Count == 0 ? 0u : StartResults.Dequeue();
            };
            Hooks.ChooseReturn = _ => ReturnTarget;
        }

        /// <summary>같은 풀/TYPE/Player/권한/기하로 운반 대상 본체를 만든다.</summary>
        /// <returns>조립한 운반 대상 본체다.</returns>
        public RawCarrierTarget Body() => new(Pool, Types, Players, () => BossValue, Board, Hooks);

        /// <summary>슬롯 바이트를 0으로 두고 free 비트를 지운다.</summary>
        /// <param name="sid">준비할 SID 값이다.</param>
        /// <returns>쓸 수 있는 슬롯 바이트다.</returns>
        public Span<byte> Slot(int sid)
        {
            Span<byte> raw = Pool.RawSlot(sid);
            raw.Clear();
            return raw;
        }
    }

    /// <summary>접근점은 첫 시도 실패 뒤 북·동 순서로 재시도한다.</summary>
    [Fact]
    public void StartTargetRetriesSidesInOrder()
    {
        var scene = new CarrierTargetScene();
        Span<byte> raw = scene.Slot(7);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 10f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20f);
        scene.StartResults.Enqueue(0u);
        scene.StartResults.Enqueue(0u);
        scene.StartResults.Enqueue(9u);
        Assert.Equal(9u, scene.Body().StartTarget(new Sid(7), new Sid(9), 0u, 0u));
        var board = new RawBoardTarget(new BoardTargetState());
        var rectangle = new SquidFootprint(100f, 200f, 140f, 240f);
        RawPathPoint first = board.Nearest(rectangle, new RawPathPoint(10f, 20f), 1);
        Assert.Equal(3, scene.Starts.Count);
        Assert.Equal(first, scene.Starts[0].Destination);
        Assert.Equal(board.Side(rectangle, 0, 1), scene.Starts[1].Destination);
        Assert.Equal(board.Side(rectangle, 2, 1), scene.Starts[2].Destination);
        Assert.Equal([7, 7, 7], scene.Starts.ConvertAll(request => (int)request.Parent));
    }

    /// <summary>네 번 재시도까지 실패하면 0으로 끝난다.</summary>
    [Fact]
    public void StartTargetReturnsZeroAfterAllRetriesFail()
    {
        var scene = new CarrierTargetScene();
        Span<byte> raw = scene.Slot(7);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 10f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20f);
        Assert.Equal(0u, scene.Body().StartTarget(new Sid(7), new Sid(9), 0u, 0u));
        Assert.Equal(5, scene.Starts.Count);
    }

    /// <summary>AI 조종 중인 부모의 귀환은 시작하지 않는다.</summary>
    [Fact]
    public void GoReturnSkipsControlledParent()
    {
        var scene = new CarrierTargetScene();
        Span<byte> raw = scene.Slot(7);
        raw[34] = 2;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(scene.Players.AsSpan(2 * 0xb4 + 0xb0, 4), 1u);
        Assert.Equal(0u, scene.Body().GoReturn(new Sid(7), new Sid(9)));
        Assert.Empty(scene.Starts);
    }

    /// <summary>AI 미조종 부모의 귀환은 한 번 시작한다.</summary>
    [Fact]
    public void GoReturnStartsUncontrolledParent()
    {
        var scene = new CarrierTargetScene();
        Span<byte> raw = scene.Slot(7);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 10f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20f);
        scene.StartResults.Enqueue(11u);
        Assert.Equal(11u, scene.Body().GoReturn(new Sid(7), new Sid(9)));
        Assert.Single(scene.Starts);
    }

    /// <summary>점유 중이거나 간헐천 genus가 아니면 간헐천 이동을 건너뛴다.</summary>
    [Fact]
    public void GoGeyserRejectsFreeOrNonGeyser()
    {
        var scene = new CarrierTargetScene();
        scene.StartResults.Enqueue(11u);
        Span<byte> busy = scene.Slot(8);
        busy[RawSidPool.StateOffset] |= RawSidPool.FreeBit;
        Assert.Equal(0u, scene.Body().GoGeyser(new Sid(7), new Sid(8)));
        Span<byte> raw = scene.Slot(9);
        raw[10] = 40;
        Assert.Equal(0u, scene.Body().GoGeyser(new Sid(7), new Sid(9)));
        Assert.Empty(scene.Starts);
    }

    /// <summary>간헐천이면 한 번 시작한다.</summary>
    [Fact]
    public void GoGeyserStartsForGeyserType()
    {
        var scene = new CarrierTargetScene();
        scene.Types[40].Flags2 |= 0x10000000u;
        scene.Types[40].Flags1 |= 0x10u;
        Span<byte> parent = scene.Slot(7);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(parent[14..], 10f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(parent[18..], 20f);
        Span<byte> raw = scene.Slot(9);
        raw[10] = 40;
        scene.StartResults.Enqueue(11u);
        Assert.Equal(11u, scene.Body().GoGeyser(new Sid(7), new Sid(9)));
        Assert.Single(scene.Starts);
    }

    /// <summary>서버 권한이 꺼져 있으면 귀환은 시작하지 않는다.</summary>
    [Fact]
    public void GoHomeReturnsZeroWithoutBoss()
    {
        var scene = new CarrierTargetScene { BossValue = false };
        scene.ReturnTarget = new Sid(9);
        Assert.Equal(0u, scene.Body().GoHome(new Sid(7)));
        Assert.Empty(scene.Starts);
        Assert.Empty(scene.Footprints);
    }

    /// <summary>서버 권한이 켜져 있으면 귀환 후보로 접근을 시작한다.</summary>
    [Fact]
    public void GoHomeDelegatesToStartTargetWithBoss()
    {
        var scene = new CarrierTargetScene();
        Span<byte> raw = scene.Slot(7);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 10f);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20f);
        scene.ReturnTarget = new Sid(9);
        scene.StartResults.Enqueue(11u);
        Assert.Equal(11u, scene.Body().GoHome(new Sid(7)));
        Assert.Single(scene.Starts);
    }

    /// <summary>풀·표·Player·권한·기하·갈래 누락과 판본·개수 불일치를 생성 단계에서 거부한다.</summary>
    [Fact]
    public void ConstructorRejectsMissingParts()
    {
        var scene = new CarrierTargetScene();
        Assert.Throws<ArgumentNullException>(() => new RawCarrierTarget(null!, scene.Types, scene.Players, () => true, scene.Board, new CarrierTargetHooks()));
        Assert.Throws<ArgumentNullException>(() => new RawCarrierTarget(scene.Pool, null!, scene.Players, () => true, scene.Board, new CarrierTargetHooks()));
        Assert.Throws<ArgumentException>(() => new RawCarrierTarget(new RawSidPool(32768, true, null, OriginalEdition.Cd1072), scene.Types, scene.Players, () => true, scene.Board, new CarrierTargetHooks()));
        Assert.Throws<ArgumentException>(() => new RawCarrierTarget(scene.Pool, scene.Types[..100], scene.Players, () => true, scene.Board, new CarrierTargetHooks()));
        Assert.Throws<ArgumentException>(() => new RawCarrierTarget(scene.Pool, scene.Types, new byte[10], () => true, scene.Board, new CarrierTargetHooks()));
    }
}
