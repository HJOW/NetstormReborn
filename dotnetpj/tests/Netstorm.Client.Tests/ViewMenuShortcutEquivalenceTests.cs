using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // View 다섯 행의 메뉴-단축키 동등성을 검사한다.

// View 메뉴 다섯 행(F2·Shift+F3·F4·F5·F7)이 단축키와 같은 명령·효과에 닿음을 검사한다.
public sealed class ViewMenuShortcutEquivalenceTests
{
    // 메뉴 다섯 행의 원문 주소와 같은 현재 명령 ID다.
    private static uint Command(uint address) =>
        GameMenuCommands.GameMenuCommandValue(address)
        ?? throw new InvalidOperationException("View 메뉴 명령 미등록: " + address.ToString("x"));

    // 다섯 행의 원문 주소가 같은 현재 명령 ID를 가리킴을 검사한다.
    [Fact]
    public void FiveViewRowsUseSameCommandIdsAsShortcuts()
    {
        // F2 건물 숨김·Shift+F3 섬 테마·F4 신전 보기·F5 사제 보기·F7 소유권 행의 순서다.
        Assert.Equal(0x020000f1u, Command(0x542ab8u));
        Assert.Equal(0x02000095u, Command(0x542948u));
        Assert.Equal(0x020000aeu, Command(0x5429acu));
        Assert.Equal(0x020000b8u, Command(0x5429d4u));
        Assert.Equal(0x0200006du, Command(0x5428acu));
    }

    // Shift+F3 메뉴 매개변수와 단축키 Tell이 같은 모드에서 같은 문자열임을 검사한다.
    [Theory]
    [InlineData(0, "SetIslands(1)")]
    [InlineData(1, "SetIslands(0)")]
    public void ShiftF3MenuParameterEqualsShortcutTell(int mode, string expected)
    {
        // 단축키가 같은 모드에서 내놓는 Tell을 받는다.
        string? told = null;
        var hide = new UIntBox();
        var redraw = new UIntBox();
        Assert.True(ViewKeyInput.Dispatch(
            new InputEvent(0x720000u | InputCode.Shift, 0, 0),
            hide,
            redraw,
            new ViewKeyInputHooks
            {
                ReadInt = (string key, ref int value) =>
                {
                    Assert.Equal("theammode", key);
                    value = mode;
                    return true;
                },
                Tell = text => told = text,
                Paused = () => false,
            }));
        // 메뉴가 같은 모드에서 만드는 매개변수와 같다.
        int islands = mode;
        string menuParameter = islands != 0 ? "SetIslands(0)" : "SetIslands(1)";
        Assert.Equal(expected, told);
        Assert.Equal(expected, menuParameter);
    }

    // F4 메뉴 행의 명령이 F4 단축키가 큐에 넣는 명령과 같고 같은 신전 SID를 가운데에 둠을 검사한다.
    [Fact]
    public void F4MenuCommandEqualsShortcutQueueAndCentersTemple()
    {
        // 단축키가 실제 명령 조회로 큐에 넣는 값을 받는다.
        var queued = new List<(uint Command, uint First, uint Second)>();
        var hooks = new SelectionKeyInputHooks
        {
            Paused = () => false,
            Command = address => GameMenuCommands.GameMenuCommandValue(address)
                ?? throw new InvalidOperationException("미등록 명령 주소"),
            LocalOwner = () => 7,
            Queue = (command, first, second) => queued.Add((command, first, second)),
            Next = _ => Assert.Fail("F4는 다음 유닛이 아니다"),
            Priest = () => Assert.Fail("F4는 사제 선택이 아니다"),
        };
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x730000u, 0, 0), hooks));
        // 메뉴 행이 읽는 같은 전역 명령과 같다.
        uint menuCommand = Command(0x5429acu);
        Assert.Single(queued);
        Assert.Equal((menuCommand, 0u, 0u), queued[0]);
        // 같은 명령을 제품 보기 분기에 넣으면 같은 신전 SID를 가운데에 둔다.
        byte[] player = new byte[180];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0x7c, 4), 0x1234u);
        uint? centered = null;
        var viewHooks = new GameMenuViewHooks
        {
            PlayerKnown = () => 1,
            Challenge = () => 0,
            LocalOwner = () => 1,
            Player = _ => player,
            CenterObject = sid => centered = sid,
            ViewPriest = _ => Assert.Fail("F4는 사제 보기가 아니다"),
            Assertion = _ => Assert.Fail("소유자 진단이 아니다"),
        };
        Assert.True(GameMenuViewCommands.Dispatch(new InputEvent(menuCommand, 0, 0), viewHooks));
        Assert.Equal(0x1234u, centered);
    }

    // F5 메뉴 행의 명령·소유자가 F5 단축키가 큐에 넣는 값과 같고 같은 사제를 봄을 검사한다.
    [Fact]
    public void F5MenuCommandEqualsShortcutQueueAndViewsPriest()
    {
        // 단축키가 실제 명령 조회로 큐에 넣는 값을 받는다.
        var queued = new List<(uint Command, uint First, uint Second)>();
        var hooks = new SelectionKeyInputHooks
        {
            Paused = () => false,
            Command = address => GameMenuCommands.GameMenuCommandValue(address)
                ?? throw new InvalidOperationException("미등록 명령 주소"),
            LocalOwner = () => 7,
            Queue = (command, first, second) => queued.Add((command, first, second)),
            Next = _ => Assert.Fail("F5는 다음 유닛이 아니다"),
            Priest = () => Assert.Fail("F5는 사제 선택 몸체가 아니다"),
        };
        Assert.True(SelectionKeyInput.DispatchSelectionKeyInput(new InputEvent(0x740000u, 0, 0), hooks));
        // 메뉴 행이 읽는 같은 전역 명령·소유자와 같다.
        uint menuCommand = Command(0x5429d4u);
        Assert.Single(queued);
        Assert.Equal((menuCommand, 7u, 7u), queued[0]);
        // 같은 명령을 제품 보기 분기에 넣으면 같은 소유자의 사제를 본다.
        uint? viewed = null;
        var viewHooks = new GameMenuViewHooks
        {
            PlayerKnown = () => 1,
            Challenge = () => 0,
            LocalOwner = () => 1,
            Player = _ => new byte[180],
            CenterObject = _ => Assert.Fail("F5는 고향 보기가 아니다"),
            ViewPriest = owner => viewed = owner,
            Assertion = _ => Assert.Fail("소유자 진단이 아니다"),
        };
        Assert.True(GameMenuViewCommands.Dispatch(new InputEvent(menuCommand, 0, 7), viewHooks));
        Assert.Equal(7u, viewed);
    }

    // F7 메뉴 매개변수 적용과 F7 단축키 쓰기가 같은 설정 값을 뒤집음을 검사한다.
    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void F7MenuParameterAppliesSameConfigAsShortcut(int before, int after)
    {
        // 메뉴가 현재값 반대값으로 만드는 매개변수를 같은 설정에 적용한다.
        var menuConfig = new ConfigInterface(null);
        menuConfig.SetInt("useBanners", before);
        string parameter = "useBanners=" + (menuConfig.GetInt("useBanners") != 0 ? "0" : "1");
        Assert.Equal("useBanners=" + after, parameter);
        ScriptCommand.ApplyScriptConfig(parameter, menuConfig);
        Assert.Equal(after, menuConfig.GetInt("useBanners"));
        // 단축키도 같은 설정 키를 반대값으로 쓴다.
        var keyConfig = new ConfigInterface(null);
        keyConfig.SetInt("useBanners", before);
        uint enabled = unchecked((uint)before);
        keyConfig.OnChanged += () => enabled = unchecked((uint)keyConfig.GetInt("useBanners"));
        Assert.True(MissionBannerKey.Dispatch(
            new InputEvent(0x760000u, 0, 0),
            new UIntBox(),
            new UIntBox(),
            () => false,
            () => enabled,
            () => keyConfig));
        Assert.Equal(after, keyConfig.GetInt("useBanners"));
    }
}
