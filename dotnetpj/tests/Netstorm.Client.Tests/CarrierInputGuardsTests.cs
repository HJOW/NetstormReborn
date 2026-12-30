// 운반체 입력 갈고리의 범위·시기·난수·음향 이름 판정이 원문과 같은지 창 없이 검증한다.
using Netstorm.Client.Input;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CarrierInputGuardsTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 같은 원문 상수·순서를 빌리는 운반체 가드 집중 검사다.
public sealed class CarrierInputGuardsTests
{
    /// <summary>내용물 WORD 상한을 지킨다.</summary>
    [Theory]
    [InlineData(0u)]
    [InlineData(65535u)]
    public void CheckDropContent_AcceptsWordRange(uint content)
    {
        CarrierInputGuards.CheckDropContent(content);
    }

    /// <summary>내용물 WORD를 넘으면 거부한다.</summary>
    [Fact]
    public void CheckDropContent_RejectsBeyondWord()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarrierInputGuards.CheckDropContent(65536u));
    }

    /// <summary>미션에서는 시각을 읽지 않고 언제나 희생할 수 있다.</summary>
    [Fact]
    public void ResolveEarlySacrifice_MissionNeverReadsClock()
    {
        Assert.False(CarrierInputGuards.ResolveEarlySacrifice(true, () => throw new InvalidOperationException(), () => throw new InvalidOperationException()));
    }

    /// <summary>대전은 기한(005c8618) 전까지만 이르다. 기한이 지워져 0이면 희생할 수 있다.</summary>
    [Theory]
    [InlineData(149.9, 150.0, true)]
    [InlineData(150.0, 150.0, false)]
    [InlineData(151.0, 150.0, false)]
    [InlineData(10.0, 0.0, false)]
    public void ResolveEarlySacrifice_BattleWaitsForDeadline(double now, double deadline, bool early)
    {
        Assert.Equal(early, CarrierInputGuards.ResolveEarlySacrifice(false, () => now, () => deadline));
    }

    /// <summary>희생 메뉴는 임무 게시 때만 숨긴다.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ShouldShowSacrifice_MirrorsMissionPost(bool missionPost, bool expected)
    {
        Assert.Equal(expected, CarrierInputGuards.ShouldShowSacrifice(missionPost));
    }

    /// <summary>난수는 구간 폭으로 다음 값을 받아 더한다.</summary>
    [Fact]
    public void NextCarrierRandom_AddsNextWidth()
    {
        List<uint> widths = [];
        int value = CarrierInputGuards.NextCarrierRandom(3, 7, width => { widths.Add(width); return 2; });
        Assert.Equal(5, value);
        Assert.Equal([4u], widths);
    }

    /// <summary>빈 구간은 거부한다.</summary>
    [Theory]
    [InlineData(7, 7)]
    [InlineData(8, 7)]
    public void NextCarrierRandom_RejectsEmptyRange(int low, int high)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarrierInputGuards.NextCarrierRandom(low, high, _ => 0));
    }

    /// <summary>음향 이름은 원문 표 순서와 같다.</summary>
    [Theory]
    [InlineData(true, 0u, "priestMove1.wav")]
    [InlineData(true, 1u, "priestMove3.wav")]
    [InlineData(false, 0u, "golemMove1.wav")]
    [InlineData(false, 3u, "golemMove5.wav")]
    public void MoveSoundName_MatchesOriginalTables(bool priest, uint index, string expected)
    {
        Assert.Equal(expected, CarrierInputGuards.MoveSoundName(priest, index));
    }

    /// <summary>표 밖 직접 인덱스는 거부한다.</summary>
    [Theory]
    [InlineData(true, 2u)]
    [InlineData(false, 4u)]
    public void MoveSoundName_RejectsBeyondTable(bool priest, uint index)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarrierInputGuards.MoveSoundName(priest, index));
    }
}
