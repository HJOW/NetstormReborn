using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ScriptCommandConfigTests 형식이 있다.
namespace Netstorm.Tests;

/// <summary>
/// 스크립트 명령→Config 쓰기 왕복을 실제 Config 객체로 검사한다.
/// 근거: cpppj/tests/ScriptCommandTests.cpp 의 ConfigOverwriteAndQueueLifetime 중 Config 부분.
/// 대화창 분리(ParseDialogPage) 부분은 DN 제품이 쓰는 1차 HTML 파서로 검사한다. (R3k-11, 2026-10-31; 2026-12-25 DN 2.463)
/// </summary>
public sealed class ScriptCommandConfigTests
{
    /// <summary>같은 키를 덮어쓰고 같은 입력으로는 다른 명령을 버리지 않는다.</summary>
    [Fact]
    public void ConfigOverwriteAndQueueLifetime()
    {
        var config = new ConfigInterface(null);
        config.Configuration.Assign("[END]\r\n");
        config.Set("DoneTutorial1", "0");
        int changed = 0;
        config.OnChanged = () => { changed++; };
        var strings = new ScriptStringRing();
        var queue = new InputQueue();
        var hooks = new ScriptCommandHooks { Lookup = _ => ScriptCommand.ScriptConfig };
        ScriptCommand.QueueScriptCommand("Config,DoneTutorial1=1", queue, strings, hooks);
        ScriptCommand.QueueScriptCommand("Config,DoneTutorial2=1", queue, strings, hooks);
        Assert.Equal(0, config.GetInt("DoneTutorial1"));
        Assert.Equal(0, changed);
        // 실제 입력 큐에서 꺼낸 순서대로 적용하며 첫 세대 전환만 보존한다(별도 큐는 사용하지 않는다).
        while (!queue.Empty)
        {
            InputEvent ev = queue.Pop(false);
            Assert.Equal(ScriptCommand.ScriptConfig, ev.Code);
            ScriptCommand.ApplyScriptConfig(strings.Resolve(unchecked((uint)ev.X)), config);
        }
        Assert.Equal(1, config.GetInt("DoneTutorial1"));
        Assert.Equal(1, config.GetInt("DoneTutorial2"));
        Assert.Equal(2, changed);
        Assert.Equal("1", new ConfigText(config.SaveText("options.cfg")).GetRaw("DoneTutorial1"));
        bool rejected = false;
        try
        {
            strings.Resolve(0);
        }
        catch (ArgumentOutOfRangeException)
        {
            rejected = true;
        }
        Assert.True(rejected);
    }

    /// <summary>본문 사이의 명령은 순서대로 큐에 들어가고 따옴표 속 쉼표·꺾쇠는 나뉘지 않으며, 가려진 조건 안의 명령은 실행하지 않는다.</summary>
    /// <remarks>근거: cpppj ConfigOverwriteAndQueueLifetime의 ParseDialogPage 부분이다. 2026-12-25 DN 2.463에서 추가했다.</remarks>
    [Fact]
    public void DialogBodyQueuesOnlyShownCommandsInOrder()
    {
        var strings = new ScriptStringRing();
        var queue = new InputQueue();
        var hooks = new ScriptCommandHooks { Lookup = name => name.Equals("Config", StringComparison.OrdinalIgnoreCase) ? ScriptCommand.ScriptConfig : ScriptCommand.ScriptWarning };
        // 본문을 해석해 표시되는 명령만 큐에 넣고 남은 본문을 돌려준다.
        string Parse(string source) => new HtmlTextParser(new HtmlTextParserState(), new HtmlTextParserGlobals(), new HtmlTextParserHooks
        {
            Command = (_, raw) => ScriptCommand.QueueScriptCommand(raw, queue, strings, hooks),
            Condition = (state, raw, close) => state.Shown = close || !raw.StartsWith("?0", StringComparison.Ordinal) ? 1u : 0u,
        }).Parse(source);
        string body = Parse("before <$Config,DoneTutorial1=1><$Warning,\"A, B > C\"> after\n$Button=OK,DoNothing,0");
        InputEvent first = queue.Pop(false), second = queue.Pop(false);
        Assert.Equal((ScriptCommand.ScriptConfig, "DoneTutorial1=1"), (first.Code, strings.Resolve(unchecked((uint)first.X))));
        Assert.Equal((ScriptCommand.ScriptWarning, "A, B > C"), (second.Code, strings.Resolve(unchecked((uint)second.X))));
        Assert.True(queue.Empty);
        Assert.StartsWith("before", body); Assert.Contains("after", body); Assert.Contains("$Button=OK,DoNothing,0", body); Assert.DoesNotContain("Warning", body);
        _ = Parse("<?0><$Config,Hidden=1></?>");
        Assert.True(queue.Empty);
    }
}
