using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 참가자 하위의 송금 여섯 명령 결선을 검사한다.

// 참가자 메뉴의 송금 실행·묻기·확정 분배를 검사한다.
public sealed class PlayerSendMoneyTests
{
    /// <summary>같은 실제 장기 SP·지갑·송신 기록 장치다.</summary>
    private sealed class Scene
    {
        /// <summary>소유자별 현재 SP(비트 그대로)다.</summary>
        public readonly Dictionary<uint, uint> SpBits = [];
        /// <summary>AI 지갑 가산 기록이다.</summary>
        public readonly List<(uint Owner, int Amount)> Wallets = [];
        /// <summary>로컬 송신 패킷 기록이다.</summary>
        public readonly List<byte[]> Sent = [];
        /// <summary>숫자 창·묻기 창 대상 기록이다.</summary>
        public readonly List<(string Kind, uint Target)> Dialogs = [];
        /// <summary>원문 진단 기록이다.</summary>
        public readonly List<(string Expression, string File, uint Line)> Assertions = [];
        /// <summary>현재 Player+0x50 DWORD다.</summary>
        public uint Flags = 0x20;
        /// <summary>현재 진단 DWORD다.</summary>
        public uint Checking;
        /// <summary>현재 미션 후처리 여부다.</summary>
        public bool Mission;
        /// <summary>현재 참가자 확인 여부다.</summary>
        public uint Known = 1;
        /// <summary>현재 지불 가능 여부 강제값이다. null이면 SP 비교를 쓴다.</summary>
        public bool? Affordable;
        /// <summary>현재 갈고리를 같은 기록 장치로 묶는다.</summary>
        public PlayerSendMoneyHooks Hooks(uint local, float money)
        {
            SpBits[local] = BitConverter.SingleToUInt32Bits(money);
            return new PlayerSendMoneyHooks
            {
                Local = () => local, Known = () => Known, Editor = () => 0, Mission = () => Mission, Checking = () => Checking,
                Money = () => BitConverter.UInt32BitsToSingle(SpBits[local]),
                CanAfford = amount => Affordable ?? amount <= BitConverter.UInt32BitsToSingle(SpBits[local]),
                Flags = _ => Flags,
                AddLocal = delta => SpBits[local] = BitConverter.SingleToUInt32Bits(BitConverter.UInt32BitsToSingle(SpBits[local]) + delta),
                AddOwner = (owner, delta) => SpBits[owner] = BitConverter.SingleToUInt32Bits(BitConverter.UInt32BitsToSingle(SpBits.TryGetValue(owner, out uint bits) ? bits : 0u) + delta),
                Wallet = (owner, amount) => Wallets.Add((owner, amount)),
                Send = packet => Sent.Add(packet),
                NumberDialog = target => Dialogs.Add(("number", target)),
                AskAll = target => Dialogs.Add(("ask", target)),
                Assertion = () => Assertions.Add(("inSingle", "", 0)),
                AssertionAt = (expression, file, line) => Assertions.Add((expression, file, line)),
            };
        }
    }

    // 현재 송금 명령·이름이 원본 여섯 갈래와 서로 이어짐을 검사한다.
    [Fact]
    public void SendCommandsMatchNativeCodesAndNames()
    {
        // 메뉴·HTML 이름표가 읽는 같은 원문 여섯 명령이어야 한다.
        Assert.Equal(0x02000120u, PlayerSendMoneyInput.SendFixed300Command);
        Assert.Equal(0x02000108u, PlayerSendMoneyInput.SendFixed700Command);
        Assert.Equal(0x020000ecu, PlayerSendMoneyInput.SendFixed1000Command);
        Assert.Equal(0x02000100u, PlayerSendMoneyInput.SendCustomCommand);
        Assert.Equal(0x0200012bu, PlayerSendMoneyInput.SendAskAllCommand);
        Assert.Equal(0x02000118u, PlayerSendMoneyInput.SendConfirmAllCommand);
        Assert.Equal(PlayerSendMoneyInput.SendFixed300Command, PlayerSendMoneyInput.SendMoneyScriptCode("send300bucks"));
        Assert.Equal(PlayerSendMoneyInput.SendFixed700Command, PlayerSendMoneyInput.SendMoneyScriptCode("Send700Bucks"));
        Assert.Equal(PlayerSendMoneyInput.SendFixed1000Command, PlayerSendMoneyInput.SendMoneyScriptCode("sendbucks"));
        Assert.Equal(PlayerSendMoneyInput.SendCustomCommand, PlayerSendMoneyInput.SendMoneyScriptCode("sendxbucks"));
        Assert.Equal(PlayerSendMoneyInput.SendAskAllCommand, PlayerSendMoneyInput.SendMoneyScriptCode("sendallbucks2"));
        Assert.Equal(PlayerSendMoneyInput.SendConfirmAllCommand, PlayerSendMoneyInput.SendMoneyScriptCode("sendallbucks"));
        Assert.Equal(0xffffffffu, PlayerSendMoneyInput.SendMoneyScriptCode("sendnothing"));
        // 같은 이름이 실제 입력 큐 코드로도 이어진다.
        Assert.Equal(0x02000120u, DialogScriptCommands.Lookup("send300bucks"));
        Assert.Equal(0x02000108u, DialogScriptCommands.Lookup("SEND700BUCKS"));
        Assert.Equal(0x020000ecu, DialogScriptCommands.Lookup("sendbucks"));
        Assert.Equal(0x02000100u, DialogScriptCommands.Lookup("sendxbucks"));
        Assert.Equal(0x0200012bu, DialogScriptCommands.Lookup("sendallbucks2"));
        Assert.Equal(0x02000118u, DialogScriptCommands.Lookup("sendallbucks"));
    }

    // 고정 금액이 AI 대상에는 로컬 차감·지갑 가산으로 이어짐을 검사한다.
    [Theory]
    [InlineData(0x02000120, 300)]
    [InlineData(0x02000108, 700)]
    [InlineData(0x020000ec, 1000)]
    public void FixedSendsTransferLocallyForAiFlag(uint code, int amount)
    {
        // 단일 미션과 같은 AI 플래그·진단 켜짐·미션 후처리 없음으로 둔다.
        var scene = new Scene { Flags = 0x20, Checking = 1, Mission = false };
        var hooks = scene.Hooks(1, 3000f);
        // 누름은 같은金額 차감·지갑 가산 한 번으로 소비된다.
        Assert.True(PlayerSendMoneyInput.Dispatch(new(code, 0, 2), hooks));
        Assert.Equal(-(float)amount, BitConverter.UInt32BitsToSingle(scene.SpBits[1]) - 3000f, 1);
        Assert.Equal([(2u, amount)], scene.Wallets);
        Assert.Empty(scene.Sent);
        // 진단은 inSingle 식·파일·줄을 남긴다.
        Assert.Single(scene.Assertions);
        Assert.Equal("inSingle", scene.Assertions[0].Expression);
    }

    // 진단 꺼짐·미션 후처리 중에는 inSingle 진단을 남기지 않음을 검사한다.
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void FixedSendSkipsInSingleAssertionWhenNotDiagnosing(uint checking, bool mission)
    {
        // 같은 AI 플래그에서 진단·미션만 바꾼다.
        var scene = new Scene { Flags = 0x20, Checking = checking, Mission = mission };
        var hooks = scene.Hooks(1, 3000f);
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendFixed300Command, 0, 2), hooks));
        Assert.Empty(scene.Assertions);
        Assert.Equal([(2u, 300)], scene.Wallets);
    }

    // 고정 금액이 연결 대상에는 11바이트 송신으로 이어짐을 검사한다.
    [Fact]
    public void FixedSendSendsPacketForLinkedFlag()
    {
        // LAN 연결과 같은 0x01 플래그·로컬 2번으로 둔다.
        var scene = new Scene { Flags = 0x01 };
        var hooks = scene.Hooks(2, 3000f);
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendFixed700Command, 0, 5), hooks));
        Assert.Equal(new byte[] { 1, 0x6c, 11, 0, 5, 2, 0, 0xbc, 0x02, 0, 0 }, Assert.Single(scene.Sent));
        Assert.Empty(scene.Wallets);
        Assert.Equal(-700f, BitConverter.UInt32BitsToSingle(scene.SpBits[2]) - 3000f, 1);
    }

    // 플래그 없음·지불 불가·뗌·다른 명령의 처리를 검사한다.
    [Fact]
    public void FixedSendIgnoresUnpayableOrForeignInputs()
    {
        // 플래그가 없으면 효과가 없다.
        var scene = new Scene { Flags = 0 };
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendFixed300Command, 0, 2), scene.Hooks(1, 3000f)));
        Assert.Empty(scene.Wallets);
        Assert.Empty(scene.Sent);
        // 지불 불가면 효과가 없다.
        scene = new Scene { Flags = 0x20, Affordable = false };
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendFixed300Command, 0, 2), scene.Hooks(1, 3000f)));
        Assert.Empty(scene.Wallets);
        // 뗌은 소비만 하며 다른 명령은 넘긴다.
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendFixed300Command | InputCode.Release, 0, 2), scene.Hooks(1, 3000f)));
        Assert.False(PlayerSendMoneyInput.Dispatch(new(0x020000b8u, 0, 2), scene.Hooks(1, 3000f)));
        Assert.False(PlayerSendMoneyInput.IsSendMoneyCommand(0x020000b8u));
        Assert.True(PlayerSendMoneyInput.IsSendMoneyCommand(PlayerSendMoneyInput.SendConfirmAllCommand | InputCode.Release));
    }

    // X·묻기가 같은 창 장치에 대상을 넘김을 검사한다.
    [Fact]
    public void CustomAndAskOpenTheirDialogs()
    {
        // 같은 창 기록 장치로 둔다.
        var scene = new Scene();
        var hooks = scene.Hooks(1, 3000f);
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendCustomCommand, 0, 7), hooks));
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendAskAllCommand, 0, 8), hooks));
        Assert.Equal([("number", 7u), ("ask", 8u)], scene.Dialogs);
        // 뗌도 소비되며 효과는 없다.
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendAskAllCommand | InputCode.Release, 0, 8), hooks));
        Assert.Equal(2, scene.Dialogs.Count);
    }

    // All 확정이 전액 절삭·지불 판정 뒤 송금함을 검사한다.
    [Fact]
    public void ConfirmAllTransfersWholeMoney()
    {
        // 소수점 SP에서 전액을 절삭한다.
        var scene = new Scene { Flags = 0x20 };
        var hooks = scene.Hooks(1, 1234.5f);
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendConfirmAllCommand, 0, 2), hooks));
        Assert.Equal([(2u, 1234)], scene.Wallets);
        // 전액도 지불 불가는 송금하지 않는다.
        scene = new Scene { Flags = 0x20, Affordable = false };
        Assert.True(PlayerSendMoneyInput.Dispatch(new(PlayerSendMoneyInput.SendConfirmAllCommand, 0, 2), scene.Hooks(1, 1234.5f)));
        Assert.Empty(scene.Wallets);
    }

    // 확인 창 단추와 같은 이름표·입력 큐를 거친 전체 보내기가 잔액·대상 경계에서 송금함을 검사한다.
    // cpppj SendMoneyInput_AllAiAndConnectedBoundaryMatrix와 같은 10사례다. 2026-12-19 2.292에서 DN-SENDALL-1용으로 추가했다.
    [Theory]
    [InlineData(0x20u, 0f)]
    [InlineData(0x20u, 0.75f)]
    [InlineData(0x20u, 1f)]
    [InlineData(0x20u, 775f)]
    [InlineData(0x20u, 1234.75f)]
    [InlineData(0x01u, 0f)]
    [InlineData(0x01u, 0.75f)]
    [InlineData(0x01u, 1f)]
    [InlineData(0x01u, 775f)]
    [InlineData(0x01u, 1234.75f)]
    public void ConfirmAllFromScriptNameMatchesCppBoundaryMatrix(uint flags, float initial)
    {
        var scene = new Scene { Flags = flags };
        var hooks = scene.Hooks(1, initial);
        var queue = new InputQueue();
        var strings = new ScriptStringRing();
        ScriptCommand.QueueScriptCommand("SendAllBucks,2", queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() });
        InputEvent input = queue.Pop(false);
        Assert.Equal((PlayerSendMoneyInput.SendConfirmAllCommand, 2), (input.Code, input.Y));
        Assert.True(PlayerSendMoneyInput.Dispatch(input, hooks));
        // 정수 부분만 보내고 소수 부분은 남는다. 0과 1 미만은 금액 0의 이전이다.
        int amount = (int)initial;
        Assert.Equal(initial - amount, BitConverter.UInt32BitsToSingle(scene.SpBits[1]));
        if (flags == 0x20u)
        {
            Assert.Equal([(2u, amount)], scene.Wallets);
            Assert.Empty(scene.Sent);
        }
        else
        {
            byte[] packet = Assert.Single(scene.Sent);
            Assert.Equal(new byte[] { 1, 0x6c, 11, 0, 2, 1, 0 }, packet[..7]);
            Assert.Equal(amount, BitConverter.ToInt32(packet, 7));
            Assert.Empty(scene.Wallets);
        }
    }

    // _ftol 절삭의 경계를 검사한다.
    [Fact]
    public void AmountTruncatesTowardZeroAndGuards()
    {
        Assert.Equal(300, PlayerSendMoneyInput.Amount(300.9f));
        Assert.Equal(-5, PlayerSendMoneyInput.Amount(-5.5f));
        Assert.Equal(0, PlayerSendMoneyInput.Amount(float.NaN));
        Assert.Equal(0, PlayerSendMoneyInput.Amount(1e30f));
    }

    // 숫자 확정이 첫 LF 앞 본문·자금 판정으로 송금함을 검사한다.
    [Fact]
    public void ConfirmSendMoneyParsesFirstLineAndChecksFunds()
    {
        // "500\n..."은 500만 읽는다.
        var scene = new Scene { Flags = 0x20 };
        Assert.Equal(1u, PlayerSendMoneyInput.ConfirmSendMoney(2, "  500\n999", scene.Hooks(1, 1000f)));
        Assert.Equal([(2u, 500)], scene.Wallets);
        // 0·음수·초과는 송금하지 않되 1로 닫는다.
        scene = new Scene { Flags = 0x20 };
        Assert.Equal(1u, PlayerSendMoneyInput.ConfirmSendMoney(2, "abc", scene.Hooks(1, 1000f)));
        Assert.Equal(1u, PlayerSendMoneyInput.ConfirmSendMoney(2, "-5", scene.Hooks(1, 1000f)));
        Assert.Equal(1u, PlayerSendMoneyInput.ConfirmSendMoney(2, "2000", scene.Hooks(1, 1000f)));
        Assert.Empty(scene.Wallets);
        // 미확인 참가자는 보이는 SP가 0이다.
        scene = new Scene { Flags = 0x20, Known = 0 };
        Assert.Equal(1u, PlayerSendMoneyInput.ConfirmSendMoney(2, "100", scene.Hooks(1, 1000f)));
        Assert.Empty(scene.Wallets);
    }

    // 일반 입력 꼬리가 송금 명령을 같은 참가자 갈고리로 전달함을 검사한다.
    [Fact]
    public void RouterRoutesSendMoneyToPlayerHook()
    {
        // 같은 실제 분배기에 송금 갈고리만 연결한다.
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
        var router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        var seen = new List<uint>();
        router.PlayerSendMoneyCommand = input => { seen.Add(input.Code & 0x03ffffffu); return true; };
        // 누름·뗌 모두 종료하지 않고 소비된다.
        Assert.False(router.Dispatch(new(PlayerSendMoneyInput.SendFixed300Command, 0, 2)));
        Assert.False(router.Dispatch(new(PlayerSendMoneyInput.SendConfirmAllCommand | InputCode.Release, 0, 2)));
        Assert.Equal([PlayerSendMoneyInput.SendFixed300Command, PlayerSendMoneyInput.SendConfirmAllCommand], seen);
    }
}
