using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Core.Tests; // 튜토리얼 1 판정이 현재 월드 저장소를 읽는지 확인한다.

/// <summary>독립 원본 판정기와 현재 공유 목록·전역의 연결을 검사한다.</summary>
public sealed class TutorialOneCurrentTests
{
    /// <summary>반복 중 실제 목록 배열과 개수가 바뀌면 다음 조회에 바로 반영한다.</summary>
    [Fact]
    public void SharedGeysersAreReadAgainDuringTraversal()
    {
        var actual = new RawPostPopList { Entries = [11, 12, 13], Count = 3 };
        var list = new RecentGeyserList(actual); var trace = new List<uint>(); int advances = 0;
        var judge = new TutorialOne(new() { Stage = () => 'D', CurrentLocalPlayer = () => 2 }, list, new()
        {
            BuiltForGenus = _ => 0, Money = _ => 0, Advance = () => advances++, SpawnGeysers = () => { }, TempleOf = owner => { Assert.Equal(2u, owner); return 99; },
            GraphFor = sid => { trace.Add(sid); if (sid == 11) { actual.Entries[1] = 44; actual.Count = 2; } return 7; }
        });
        Assert.Equal(0u, judge.Handle(0)); Assert.Equal(new uint[] { 99, 11, 44 }, trace); Assert.Equal(2, advances);
        Assert.Equal(2u, list.Count);
    }

    /// <summary>현재 SP 조회 허용과 소유자는 각 판정에서 다시 읽는다.</summary>
    [Fact]
    public void CurrentPlayerAndPermissionAreReadAgain()
    {
        uint owner = 1, shown = 0; var queried = new List<uint>(); int advances = 0;
        var judge = new TutorialOne(new() { Stage = () => 'E', CurrentLocalPlayer = () => owner, CurrentBattleShown = () => shown }, new(), new()
        {
            BuiltForGenus = _ => 0, GraphFor = _ => 0, Money = value => { queried.Add(value); return 200; },
            Advance = () => advances++, SpawnGeysers = () => { }, TempleOf = _ => 0
        });
        _ = judge.Handle(0); owner = 3; shown = 1; _ = judge.Handle(0); owner = 4; _ = judge.Handle(0);
        Assert.Equal(new uint[] { 3, 4 }, queried); Assert.Equal(2, advances);
    }
}
