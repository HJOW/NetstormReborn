using Netstorm.Client.Gump;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 도움말의 원본 내부·외부 링크 분배를 검사한다.

/// <summary>원문 토큰 소비와 실제 선택 분기만 호출하는 계약을 검증한다.</summary>
public sealed class HelpLinkPolicyTests
{
    /// <summary>인용과 연속 구분자를 원본 토큰으로 소비한다.</summary>
    [Theory]
    [InlineData("topic", "", "topic")]
    [InlineData("  \"cmd\"::show(x)", "cmd:", "show(x)")]
    [InlineData("https:#local", "https:", "#local")]
    [InlineData("http://example.test", "http:", "//example.test")]
    public void ParsesOriginalTokenAndBody(string raw, string protocol, string body)
    {
        Assert.Equal(new HelpLinkAddress(protocol, body), HelpLinkPolicy.Parse(raw));
    }

    /// <summary>명령·내부 주제·외부 주소가 각 실제 소비자에만 도달한다.</summary>
    [Fact]
    public void DispatchesOnlySelectedDestination()
    {
        var calls = new List<string>(); var hooks = new HelpLinkHooks
        {
            Script = text => calls.Add("명령:" + text), Help = (text, mode, learn) => calls.Add($"도움말:{text}:{mode}:{learn}"),
            External = (full, protocol, body) => calls.Add($"외부:{full}:{protocol}:{body}")
        };
        HelpLinkPolicy.Dispatch(OriginalEdition.Patch1078, "CMD:ShowTechnology", hooks);
        HelpLinkPolicy.Dispatch(OriginalEdition.Patch1078, "themeHelp", hooks);
        HelpLinkPolicy.Dispatch(OriginalEdition.Patch1078, "https:#target", hooks);
        HelpLinkPolicy.Dispatch(OriginalEdition.Patch1078, "https://example.test\0ignored", hooks);
        Assert.Equal(new[] { "명령:ShowTechnology", "도움말:themeHelp:1:0", "도움말:#target:1:0", "외부:https://example.test:https:://example.test" }, calls);
        Assert.Throws<ArgumentException>(() => HelpLinkPolicy.Dispatch(OriginalEdition.Cd1072, "themeHelp", hooks));
        Assert.Throws<InvalidOperationException>(() => HelpLinkPolicy.Dispatch(OriginalEdition.Patch1078, "cmd:go", new()));
    }

    /// <summary>긴 토큰은 원본 입력 제한에서 멈추고 본문 버퍼 한계를 넘기지 않는다.</summary>
    [Fact]
    public void EnforcesOriginalInputAndBodyLimits()
    {
        var result = HelpLinkPolicy.Parse(new string('x', 79) + ":tail");
        Assert.Equal(new string('x', 78) + ':', result.Protocol); Assert.Equal("x:tail", result.Body);
        Assert.Throws<ArgumentOutOfRangeException>(() => HelpLinkPolicy.Parse(new string('x', 256)));
    }
}
