using Netstorm.Tests;
using Netstorm.Core.Original;

// 실제 두 PE의 독립 제목 관측과 현재 UTF-8 출력 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>WindowTitle.cpp의 우선순위·조회 순서·물리 출력 범위 대조다.</summary>
public sealed class WindowTitleTests
{
    /// <summary>기대 문자열을 계산하지 않고 각 판본의576행을 실제 함수로 재생한다.</summary>
    [Theory]
    [InlineData("originals")]
    [InlineData("originalCD")]
    public void NativeEditionTraceAndTitle(string edition)
    {
        int count = 0;
        // 원본이 기록한 입력과 호출 흔적·최종 제목을 모든 조합에서 비교한다.
        foreach (string[] row in X86Fixture.Read("window-title").Where(row => row[0] == edition))
        {
            var trace = new List<string>(); string? actual = null;
            WindowTitle.Refresh(new() { FortName = row[1] == "#NULL" ? null : row[1], Editor = row[2] != "0", Mission = row[3] != "0", TemplatePresent = row[4] != "0", TemplateReadOnly = row[5] != "0", Demo = row[6] != "0", TestBattle = row[7] != "0" },
                new() { PathSpec = (key, arg) => { trace.Add(key + "=" + (arg ?? "<null>")); return "<" + key + ":" + (arg ?? "<null>") + ">"; }, MissionTitle = () => { trace.Add("title"); return row[8]; }, SetTitle = value => actual = value });
            Assert.Equal(row[9], string.Join('|', trace)); Assert.Equal(row[10], actual); count++;
        }
        Assert.Equal(576, count);
    }
    /// <summary>실제 설정의 지역 치환 인자로 메뉴와 미션 제목을 만든다.</summary>
    [Fact]
    public void ActualConfigSubstitution()
    {
        var config = new ConfigInterface(null); config.Configuration.Assign("blankWindowName = NetStorm Menu\nmissionWindowName = NetStorm: {local.1}\n");
        string? result = null; var hooks = new WindowTitleHooks { PathSpec = (key, arg) => config.PathSpec(key, arg), MissionTitle = () => "The War Begins", SetTitle = value => result = value };
        WindowTitle.Refresh(new(), hooks); Assert.Equal("NetStorm Menu", result);
        WindowTitle.Refresh(new() { FortName = "thewarbegins", Mission = true }, hooks); Assert.Equal("NetStorm: The War Begins", result);
    }
    /// <summary>끝 NUL 한BYTE를 남긴255BYTE까지 허용하며 초과/NUL 뒤 창 쓰기를 막는다.</summary>
    [Theory]
    [InlineData(255, false)]
    [InlineData(256, true)]
    public void PhysicalOutputBound(int size, bool rejected)
    {
        int set = 0; var hooks = new WindowTitleHooks { PathSpec = (_, _) => new string('x', size), MissionTitle = () => "", SetTitle = _ => set++ };
        if (rejected) Assert.Throws<ArgumentException>(() => WindowTitle.Refresh(new(), hooks)); else WindowTitle.Refresh(new(), hooks);
        Assert.Equal(rejected ? 0 : 1, set);
    }
    /// <summary>UTF-8 BYTE 폭과 문자열 속 NUL로 물리 출력 범위를 판정한다.</summary>
    [Theory]
    [InlineData("한", 85, false)]
    [InlineData("한", 86, true)]
    [InlineData("x\0", 1, true)]
    public void Utf8AndNulBound(string unit, int count, bool rejected)
    {
        int set = 0; var hooks = new WindowTitleHooks { PathSpec = (_, _) => string.Concat(Enumerable.Repeat(unit, count)), MissionTitle = () => "", SetTitle = _ => set++ };
        if (rejected) Assert.Throws<ArgumentException>(() => WindowTitle.Refresh(new(), hooks)); else WindowTitle.Refresh(new(), hooks);
        Assert.Equal(rejected ? 0 : 1, set);
    }
    /// <summary>원문처럼 선택과 무관하게 세 장치를 먼저 요구해 부분 조회를 만들지 않는다.</summary>
    [Fact]
    public void MissingMissionHookFailsBeforeBlankLookup()
    {
        int calls = 0; Assert.Throws<ArgumentException>(() => WindowTitle.Refresh(new(), new() { PathSpec = (_, _) => { calls++; return ""; }, SetTitle = _ => calls++ })); Assert.Equal(0, calls);
    }
}
