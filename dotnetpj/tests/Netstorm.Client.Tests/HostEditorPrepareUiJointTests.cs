// H-1f3a5 합동 복귀와 State3/6·Guide 공개 경계: 실제 Game 경로로 여섯 준비와 다섯 단계 prepareUi·tail이 합동 정상 복귀함을 검증한다.
// 탐침의 명시 호출 없이(PrepareNative* 직접 호출 없음) 자연 Poll(next 예약→PrepareNativeFrameInput)만으로 진입한다.
// 2026-12-07 1.863에서 H-1f3a5용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostEditorPrepareUiJointTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Game의 State1 편집 진입이 여섯 준비·다섯 단계 prepareUi·tail을 합동으로 돌리는지 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostEditorPrepareUiJointTests
{
    /// <summary>실제 Game 경로(next1→자연 Poll)로 편집 UI/tail이 합동 정상 복귀하고 다음 State4를 예약한다.</summary>
    /// <remarks>
    /// 사용법은 자연 예약 뒤 제품의 실제 프레임 입력 위치만 호출한다. 여섯 준비·다섯 단계 prepareUi(효과→Hud→크기→월드 표시→팔레트)·tail을 각각 명시 호출하지 않는다.
    /// 근거: cpppj UberEditor.inc 121~127행의 SetEffects·SetExternal·InstallHud·Resize·SetPalette 순서와 DN FortState.cs의 다섯 단계 람다다.
    /// </remarks>
    [Fact]
    public void RealEditorParentRunsSixDevicesAndFiveStepPrepareUiAndTailJointly()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 메뉴 검색 시험에 쓰는 요새 이름이다.
        const string fortName = "BC1Menu";
        byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!;
        temp.Seed("d/" + fortName + ".fort", fort);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        game.NativeOptions.Window.LogicalWidth = 1024;
        game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024;
        game.NativeOptions.Window.PresentHeight = 768;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임의 비공개 필드에 값을 넣는다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        // 게임의 비공개 초기화 메서드를 이름으로 부른다.
        void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Init("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Set("_mainMenu", menu);
        var strings = Field<ScriptStringRing>("_scriptStrings");
        var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
        Set("_htmlWindows", windows);
        Set("_htmlText", text);
        Set("_htmlMenus", menus);
        Set("_htmlFactory", factory);
        menus.BindInput(input, _ => { }, (_, _) => { });
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        Init("InitializeNativeWarningMessages");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var colors = game.ColorSortInput;
        colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
        colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
        colors.Rebuild(0);
        Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
        Init("InitializeNativeChatEditing");
        Init("InitializeNativeChatGeometry");
        game.BindNativeMapView(() => menu.CurrentMapView);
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
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        Set("_editor", editor);
        Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.PendingBytes());
        var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var state = Field<ClientLocalStateGlobals>("_localState").State;
        ClientPlayerRuntime.Initialize(gameplay);
        // 편집 진입 전 실제 Player/World 전제를 제품 값으로 둔다(자연 Poll이 공통 Fort prefix를 통과하도록).
        gameplay.Player.BattleOwner = 1;
        gameplay.Player.TemplateOwner = 1;
        gameplay.Player.PlayerKnown = 1;
        // 기존 Editor 경로: next1을 예약하고 제품의 실제 프레임 입력 위치만 호출한다.
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 1);
        Init("PrepareNativeFrameInput");
        // 합동 정상 복귀: 여섯 준비·다섯 단계 prepareUi·tail이 같은 Session에서 끝나고 다음 State4가 예약된다.
        HostSession session = gameplay.RequireSession();
        Assert.True(session.EditorUiPrepared);
        Assert.True(session.EditorUiTailReady);
        Assert.True(session.NativeLoaded);
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        // 다섯 단계 prepareUi의 실제 효과: 커서 본체 연결·현재 화면 크기 카메라·타일 색표 갱신·HUD/월드 표시 설치.
        Assert.True(session.HasCursorRuntimeForState);
        Assert.NotNull(session.TerrainBinding);
    }
}
