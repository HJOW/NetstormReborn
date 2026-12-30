// State 확정 뒤 50개 메시지를 실제 Session 수명 관문·패킷 대여 아래에서 등록하고 반납하는지 검증한다.
using System.Reflection;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostPriestWorldLiveTests 형식이 있다.
namespace Netstorm.Client.Tests;

// H-1f1b21b4 Session 50행 등록 자동 호출을 검사한다. 2026-12-02 H-1f1b21b4에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>4x2 화면으로 세션 패킷 시험용 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalSessionPacketGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        return new ClientHostGame(driver, HostOptions.Parse([]));
    }

    /// <summary>공개되지 않은 세션에는 패킷 표를 건드리기 전에 수명 관문에서 거부한다.</summary>
    [Fact]
    public void ProductSessionPacketsNeedPublishedCurrentSession()
    {
        using var game = MinimalSessionPacketGame();
        var foreign = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(2));
        try
        {
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
            var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, foreign.Gameplay.Authority, foreign.Gameplay.GameAux);
            Assert.Throws<ArgumentNullException>(() => { game.BindNativeSessionPackets(null!, dispatch, storage); });
            Assert.Throws<ArgumentNullException>(() => { game.BindNativeSessionPackets(foreign, null!, storage); });
            Assert.Throws<ArgumentNullException>(() => { game.BindNativeSessionPackets(foreign, dispatch, null!); });
            Assert.Throws<InvalidOperationException>(() => { game.BindNativeSessionPackets(foreign, dispatch, storage); });
            Assert.False(dispatch.Registration(0x77).Leased);
        }
        finally { foreign.ReleasePlayerRecordViews(); }
    }

    /// <summary>반납된 세션에는 대여를 만들지 않고 Player 뷰 반납을 먼저 거부한다.</summary>
    [Fact]
    public void ProductSessionPacketsRejectReleasedSessionBeforeLease()
    {
        using var game = MinimalSessionPacketGame();
        var gameplay = new ClientGameplayGlobals();
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, gameplay.Authority, gameplay.GameAux);
        var session = new HostSession(new Kernel(), new GameRandom(3), new CrtRandom(4), sharedGameplay: gameplay, pool: storage.Pool);
        using var runtime = HostMissionRuntime.Create(session, storage);
        session.ReleasePlayerRecordViews();
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        Assert.Throws<ObjectDisposedException>(() => { game.BindNativeSessionPackets(session, dispatch, storage); });
        Assert.False(dispatch.Registration(0x77).Leased);
    }

    /// <summary>후반 등록 실패는 이미 바뀐 수신을 복원하고 같은 표의 재대여를 허용한다.</summary>
    [Fact]
    public void ProductSessionPacketsRestorePartialRegistrationOnFailure()
    {
        if (!OperatingSystem.IsWindows()) return;
        var surface = NativeSessionSurface();
        using var scene = new BurningContext(sharedSurface: surface);
        HostSession session = scene.Session;
        RawPacketDispatch dispatch = NativeSessionDispatch(surface);
        using var game = MinimalSessionPacketGame();
        using var runtime = HostMissionRuntime.Create(session, surface.Storage);
        var before = dispatch.SnapshotReceiver(0x77);
        FieldInfo field = typeof(HostSession).GetField("_constructionData", BindingFlags.Instance | BindingFlags.NonPublic)!;
        object? data = field.GetValue(session); Assert.NotNull(data);
        try
        {
            field.SetValue(session, null);
            Assert.Throws<InvalidOperationException>(() => game.BindNativeSessionPackets(session, dispatch, surface.Storage));
            Assert.False(dispatch.Registration(0x77).Leased); Assert.Same(before, dispatch.SnapshotReceiver(0x77));
        }
        finally { field.SetValue(session, data); }
        using PacketRegistrationLease lease = game.BindNativeSessionPackets(session, dispatch, surface.Storage);
        Assert.True(dispatch.Registration(0x77).Leased);
    }

    /// <summary>탐침의 명시 Bind 없이 50행이 대여되고 반납 뒤 호출이 거부되는지 검증한다.</summary>
    [Fact]
    public void ProductSessionPacketsRegisterFiftyRowsAndRestoreOnRelease()
    {
        if (!OperatingSystem.IsWindows()) return;
        var surface = NativeSessionSurface();
        using var scene = new BurningContext(sharedSurface: surface);
        HostSession session = scene.Session;
        RawPacketDispatch dispatch = NativeSessionDispatch(surface);
        using var game = MinimalSessionPacketGame();
        var runtime = HostMissionRuntime.Create(session, surface.Storage);
        var baseline = dispatch.SnapshotReceiver(0x32);
        PacketRegistrationLease lease = game.BindNativeSessionPackets(session, dispatch, surface.Storage);
        try
        {
            uint[] rows = [0x77, 0x79, 0x6f, 0x31, 0x32, 0x33, 0x34, 0x35, 0x30, 0x6a, 0x2c, 0x3a, 0x39, 0x86, 0x3b, 0x3c, 0x38, 0x73, 0x74, 0x53, 0x62, 0x4a, 0x4b, 0x2d, 0x2e, 0x65, 0x7e, 0x7a, 0x70, 0x5b, 0x40, 0x4f, 0x50, 0x60, 0x61, 0x5c, 0x5f, 0x7d, 0x6b, 0x6d, 0x75, 0x76, 0x3e, 0x3f, 0x37, 0x54, 0x51, 0x2f, 0x6c, 0x58];
            Assert.Equal(50, rows.Distinct().Count());
            // 등록 대상 메시지 50개가 모두 대여 상태인지 확인한다.
            foreach (uint type in rows) Assert.True(dispatch.Registration(type).Leased);
            Assert.Same(baseline, dispatch.SnapshotReceiver(0x32)); Assert.False(dispatch.Registration(0x41).Leased);
            lease.Detach();
            // 대여를 반납한 뒤 모든 메시지 행이 풀렸는지 확인한다.
            foreach (uint type in rows) Assert.False(dispatch.Registration(type).Leased);
            Assert.Same(baseline, dispatch.SnapshotReceiver(0x32));
            Assert.Equal(0x00453d70u, dispatch.SnapshotReceiver(0x58)!.NativeEntry);
        }
        finally { lease.Detach(); runtime.Dispose(); }
        Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x77, 3, null, new byte[] { 1, 0x50, 6, 0, 2, 1 }));
    }
}
