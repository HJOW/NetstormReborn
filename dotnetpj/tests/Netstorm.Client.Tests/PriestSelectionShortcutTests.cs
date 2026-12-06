using Netstorm.Client.Input;

// 원본 P/R 키의 사제 조회·첫 선택·반복 가운데 명령과 누적 카운터를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/PriestSelectionShortcut.cpp의 조회·선택·View 큐를 검사한다.</summary>
public sealed class PriestSelectionShortcutTests
{
    /// <summary>같은 장기 선택·누적과 실제 호출 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>현재 선택 SID다.</summary>
        public uint Selected = 5;

        /// <summary>현재 누적 카운터(005caf40)다.</summary>
        public uint Repeated;

        /// <summary>실제 장치 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>조회가 돌려줄 후보 SID다.</summary>
        public uint Found = 9;

        /// <summary>현재 소유자 값이다.</summary>
        public uint Owner = 3;

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public PriestSelectionShortcutHooks Hooks(Func<bool>? pieceHeld = null, Action? cancel = null) => new()
        {
            LocalOwner = () => { Calls.Add("owner"); return Owner; },
            ViewCommand = () => { Calls.Add("view"); return 0x005429d4u; },
            Find = owner => { Calls.Add($"find:{owner}"); return Found; },
            Select = (sid, force, activate) => Calls.Add($"select:{sid},{force},{activate}"),
            Queue = (command, first, second) => Calls.Add($"queue:{command:x},{first},{second}"),
            PieceHeld = pieceHeld,
            CancelPiece = cancel,
        };
    }

    /// <summary>후보가 바뀌면 카운터를 0으로 두고 선택 뒤 1로 센다.</summary>
    [Fact]
    public void DifferentCandidateResetsCountAndSelects()
    {
        var scene = new Scene { Repeated = 3, Found = 7 };
        PriestSelectionShortcut.SelectPriestByKey(ref scene.Selected, ref scene.Repeated, scene.Hooks());
        Assert.Equal(["owner", "find:3", "select:7,0,1"], scene.Calls);
        Assert.Equal(5u, scene.Selected);
        Assert.Equal(1u, scene.Repeated);
    }

    /// <summary>같은 후보가 카운터 비0이면 View 명령을 큐에 넣고 선택하지 않는다.</summary>
    [Fact]
    public void SameCandidateWithCountQueuesView()
    {
        var scene = new Scene { Repeated = 2, Found = 5 };
        PriestSelectionShortcut.SelectPriestByKey(ref scene.Selected, ref scene.Repeated, scene.Hooks());
        Assert.Equal(["owner", "find:3", "owner", "view", "queue:5429d4,3,3"], scene.Calls);
        Assert.Equal(2u, scene.Repeated);
    }

    /// <summary>같은 후보라도 카운터가 0이면 선택하고 1로 센다.</summary>
    [Fact]
    public void SameCandidateWithoutCountSelects()
    {
        var scene = new Scene { Repeated = 0, Found = 5 };
        PriestSelectionShortcut.SelectPriestByKey(ref scene.Selected, ref scene.Repeated, scene.Hooks());
        Assert.Equal(["owner", "find:3", "select:5,0,1"], scene.Calls);
        Assert.Equal(1u, scene.Repeated);
    }

    /// <summary>조각이 붙어 있으면 선택보다 취소를 먼저 수행한다.</summary>
    [Fact]
    public void PieceHeldCancelsBeforeSelect()
    {
        var scene = new Scene { Repeated = 0, Found = 9 };
        bool cancelled = false;
        PriestSelectionShortcut.SelectPriestByKey(ref scene.Selected, ref scene.Repeated,
            scene.Hooks(() => true, () => cancelled = true));
        Assert.True(cancelled);
        Assert.Equal(["owner", "find:3", "select:9,0,1"], scene.Calls);
        Assert.Equal(1u, scene.Repeated);
    }

    /// <summary>조각 장치 한쪽만 있으면 원문 순서 그대로 선택한다.</summary>
    [Fact]
    public void PartialPieceHooksKeepOriginalOrder()
    {
        var scene = new Scene { Repeated = 0, Found = 9 };
        PriestSelectionShortcut.SelectPriestByKey(ref scene.Selected, ref scene.Repeated, scene.Hooks(() => true, null));
        Assert.Equal(["owner", "find:3", "select:9,0,1"], scene.Calls);
    }

    /// <summary>필수 장치 누락은 해당 위치에서 실패한다.</summary>
    [Fact]
    public void MissingRequiredHookThrows()
    {
        var scene = new Scene();
        Assert.Throws<ArgumentNullException>(() => PriestSelectionShortcut.SelectPriestByKey(ref scene.Selected, ref scene.Repeated, null!));
        Assert.Throws<InvalidOperationException>(() => PriestSelectionShortcut.SelectPriestByKey(ref scene.Selected, ref scene.Repeated, new PriestSelectionShortcutHooks()));
    }
}
