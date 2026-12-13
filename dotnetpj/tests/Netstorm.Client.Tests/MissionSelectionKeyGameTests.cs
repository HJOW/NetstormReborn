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

    /// <summary>정지·키 뗌·대화 포커스·열린 메뉴·편집 모드는 미션 명령을 예약하지 않는다.</summary>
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
            menus.State.Instances = 1;
            Assert.False(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x730000u, 0, 0)));
            menus.State.Instances = 0; prepared.Battle.Gameplay.World.Editor = 1;
            Assert.False(prepared.Game.DispatchNativeMissionSelectionKey(new InputEvent(0x740000u, 0, 0)));
            prepared.Battle.Gameplay.World.Editor = 0; Assert.True(driver.Input.Empty);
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
}
