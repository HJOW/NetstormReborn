using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 참가자 하위의 무시·귓속말 토글 결선을 검사한다.

// 참가자 메뉴의 채팅 무시·귓속말 행 분배를 검사한다.
public sealed class PlayerMenuChatToggleTests
{
    // 현재 무시·귓속말 행 분배를 위한 같은 실제 메뉴 트리와 입력 분배기를 조립한다.
    private static HostMenuInput ToggleMenuScene()
    {
        // 창·음향을 열지 않고 실제 메뉴 트리와 입력 분배기를 만든다.
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        menus.BindInput(queue, _ => { }, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => { });
        return new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
    }

    // 무시·귓속말 명령이 참가자 메뉴 상태표의 같은 두 명령과 서로 이어짐을 검사한다.
    [Fact]
    public void ToggleCommandsMatchPlayerMenuState()
    {
        // 메뉴 행이 적는 같은 상태 명령이어야 한다.
        var state = new PlayerMenuState();
        Assert.Equal(PlayerIgnoreInput.IgnoreCommand, state.Ignore[0]);
        Assert.Equal(PlayerIgnoreInput.UnignoreCommand, state.Ignore[1]);
        Assert.Equal(PlayerWhisperInput.WhisperCommand, state.Whisper[0]);
        Assert.Equal(PlayerWhisperInput.UnwhisperCommand, state.Whisper[1]);
    }

    // 무시 추가·해제가 같은 장기 목록에 머물고 뗌은 바꾸지 않음을 검사한다.
    [Fact]
    public void IgnoreAddsAndRemovesSubscriber()
    {
        // 같은 실제 장기 목록 사본을 둔다.
        var ignored = new List<uint> { 7 };
        // 0xee 누름은 대상을 한 번만 더한다.
        Assert.True(PlayerIgnoreInput.Dispatch(new(PlayerIgnoreInput.IgnoreCommand, 0, 2), ignored));
        Assert.Equal([7u, 2u], ignored);
        Assert.True(PlayerIgnoreInput.Dispatch(new(PlayerIgnoreInput.IgnoreCommand, 0, 2), ignored));
        Assert.Equal([7u, 2u], ignored);
        // 0xef 누름은 대상만 지운다.
        Assert.True(PlayerIgnoreInput.Dispatch(new(PlayerIgnoreInput.UnignoreCommand, 0, 2), ignored));
        Assert.Equal([7u], ignored);
        // 뗌은 소비만 하고 바꾸지 않으며 다른 명령은 넘긴다.
        Assert.True(PlayerIgnoreInput.Dispatch(new(PlayerIgnoreInput.IgnoreCommand | InputCode.Release, 0, 3), ignored));
        Assert.True(PlayerIgnoreInput.Dispatch(new(PlayerIgnoreInput.UnignoreCommand | InputCode.Release, 0, 7), ignored));
        Assert.Equal([7u], ignored);
        Assert.False(PlayerIgnoreInput.Dispatch(new(PlayerWhisperInput.WhisperCommand, 0, 2), ignored));
        Assert.False(PlayerIgnoreInput.Dispatch(new(GameMenuCommands.ViewPriestCommand, 0, 2), ignored));
    }

    // 귓속말 추가·해제가 같은 실제 창 전달에 (명령, 구독자)로 이어짐을 검사한다.
    [Fact]
    public void WhisperForwardsCodeAndSubscriber()
    {
        // 같은 실제 전달 기록 장치를 둔다.
        var seen = new List<(uint Code, uint Subscriber)>();
        // 받은 명령 코드와 구독자 번호를 기록하고 처리했다고 답한다.
        bool bubble(uint code, uint subscriber) { seen.Add((code, subscriber)); return true; }
        // 0x27·0x101 누름은 같은 인자로 한 번 전달된다.
        Assert.True(PlayerWhisperInput.Dispatch(new(PlayerWhisperInput.WhisperCommand, 0, 5), bubble));
        Assert.True(PlayerWhisperInput.Dispatch(new(PlayerWhisperInput.UnwhisperCommand, 0, 6), bubble));
        Assert.Equal([(PlayerWhisperInput.WhisperCommand, 5u), (PlayerWhisperInput.UnwhisperCommand, 6u)], seen);
        // 뗌은 전달 없이 소비되며 다른 명령은 넘긴다.
        Assert.True(PlayerWhisperInput.Dispatch(new(PlayerWhisperInput.WhisperCommand | InputCode.Release, 0, 5), bubble));
        Assert.Equal(2, seen.Count);
        Assert.False(PlayerWhisperInput.Dispatch(new(PlayerIgnoreInput.IgnoreCommand, 0, 5), bubble));
        Assert.Throws<ArgumentNullException>(() => PlayerWhisperInput.Dispatch(new(PlayerWhisperInput.WhisperCommand, 0, 5), null!));
        Assert.Throws<ArgumentNullException>(() => PlayerIgnoreInput.Dispatch(new(PlayerIgnoreInput.IgnoreCommand, 0, 5), null!));
    }

    // 일반 입력 꼬리가 무시·귓속말 명령을 같은 참가자 갈고리로 전달함을 검사한다.
    [Fact]
    public void RouterRoutesPlayerTogglesToPlayerHooks()
    {
        // 같은 실제 분배기에 두 갈고리만 연결한다.
        var router = ToggleMenuScene(); var seen = new List<uint>();
        router.PlayerIgnoreCommand = input => { seen.Add(input.Code & 0x03ffffffu); return true; };
        router.PlayerWhisperCommand = input => { seen.Add(input.Code & 0x03ffffffu); return true; };
        // 누름·뗌 모두 종료하지 않고 소비된다.
        Assert.False(router.Dispatch(new(PlayerIgnoreInput.IgnoreCommand, 0, 2)));
        Assert.False(router.Dispatch(new(PlayerIgnoreInput.UnignoreCommand | InputCode.Release, 0, 2)));
        Assert.False(router.Dispatch(new(PlayerWhisperInput.WhisperCommand, 0, 3)));
        Assert.False(router.Dispatch(new(PlayerWhisperInput.UnwhisperCommand | InputCode.Release, 0, 3)));
        Assert.Equal([PlayerIgnoreInput.IgnoreCommand, PlayerIgnoreInput.UnignoreCommand, PlayerWhisperInput.WhisperCommand, PlayerWhisperInput.UnwhisperCommand], seen);
    }
}
