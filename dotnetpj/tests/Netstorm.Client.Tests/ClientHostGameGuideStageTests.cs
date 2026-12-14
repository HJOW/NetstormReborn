using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;
using MissionScript = Netstorm.Client.Mission.MissionScript;

namespace Netstorm.Client.Tests; // 실제 제품 입력과 미션 HTML 안내를 한 트리에서 검사한다.

/// <summary>직접 미션의 First가 실제 현재 대본과 창에 닿는지 확인한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientHostGameGuideStageTests
{
    /// <summary>직접 또는 메뉴 소유 Guide의 First는 같은 대본 섹션과 창을 표시한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DirectMissionFirstShowsCurrentGuideSection(bool owned)
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var strings = new ScriptStringRing(); var windows = new HostHtmlWindows(menu, input, () => 42, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(input, _ => { }, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 42, _ => 0, _ => { });
        var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        // 제품 Game과 같은 트리·창·문자열 장치를 공유한다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        Set("_mainMenu", menu); Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); Set("_menuInput", menuInput);
        game.BindNativeMapView(() => menu.CurrentMapView); game.BindNativeGuideCommands();
        startup.Configuration.Set("missionSpec", "test.{currentLanguage}");
        byte[] source = Encoding.Latin1.GetBytes("[Header]\nmissionType=\"Tutorial\"\n[A.]\nGuide body<br>\n$Button=OK,Tell,Blank\n[A1.]\nNext body<br>\n[END]\n");
        var storage = (CampaignGuideMissionStorage)typeof(ClientHostGame).GetField("_nativeGuide", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var owner = (GuideMissionOwner)typeof(ClientHostGame).GetField("_nativeGuideOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        GuideMissionRuntime runtime;
        if (owned)
        {
            owner.Begin("one", source: _ => source);
            runtime = owner.Runtime ?? throw new InvalidOperationException("Guide 생성 실패");
        }
        else
        {
            var script = new MissionScript(startup.Configuration, "one", source: _ => source); uint token = 0;
            runtime = GuideMissionRuntime.Create(script, 0, 0, ref token); storage.Script = script; storage.Runtime = runtime;
        }
        runtime.State.Sequence = 4;
        try
        {
            menuInput.Dispatch(new InputEvent(MissionGuideInput.FirstCommand, 0, 0));
            Assert.Equal(1u, runtime.StageShown); Assert.Equal(1u, runtime.Gate.ScriptPaused); Assert.True(game.NativeGamePaused);
            Assert.NotEqual(0u, windows.State.Instances);
            // 안내 버튼이 예약한 일반 Tell도 같은 현재 미션의 다음 섹션을 찾는다.
            Assert.True(menuInput.TryShowTell("A1."));
        }
        finally
        {
            // 이 검사에서 게시한 대본은 실패 시에도 Game 정리 전에 소유권을 반납한다.
            if (owned) owner.Release();
            storage.Runtime = null; storage.Script = null;
        }
    }

    /// <summary>직접 진입의 순번0 First는 개시 표식만 남기고 안내 창을 열지 않는다.</summary>
    /// <remarks>2026-12-14 2.174에서 R6-G5b3 직접 진입 판정을 고정하려고 추가했다. 근거: 메뉴 경로 Start를 거치지 않은 직접 진입은 Sequence가 0이라 F8이 TellStage를 호출하지 않으며, 격리 실제 창 dn-b2b-2174-direct에서 F8 전후 BMP가 바이트 일치로 확인했다.</remarks>
    [Fact]
    public void DirectMissionFirstAtSequenceZeroLeavesNoDialog()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var strings = new ScriptStringRing(); var windows = new HostHtmlWindows(menu, input, () => 42, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(input, _ => { }, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 42, _ => 0, _ => { });
        var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        // 제품 Game과 같은 트리·창·문자열 장치를 공유한다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        Set("_mainMenu", menu); Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); Set("_menuInput", menuInput);
        game.BindNativeMapView(() => menu.CurrentMapView); game.BindNativeGuideCommands();
        startup.Configuration.Set("missionSpec", "test.{currentLanguage}");
        byte[] source = Encoding.Latin1.GetBytes("[Header]\nmissionType=\"Tutorial\"\n[A.]\nGuide body<br>\n$Button=OK,Tell,Blank\n[A1.]\nNext body<br>\n[END]\n");
        var storage = (CampaignGuideMissionStorage)typeof(ClientHostGame).GetField("_nativeGuide", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var script = new MissionScript(startup.Configuration, "one", source: _ => source); uint token = 0;
        var runtime = GuideMissionRuntime.Create(script, 0, 0, ref token); storage.Script = script; storage.Runtime = runtime;
        try
        {
            // 메뉴 경로 Start를 거치지 않았으므로 순번은 0이다. F8은 개시 표식만 남긴다.
            Assert.Equal(0u, runtime.State.Sequence);
            menuInput.Dispatch(new InputEvent(MissionGuideInput.FirstCommand, 0, 0));
            Assert.NotEqual(0u, runtime.State.Flags & 1u);
            Assert.Equal(0u, runtime.StageShown);
            Assert.Equal(0u, windows.State.Instances);
            Assert.False(game.NativeGamePaused);
        }
        finally
        {
            // 이 검사에서 게시한 대본은 실패 시에도 Game 정리 전에 소유권을 반납한다.
            storage.Runtime = null; storage.Script = null;
        }
    }
}
