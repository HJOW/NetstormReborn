// H-1g2 선택 저장: 선택된 Game 파일 저장이 원문 위치에서 사용자 루트에만 쓰이는지 검증한다.
// 탐침의 명시 호출 없이(Install* 직접 호출 없음) 실제 메뉴 입력 분배와 자연 진입만으로 구동한다.
// 2026-12-07 1.870에서 H-1g2용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSelectedGameSaveTests, SaveScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Game의 선택 저장(SaveGoMain→SnapshotNativeCurrent)이 설치본이 아닌 사용자 루트에만 쓰는지 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostSelectedGameSaveTests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 선택 저장을 묶는다.</summary>
    private sealed class SaveScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>격리 작업본이다. 사용자 루트 대용 Work와 설치본 대용 Source를 둔다.</summary>
        public EditorTempRoot Temp { get; } = new();

        /// <summary>실제 데이터와 자산으로 Game을 조립한다.</summary>
        public SaveScene()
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
            // 제품과 같은 위치·조건의 선택 저장 갈고리다(원문 SaveGoMain y≠0 누름).
            MenuInput.EditorSaveGoMain = input =>
            {
                var session = Field<ClientGameplayGlobals>("_gameplay").RequireSession();
                return session.NativeLoaded && gameplay.World.Editor != 0
                    && Netstorm.Client.EditorSaveGoMain.Dispatch(input, Field<ClientLocalStateGlobals>("_localState").State.Next, () => Game.SnapshotNativeCurrent(true));
            };
        }

        /// <summary>실제 Fort 파일을 격리 설치본에 시드한다.</summary>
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

        /// <summary>제품의 실제 프레임 입력 위치만 호출한다.</summary>
        public void Frame()
        {
            typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
        }

        /// <summary>실제 입력 큐를 실제 메뉴 입력 분배기로 소비한다.</summary>
        public void DispatchQueued()
        {
            var driver = (HostFrameDriver)typeof(ClientHostGame).GetField("_driver", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            driver.ProcessInput(false);
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose()
        {
            Game.Dispose();
            Temp.Dispose();
        }
    }

    /// <summary>선택 저장은 실제 설치본을 건드리지 않고 사용자 작업본에만 쓴다.</summary>
    /// <remarks>
    /// 사용법은 자연 진입 뒤 실제 메뉴 입력 분배로 저장 명령만 보낸다. 원문 위치
    /// (SaveGoMain y≠0 누름→`SnapshotNativeCurrent(true)`)의 선택 저장이 설치 데이터 폴더에는
    /// 어떤 파일도 만들거나 바꾸지 않고 사용자 작업본에만 저장함을 확인한다.
    /// </remarks>
    [Fact]
    public void RealSelectedSaveWritesOnlyToUserRoot()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new SaveScene();
        scene.SeedFort("BC1Menu");
        scene.NameFort("BC1Menu", "BC1Menu");
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        var dataRoot = Field<HostStartupScene>("_startup").Files.BaseDirectory!;
        // 설치본 기준: 원문 데이터 폴더의 파일 목록을 보관한다.
        string[] Before() => Directory.GetFileSystemEntries(dataRoot, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        string[] beforeFiles = Before();
        byte[] beforeFort = File.ReadAllBytes(Path.Combine(dataRoot, "d", "BC1Menu.fort"));
        // Fort 진입 뒤 선택 저장을 실제 메뉴 입력 경로로 수행한다.
        BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 1);
        scene.Frame();
        scene.Input.PushCommand(0x020000cb, 0, 1);
        scene.DispatchQueued();
        // 사용자 작업본에 저장됐고 설치본은 목록·바이트 그대로다.
        string saved = Path.Combine(scene.Temp.Work, "d", "BC1Menu.fort");
        Assert.True(File.Exists(saved));
        Assert.Equal(beforeFiles, Before());
        Assert.Equal(beforeFort, File.ReadAllBytes(Path.Combine(dataRoot, "d", "BC1Menu.fort")));
    }
}
