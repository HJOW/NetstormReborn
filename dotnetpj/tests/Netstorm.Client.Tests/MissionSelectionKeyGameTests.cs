using System.Reflection;
using Netstorm.Client;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 실제 미션 선택 키의 입력 큐와 UI 관문을 검사한다.

/// <summary>제품 Session의 고향·사제 보기 단축키가 같은 실제 명령 큐에 도달한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class MissionSelectionKeyGameTests
{
    /// <summary>실제 로그인 종료 뒤 다음 프레임의 Gump 지연 삭제까지 수행한다.</summary>
    private static HostMainMenu CompleteLoginUi(ClientHostGame game, HostSession session)
    {
        var menu = (HostMainMenu)typeof(ClientHostGame).GetField("_mainMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        game.CloseNativeGeneralBattleLoginProgress(session); menu.Tree.Lifetime.Cleanup();
        // 시험 장면에 남은 대화창도 실제 Gump 반납을 거쳐 월드 입력 상태로 옮긴다.
        for (int count = 0; count < 16 && menu.Tree.LifeState.CurrentDialog != 0; count++)
        {
            menu.Tree.Lifetime.Kill(menu.Tree.LifeState.CurrentDialog); menu.Tree.Lifetime.Cleanup();
        }
        Assert.Equal(0u, menu.Tree.LifeState.CurrentDialog);
        return menu;
    }

    /// <summary>현재 소유자와 원본 명령 번호를 F4·H·F5·F6 사건으로 예약한다.</summary>
    [Theory]
    [InlineData(0x730000u, 0x020000aeu, 0, 0)]
    [InlineData((uint)'H', 0x020000aeu, 0, 0)]
    [InlineData(0x740000u, 0x020000b8u, 3, 3)]
    [InlineData(0x750000u, 0x020000a0u, 0, 0)]
    public void QueuesCurrentMissionCommand(uint key, uint command, int x, int y)
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            prepared.Battle.MissionPlayer.BattleOwner = 3;
            var driver = (HostFrameDriver)typeof(ClientHostGame).GetField("_driver", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            _ = CompleteLoginUi(prepared.Game, prepared.Battle);
            // 준비 단계의 기존 입력은 대상 사건을 관측하기 전에 비운다.
            while (!driver.Input.Empty) _ = driver.Input.Pop(false);
            Assert.True(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(key, 0, 0)));
            InputEvent queued = driver.Input.Pop(false);
            Assert.Equal(command, queued.Code); Assert.Equal(x, queued.X); Assert.Equal(y, queued.Y); Assert.True(driver.Input.Empty);
        }
    }

    /// <summary>정지·키 뗌·대화 포커스·편집 모드는 미션 명령을 예약하지 않고, 열린 메뉴는 막지 않는다.</summary>
    [Fact]
    public void PausedReleasedAndFocusedKeysDoNotQueue()
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            var driver = (HostFrameDriver)typeof(ClientHostGame).GetField("_driver", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            Assert.False(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x730000u, 0, 0)));
            var menu = CompleteLoginUi(prepared.Game, prepared.Battle);
            // 준비된 이전 사건은 이후 관문 검사와 구별한다.
            while (!driver.Input.Empty) _ = driver.Input.Pop(false);
            Assert.False(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x80730000u, 0, 0)));
            prepared.Game.PushNativeGamePause();
            Assert.True(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x730000u, 0, 0)));
            prepared.Game.PopNativeGamePause(); Assert.True(driver.Input.Empty);
            menu.Tree.LifeState.Focus = 1;
            Assert.False(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x740000u, 0, 0)));
            menu.Tree.LifeState.Focus = 0;
            var menus = (HostHtmlMenus)typeof(ClientHostGame).GetField("_htmlMenus", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            // 상단 메뉴·객체 메뉴가 떠 있어도 cpppj처럼 선택 키를 받는다(2026-12-23 DN 2.389).
            menus.State.Instances = 1;
            Assert.True(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x730000u, 0, 0)));
            InputEvent withMenu = driver.Input.Pop(false); Assert.Equal(0x020000aeu, withMenu.Code);
            menus.State.Instances = 0; prepared.Battle.Gameplay.World.Editor = 1;
            // 편집에서도 원문(UserInput.cpp)처럼 같은 키를 받는다. 막던 조건은 2.484 DN-EXP-I-08에서 뺐다(2026-12-27).
            Assert.True(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x730000u, 0, 0)));
            Assert.Equal(0x020000aeu, driver.Input.Pop(false).Code);
            prepared.Battle.Gameplay.World.Editor = 0; Assert.True(driver.Input.Empty);
        }
    }

    /// <summary>제품 미션 카메라 조립 뒤 Shift+숫자가 지금 화면을 저장하고 숫자 키가 소비된다.</summary>
    /// <remarks>DN-ZIP-02. 2026-12-23 2.389: 숫자 키 장치가 제품 경로에 없던 결함이다.</remarks>
    [Fact]
    public void ShiftDigitSavesCurrentViewAfterMissionCameraBinding()
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            _ = CompleteLoginUi(prepared.Game, prepared.Battle);
            // 게임의 비공개 인스턴스 멤버에 접근할 때 쓰는 리플렉션 조건이다.
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var points = prepared.Battle.Gameplay.Camera.SavedPositions.Points;
            Assert.Equal(-10000f, points[0].X);
            if (!prepared.Battle.DispatchSavedCameraKey(new InputEvent('0', 0, 0)))
                typeof(ClientHostGame).GetMethod("BindMissionCameraDevices", flags)!.Invoke(prepared.Game, [prepared.Battle]);
            Assert.True(prepared.Battle.DispatchSavedCameraKey(new InputEvent('!' | InputCode.Shift, 0, 0)));
            Assert.True(RawSavedCameraKey.IsSavedCameraPositionValid(points[0]), $"{points[0].X},{points[0].Y}");
            // 저장하지 않은 칸의 호출은 소비만 하고 화면을 옮기지 않는다.
            var view = prepared.Battle.Gameplay.Camera.RendererView;
            int x = view.Pixels[0], y = view.Pixels[1];
            Assert.True(prepared.Battle.DispatchSavedCameraKey(new InputEvent('2', 0, 0)));
            Assert.Equal((x, y), (view.Pixels[0], view.Pixels[1]));
        }
    }

    /// <summary>선택이 없는 미니맵 이동 요청은 예외 없이 끝나고 선택 강조만 정리한다.</summary>
    /// <remarks>DN-ZIP-02. 2026-12-23 2.389: 미니맵 이동이 연결 전이라 게임이 종료되던 결함이다.</remarks>
    [Fact]
    public void MinimapMoveReachesCarrierInput()
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            _ = CompleteLoginUi(prepared.Game, prepared.Battle);
            // 게임의 비공개 인스턴스 멤버에 접근할 때 쓰는 리플렉션 조건이다.
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(ClientHostGame).GetMethod("MoveNativeFromMinimap", flags)!.Invoke(prepared.Game, [20f, 20f]);
            Assert.True(prepared.Battle.HasCarrierInputWorld);
        }
    }

    /// <summary>실제 세션의 지식 카드들이 공통 Gump 루트에 부착되고 팝업 정리로 반납된다.</summary>
    [Fact]
    public void KnowledgeCardsUseActualSessionAndMenuTree()
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            var main = CompleteLoginUi(prepared.Game, prepared.Battle);
            var menus = (HostHtmlMenus)typeof(ClientHostGame).GetField("_htmlMenus", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(surface.Storage.Source()).Definitions;
            prepared.Battle.MissionPlayer.PlayerKnown = 1; uint marked = 0;
            IReadOnlyList<uint> cards = menus.OpenKnowledge(prepared.Battle, new KnowledgeMenuState { Width = 1024, Height = 768 }, definitions,
                surface.Construction.ConstructionExcludedTypes, KnowledgeMenuKind.Storm, text => text, type => surface.Storage.Types[(int)type].Description,
                0x61000001u, command => marked = command, () => { });
            Assert.True(cards.Count >= 4); Assert.Equal(cards[0], menus.Popup); Assert.Equal(0x020000a0u, marked);
            Assert.All(cards, token => Assert.Equal(menus.MenuRoot, Assert.IsType<MenuGumpNode>(main.Tree.Node(token)).Parent));
            Assert.Equal(0u, menus.State.Index); menus.RequestClosePopups(() => { }); main.Tree.Lifetime.Cleanup();
            Assert.All(cards, token => Assert.Null(main.Tree.Node(token)));
        }
    }

    /// <summary>일반 기술 명령의 누름은 실제 현재 카드와 팝업 기록에 도달하고 뗌은 생성하지 않는다.</summary>
    [Theory]
    [InlineData(0x020000a0u)]
    [InlineData(0x02000132u)]
    [InlineData(0x02000133u)]
    public void KnowledgeCommandOpensCardsInCurrentGame(uint command)
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            _ = CompleteLoginUi(prepared.Game, prepared.Battle); prepared.Battle.MissionPlayer.PlayerKnown = 1;
            var menus = (HostHtmlMenus)typeof(ClientHostGame).GetField("_htmlMenus", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            var resources = (ClientStateResources)typeof(ClientHostGame).GetField("_stateResources", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            uint before = menus.Popup;
            Assert.False(prepared.Game.DispatchNativeKnowledgeCommand(new InputEvent(0x020000aeu, 0, 0)));
            Assert.True(prepared.Game.DispatchNativeKnowledgeCommand(new InputEvent(command | InputCode.Release, 0, 0)));
            Assert.Equal(before, menus.Popup);
            Assert.True(prepared.Game.DispatchNativeKnowledgeCommand(new InputEvent(command, 0, 0)));
            Assert.NotEqual(0u, menus.Popup); Assert.Equal(command, resources.Popup.Command);
        }
    }

    /// <summary>미션 없는 메인 메뉴의 지식 명령은 모든 유닛을 활성으로 열고, 카드 밖 누름과 ESC만 창을 닫으며 소비한다.</summary>
    /// <param name="escape">참이면 ESC로, 거짓이면 뒤에 메인 메뉴 버튼이 있는 곳까지 포함한 바깥 누름으로 닫는다.</param>
    /// <remarks>DN-KNOW-1·2. 2026-12-30 2.510에서 추가했다. 미션을 떠난 상태는 현재 세션 칸을 비워 만든다.</remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MainMenuKnowledgeOpensWithoutSession(bool escape)
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            // 게임의 비공개 인스턴스 멤버에 접근할 때 쓰는 리플렉션 조건이다.
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var main = CompleteLoginUi(prepared.Game, prepared.Battle);
            // 게임 객체의 비공개 필드를 이름으로 읽어 지정 형으로 돌려준다.
            T Field<T>(string name) => (T)typeof(ClientHostGame).GetField(name, flags)!.GetValue(prepared.Game)!;
            var menus = Field<HostHtmlMenus>("_htmlMenus"); var types = Field<ClientSurfaceGlobals>("_surfaceGlobals").Storage.Types;
            // 메인 메뉴 지식 창 닫기 처리를 호출하고 소비 여부를 돌려준다.
            bool Close(InputEvent input) => (bool)typeof(ClientHostGame).GetMethod("DispatchNativeMainMenuKnowledgeClose", flags)!.Invoke(prepared.Game, [input])!;
            // 지식 창을 여는 명령을 보내고 만들어진 카드 토큰 목록을 돌려준다.
            IReadOnlyList<uint> Open() { Assert.True(prepared.Game.DispatchNativeKnowledgeCommand(new InputEvent(0x020000a0u, 0, 0))); return Field<IReadOnlyList<uint>>("_knowledgeCards"); }
            // 유닛 카드마다 (TYPE 번호, 모든 줄이 활성인지)를 읽는다. 앞의 네 장은 원소 머리다.
            List<(uint Type, bool Enabled)> Units(IReadOnlyList<uint> cards) => [.. cards.Skip(4).Select(token => (MenuGumpNode)main.Tree.Node(token)!)
                .Select(node => (node.Items[0].Parameter, node.Items.Take((int)node.ItemCount).All(item => (item.Flags & 0x200) == 0)))];
            FieldInfo sessionField = typeof(ClientHostGame).GetField("_missionSession", flags)!; object battle = sessionField.GetValue(prepared.Game)!;
            // 미션 안에서는 전과 같이 보유한 유닛만 밝고, 새 닫기 관문은 끼어들지 않는다.
            prepared.Battle.MissionPlayer.PlayerKnown = 1; List<(uint Type, bool Enabled)> mission = Units(Open());
            Assert.Contains(mission, unit => !unit.Enabled); Assert.False(Close(new InputEvent(InputCode.LeftButton, 1, 1)));
            menus.RequestClosePopups(() => { }); main.Tree.Lifetime.Cleanup();
            sessionField.SetValue(prepared.Game, null);
            try
            {
                main.ForgetReleasedControls(); main.RestoreReleasedControls(); Assert.True(main.IsShowing); // 미션을 떠날 때처럼 메인 메뉴 버튼을 되살린다.
                IReadOnlyList<uint> cards = Open(); List<(uint Type, bool Enabled)> units = Units(cards);
                Assert.Equal(25, units.Count); Assert.All(units, unit => Assert.True(unit.Enabled, types[(int)unit.Type].Name));
                Assert.Equal(mission.Select(unit => unit.Type).Order(), units.Select(unit => unit.Type).Order());
                Assert.All(cards, token => Assert.Equal(-90, unchecked((int)main.Tree.Node(token)!.Depth)));
                // 카드 안의 누름과 모든 뗌은 넘기고, 바깥 누름은 화면 끝까지 소비한다.
                Netstorm.Client.Display.ScreenRect first = main.Tree.Collection.Bounds(cards[4]); int x = (first.Left + first.Right) / 2, y = (first.Top + first.Bottom) / 2;
                Assert.False(Close(new InputEvent(InputCode.LeftButton, x, y))); Assert.False(Close(new InputEvent(InputCode.LeftButton | InputCode.Release, 1, 1))); Assert.False(Close(new InputEvent(0x41, 1, 1)));
                Assert.True(menus.HasOpenPopup()); Assert.True(Close(escape ? new InputEvent(0x1bu, x, y) : new InputEvent(InputCode.LeftButton, 1, 1)));
                main.Tree.Lifetime.Cleanup(); Assert.False(menus.HasOpenPopup()); Assert.All(cards, token => Assert.Null(main.Tree.Node(token)));
                Assert.False(Close(new InputEvent(InputCode.LeftButton, 1, 1))); Assert.False(Close(new InputEvent(0x1bu, 0, 0))); // 닫힌 뒤에는 입력을 가로채지 않는다.
                Assert.Equal(25, Units(Open()).Count); menus.RequestClosePopups(() => { });
            }
            finally { sessionField.SetValue(prepared.Game, battle); }
        }
    }

    /// <summary>옵션 메뉴나 안내 창이 설정을 바꾸면 자동 데모·시작 팁·팁 번호의 현재 값도 바로 바뀌고, 호스트를 닫으면 더 따라가지 않는다.</summary>
    /// <remarks>DN-TIP-1. 2026-12-30 2.510: 마지막 팁의 번호 초기화가 "다음 팁" 단추에 반영되지 않던 결함이다.</remarks>
    [Fact]
    public void MainMenuValuesFollowConfigurationChanges()
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        {
            // 게임의 비공개 인스턴스 멤버에 접근할 때 쓰는 리플렉션 조건이다.
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var local = (ClientLocalStateGlobals)typeof(ClientHostGame).GetField("_localState", flags)!.GetValue(prepared.Game)!;
            ConfigInterface config = ((HostStartupScene)typeof(ClientHostGame).GetField("_startup", flags)!.GetValue(prepared.Game)!).Configuration;
            using (prepared.Game)
            {
                config.Set("tipNumber", "39"); config.Set("autoDemo", "1"); config.Set("tellTips", "1");
                Assert.Equal((39u, 1u, 1u), (local.TipNumber.Value, local.AutoDemo.Value, local.TellTips.Value));
                config.Set("tipNumber", "0"); config.Set("autoDemo", "0"); config.Set("tellTips", "0"); // 마지막 팁의 초기화 명령과 옵션 끄기다.
                Assert.Equal((0u, 0u, 0u), (local.TipNumber.Value, local.AutoDemo.Value, local.TellTips.Value));
                Assert.True(TellTipInput.Dispatch(new InputEvent(TellTipInput.Command, 0, 2), local.TipNumber, (key, value) => config.Set(key, value), _ => { }));
                Assert.Equal(1u, local.TipNumber.Value); Assert.Equal("1", config.Configuration.Get("tipNumber"));
            }
            config.Set("tipNumber", "7"); Assert.Equal(1u, local.TipNumber.Value);
        }
    }

    /// <summary>미션 중 채팅 패킷은 현재 Session의 수송으로 예외 없이 나간다.</summary>
    /// <remarks>2026-12-23 DN 2.389(DN-ZIP-02). 채팅 Enter가 게임을 종료하던 결함의 재발 확인이다.</remarks>
    [Fact]
    public void ChatPacketLeavesThroughMissionTransport()
    {
        MethodInfo prepare = typeof(ClientHostGameAiSessionEntryGameTests).GetMethod("PrepareGeneralBattleSession", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prepared = ((EditorTempRoot Temp, ClientHostGame Game, HostSession Battle))prepare.Invoke(null, null)!;
        using (prepared.Temp)
        using (prepared.Game)
        {
            _ = CompleteLoginUi(prepared.Game, prepared.Battle);
            _ = prepared.Battle.DeliverLocalMissionRequests();
            MethodInfo send = typeof(ClientHostGame).GetMethod("SendNativeChatPacket", BindingFlags.Instance | BindingFlags.NonPublic)!;
            // 이름 1바이트, 본문과 수신자가 없는 최소 41h 채팅 패킷이다.
            _ = send.Invoke(prepared.Game, [9, new byte[] { 3, 0x41, 16, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0 }]);
            Assert.Equal(0, prepared.Battle.PendingLocalMissionRequests);
        }
    }
}
