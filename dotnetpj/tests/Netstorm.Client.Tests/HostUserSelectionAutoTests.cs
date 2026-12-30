// Game 소유 실제 선택 객체가 운반물 요청의 선택 수명 경계를 잇는지 검증한다.
using System.Reflection;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostPriestWorldLiveTests 형식이 있다.
namespace Netstorm.Client.Tests;

// H-1f1b21c1 실제 선택 객체를 검사한다. 2026-12-02 H-1f1b21c1에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>선택 시험용 최소 Game을 만든다.</summary>
    private static ClientHostGame MinimalUserSelectionGame()
    {
        // 작은 화면·입력으로 제품 Game 골격만 만든다.
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        return new ClientHostGame(driver, HostOptions.Parse([]));
    }

    /// <summary>빈 인자와 다른 풀·미공개 Runtime을 먼저 거부한다.</summary>
    [Fact]
    public void ProductUserSelectionNeedsSamePoolAndPublishedRuntime()
    {
        using var game = MinimalUserSelectionGame();
        var foreign = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(2));
        try
        {
            var gameplay = new ClientGameplayGlobals();
            var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, gameplay.Authority, gameplay.GameAux);
            // null 인자를 먼저 거부한다.
            Assert.Throws<ArgumentNullException>(() => game.EnsureNativeUserSelection(null!, [], storage));
            // 188TYPE이 아니면 거부한다.
            Assert.Throws<ArgumentException>(() => game.EnsureNativeUserSelection(foreign, [], storage));
            // 다른 물리 풀을 거부한다.
            var types = new List<OriginalTypeRecord>();
            // 기본 타입 레코드 188개를 채운다.
            for (int index = 0; index < 188; index++) types.Add(new OriginalTypeRecord());
            Assert.Throws<ArgumentException>(() => game.EnsureNativeUserSelection(foreign, types, storage));
            // Runtime에 공개되지 않은 Session을 거부한다.
            var unpubGameplay = new ClientGameplayGlobals();
            var unpubStorage = new RawSurfaceStorage(OriginalEdition.Patch1078, unpubGameplay.Authority, unpubGameplay.GameAux);
            var unpub = new HostSession(new Kernel(), new GameRandom(5), new CrtRandom(6), sharedGameplay: unpubGameplay, pool: unpubStorage.Pool);
            try { Assert.Throws<InvalidOperationException>(() => game.EnsureNativeUserSelection(unpub, types, unpubStorage)); }
            finally { unpub.ReleasePlayerRecordViews(); }
            // 소유 객체가 없으면 조회도 거부한다.
            Assert.Throws<InvalidOperationException>(() => game.NativeUserSelection);
        }
        finally { foreign.ReleasePlayerRecordViews(); }
    }

    /// <summary>반납된 Player 뷰에는 선택 대여를 만들지 않는다.</summary>
    [Fact]
    public void ProductUserSelectionRejectsReleasedSessionBeforeMake()
    {
        using var game = MinimalUserSelectionGame();
        var gameplay = new ClientGameplayGlobals();
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, gameplay.Authority, gameplay.GameAux);
        var session = new HostSession(new Kernel(), new GameRandom(3), new CrtRandom(4), sharedGameplay: gameplay, pool: storage.Pool);
        using var runtime = HostMissionRuntime.Create(session, storage);
        var types = new List<OriginalTypeRecord>();
        // 기본 타입 레코드 188개를 채운다.
        for (int index = 0; index < 188; index++) types.Add(new OriginalTypeRecord());
        session.ReleasePlayerRecordViews();
        Assert.Throws<ObjectDisposedException>(() => game.EnsureNativeUserSelection(session, types, storage));
        Assert.False(session.HasActiveSelection);
    }

    /// <summary>탐침의 명시 호출 없이 Game 소유 선택이 살아 선택 수명 거부를 없앤다.</summary>
    [Fact]
    public void ProductUserSelectionStaysAliveAndClearsEmptySelection()
    {
        if (!OperatingSystem.IsWindows()) return;
        var surface = NativeSessionSurface();
        using var scene = new BurningContext(sharedSurface: surface);
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, surface.Storage);
        using var game = MinimalUserSelectionGame();
        // 만들기 전에는 선택 수명 경계에서 명시 실패한다.
        Assert.False(session.HasActiveSelection);
        Assert.Throws<InvalidOperationException>(() => session.SelectViaActiveSelection(0, 0, 1));
        // Game이 같은 Session Pool·TYPE·선택 owner로 만들고 소유한다.
        RawUserSelection selection = game.EnsureNativeUserSelection(session, scene.Types, surface.Storage);
        Assert.Same(selection, game.NativeUserSelection);
        Assert.True(session.HasActiveSelection);
        // Game이 강한 참조를 소유해 GC 뒤에도 약한 연결이 만료되지 않는다.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        Assert.True(session.HasActiveSelection);
        // 주문 요청의 선택(0,0,1) 경로가 명시 실패 없이 끝난다.
        Assert.Equal(0u, session.SelectViaActiveSelection(0, 0, 1));
        Assert.Equal(0u, session.Gameplay.Selection.Selected.Value);
        Assert.Equal(0u, session.Gameplay.Selection.Mode.Value);
        // 두 번째 만들기가 살아 있는 연결을 교체한다.
        RawUserSelection second = game.EnsureNativeUserSelection(session, scene.Types, surface.Storage);
        Assert.NotSame(selection, second);
        Assert.Same(second, game.NativeUserSelection);
        Assert.Equal(0u, session.SelectViaActiveSelection(0, 0, 1));
        GC.KeepAlive(selection);
        GC.KeepAlive(second);
    }

    /// <summary>실제 Game UI 경로의 선택이 마나 표시 R6 거부 없이 끝나고 표시가 생긴다.</summary>
    [Fact]
    public void ProductUserSelectionCreatesManaDisplayOnActualPath()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        PrepareBombTargets(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions);
        session.BuildCursorManaWorldDevices();
        int priest = PlacePriest(session, scene.Types);
        // 마나 표시의 원문 조건(Flags1 0x10000000)을 실제 TYPE에 둔다.
        scene.Types[158].Flags1 |= 0x10000000u;
        using var game = MinimalUserSelectionGame();
        // 실제 진단을 별도 스트림에 보관해 검사 실행기의 표준 출력 JSON과 섞이지 않게 한다.
        using var diagnostic = new MemoryStream(); game.NativeOptions.Trace.Log.Stream = diagnostic;
        // 만들기 전에는 선택 수명 경계에서 명시 실패한다.
        Assert.False(session.HasActiveSelection);
        Assert.Throws<InvalidOperationException>(() => session.SelectViaActiveSelection((uint)priest, 0, 0));
        // Game 소유 선택의 실제 UI 경로는 마나 표시를 만든 뒤 끝까지 간다.
        _ = game.EnsureNativeUserSelection(session, scene.Types, scene.Surface.Storage);
        var failure = Assert.Throws<InvalidOperationException>(() => session.SelectViaActiveSelection((uint)priest, 0, 0));
        Assert.DoesNotContain("마나 표시", failure.Message);
        Assert.Contains("SID " + priest, System.Text.Encoding.Latin1.GetString(diagnostic.ToArray()));
        // 같은 실제 풀에 마나 표시 객체가 살아 있다.
        Assert.Contains(Enumerable.Range(5, session.Pool.Capacity - 5),
            sid => session.Pool.Slot(sid)[10] == 103 && (session.Pool.Slot(sid)[11] & 3) == 0);
    }

    /// <summary>Game 소유 선택의 이동 강조가 실제 운반체 입력에 닿는다.</summary>
    [Fact]
    public void ProductUserSelectionMoveHighlightUsesSessionCarrierInput()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        using var game = MinimalUserSelectionGame();
        _ = game.EnsureNativeUserSelection(session, scene.Types, scene.Surface.Storage);
        var highlight = (RawUserHighlight)typeof(ClientHostGame).GetField("_nativeUserHighlight", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        session.Gameplay.Selection.MouseX.Value = 100; session.Gameplay.Selection.MouseY.Value = 111;
        // 입력 본체가 없으면 세션 수명으로 거부한다(R6 막다른 대신 실제 결선 순서).
        var missing = Assert.Throws<InvalidOperationException>(() => highlight.Highlight(5));
        Assert.Contains("운반체 입력", missing.Message);
        // 실제 입력 본체를 이으면 강조가 끝까지 간다.
        session.BuildGunTargetWorldDevices(definitions); _ = PrepareGemReward(scene); var owner = PrepareConstructionPlacement(scene); session.BuildMotionRootDevices(definitions);
        IReadOnlyList<CarrierInputType> audio = CarrierInputAudio.Build(definitions, scene.Types.Count, _ => 0u);
        session.BuildCarrierInputWorldDevices(CarrierInputCaller(), audio, _ => 0u, _ => { }, owner);
        int priest = PlacePriest(session, scene.Types, 0, 9);
        session.Gameplay.Selection.Selected.Value = unchecked((uint)priest);
        session.Gameplay.Selection.Mode.Value = 0;
        highlight.Highlight(5);
        Assert.Equal(5u, session.Gameplay.Selection.Mode.Value);
    }
}
