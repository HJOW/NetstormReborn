// 원본 WORD 거리·정렬·엄격 최소와 귀환·간헐천 수집을 검사한다.
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawCarrierChoiceTests, ChoiceScene 형식이 있다.
namespace Netstorm.Core.Tests;

// 운반 후보 본체를 검사하는 클래스다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.
// 근거: cpppj o/RawCarrierChoice.h/.cpp의 RawCarrierChoice다.
public sealed class RawCarrierChoiceTests
{
    /// <summary>풀·타입·목록·보드·후크로 장면을 준비한다.</summary>
    private sealed class ChoiceScene
    {
        /// <summary>실제 풀이다. 기본 판본은 Patch1078이다.</summary>
        public readonly RawSidPool Pool = new(32768);

        /// <summary>같은 실제 188 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();

        /// <summary>현재 9개 Player의 귀환점/AI 포인터다.</summary>
        public readonly byte[] Players = new byte[9 * 0xb4];

        /// <summary>현재 별도 신전·아웃포스트 목록이다.</summary>
        public readonly RawPostPopList Returns = new() { Entries = new uint[8] };

        /// <summary>현재 간헐천 목록이다.</summary>
        public readonly RawPostPopList Geysers = new() { Entries = new uint[8] };

        /// <summary>같은 접근점 기하다.</summary>
        public readonly RawBoardTarget Board = new(new BoardTargetState());

        /// <summary>현재 탐색 설정이다.</summary>
        public readonly CarrierChoiceState State = new() { ComparePaths = false };

        /// <summary>기록한 원본 진단 줄이다.</summary>
        public readonly List<uint> Assertions = new();

        /// <summary>같은 실제 발자국·탐색 경계다.</summary>
        public readonly CarrierChoiceHooks Hooks = new();

        /// <summary>같은 실제 후보 본체다.</summary>
        public readonly RawCarrierChoice Choice;

        /// <summary>기본 이동값·좌표 발자국·무동작 탐색으로 장면을 준비한다.</summary>
        public ChoiceScene()
        {
            Hooks.Movement = _ => new RawPathPoint(1f, 90f);
            Hooks.Footprint = sid =>
            {
                ReadOnlySpan<byte> raw = Pool.Slot(sid.Value);
                float x = BitConverter.ToSingle(raw.Slice(14, 4)), y = BitConverter.ToSingle(raw.Slice(18, 4));
                return new SquidFootprint(x, y, x, y);
            };
            Hooks.Search = (_, _, _, _, _) => { };
            Hooks.ValidReturn = (_, _) => true;
            Hooks.ValidGeyser = (_, _) => true;
            Hooks.GraphFor = _ => 0u;
            Hooks.Assertion = line => Assertions.Add(line);
            Choice = new RawCarrierChoice(Pool, Types, Players, Returns, Geysers, () => 10.0, new RawCheckingFlag(), Board, State, Hooks);
        }

        /// <summary>슬롯을 비우고 좌표·TYPE을 쓴다.</summary>
        /// <param name="sid">준비할 SID 값이다.</param>
        /// <param name="type">쓸 TYPE 번호다.</param>
        /// <param name="x">쓸 X 좌표다.</param>
        /// <param name="y">쓸 Y 좌표다.</param>
        /// <returns>쓴 SID 값이다.</returns>
        public int Slot(int sid, byte type, float x, float y)
        {
            Span<byte> raw = Pool.RawSlot(sid);
            raw.Clear();
            raw[10] = type;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x);
            BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y);
            return sid;
        }
    }

    /// <summary>풀·표 누락과 판본·개수·Player9 불일치는 생성 단계에서 거부한다.</summary>
    [Fact]
    public void ConstructorRejectsMissingPoolAndMismatchedTables()
    {
        var scene = new ChoiceScene();
        var hooks = new CarrierChoiceHooks();
        Assert.Throws<ArgumentNullException>(() => new RawCarrierChoice(null!, scene.Types, scene.Players, scene.Returns, scene.Geysers, () => 0, new(), scene.Board, new(), hooks));
        var old = new RawSidPool(32768, true, null, OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawCarrierChoice(old, scene.Types, scene.Players, scene.Returns, scene.Geysers, () => 0, new(), scene.Board, new(), hooks));
        Assert.Throws<ArgumentException>(() => new RawCarrierChoice(scene.Pool, scene.Types[..100], scene.Players, scene.Returns, scene.Geysers, () => 0, new(), scene.Board, new(), hooks));
        Assert.Throws<ArgumentException>(() => new RawCarrierChoice(scene.Pool, scene.Types, new byte[8], scene.Returns, scene.Geysers, () => 0, new(), scene.Board, new(), hooks));
    }

    /// <summary>물리 범위를 벗어난 DWORD 후보는 SID로 바꾸지 않는다.</summary>
    [Fact]
    public void EvaluateRejectsOutOfRangeCandidate()
    {
        var scene = new ChoiceScene();
        scene.Slot(1, 40, 0f, 0f);
        var candidates = new RawPostPopList { Entries = [70000u] };
        candidates.Count = 1;
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Choice.Evaluate(candidates, new Sid(1), new Sid(0)));
    }

    /// <summary>빈 목록은 빈 SID로 끝난다.</summary>
    [Fact]
    public void EvaluateReturnsZeroWithEmptyList()
    {
        var scene = new ChoiceScene();
        scene.Slot(1, 40, 0f, 0f);
        var candidates = new RawPostPopList { Entries = [] };
        Assert.Equal(new Sid(0), scene.Choice.Evaluate(candidates, new Sid(1), new Sid(0)));
        Assert.Empty(scene.Assertions);
    }

    /// <summary>거친 WORD가 작은 후보를 고르고 0/0을 쓰지 않는다.</summary>
    [Fact]
    public void EvaluateSelectsSmallerTravelWord()
    {
        var scene = new ChoiceScene();
        scene.Slot(1, 40, 0f, 0f);
        scene.Slot(3, 40, 3f, 0f);
        scene.Slot(4, 40, 30f, 0f);
        var candidates = new RawPostPopList { Entries = [3u, 4u] };
        candidates.Count = 2;
        Assert.Equal(new Sid(3), scene.Choice.Evaluate(candidates, new Sid(1), new Sid(0)));
        Assert.Empty(scene.Assertions);
    }

    /// <summary>같은 WORD 동률은 뒤에 둔 후보가 남는다.</summary>
    [Fact]
    public void EvaluateKeepsLaterCandidateOnTie()
    {
        var scene = new ChoiceScene();
        scene.Slot(1, 40, 0f, 0f);
        scene.Slot(3, 40, 3f, 0f);
        scene.Slot(4, 40, 0f, 3f);
        var candidates = new RawPostPopList { Entries = [3u, 4u] };
        candidates.Count = 2;
        Assert.Equal(new Sid(4), scene.Choice.Evaluate(candidates, new Sid(1), new Sid(0)));
        Assert.Empty(scene.Assertions);
    }

    /// <summary>유효한 귀환점은 목록보다 먼저 들어가 그대로 고른다.</summary>
    [Fact]
    public void ChooseReturnPrefersValidHome()
    {
        var scene = new ChoiceScene();
        int parent = scene.Slot(1, 40, 0f, 0f);
        scene.Pool.RawSlot(parent)[34] = 2;
        int home = scene.Slot(9, 40, 50f, 0f);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Players.AsSpan(2 * 0xb4 + 0x7c, 4), (uint)home);
        scene.Returns.Count = 0;
        Assert.Equal(new Sid(unchecked((ushort)home)), scene.Choice.ChooseReturn(new Sid(unchecked((ushort)parent))));
        Assert.Empty(scene.Assertions);
    }

    /// <summary>귀환점이 없으면 간헐천 수집으로 가지 않고 빈 SID로 끝난다.</summary>
    [Fact]
    public void ChooseGeyserReturnsZeroWithoutHome()
    {
        var scene = new ChoiceScene();
        int parent = scene.Slot(1, 40, 0f, 0f);
        scene.Pool.RawSlot(parent)[34] = 2;
        scene.Returns.Count = 0;
        scene.Geysers.Count = 0;
        Assert.Equal(new Sid(0), scene.Choice.ChooseGeyser(new Sid(unchecked((ushort)parent))));
    }

    /// <summary>유효한 간헐천 하나는 귀환점 기준으로 그대로 고른다.</summary>
    [Fact]
    public void ChooseGeyserSelectsSingleValidGeyser()
    {
        var scene = new ChoiceScene();
        int parent = scene.Slot(1, 40, 0f, 0f);
        scene.Pool.RawSlot(parent)[34] = 2;
        int home = scene.Slot(9, 40, 50f, 0f);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Players.AsSpan(2 * 0xb4 + 0x7c, 4), (uint)home);
        int geyser = scene.Slot(11, 40, 60f, 0f);
        scene.Geysers.Entries[0] = (uint)geyser;
        scene.Geysers.Count = 1;
        scene.Returns.Count = 0;
        Assert.Equal(new Sid(unchecked((ushort)geyser)), scene.Choice.ChooseGeyser(new Sid(unchecked((ushort)parent))));
        Assert.Empty(scene.Assertions);
    }
}
