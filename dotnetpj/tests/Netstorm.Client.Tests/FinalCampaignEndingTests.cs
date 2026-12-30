using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 FinalCampaignEndingTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 11.01 최종 캠페인 엔딩의 무장·확인·종료·화면 맞춤 계약을 검사한다.
// 근거: cpppj tests/FinalCampaignEndingTests.cpp의 사례와 docs/final-campaign-ending-1101-contract.md. 2026-12-19 2.284 DN-END-01에서 추가했다.
public sealed class FinalCampaignEndingTests
{
    /// <summary>최종 캠페인 성공의 표준 문맥이다.</summary>
    private static FinalEndingContext Official => new("finalconfrontation", Campaign: true, Demo: false, TestBattle: false, Editor: false, Lan: false);

    /// <summary>MissionAbort 확인 사건이다.</summary>
    private static InputEvent Confirm(int argument = 1) => new(MissionGuideInput.AbortCommand, 0, argument);

    /// <summary>색 번호가 위치마다 다른 작은 그림을 만든다.</summary>
    private static IndexedImage Image() => new() { Width = 4, Height = 2, Indices = [1, 2, 3, 4, 5, 6, 7, 8] };

    /// <summary>제외 문맥과 다른 섹션은 확인 대기 상태가 되지 않는다.</summary>
    [Theory]
    [InlineData("thewarbegins", true, false, false, false, false, "BadTeamDead")]
    [InlineData("finalconfrontation", false, false, false, false, false, "BadTeamDead")]
    [InlineData("finalconfrontation", true, true, false, false, false, "BadTeamDead")]
    [InlineData("finalconfrontation", true, false, true, false, false, "BadTeamDead")]
    [InlineData("finalconfrontation", true, false, false, true, false, "BadTeamDead")]
    [InlineData("finalconfrontation", true, false, false, false, true, "BadTeamDead")]
    [InlineData("finalconfrontation", true, false, false, false, false, "PriestLost")]
    public void ExcludedContextsStayIdle(string mission, bool campaign, bool demo, bool test, bool editor, bool lan, string section)
    {
        var ending = new FinalCampaignEnding();
        ending.Arm(new(mission, campaign, demo, test, editor, lan), section);
        Assert.False(ending.Armed);
        Assert.False(ending.Confirm(Confirm(), Image));
        Assert.False(ending.Active);
    }

    /// <summary>대소문자가 달라도 공식 최종 성공은 확인 대기하고, 확인 전에는 열지 않는다.</summary>
    [Fact]
    public void WaitsForConfirmationAndShowsOnce()
    {
        var ending = new FinalCampaignEnding();
        ending.Arm(new("FinalConfrontation", true, false, false, false, false), "badteamdead");
        Assert.True(ending.Armed);
        Assert.False(ending.Active);
        // 확인 인자가 0이면 ABORT 확인 창 경로이므로 엔딩이 소비하지 않는다.
        Assert.False(ending.Confirm(Confirm(0), Image));
        Assert.True(ending.Confirm(Confirm(), Image));
        Assert.True(ending.Active);
        Assert.True(ending.Shown);
        // 같은 미션에서는 중복 확인과 재무장이 효과가 없다.
        Assert.False(ending.Confirm(Confirm(), Image));
        ending.Arm(Official, "BadTeamDead");
        Assert.False(ending.Armed);
    }

    /// <summary>확인에 쓴 키의 뗌·반복은 소비만 하고 새로 누른 종료 입력에서 닫힌다.</summary>
    [Fact]
    public void HeldInputDoesNotCloseButFreshPressDoes()
    {
        var ending = new FinalCampaignEnding();
        uint escape = 27u << InputCode.VirtualKeyShift;
        Assert.False(ending.Input(new(escape, 0, 0)));
        ending.Arm(Official, "BadTeamDead");
        Assert.True(ending.Confirm(Confirm(), Image));
        // 확인 전부터 누르고 있던 Esc의 반복은 닫지 않는다.
        Assert.False(ending.Input(new(escape, 0, 0)));
        Assert.False(ending.Input(new(escape | InputCode.Release, 0, 0)));
        Assert.False(ending.Input(new(InputCode.LeftButton | InputCode.Alt, 0, 0)));
        Assert.False(ending.Input(new(InputCode.LeftButton | InputCode.Alt | InputCode.Release, 0, 0)));
        Assert.True(ending.Input(new(InputCode.RightButton, 0, 0)));
        Assert.False(ending.Active);
        Assert.True(ending.Shown);
    }

    /// <summary>그림 읽기 실패는 확인 대기를 보존한다.</summary>
    [Fact]
    public void LoadFailureKeepsArmed()
    {
        var ending = new FinalCampaignEnding();
        ending.Arm(Official, "BadTeamDead");
        Assert.Throws<InvalidDataException>(() => ending.Confirm(Confirm(), () => throw new InvalidDataException("읽기 실패")));
        Assert.True(ending.Armed);
        Assert.False(ending.Shown);
    }

    /// <summary>4:3·16:9·16:10 화면에서 네 모서리가 원본 모서리를 가리키고 전체를 채운다.</summary>
    [Theory]
    [InlineData(1024, 768)]
    [InlineData(1280, 720)]
    [InlineData(1280, 800)]
    public void FitFillsEveryCorner(int width, int height)
    {
        var ending = new FinalCampaignEnding();
        ending.Arm(Official, "BadTeamDead");
        Assert.True(ending.Confirm(Confirm(), Image));
        IndexedImage fitted = ending.Fit(width, height);
        Assert.Equal(width * height, fitted.Indices.Length);
        Assert.Equal(1, fitted.Indices[0]);
        Assert.Equal(4, fitted.Indices[width - 1]);
        Assert.Equal(5, fitted.Indices[(height - 1) * width]);
        Assert.Equal(8, fitted.Indices[height * width - 1]);
    }

    /// <summary>재시작 초기화 뒤에는 무장·표시·누름 기록이 남지 않는다.</summary>
    [Fact]
    public void ResetClearsLifetime()
    {
        var ending = new FinalCampaignEnding();
        ending.Arm(Official, "BadTeamDead");
        Assert.True(ending.Confirm(Confirm(), Image));
        ending.Reset();
        Assert.False(ending.Armed || ending.Active || ending.Shown);
        Assert.Throws<InvalidOperationException>(() => ending.Fit(10, 10));
        ending.Arm(Official, "BadTeamDead");
        Assert.True(ending.Armed);
    }
}
