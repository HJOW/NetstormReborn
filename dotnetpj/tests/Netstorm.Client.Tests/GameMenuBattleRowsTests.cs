using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 게임 하위 메뉴의 전투 이탈·무승부 행 결선을 검사한다.

// 게임 메뉴의 전투 이탈 송신과 무승부 선언 분배를 검사한다.
public sealed class GameMenuBattleRowsTests
{
    // 원문 전투 이탈의 실제 전역 묽음이다.
    private sealed class LeaveScene
    {
        // 같은 실제720바이트와 직접 쓰기 대상이다.
        public ClientLocalStateGlobals Local { get; } = new(new(), new());
        // 005c85ac의 별도 결과값이다.
        public UIntBox Outcome { get; } = new() { Value = 2 };
        // 현재 직접 읽기 선택 모드다.
        public bool Post = true;
        // 실제 editor DWORD이며 bool 사본으로 바꾸지 않는다.
        public uint Editor;
        // 현재 로컬 참가자 확정 여부다.
        public uint Known = 1;
        // 미션 전투 상태다.
        public bool Battle = true;
        // 공통 중단을 같은 실제 전역으로 묶는다.
        public BattleAbortStateGlobals Abort() => new() { State = Local.State, AbortPending = Local.AbortPending, Outcome = Outcome, MissionPost = () => Post, Editor = () => Editor, Metamap = () => false, Battle = () => Battle };
        // 양수 이유도 같은 실제 전역과 공통 상태를 빌린다.
        public BattleLeaveStateGlobals Leave() => new() { Abort = Abort(), ScriptBreak = Local.ScriptBreak, SourceType = Local.SourceType, PlayerKnown = () => Known };
    }

    // 현재 전투 이탈 송신을 위한 같은 실제 메뉴 트리와 입력 분배기를 조립한다.
    private static HostMenuInput DrawMenuScene()
    {
        // 창·음향을 열지 않고 실제 메뉴 트리와 입력 분배기를 만든다.
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null;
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
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        return router;
    }

    // 무승부 선언 명령이 원문 0xdb와 주소표 0x542a60에 서로 이어짐을 검사한다.
    [Fact]
    public void DeclareDrawCommandMatchesNativeAddress()
    {
        // 메뉴 행이 읽는 같은 원문 전역이 같은 현재 명령이어야 한다.
        Assert.Equal(0x020000dbu, GameMenuCommands.DeclareDrawCommand);
        Assert.Equal(GameMenuCommands.DeclareDrawCommand, GameMenuCommands.GameMenuCommandValue(0x542a60u));
    }

    // 무승부 선언 입력이 같은 소유자의 6바이트 패킷을 실제 송신에 전달함을 검사한다.
    [Fact]
    public void DrawInputSendsLocalDrawPacket()
    {
        // 같은 실제 패킷 기록 장치를 둔다.
        var sent = new List<(int Target, byte[] Packet)>();
        var hooks = new AllianceRequestInputHooks
        {
            Clock = () => 0,
            Tell = _ => Assert.Fail("무승부 선언은 안내를 열지 않는다"),
            LocalOwner = () => 7u,
            Send = packet => sent.Add((-1, packet)),
        };
        // 0xdb 누름은 같은 패킷 한 번으로 소비된다.
        Assert.True(RawPlayerParticipation.HandleAllianceRequestInput(GameMenuCommands.DeclareDrawCommand, 0, new AllianceRequestState(), new byte[1620], hooks));
        Assert.Single(sent);
        Assert.Equal(new byte[] { 1, 0x6f, 6, 0, 7, 1 }, sent[0].Packet);
    }

    // 일반 입력 꼬리가 무승부 명령을 같은 게임 결선 갈고리로 전달함을 검사한다.
    [Fact]
    public void RouterRoutesDrawCommandToGameDrawHook()
    {
        // 같은 실제 분배기에 무승부 갈고리만 연결한다.
        var router = DrawMenuScene(); var seen = new List<uint>();
        router.GameDrawCommand = input => { seen.Add(input.Code & 0x03ffffffu); return true; };
        // 누름·뗌 모두 종료하지 않고 소비된다.
        Assert.False(router.Dispatch(new(GameMenuCommands.DeclareDrawCommand, 0, 0)));
        Assert.False(router.Dispatch(new(GameMenuCommands.DeclareDrawCommand | InputCode.Release, 0, 0)));
        Assert.Equal(new[] { 0x020000dbu, 0x020000dbu }, seen);
    }

    // 이탈 이유 1·9가 같은 로컬 9번 슬롯에 이탈 패킷을 보내고 명시 실패 없이 끝남을 검사한다.
    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void LeaveReasonsSendLocalLeavePacket(int reason)
    {
        // 단일 미션과 같은 전역(참가자 확인·전투·미션 후처리 없음)으로 둔다.
        var scene = new LeaveScene { Post = false, Editor = 0, Known = 1, Battle = true };
        var sent = new List<(int Target, byte[] Packet)>(); int deletes = 0;
        // 원문과 같이 항상 로컬 9번에 보낸다. 상대가 없어도 보내며 세션이 없으면 명시 실패한다.
        RawBattleLeave.PrepareLeave(reason, scene.Leave(), () => deletes++,
            () => RawBattleLeave.SendForState((target, packet) => sent.Add((target, packet.ToArray()))));
        // 같은 헤더(1·0x52·5·0·0)와 선행 저장을 확인한다.
        Assert.Single(sent);
        Assert.Equal(9, sent[0].Target);
        Assert.Equal(new byte[] { 1, 0x52, 5, 0, 0 }, sent[0].Packet);
        Assert.Equal(1u, scene.Local.ScriptBreak.Value);
        Assert.True(deletes >= 1);
    }
}
