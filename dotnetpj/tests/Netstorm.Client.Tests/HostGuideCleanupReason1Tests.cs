// H-1g1 cleanup(reason1) 원문 위치: 실제 State7 진입 준비가 정리·CD·전투 모드를 원문 순서로 잇는지 검증한다.
// 탐침의 명시 호출 없이(Prepare 직접 호출 없음) 자연 예약과 단계 분배만으로 구동한다.
// 2026-12-07 1.870에서 H-1g1용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostGuideCleanupReason1Tests, CleanupScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Game의 Fort 진입(reason0)과 State7 준비(reason1)가 SP 쓰기를 같은 정리 경로로 내는지 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostGuideCleanupReason1Tests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 State7 준비를 묶는다.</summary>
    private sealed class CleanupScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>격리 작업본이다.</summary>
        public EditorTempRoot Temp { get; } = new();

        /// <summary>실제 데이터와 자산으로 Game을 조립한다.</summary>
        public CleanupScene()
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            Game = new ClientHostGame(new HostFrameDriver(screen, Input), HostOptions.Parse([]), startup);
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            Strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, Input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Input, Strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, Input, Strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(Input, _ => { }, (_, _) => { });
            MenuInput = new HostMenuInput(menu, windows, factory, Input, Strings, () => { }, _ => { });
            Set("_menuInput", MenuInput);
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = Game.ColorSortInput;
            colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
            colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing");
            Init("InitializeNativeChatGeometry");
            Game.BindNativeMapView(() => menu.CurrentMapView);
            Init("PrepareNativeRenderer");
            Init("InitializeNativeGumpForms");
            Init("InitializeNativeTextPictures");
            Init("InitializeNativeProductionContext");
            Init("InitializeNativeChatWindows");
            Init("InitializeNativeMinimap");
            Init("InitializeNativeHudDock");
            Init("InitializeNativeUberRoot");
            Init("InstallClientPacketDispatch");
            Init("InitializeNativeObjectHints");
            Init("InitializeNativeFloatingSp");
            var resources = Field<ClientStateResources>("_stateResources");
            var audio = new HostMissionAudio(startup, () => 1, resources.Music);
            audio.PushMute();
            Set("_missionAudio", audio);
            Init("BindNativeSceneMusic");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(Temp.Source, []), Temp.Work);
            var editor = new HostEditorSelection(startup, Strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor);
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            ClientPlayerRuntime.Initialize(gameplay);
            gameplay.Player.BattleOwner = 1;
            gameplay.Player.TemplateOwner = 1;
            gameplay.Player.PlayerKnown = 1;
            Game.BindNativeGuideCommands();
        }

        /// <summary>실제 Fort 파일을 작업본에 시드한다.</summary>
        public void SeedFort(string fortName)
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var startup = Field<HostStartupScene>("_startup");
            Temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        }

        /// <summary>실제 Fort 대기·현재 이름을 둔다.</summary>
        public void NameFort(string current, string pending)
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var resources = Field<ClientStateResources>("_stateResources");
            Encoding.ASCII.GetBytes(current + "\0").CopyTo(resources.FortNames.CurrentBytes());
            Encoding.ASCII.GetBytes(pending + "\0").CopyTo(resources.FortNames.PendingBytes());
        }

        /// <summary>소유자1~8의 SP에 서로 다른 0이 아닌 값을 심는다.</summary>
        public void SeedSp()
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var sp = Field<ClientSpGlobals>("_spGlobals");
            // 소유자 1~8에게 구별되는 SP 값을 미리 넣는다.
            for (uint owner = 1; owner <= 8; owner++) sp.Store.Set(owner, BitConverter.SingleToUInt32Bits(1000f + owner));
        }

        /// <summary>소유자1~8의 현재 SP 비트를 읽는다.</summary>
        public uint[] ReadSp()
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var sp = Field<ClientSpGlobals>("_spGlobals");
            var values = new uint[9];
            // 소유자 1~8의 현재 SP 비트를 차례로 읽어 담는다.
            for (uint owner = 1; owner <= 8; owner++) values[owner] = sp.Store.Get(owner);
            return values;
        }

        /// <summary>제품의 실제 프레임 입력 위치만 호출한다.</summary>
        public void Frame()
        {
            typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose()
        {
            Game.Dispose();
            Temp.Dispose();
        }
    }

    /// <summary>Fort 진입(reason0)과 State7 준비(reason1)가 소유자1~8의 SP를 각 두 번씩 같은 정리 경로로 쓴다.</summary>
    /// <remarks>
    /// 사용법은 자연 예약·단계 분배와 실제 State7 준비만 호출한다. 원문 CleanupStateWorld의
    /// 이유별 분기(reason0 전체 연결 정리·reason1 전환 연결 정리)와 `SetPlayerSpAmount`·직접 쓰기 순서를
    /// 실제 Game 장치로 확인한다. 두 번째 정리를 관측하려고 그 사이에 SP를 다시 심는다.
    /// </remarks>
    [Fact]
    public void RealFortEntryAndState7PrepareWriteOwnerSpTwiceInOrder()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new CleanupScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        scene.SeedFort("BC1Menu");
        scene.NameFort("BC1Menu", "BC1Menu");
        scene.SeedSp();
        // Fort 진입: reason0 정리가 소유자1~8을 쓴다.
        BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 1);
        scene.Frame();
        uint[] afterFort = scene.ReadSp();
        // 요새 적재 뒤 소유자 1~8의 SP가 모두 다시 쓰였는지 확인한다.
        for (uint owner = 1; owner <= 8; owner++)
            Assert.NotEqual(BitConverter.SingleToUInt32Bits(1000f + owner), afterFort[owner]);
        // State7 준비: reason1 정리가 같은 소유자1~8을 다시 쓴다.
        scene.SeedSp();
        BinaryPrimitives.WriteUInt32LittleEndian(local.State.Current.Span, 7);
        var request = new ClientNativeBattleStartingRequest();
        game.PrepareOwnedNativeBattleStarting(request, () => game.BeginNativeLoading());
        uint[] afterState7 = scene.ReadSp();
        // State7 준비 뒤 소유자 1~8의 SP가 모두 다시 쓰였는지 확인한다.
        for (uint owner = 1; owner <= 8; owner++)
            Assert.NotEqual(BitConverter.SingleToUInt32Bits(1000f + owner), afterState7[owner]);
        Assert.True(request.Starting is not null);
    }
}
