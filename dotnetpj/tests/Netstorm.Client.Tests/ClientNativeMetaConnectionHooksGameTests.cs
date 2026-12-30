using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// 실제 Game의 메타 접속 상태의 실제 Game 장치 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Game의 메타 접속 상태의 실제 서버 목록과 진행 창을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaConnectionHooksGameTests
{
    /// <summary>Root 주소와 Challenge 서버 행을 구분해 같은 진행 창과 수송 경계에 전달한다.</summary>
    [Fact]
    public void GameConnectStateUsesCurrentServerRowsAndProgress()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var queue = new InputQueue(); var game = new ClientHostGame(new HostFrameDriver(screen, queue), HostOptions.Parse([]), startup);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var strings = new ScriptStringRing(); var windows = new HostHtmlWindows(menu, queue, () => 42, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 42, _ => 0, _ => { });
        // 제품 Game과 공통 창 트리가 같은 소유자를 사용한다.
        void Field(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        Field("_mainMenu", menu); Field("_htmlWindows", windows); Field("_htmlText", text); Field("_htmlMenus", menus); Field("_htmlFactory", factory);
        game.BindNativeMapView(() => menu.CurrentMapView);
        try
        {
            // 게임의 비공개 필드를 읽는다.
            T ReadField<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            var local = ReadField<ClientLocalStateGlobals>("_localState"); var info = ReadField<ClientNsInfoGlobals>("_nsInfoGlobals");
            info.Servers.Add("127.0.0.1:2711;Local;37"); var endpoints = new List<(string Address, uint Kind)>();
            var hooks = game.BindNativeMetaConnectionHooks((address, port, kind) => { Assert.Equal(0u, port); endpoints.Add((address, kind)); return false; },
                _ => 0, _ => false, _ => { }, (_, _) => false);
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Current.Span, 21);
            ClientMetaConnectionState.Run(21, local.State, hooks); Assert.NotEqual(0u, windows.State.TransientSerial);
            Assert.Equal(22u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Current.Span, 25);
            ClientMetaConnectionState.Run(25, local.State, hooks);
            Assert.Equal(26u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
            Assert.Equal(new[] { ("127.0.0.1:2711", 0u), ("127.0.0.1:2711;Local;37", 1u) }, endpoints);
            Assert.Null(hooks.ChallengeAddress!(-1)); Assert.Equal("", hooks.RootAddress!(99));
        }
        finally { game.Dispose(); }
    }
}
