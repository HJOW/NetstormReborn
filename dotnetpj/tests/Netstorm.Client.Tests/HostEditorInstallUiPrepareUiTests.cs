// H-1f3a4c prepareUi 커서 효과·크기·팔레트 순서 결선을 검사한다.
using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostPriestWorldLiveTests, PrepareUiCursorScene 형식이 있다.
namespace Netstorm.Client.Tests;

// prepareUi의 새 세 단계가 원본 순서대로 호출되고 명시 실패 없이 도는지 확인한다.
// 2026-12-07 1.860에서 H-1f3a4c용으로 추가했다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>prepareUi 세 단계 시험용 실제 Session과 커서 본체를 조립한다.</summary>
    private sealed class PrepareUiCursorScene : IDisposable
    {
        /// <summary>검사 중인 같은 실제 Session이다.</summary>
        public HostSession Session { get; }

        /// <summary>같은 지형 Pop 장치와 묶은 실제 TYPE 표다.</summary>
        public IReadOnlyList<OriginalTypeRecord> Types { get; }

        /// <summary>세 단계 실행 순서를 기록한다.</summary>
        public List<string> Trace { get; } = [];

        /// <summary>외부 경계의 원문 호출 순서 기록이다.</summary>
        private readonly HostMissionRuntime _runtime;

        /// <summary>실제 World 종료 뒤 checkpoint 정상 복귀를 준비한다.</summary>
        /// <param name="withCursor">참이면 커서 본체까지 조립한다.</param>
        public PrepareUiCursorScene(bool withCursor)
        {
            var (session, types, surface) = WorldDeletionRootScene(sharedNative: true);
            Session = session;
            Types = types;
            _runtime = HostMissionRuntime.Create(session, surface.Storage, surface);
            EditorObjectModes(session);
            if (withCursor)
            {
                session.BuildPlayerWorldHooks();
                session.BuildCursorDevices(types);
            }

            session.BindExistingEditorUiEntry(false);
            byte[] state = new byte[28];
            Assert.True(session.InstallExistingEditorCheckpoint(new()
            {
                CurrentName = () => "same", PendingName = () => "same", Compare = string.CompareOrdinal, InMission = () => 0,
                File = () => Trace.Add("file"), World = () => EditorPlayersWorldInput(session), Owner = () => 1,
                Deck = _ => Trace.Add("deck"), Priests = () => Trace.Add("priests"), Camera = () => Trace.Add("camera"),
                Production = () => Trace.Add("production"), CoreWrite = _ => Trace.Add("core"), Snapshot = _ => Trace.Add("snapshot"),
                State = _ => state, Notify = _ => Trace.Add("notify"), StartupStateCheck = () => Trace.Add("startup"), Editor = () => 0,
            }));
            Trace.Clear();
            session.LocalState.State.Current.Span.Fill(0x51);
            session.LocalState.State.Phase.Span.Fill(0x61);
            Word(session.LocalState.State.Current, 1);
            Word(session.LocalState.State.Immediate, 0);
            Word(session.LocalState.State.Next, 0);
        }

        /// <summary>현재 객체/Player 소비자를 먼저 끝내고 외곽 대여를 반납한다.</summary>
        public void Dispose()
        {
            Session.ReleasePlayerRecordViews();
            _runtime.Dispose();
        }
    }

    /// <summary>설치 범위 밖 Session에서는 세 단계 모두 실제 UI 설치 범위를 먼저 요구한다.</summary>
    [Theory]
    [InlineData("effects", "커서 효과의 실제 UI 설치 범위 필요")]
    [InlineData("size", "월드 크기의 실제 UI 설치 범위 필요")]
    [InlineData("palette", "월드 팔레트의 실제 UI 설치 범위 필요")]
    public void PrepareUiStagesRequireInstallingScopeFirst(string stage, string message)
    {
        using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]));
        var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(2));
        try
        {
            var error = Assert.Throws<InvalidOperationException>(() => RunPrepareUiStage(game, session, stage));
            Assert.Equal(message, error.Message);
        }
        finally
        {
            session.ReleasePlayerRecordViews();
        }
    }

    /// <summary>커서 본체 없이 효과 단계를 부르면 실제 커서 본체를 먼저 요구한다.</summary>
    [Fact]
    public void PrepareUiCursorEffectsRequireActualCursorRuntime()
    {
        using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]));
        using var scene = new PrepareUiCursorScene(withCursor: false);
        var session = scene.Session;
        var error = Assert.Throws<InvalidOperationException>(() =>
            session.WithEditorInstallUi(session.LocalState, new InputQueue(), PrepareUiTailStub(scene), PrepareUiDevicesStub(scene), () =>
            {
                Assert.True(session.EditorUiInstalling);
                game.PrepareNativeEditorCursorEffects(session);
            }));
        Assert.Equal("커서 효과의 실제 커서 본체 미설치", error.Message);
    }

    /// <summary>세 단계가 원문 prepareUi 순서(효과·크기·팔레트)로 명시 실패 없이 돈다.</summary>
    [Fact]
    public void PrepareUiCursorSizePaletteRunInOriginalOrder()
    {
        using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]));
        game.BindNativeMapView(() => new ScreenRect(0, 0, 4, 2));
        using var scene = new PrepareUiCursorScene(withCursor: true);
        var session = scene.Session;
        session.WithEditorInstallUi(session.LocalState, new InputQueue(), PrepareUiTailStub(scene), PrepareUiDevicesStub(scene), () =>
        {
            Assert.True(session.EditorUiInstalling);
            game.PrepareNativeEditorCursorEffects(session);
            scene.Trace.Add("effects");
            game.PrepareNativeEditorWorldSize(session);
            scene.Trace.Add("size");
            game.PrepareNativeEditorWorldPalette(session);
            scene.Trace.Add("palette");
        });
        Assert.Equal(new[] { "devastation", "carrier", "prayer", "builder", "placement", "cursor" }, scene.Trace.Take(6));
        Assert.Equal(new[] { "effects", "size", "palette" }, scene.Trace.Skip(6).Take(3));
        Assert.Contains("hud", scene.Trace);
    }

    /// <summary>지정된 prepareUi 세 단계 하나를 실제 Game에서 실행한다.</summary>
    private static void RunPrepareUiStage(ClientHostGame game, HostSession session, string stage)
    {
        if (stage == "effects") game.PrepareNativeEditorCursorEffects(session);
        else if (stage == "size") game.PrepareNativeEditorWorldSize(session);
        else game.PrepareNativeEditorWorldPalette(session);
    }

    /// <summary>여섯 준비 경계의 순서를 기록한다.</summary>
    private static HostEditorUiPreparationHooks PrepareUiDevicesStub(PrepareUiCursorScene scene)
    {
        // UI 준비가 끝나기 전 상태인지 확인하고 단계 이름을 기록한다.
        void Step(string name)
        {
            Assert.False(scene.Session.EditorUiInstalling);
            Assert.False(scene.Session.EditorUiPrepared);
            scene.Trace.Add(name);
        }

        return new()
        {
            Devastation = () => Step("devastation"), CarrierDrop = () => Step("carrier"), PriestPrayer = () => Step("prayer"),
            Builder = () => Step("builder"), Placement = () => Step("placement"), Cursor = () => Step("cursor"),
        };
    }

    /// <summary>실제 공통 tail 본체가 선택하는 외부 UI/시계/음악/palette/섬 경계를 기록한다.</summary>
    private static ExistingEditorAfterCheckpointEffects PrepareUiTailStub(PrepareUiCursorScene scene) => new()
    {
        Hud = _ => { Assert.True(scene.Session.EditorUiInstalling); scene.Trace.Add("hud"); },
        WallSeconds = () => { scene.Trace.Add("clock"); return 1000; },
        RequestMusic = name => scene.Trace.Add(name),
        FortPalette = () => scene.Trace.Add("palette"),
        IslandCount = () => 1,
        BattleOver = () => scene.Trace.Add("battleOver"),
    };
}
