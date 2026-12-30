using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 Native Session/World와 독립 외부 경계 입력에서 UI 준비의 순서·전체 State·부분 실패를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>기록용 장치 callback은 제품 게임 장치의 구현 완료 증거와 구별한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>UI 관문에 필요한 실제 Native 대여/World를 소유하고 파일/Deck 등 외부 경계는 명시 독립 입력으로 둔다.</summary>
    private sealed class EditorUiScene : IDisposable
    {
        /// <summary>검사 중인 같은 실제 Session이다.</summary>
        public HostSession Session { get; }
        /// <summary>현재 World의 실제 외곽 대여다.</summary>
        private readonly HostMissionRuntime _runtime;
        /// <summary>현재 UI가 입력을 예약할 독립 고리다.</summary>
        public InputQueue Input { get; } = new();
        /// <summary>외부 경계의 원문 호출 순서 기록이다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>실제 World 종료 뒤 checkpoint 정상 복귀를 준비하며 UI/최종 공개는 실행하지 않는다.</summary>
        public EditorUiScene(bool ordinary = false)
        {
            var (session, _, surface) = WorldDeletionRootScene(sharedNative: true); Session = session;
            _runtime = HostMissionRuntime.Create(session, surface.Storage, surface);
            EditorObjectModes(session); if (ordinary) { session.WorldGlobals.Editor = 0; session.WorldGlobals.MissionPost = false; }
            session.BindExistingEditorUiEntry(ordinary);
            byte[] state = new byte[28];
            Assert.True(session.InstallExistingEditorCheckpoint(new()
            {
                CurrentName = () => "same", PendingName = () => "same", Compare = string.CompareOrdinal, InMission = () => 0,
                File = () => Trace.Add("file"), World = () => EditorPlayersWorldInput(session), Owner = () => 1,
                Deck = _ => Trace.Add("deck"), Priests = () => Trace.Add("priests"), Camera = () => Trace.Add("camera"),
                Production = () => Trace.Add("production"), CoreWrite = _ => Trace.Add("core"), Snapshot = _ => Trace.Add("snapshot"),
                State = _ => state, Notify = _ => Trace.Add("notify"), StartupStateCheck = () => Trace.Add("startup"), Editor = () => 0,
            }));
            Trace.Clear(); session.LocalState.State.Current.Span.Fill(0x51); session.LocalState.State.Phase.Span.Fill(0x61);
            Word(session.LocalState.State.Current, 1); Word(session.LocalState.State.Immediate, 0); Word(session.LocalState.State.Next, 0);
        }
        /// <summary>현재 객체/Player 소비자를 먼저 끝내고 외곽 대여를 반납한다.</summary>
        public void Dispose() { Session.ReleasePlayerRecordViews(); _runtime.Dispose(); }
    }

    /// <summary>현재 첫 DWORD만 명시 검사 입력으로 바꾸며 뒤140BYTE는 보존한다.</summary>
    private static void Word(Memory<byte> bytes, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span, value);

    /// <summary>여섯 준비 경계의 순서를 기록하며 선택된 단계에서만 중단한다.</summary>
    private static HostEditorUiPreparationHooks UiDevices(EditorUiScene scene, string? stop = null)
    {
        // UI 설치 전 상태를 확인해 단계 이름을 기록하고, 지정 단계면 예외를 던진다.
        void Step(string name)
        {
            Assert.False(scene.Session.EditorUiInstalling); Assert.False(scene.Session.EditorUiPrepared);
            scene.Trace.Add(name); if (stop == name) throw new IOException(name);
        }
        return new()
        {
            Devastation = () => Step("devastation"), CarrierDrop = () => Step("carrier"), PriestPrayer = () => Step("prayer"),
            Builder = () => Step("builder"), Placement = () => Step("placement"), Cursor = () => Step("cursor"),
        };
    }

    /// <summary>실제 공통 tail 본체가 선택하는 외부 UI/시계/음악/palette/섬 경계를 기록한다.</summary>
    private static ExistingEditorAfterCheckpointEffects UiTail(EditorUiScene scene, bool failClock = false) => new()
    {
        Hud = _ => { Assert.True(scene.Session.EditorUiInstalling); scene.Trace.Add("hud"); },
        WallSeconds = () => { scene.Trace.Add("clock"); return failClock ? throw new IOException("clock") : 1000; },
        RequestMusic = name => scene.Trace.Add(name), FortPalette = () => scene.Trace.Add("palette"),
        IslandCount = () => 1, BattleOver = () => scene.Trace.Add("battleOver"),
    };

    /// <summary>다른 State·즉시 요청·허용되지 않은 상태는 준비/스냅샷 쓰기 전에 거부한다.</summary>
    [Theory]
    [InlineData(3u, 0u)] [InlineData(6u, 0u)] [InlineData(1u, 7u)]
    public void EditorUiRejectsInvalidEntryBeforeAnyPreparation(uint state, uint immediate)
    {
        using var scene = new EditorUiScene(); var session = scene.Session;
        Word(session.LocalState.State.Current, state); Word(session.LocalState.State.Immediate, immediate);
        Assert.Throws<InvalidOperationException>(() => session.WithEditorInstallUi(session.LocalState, scene.Input, UiTail(scene), UiDevices(scene), () => scene.Trace.Add("ui")));
        Assert.Empty(scene.Trace); Assert.Empty(session.EditorUiRequest.ToArray()); Assert.False(session.EditorUiPrepared);
    }

    /// <summary>동일 바이트의 다른 owner는 거부하며 이후 실제 Editor DWORD 변화로 일반6을 허용하지 않는다.</summary>
    [Fact]
    public void EditorUiUsesExactOwnerAndFactoryEntryMode()
    {
        using var scene = new EditorUiScene(); var session = scene.Session;
        var foreign = new ClientLocalStateGlobals(session.Gameplay, new()); session.LocalState.State.Current.CopyTo(foreign.State.Current);
        Assert.Throws<InvalidOperationException>(() => session.WithEditorInstallUi(foreign, scene.Input, UiTail(scene), UiDevices(scene), () => scene.Trace.Add("ui")));
        session.WorldGlobals.Editor = 0; Word(session.LocalState.State.Current, 6);
        Assert.Throws<InvalidOperationException>(() => session.WithEditorInstallUi(session.LocalState, scene.Input, UiTail(scene), UiDevices(scene), () => scene.Trace.Add("ui")));
        Assert.Empty(scene.Trace); Assert.False(session.UsesEditorUiState(session.LocalState));
    }

    /// <summary>준비 실패는 전체144BYTE 요청/phase와 앞선 단계만 남기고 UI/꼬리/재시도를 허용하지 않는다.</summary>
    [Theory]
    [InlineData("prayer", 3)] [InlineData("placement", 5)]
    public void EditorUiPreparationFailureKeepsStateAndEarlierSteps(string stop, int count)
    {
        using var scene = new EditorUiScene(); var session = scene.Session;
        byte[] request = session.LocalState.State.Current.ToArray(), phase = session.LocalState.State.Phase.ToArray();
        Assert.Equal(stop, Assert.Throws<IOException>(() => session.WithEditorInstallUi(session.LocalState, scene.Input, UiTail(scene), UiDevices(scene, stop), () => scene.Trace.Add("ui"))).Message);
        Assert.Equal(count, scene.Trace.Count); Assert.Equal(request, session.EditorUiRequest.ToArray()); Assert.Equal(phase, session.EditorUiPreviousPhase.ToArray());
        Assert.True(session.UsesEditorUiState(session.LocalState)); Assert.False(session.EditorUiPrepared); Assert.False(session.EditorUiInstalling); Assert.False(session.EditorUiTailReady);
        Assert.Throws<InvalidOperationException>(() => session.WithEditorInstallUi(session.LocalState, scene.Input, UiTail(scene), UiDevices(scene), () => scene.Trace.Add("ui")));
        Assert.Equal(count, scene.Trace.Count); Assert.False(session.NativeLoaded);
    }

    /// <summary>여섯 장치 뒤 UI 또는 tail의 실패는 prepared와 앞선 효과를 유지하고 scope/tail 완료만 닫는다.</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void EditorUiOrTailFailureDoesNotPublishCompletion(bool failClock)
    {
        using var scene = new EditorUiScene(); var session = scene.Session;
        Assert.Throws<IOException>(() => session.WithEditorInstallUi(session.LocalState, scene.Input, UiTail(scene, failClock), UiDevices(scene), () =>
        {
            Assert.True(session.EditorUiPrepared); Assert.True(session.EditorUiInstalling); scene.Trace.Add("ui");
            if (!failClock) throw new IOException("ui");
        }));
        Assert.True(session.EditorUiPrepared); Assert.False(session.EditorUiInstalling); Assert.False(session.EditorUiTailReady); Assert.False(session.NativeLoaded);
        Assert.Equal(failClock ? "clock" : "ui", scene.Trace[^1]);
    }

    /// <summary>독립 외부 경계가 정상 복귀하면 원문 tail만 완료하며 State 확정/NativeLoaded는 앞당기지 않는다.</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void EditorUiRunsPreparationAndActualTailBeforeAnyPublish(bool ordinary)
    {
        using var scene = new EditorUiScene(ordinary); var session = scene.Session;
        Word(session.LocalState.State.Current, ordinary ? 6u : 1u);
        session.WithEditorInstallUi(session.LocalState, scene.Input, UiTail(scene), UiDevices(scene), () => { Assert.True(session.EditorUiInstalling); scene.Trace.Add("ui"); });
        Assert.Equal(new[] { "devastation", "carrier", "prayer", "builder", "placement", "cursor", "ui", "hud", "clock", "ser22.mus", ordinary ? "battleOver" : "palette" }, scene.Trace);
        Assert.True(session.EditorUiPrepared); Assert.True(session.EditorUiTailReady); Assert.False(session.EditorUiInstalling); Assert.False(session.NativeLoaded);
        Assert.Equal(ordinary ? 0u : 4u, BinaryPrimitives.ReadUInt32LittleEndian(session.LocalState.State.Next.Span));
    }
}
