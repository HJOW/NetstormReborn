using Netstorm.Client.Mission;

// Early Missions Tutorial1~6의 40단계/39키 대응을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>
/// DN-TUT-1 데이터 표가 원문 40행과 39개 번역 키를 정확히 보존하는지 확인한다.
/// 2026-12-05 1.791에서 cpppj TutorialObjectiveCatalog.inc를 DN에 옮기며 추가했다.
/// </summary>
public sealed class TutorialObjectiveCatalogTests
{
    /// <summary>40단계가 미션별로 중복 없이 배치되고 고유 영어 키가 38+대기1=39인지 검사한다.</summary>
    [Fact]
    public void CatalogKeepsFortyStepsAndThirtyNineKeys()
    {
        IReadOnlyList<TutorialObjectiveCatalog.Entry> entries = TutorialObjectiveCatalog.Entries;
        Assert.Equal(40, entries.Count);
        // 미션별 행 수는 원문 조건표와 같다.
        Assert.Equal(new[] { 6, 8, 7, 8, 6, 5 }, Enumerable.Range(1, 6).Select(tutorial => entries.Count(entry => entry.Tutorial == tutorial)));
        // 같은 미션 안에서 단계는 중복되지 않고 모두 A~I 범위다.
        foreach (IGrouping<int, TutorialObjectiveCatalog.Entry> group in entries.GroupBy(entry => entry.Tutorial))
            Assert.Equal(group.Count(), group.Select(entry => entry.Stage).Distinct().Count());
        Assert.All(entries, entry => Assert.InRange(entry.Stage, 'A', 'I'));
        Assert.All(entries, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Key)));
        // 40단계는 중복 두 쌍을 공유해 고유 행동 키38개이며, 대기 키를 더하면39개다.
        Assert.Equal(38, entries.Select(entry => entry.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(39, entries.Select(entry => entry.Key).Append(TutorialObjectiveCatalog.WaitingKey).Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>조회가 미션/단계 대소문자와 중복 키 공유, 없는 단계 null을 원문대로 다루는지 검사한다.</summary>
    [Fact]
    public void FindSharesDuplicateKeysAndRejectsMissingStages()
    {
        Assert.Equal("Press F4 to return to your island, or place a bridge.", TutorialObjectiveCatalog.Find(1, 'A'));
        Assert.Equal(TutorialObjectiveCatalog.Find(1, 'a'), TutorialObjectiveCatalog.Find(1, 'A'));
        Assert.Equal("Start the ritual with your Priest and wait for the sacrifice.", TutorialObjectiveCatalog.Find(4, 'H'));
        Assert.Equal("Destroy all enemy Sun Disc Throwers, Whirlibases, and Thunder Cannons.", TutorialObjectiveCatalog.Find(6, 'E'));
        Assert.Equal(TutorialObjectiveCatalog.Find(2, 'C'), TutorialObjectiveCatalog.Find(3, 'C'));
        Assert.Equal(TutorialObjectiveCatalog.Find(3, 'G'), TutorialObjectiveCatalog.Find(4, 'E'));
        Assert.Null(TutorialObjectiveCatalog.Find(1, 'G'));
        Assert.Null(TutorialObjectiveCatalog.Find(7, 'A'));
    }
}
