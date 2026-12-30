using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 원본 N 키의 다음 이동 유닛 검색과 선택/카메라/정지 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NextUnitSelection.cpp의 검색·선택·가운데·정지 순서를 검사한다.</summary>
public sealed class NextUnitSelectionTests
{
    /// <summary>같은 실제 풀·TYPE·선택 owner를 준비한다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 10.78 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);

        /// <summary>같은 실제 188TYPE 표다.</summary>
        public readonly IReadOnlyList<OriginalTypeRecord> Types =
            Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToList();

        /// <summary>같은 장기 선택 SID와 정지·다중 호출 기록이다.</summary>
        public uint Selected;

        /// <summary>실제 장치를 기록하며 선택 SID는 호출자가 보관한다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>앞의 클라이언트 번호부터 후보를 순서대로 확보한다.</summary>
        public Scene()
        {
            // SID 5~12를 차례로 할당해 시험 객체 자리를 확보한다.
            for (int sid = 5; sid <= 12; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
        }

        /// <summary>같은 풀 슬롯에 TYPE·소유자·해제 비트를 쓴다.</summary>
        public void Put(int sid, int type, byte owner, bool free)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid);
            raw[10] = unchecked((byte)type); raw[34] = owner;
            if (free) raw[RawSidPool.StateOffset] |= RawSidPool.FreeBit;
        }

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public NextUnitSelectionHooks Hooks(Func<uint>? paused = null) => new()
        {
            LocalOwner = () => 1,
            Paused = paused ?? (() => 0),
            Select = (sid, force, activate) => Calls.Add($"select:{sid},{force},{activate}"),
            Center = sid => Calls.Add($"center:{sid}"),
            Multiple = (sid, value) => Calls.Add($"multiple:{sid},{value}"),
        };
    }

    /// <summary>앞 소유 이동 유닛을 순서대로 고르고 선택·가운데·확정을 같은 순서로 부른다.</summary>
    [Fact]
    public void SelectsFirstOwnedMobileInPoolOrder()
    {
        var scene = new Scene();
        scene.Types[1].Flags2 = 0x30000; scene.Types[2].Flags2 = 0x30000;
        scene.Put(5, 1, 1, false); scene.Put(6, 1, 1, false); scene.Put(7, 2, 1, false);
        uint selected = 0;
        NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 0, scene.Hooks());
        Assert.Equal(["select:5,0,1", "center:5", "select:5,0,1"], scene.Calls);
        Assert.Equal(0u, selected);
    }

    /// <summary>마지막 후보 뒤에는 처음으로 순환한다.</summary>
    [Fact]
    public void WrapsAroundAfterLastCandidate()
    {
        var scene = new Scene();
        scene.Types[1].Flags2 = 0x30000; scene.Types[2].Flags2 = 0x30000;
        // SID 6~11에 다른 소유자의 객체를 놓아 후보가 아니게 한다.
        scene.Put(5, 1, 1, false); for (int sid = 6; sid <= 11; sid++) scene.Put(sid, 1, 2, false);
        scene.Put(12, 1, 1, false);
        uint selected = 12;
        NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 0, scene.Hooks());
        Assert.Equal(["select:5,0,1", "center:5", "select:5,0,1"], scene.Calls);
    }

    /// <summary>정지 중에는 첫 선택·가운데까지만 하고 확정·다중을 건드리지 않는다.</summary>
    [Fact]
    public void PausedSkipsConfirmAndMultiple()
    {
        var scene = new Scene();
        scene.Types[1].Flags2 = 0x30000;
        scene.Put(5, 1, 1, false); scene.Put(6, 1, 1, false);
        uint selected = 5;
        NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 1, scene.Hooks(() => 1));
        Assert.Equal(["select:6,0,1", "center:6"], scene.Calls);
    }

    /// <summary>현재 선택이 살아 있는 이동 유닛이면 다중으로 잇고 확정 선택을 생략한다.</summary>
    [Fact]
    public void ShiftWithLiveSelectionUsesMultiple()
    {
        var scene = new Scene();
        scene.Types[1].Flags2 = 0x30000;
        scene.Put(5, 1, 1, false); scene.Put(6, 1, 1, false);
        uint selected = 5;
        NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 1, scene.Hooks());
        Assert.Equal(["select:6,0,1", "center:6", "multiple:6,1"], scene.Calls);
    }

    /// <summary>해제된 현재 선택은 0으로 보고 처음부터 다시 검색한다.</summary>
    [Fact]
    public void ReleasedSelectionRestartsFromBeginning()
    {
        var scene = new Scene();
        scene.Types[1].Flags2 = 0x30000;
        scene.Put(5, 1, 1, false); scene.Put(6, 1, 1, false); scene.Put(7, 1, 1, false);
        scene.Pool.Release(6);
        uint selected = 6;
        NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 0, scene.Hooks());
        Assert.Equal(["select:5,0,1", "center:5", "select:5,0,1"], scene.Calls);
    }

    /// <summary>일치하는 후보가 없으면 장치를 부르지 않는다.</summary>
    [Fact]
    public void NoCandidateCallsNothing()
    {
        var scene = new Scene();
        scene.Types[1].Flags2 = 0x30000;
        // 모든 객체를 다른 소유자 것으로 놓아 후보를 없앤다.
        for (int sid = 5; sid <= 12; sid++) scene.Put(sid, 1, 2, false);
        uint selected = 0;
        NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 0, scene.Hooks());
        Assert.Empty(scene.Calls);
    }

    /// <summary>풀·표·장치 계약 위반은 해당 위치에서 실패한다.</summary>
    [Fact]
    public void RejectsBadPoolTypesAndHooks()
    {
        var scene = new Scene();
        uint selected = 0;
        Assert.Throws<ArgumentException>(() => NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types.Take(5).ToList(), ref selected, 0, scene.Hooks()));
        Assert.Throws<ArgumentNullException>(() => NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 0, null!));
        scene.Types[1].Flags2 = 0x30000; scene.Put(5, 1, 1, false);
        Assert.Throws<InvalidOperationException>(() => NextUnitSelection.SelectNextMovingUnit(scene.Pool, scene.Types, ref selected, 0, new NextUnitSelectionHooks { LocalOwner = () => 1 }));
    }
}
