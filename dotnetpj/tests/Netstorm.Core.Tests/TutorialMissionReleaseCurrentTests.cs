using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Client 제한 상자와 현재 AI 반납 장치를 원문 소멸 위치에서 공유하는지 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>기존 Player 경로와 현재 소유자 경로가 같은 직접 쓰기·unwind 본체를 사용하는지 검증한다.</summary>
public sealed class TutorialMissionReleaseCurrentTests
{
    /// <summary>현재 Client의 signed 두 상자가 Start 뷰와 원문 소멸 본체를 양방향으로 공유한다.</summary>
    [Fact]
    public void StartAndReleaseShareCurrentSignedConstraintBoxes()
    {
        var salvage = new IntBox { Value = int.MinValue }; var ascend = new IntBox { Value = -7 };
        var start = new MissionStartGlobals { SharedDenySalvage = salvage, SharedDenyAscend = ascend };
        Assert.Equal(int.MinValue, start.DenySalvage); start.DenyAscend = int.MaxValue; Assert.Equal(int.MaxValue, ascend.Value);
        var gate = new MissionFrameGateState { TutorialNumber = 8, Stage = 70, StageDirty = 1 }; var globals = new TutorialMissionReleaseGlobals { MissionNumber = 6 }; var calls = new List<string>();
        RawTutorialMissionRelease.ReleaseUsingCurrentBrains(start, gate, globals,
            value => { Assert.Equal(1u, value); Assert.Equal(int.MinValue, salvage.Value); calls.Add("allow"); },
            () => { Assert.Equal(0, salvage.Value); Assert.Equal(0, ascend.Value); Assert.Equal(0, gate.Stage); Assert.Equal(0u, globals.MissionNumber); calls.Add("brains"); },
            () => calls.Add("base"));
        Assert.Equal(new[] { "allow", "brains", "base" }, calls);
    }
    /// <summary>선택된 현재 AI 장치 누락도 여섯 선행 쓰기를 유지하고 기본 Mission을 정확히 한 번 반납한다.</summary>
    [Fact]
    public void MissingCurrentBrainsRetainsResetsAndRunsBaseOnce()
    {
        var start = new MissionStartGlobals { DenySalvage = 7, DenyAscend = 8 }; var gate = new MissionFrameGateState { TutorialNumber = 3, Stage = 66, StageDirty = 1 }; var globals = new TutorialMissionReleaseGlobals { MissionNumber = 9 }; int bases = 0;
        Assert.Throws<InvalidOperationException>(() => RawTutorialMissionRelease.ReleaseUsingCurrentBrains(start, gate, globals, _ => { }, null, () => bases++));
        Assert.Equal(1, bases); Assert.Equal(0, start.DenySalvage); Assert.Equal(0, start.DenyAscend); Assert.Equal(0u, globals.MissionNumber);
        Assert.Equal(0u, gate.TutorialNumber); Assert.Equal(0, gate.Stage); Assert.Equal(0u, gate.StageDirty);
    }
    /// <summary>같은255DWORD 허용 helper는 부분 뷰의 양쪽 이웃과 마지막 미초기화 칸을 보존한다.</summary>
    [Theory]
    [InlineData(0, 1u)]
    [InlineData(1, 0u)]
    [InlineData(int.MinValue, 0u)]
    public void SharedAllowAllPreservesUnwrittenNeighbors(int allowed, uint expected)
    {
        uint[] storage = Enumerable.Repeat(0xdeadbeefu, 260).ToArray(); TotalMade.SetAllowAll(storage.AsSpan(3, 256), allowed);
        Assert.All(storage[..3], value => Assert.Equal(0xdeadbeefu, value)); Assert.All(storage[3..258], value => Assert.Equal(expected, value));
        Assert.All(storage[258..], value => Assert.Equal(0xdeadbeefu, value));
    }
}
