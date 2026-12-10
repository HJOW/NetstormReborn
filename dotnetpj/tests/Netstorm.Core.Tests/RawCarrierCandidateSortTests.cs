// 원본 비교기와 CRT 정렬의 폭·동률·pivot 순서를 검사한다.
namespace Netstorm.Core.Tests;

using Netstorm.Core.Original;

// 후보 정렬 본체를 검사하는 클래스다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.
// 근거: cpppj o/RawCarrierCandidateSort.h/.cpp의 RawCarrierCandidateSort다. 세션 결선은 R6 후속에서 잇는다.
public sealed class RawCarrierCandidateSortTests
{
    /// <summary>풀·정렬기로 장면을 준비한다.</summary>
    private sealed class SortScene
    {
        /// <summary>실제 풀이다. 기본 판본은 Patch1078이다.</summary>
        public readonly RawSidPool Pool = new(32768);

        /// <summary>같은 실제 풀의 정렬 본체다.</summary>
        public readonly RawCarrierCandidateSort Sorter;

        /// <summary>빈 해시로 장면을 준비한다.</summary>
        public SortScene()
        {
            Sorter = new RawCarrierCandidateSort(Pool);
        }

        /// <summary>슬롯을 비우고 WORD를 쓴다.</summary>
        /// <param name="sid">준비할 SID 값이다.</param>
        /// <param name="word">쓸 raw+8 WORD 값이다.</param>
        public void Slot(int sid, ushort word)
        {
            Span<byte> raw = Pool.RawSlot(sid);
            raw.Clear();
            raw[8] = (byte)word;
            raw[9] = (byte)(word >> 8);
        }
    }

    /// <summary>작은 WORD가 앞으로 오고 동률은 먼저 온 후보가 남는다.</summary>
    [Fact]
    public void SortOrdersByWordWithFirstWinsOnTie()
    {
        var scene = new SortScene();
        scene.Slot(3, 30);
        scene.Slot(4, 10);
        scene.Slot(5, 20);
        scene.Slot(6, 10);
        var values = new List<uint> { 3u, 4u, 5u, 6u };
        scene.Sorter.Sort(values);
        Assert.Equal([4u, 6u, 5u, 3u], values);
    }

    /// <summary>범위 밖 SID는 유효한 SID보다 뒤에 둔다.</summary>
    [Fact]
    public void SortPutsOutOfRangeLast()
    {
        var scene = new SortScene();
        scene.Slot(3, 30);
        var values = new List<uint> { 3u, 40000u };
        scene.Sorter.Sort(values);
        Assert.Equal([3u, 40000u], values);
    }

    /// <summary>한 항목 이하는 그대로 두고 풀·판본 누락은 생성 단계에서 거부한다.</summary>
    [Fact]
    public void SortKeepsShortListsAndRejectsBadPool()
    {
        var scene = new SortScene();
        var single = new List<uint> { 3u };
        scene.Sorter.Sort(single);
        Assert.Equal([3u], single);
        Assert.Throws<ArgumentNullException>(() => new RawCarrierCandidateSort(null!));
        var old = new RawSidPool(32768, true, null, OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawCarrierCandidateSort(old));
    }
}
