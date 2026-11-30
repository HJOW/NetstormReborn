using Netstorm.Core.Original;

// 원문 진단·현재 권한/TYPE 선택과 공유되지 않은 지역 난수 경계를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>선택된 효과 순서와 미선택 장치 지연·원 예외를 확인한다.</summary>
public sealed class BattleNuggetPlacementTests
{
    /// <summary>wall/지역 byte3의 서로 다른 seed와 현재 TYPE·전체 수량/범위 비트를 보존한다.</summary>
    [Theory]
    [InlineData(true, 0u)]
    [InlineData(false, uint.MaxValue)]
    public void SelectedSeedAndCurrentTypeReachActualPlacementInOrder(bool boss, uint quantity)
    {
        var rectangle = new FortRandomRectangle(-3.25f, 7.5f, 121.25f, 244.5f); uint type = 112; List<string> trace = [];
        RawBattleNuggetPlacement.Run(rectangle, quantity, new() { Single = () => true, Boss = () => boss, BuriedType = () => { trace.Add("type"); return type; } }, new()
        {
            SingleAssertion = () => trace.Add("assert"),
            WallSeconds = () => { trace.Add("wall"); type = 0xffffffab; return 1.25; },
            RegionZero = () => { trace.Add("region"); type = 77; return [1, 2, 3, 254, 5, 6]; },
            Place = (random, actual, region, count, kind, force) =>
            {
                trace.Add("place"); Assert.Equal(boss ? 41857u : 26162u, random.State()); Assert.Equal(rectangle, actual); Assert.Equal(-1, region); Assert.Equal(quantity, count); Assert.Equal(boss ? 0xffffffabu : 77u, kind); Assert.Equal(1u, force);
            },
        });
        Assert.Equal(new[] { "assert", boss ? "wall" : "region", "type", "place" }, trace);
    }
    /// <summary>진단이 현재 권한을 바꾸면 후속 seed 선택도 바뀌며 미선택 시각 장치를 요구하지 않는다.</summary>
    [Fact]
    public void DiagnosticReturnReadsCurrentBossAndLeavesUnselectedDeviceUntouched()
    {
        bool boss = true; int calls = 0;
        RawBattleNuggetPlacement.Run(default, 1, new() { Single = () => true, Boss = () => boss, BuriedType = () => 112 }, new()
        {
            SingleAssertion = () => boss = false, RegionZero = () => [0, 0, 0, 7, 0, 0],
            Place = (random, _, _, _, _, _) => { calls++; Assert.Equal(721u, random.State()); },
        }); Assert.Equal(1, calls);
    }
    /// <summary>시각의 원 예외는 현재 TYPE/배치보다 먼저 전파되고 선택되지 않은 진단은 필요 없다.</summary>
    [Fact]
    public void SelectedFailurePreservesExceptionAndOriginalEffectPrefix()
    {
        var failure = new IOException("원 시각 실패"); bool readType = false;
        Assert.Same(failure, Assert.Throws<IOException>(() => RawBattleNuggetPlacement.Run(default, 1, new() { Single = () => false, Boss = () => true, BuriedType = () => { readType = true; return 112; } }, new() { WallSeconds = () => throw failure }))); Assert.False(readType);
        Assert.Throws<InvalidOperationException>(() => RawBattleNuggetPlacement.Run(default, 1, new() { Single = () => false, Boss = () => false, BuriedType = () => throw failure }, new() { RegionZero = () => new byte[6] }));
        Assert.Throws<ArgumentException>(() => RawBattleNuggetPlacement.Run(default, 1, new() { Single = () => false, Boss = () => false }, new() { RegionZero = () => new byte[5] }));
    }
}
