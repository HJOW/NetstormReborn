using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 장기 표에 Session의 원본 등록 순서와 부분 실패·반납을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Session 고정 수신 묶음의 순서와 수명을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 게임과 Native 전송을 가진 표면을 준비한다.</summary>
    private static ClientSurfaceGlobals NativeSessionSurface()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        return new(game, new(local), new Kernel(), () => 0, installDevices: surface =>
            surface.Storage.BindTransmissionDevices(new() { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } }));
    }

    /// <summary>실제 전송용 분배기와 세 묶음의 장기 고정 수신을 준비한다.</summary>
    private static RawPacketDispatch NativeSessionDispatch(ClientSurfaceGlobals surface)
    {
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        NativeCarrierPacketReceivers.Install(dispatch, surface.Gameplay, surface.Storage);
        NativeGameplayPacketReceivers.Install(dispatch, surface.Gameplay, surface.Storage);
        NativeConstructionPacketReceivers.Install(dispatch, surface.Gameplay, surface.Storage);
        ClientMissionPacketDefaults.InstallSettings(dispatch, surface.Gameplay); return dispatch;
    }

    /// <summary>다른 일반 수신이 하나라도 있으면 앞선 정상 행을 바꾸기 전에 충돌을 거부한다.</summary>
    [Theory]
    [InlineData(0x77u)] [InlineData(0x58u)] [InlineData(0x41u)] [InlineData(0x52u)] [InlineData(0x64u)]
    public void EditorRegistrationRejectsOtherReceiverBeforeWriting(uint type)
    {
        var surface = NativeSessionSurface(); RawPacketDispatch dispatch = NativeSessionDispatch(surface);
        var baseline = dispatch.SnapshotReceiver(0x32); Action<uint, PacketConnection, ReadOnlyMemory<byte>> other = (_, _, _) => { };
        dispatch.Register(type, other);
        Assert.Throws<InvalidOperationException>(() => NativeSessionPacketReceivers.ValidateEditorRegistrationOwners(dispatch));
        Assert.Same(other, dispatch.Registration(type).Receive); Assert.Same(baseline, dispatch.SnapshotReceiver(0x32));
        Assert.False(dispatch.Registration(type).Leased);
    }

    /// <summary>세 장기 수신은 잘못된 고정 주소를 거부하며 빈 행과 검토된 고정 행은 허용한다.</summary>
    [Theory]
    [InlineData(0x41u, 0x0042dc90u)] [InlineData(0x52u, 0x004a71a0u)] [InlineData(0x64u, 0x004b6180u)]
    public void EditorRegistrationChecksLongLivedReceiverIdentity(uint type, uint expected)
    {
        var surface = NativeSessionSurface(); RawPacketDispatch dispatch = NativeSessionDispatch(surface);
        NativeSessionPacketReceivers.ValidateEditorRegistrationOwners(dispatch);
        dispatch.RegisterCanonicalDirect(type, expected + 1, (_, _, _) => { });
        var wrong = dispatch.SnapshotReceiver(type);
        Assert.Throws<InvalidOperationException>(() => NativeSessionPacketReceivers.ValidateEditorRegistrationOwners(dispatch));
        Assert.Same(wrong, dispatch.SnapshotReceiver(type));
        dispatch.RegisterCanonicalDirect(type, expected, (_, _, _) => { });
        NativeSessionPacketReceivers.ValidateEditorRegistrationOwners(dispatch);
    }

    /// <summary>고정 수신이라도 다른 세션이 대여 중이면 편집기에서 덮지 않는다.</summary>
    [Fact]
    public void EditorRegistrationRejectsLeasedCanonicalReceiver()
    {
        var surface = NativeSessionSurface(); RawPacketDispatch dispatch = NativeSessionDispatch(surface);
        var receiver = dispatch.SnapshotReceiver(0x77); Assert.NotNull(receiver);
        using var lease = dispatch.Registrations.BindSession(surface.Gameplay);
        dispatch.RegisterCanonical(0x77, receiver);
        Assert.Throws<InvalidOperationException>(() => NativeSessionPacketReceivers.ValidateEditorRegistrationOwners(dispatch));
        Assert.True(dispatch.Registration(0x77).Leased); Assert.Same(receiver, dispatch.SnapshotReceiver(0x77));
    }

    /// <summary>실제 건설 상태 본체와 50행을 대여하고 반납 후 이전 고정 수신을 복구한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeSessionBindsFiftyRowsAndRestoresBaselines()
    {
        if (!OperatingSystem.IsWindows()) return;
        var surface = NativeSessionSurface(); using var scene = new BurningContext(sharedSurface: surface);
        HostSession session = scene.Session; RawPacketDispatch dispatch = NativeSessionDispatch(surface);
        var baseline = dispatch.SnapshotReceiver(0x32); using var lease = dispatch.Registrations.BindSession(session);
        NativeSessionPacketReceivers.Bind(dispatch, session.Gameplay, surface.Storage, session);
        // 전체 원본 메시지와 무관한 행을 구별해 대여 개수와 반납을 검사한다.
        uint[] rows = [0x77,0x79,0x6f,0x31,0x32,0x33,0x34,0x35,0x30,0x6a,0x2c,0x3a,0x39,0x86,0x3b,0x3c,0x38,0x73,0x74,0x53,0x62,0x4a,0x4b,0x2d,0x2e,0x65,0x7e,0x7a,0x70,0x5b,0x40,0x4f,0x50,0x60,0x61,0x5c,0x5f,0x7d,0x6b,0x6d,0x75,0x76,0x3e,0x3f,0x37,0x54,0x51,0x2f,0x6c,0x58];
        Assert.Equal(50, rows.Distinct().Count());
        // 등록 대상 메시지 50개가 모두 대여 상태인지 확인한다.
        foreach (uint type in rows) Assert.True(dispatch.Registration(type).Leased);
        Assert.Same(baseline, dispatch.SnapshotReceiver(0x32)); Assert.False(dispatch.Registration(0x41).Leased); lease.Detach();
        // 반납 후 각 행이 더 이상 Session 대여를 표시하지 않는지 확인한다.
        foreach (uint type in rows) Assert.False(dispatch.Registration(type).Leased);
        Assert.Same(baseline, dispatch.SnapshotReceiver(0x32)); Assert.Equal(0x00453d70u, dispatch.SnapshotReceiver(0x58)!.NativeEntry);
    }

    /// <summary>건설 상태 부재는 3e·3f 뒤에만 실패하고 앞선 대여는 반납할 때 복원한다.</summary>
    [Fact]
    public void MissingConstructionDataFailsAfterCommandPrefix()
    {
        var surface = NativeSessionSurface(); var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(), sharedGameplay: surface.Gameplay, pool: surface.Storage.Pool);
        try
        {
            RawPacketDispatch dispatch = NativeSessionDispatch(surface); var baseline = dispatch.SnapshotReceiver(0x32);
            using var lease = dispatch.Registrations.BindSession(session);
            Assert.Throws<InvalidOperationException>(() => NativeSessionPacketReceivers.Bind(dispatch, session.Gameplay, surface.Storage, session));
            Assert.True(dispatch.Registration(0x50).Leased); Assert.True(dispatch.Registration(0x3e).Leased); Assert.True(dispatch.Registration(0x3f).Leased);
            Assert.False(dispatch.Registration(0x37).Leased); Assert.False(dispatch.Registration(0x54).Leased); Assert.False(dispatch.Registration(0x58).Leased);
            lease.Detach(); Assert.False(dispatch.Registration(0x50).Leased); Assert.False(dispatch.Registration(0x3e).Leased);
            Assert.Same(baseline, dispatch.SnapshotReceiver(0x32));
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    /// <summary>운반 수신 불일치는 바로 앞 4f 이후에 실패하며 뒤 60과 건설은 등록하지 않는다.</summary>
    [Fact]
    public void CarrierMismatchStopsAtOriginalPosition()
    {
        var surface = NativeSessionSurface(); var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(), sharedGameplay: surface.Gameplay, pool: surface.Storage.Pool);
        try
        {
            RawPacketDispatch dispatch = NativeSessionDispatch(surface); dispatch.RequireLength(0x50, 8);
            using var lease = dispatch.Registrations.BindSession(session);
            Assert.Throws<InvalidOperationException>(() => NativeSessionPacketReceivers.Bind(dispatch, session.Gameplay, surface.Storage, session));
            Assert.True(dispatch.Registration(0x4f).Leased); Assert.False(dispatch.Registration(0x50).Leased);
            Assert.False(dispatch.Registration(0x60).Leased); Assert.False(dispatch.Registration(0x3e).Leased);
            lease.Detach(); Assert.Equal(8, dispatch.Registration(0x50).Length); Assert.False(dispatch.Registration(0x4f).Leased);
        }
        finally { session.ReleasePlayerProcesses(); }
    }

    /// <summary>장기 설정 F가 없는 독립 표에서는 원본처럼 NULL 관찰기와 현재 설정 수신을 등록한다.</summary>
    [Fact]
    public void SettingsFallbackWritesCurrentValuesAndRestoresPreviousRow()
    {
        var surface = NativeSessionSurface(); RawPacketDispatch dispatch = NativeSessionDispatch(surface);
        dispatch.Register(0x32, null); using var lease = dispatch.Registrations.BindSession(surface.Gameplay);
        ClientMissionPacketDefaults.BindSessionSettings(dispatch, surface.Gameplay);
        Assert.Null(dispatch.Registration(0x32).Observer); Assert.Null(dispatch.Registration(0x32).CanonicalReceive);
        byte[] packet = new byte[32]; System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), 123u);
        dispatch.Registration(0x32).Receive!(0, new PacketConnection(), packet);
        Assert.Equal(123u, surface.Gameplay.GameAux.MissionSettings[0]); lease.Detach(); Assert.Null(dispatch.Registration(0x32).Receive);
    }
}
