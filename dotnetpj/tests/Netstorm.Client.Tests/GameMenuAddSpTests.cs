using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 게임 메뉴의 현재 모드별 SP 명령을 검사한다.

/// <summary>원본 signed 인자와 비선택·키 뗌 경계를 검증한다.</summary>
public sealed class GameMenuAddSpTests
{
    /// <summary>편집·미션 모드에서는 signed 인자를, 다른 모드에서는 0도 실제 가산기에 보낸다.</summary>
    [Theory]
    [InlineData(0u, false, -123, 0f)]
    [InlineData(1u, false, -123, -123f)]
    [InlineData(0u, true, 10000, 10000f)]
    public void AppliesModeAndSignedAmount(uint editor, bool mission, int amount, float expected)
    {
        var calls = new List<float>();
        Assert.True(GameMenuAddSp.Dispatch(new InputEvent(0x02000061u, 0, amount), () => editor, () => mission, calls.Add));
        Assert.Equal(expected, Assert.Single(calls));
    }

    /// <summary>다른 명령과 뗌은 현재 모드와 장부를 읽지 않는다.</summary>
    [Fact]
    public void UnrelatedAndReleaseDoNotReadEffects()
    {
        Assert.False(GameMenuAddSp.Dispatch(new InputEvent(0x02000062u, 0, 1), null!, null!, null!));
        Assert.True(GameMenuAddSp.Dispatch(new InputEvent(0x82000061u, 0, 1), null!, null!, null!));
    }
}
