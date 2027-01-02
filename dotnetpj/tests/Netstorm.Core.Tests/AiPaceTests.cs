using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 AiPaceTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>11차 난이도의 인공지능별 행동 속도(<see cref="AiPace"/>)를 검사한다. 값은 cpppj <c>AiDifficultyTests.cpp</c>의 AiPace 검사와 같다.</summary>
/// <remarks>2027-01-02 2.529에서 추가했다.</remarks>
public sealed class AiPaceTests
{
    /// <summary>난이도의 배율을 쓰는 속도를 만든다.</summary>
    /// <param name="level">난이도다.</param>
    private static AiPace Create(AiDifficultyLevel level) { var pace = new AiPace(); pace.Reset(AiDifficulty.CycleFactor(level)); return pace; }

    /// <summary>보통은 원본 상수와 같고 다른 단계는 대기·완공 뒤 휴식·탐색량에 같은 배율을 쓴다.</summary>
    [Fact]
    public void ScalesEveryWait()
    {
        AiPace normal = Create(AiDifficultyLevel.Normal);
        normal.PlaceBuilding(10.0);
        Assert.Equal((20.0, 1000, 0.0, false), (normal.Wait(20.0), normal.Budget(1000), normal.FinishBuilding(22.0), normal.Resting(0.0)));
        Assert.True(normal.UnitReady(7, true, 1.0) && normal.UnitReady(7, false, 9.0));

        AiPace easy = Create(AiDifficultyLevel.Easy);
        Assert.Equal((40.0, 500, 0.0), (easy.Wait(20.0), easy.Budget(1000), easy.FinishBuilding(5.0)));
        easy.PlaceBuilding(10.0); easy.PlaceSupply(12.0);
        Assert.Equal(34.0, easy.FinishBuilding(22.0)); // 짓는 데 걸린 12초를 한 번만 더 쉰다.
        Assert.True(easy.Resting(33.9) && !easy.Resting(34.0));
        Assert.Equal((24.0, 0.0), (easy.FinishSupply(18.0), easy.FinishBuilding(30.0)));

        AiPace slow = Create(AiDifficultyLevel.VeryEasy); slow.PlaceBuilding(10.0);
        Assert.Equal((50.0, 125, 1), (slow.FinishBuilding(20.0), slow.Budget(500), slow.Budget(1)));
        AiPace fast = Create(AiDifficultyLevel.VeryHard); fast.PlaceBuilding(10.0);
        Assert.Equal((10.0, 2000, 0.0), (fast.Wait(20.0), fast.Budget(1000), fast.FinishBuilding(20.0)));
    }

    /// <summary>유닛마다 이동한 시간만큼 따로 쉬고, 새 인공지능은 이전 기록을 잇지 않으며, 본체마다 속도가 다르다.</summary>
    [Fact]
    public void RestsEachUnitAndBrainSeparately()
    {
        AiPace easy = Create(AiDifficultyLevel.Easy);
        Assert.True(easy.UnitReady(1, false, 0.0));
        easy.UnitReady(1, true, 1.0); easy.UnitReady(1, true, 5.0);
        Assert.Equal((false, false, true, true), (easy.UnitReady(1, false, 5.1), easy.UnitReady(1, false, 8.9), easy.UnitReady(1, false, 9.0), easy.UnitReady(2, false, 5.1)));
        easy.UnitReady(1, true, 10.0); easy.Reset(2.0);
        Assert.True(easy.UnitReady(1, false, 10.5));

        var memory = new RawAiBrainMemory(0x1000, static _ => { });
        uint first = memory.Allocate(8), second = memory.Allocate(8);
        memory.Pace(first).Reset(2.0);
        Assert.Equal((2.0, 1.0), (memory.Pace(first).Factor, memory.Pace(second).Factor));
        memory.Free(first);
        Assert.Throws<ArgumentOutOfRangeException>(() => memory.Pace(first));
    }
}
