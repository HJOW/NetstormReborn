using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Client 장기 주문 등록·World 분배와 현재 시전 정기의 전체 후단을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>선택된 실제 정기를 창 없이 실행하며 자동 State/전체 플레이와 구별한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 같은 Client 약한 후단과 World의 장기 주문 분배를 설치한다.</summary>
    private static void PrepareBombRegular(BombStrikeContext scene)
    {
        PrepareBombEffect(scene); scene.Surface.BindNativeBombDevices(); scene.Session.BuildBombRegularWorldDevices();
    }
    /// <summary>기존 지면 위 두 번째 실제 사제를 Pop해 시전 플레어의 살아 있는 QA로 만든다.</summary>
    private static void PopBombCaster(BombStrikeContext scene, int caster)
    {
        HostSession session = scene.Session; session.PriestWorld.SetOwner(caster, 1); session.SetWorldLoadingDepth(1); session.PopWorldObject(caster, 50, 60, 9); session.SetWorldLoadingDepth(0); RawHp(session, caster, 10000);
    }
    /// <summary>실제 부모를 Pop하고5c 활성화가 만든 동일61 정기를 반환한다.</summary>
    private static (int Target, int Caster, int Parent, RegularProcess Cast) BeginActualBombCast(BombStrikeContext scene, string name)
    {
        HostSession session = scene.Session; int target = StrikeActors(scene).Target, caster = session.BuildPlayerWorldHooks().Create!(158, 0); PopBombCaster(scene, caster); int parent = TargetBombParent(scene, name, caster); session.WorldGlobals.MissionPost = true; session.WorldGlobals.Editor = 1; session.Alliances[10] = 0;
        Assert.Equal((ushort)caster, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(parent)[12..])); session.PopWorldObject(parent, 50, 60, 0); Assert.Equal((ushort)caster, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(parent)[12..])); Assert.Equal(0, session.Pool.Slot(parent)[11] & 7); Assert.Null(session.PlayerProcesses.FindEvent(parent, 0)); session.ReceiveWorldBombActivation(ActivationPacket(parent));
        return (target, caster, parent, Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(parent, 0)));
    }
    /// <summary>다른 R6 정기는 건드리지 않고 같은 시계의 실제 시전 정기를 자기 삭제까지 진행한다.</summary>
    private static void RunActualBombCast(HostSession session, RegularProcess cast)
    {
        // 원문 자산 casttime을 줄이거나 count를 강제로 쓰지 않는다.
        for (int tick = 0; tick < 2000 && session.Kernel.Find(cast) != 0; tick++) { session.PlayerProcessClock.Now = cast.Time(); cast.RunFrame(); }
        Assert.Equal(0u, session.Kernel.Find(cast));
    }
    /// <summary>등록/준비는 현재 Player/난수/풀을 보존하고 같은 장기 본체/상태를 빌린다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombRegularPreparationPreservesCurrentClientAndWorld()
    {
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldBombRegular); uint random = session.Game.State(), free = session.Pool.FreeCount; byte[] players = session.PlayerRecords.ToArray(); int count = session.Kernel.Size();
        scene.Surface.BindNativeBombDevices(); scene.Surface.BindNativeBombDevices(); session.BuildBombRegularWorldDevices(); Assert.Same(scene.Surface.Storage.BombRegular(), session.WorldBombRegular); Assert.Same(scene.Surface.Storage.BombState(), session.WorldBombRegularState); Assert.Same(session.Pool, session.WorldBombRegular.Pool); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(players, session.PlayerRecords); Assert.Equal(count, session.Kernel.Size()); Assert.Equal(0, session.WorldBombSearchReservations); Assert.Throws<InvalidOperationException>(() => scene.Surface.Storage.BombSearchBuffer()); Assert.Throws<InvalidOperationException>(session.BuildBombRegularWorldDevices);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldBombRegular); scene.Surface.BindNativeBombDevices();
    }
    /// <summary>세 실제 폭발이 플레어→현재 검색→전체 수신/피해→자기 정기/부모 삭제와 예약 반납을 마친다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData("bombExplodeSmall")] [InlineData("bombExplodeMedium")] [InlineData("bombExplodeLarge")]
    public void NativeBombRegularCastsThroughActualWorldTargetsEffectAndDeletion(string name)
    {
        using var scene = new BombStrikeContext(); PrepareBombRegular(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var actors = BeginActualBombCast(scene, name); int flares = SummonLiveType(session, session.GameAux.BombFlareTypeBox.Value, true).Length; int form = actors.Cast.Form();
        session.PlayerProcessClock.Now = actors.Cast.Time(); actors.Cast.RunFrame(); Assert.Equal(flares + 6, SummonLiveType(session, session.GameAux.BombFlareTypeBox.Value, true).Length); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..])); RunActualBombCast(session, actors.Cast);
        Assert.Equal(9000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..])); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Caster)[26..])); Assert.NotEqual(0, session.Pool.Slot(actors.Parent)[11] & 3); Assert.Null(session.PlayerProcesses.FromForm(form)); Assert.Equal(0, session.WorldBombSearchReservations); Assert.Equal(0, session.WorldBombEffectReservations); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
    /// <summary>현재 boss0은 정기 애니메이션만 진행하고 같은 살아 있는 정기는 boss1 뒤 자연 시전을 마친다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombRegularReadsCurrentAuthorityBeforeTargetsAndReceive()
    {
        using var scene = new BombStrikeContext(); PrepareBombRegular(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var actors = BeginActualBombCast(scene, "bombExplodeSmall"); session.Gameplay.Authority.Boss = false; int kind = session.Pool.Slot(actors.Parent)[10], steps = scene.Surface.Storage.BombCastTimes()[kind] * 10 + 20;
        // 실제 시전 시간을 지나도 서버 권한이 없으면 대상 검색/피해를 실행하지 않는다.
        for (int tick = 0; tick < steps; tick++) { session.PlayerProcessClock.Now = actors.Cast.Time(); actors.Cast.RunFrame(); }
        Assert.NotEqual(0u, session.Kernel.Find(actors.Cast)); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..])); Assert.Equal(0, session.WorldBombSearchReservations); session.Gameplay.Authority.Boss = true; RunActualBombCast(session, actors.Cast); Assert.Equal(9000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..]));
    }
    /// <summary>실제 전체 Runtime 누락은 검색 전 거부하고400BYTE를 반납하며 실제 owner 공개 뒤 같은 경로가 복구된다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombRegularRequiresActualRuntimeAndReturnsSearchMemoryOnFailure()
    {
        using var scene = new BombStrikeContext(); PrepareBombRegular(scene); HostSession session = scene.Session; int qa = session.BuildPlayerWorldHooks().Create!(158, 2), parent = TargetBombParent(scene, "bombExplodeSmall", qa); scene.Surface.Storage.BombCastTimes()[session.Pool.Slot(parent)[10]] = 0;
        Assert.Throws<InvalidOperationException>(() => session.WorldBombRegular.Handle(parent, 99, 1, .1f)); Assert.Equal(0, session.WorldBombSearchReservations); Assert.Equal(0, session.WorldBombEffectReservations); Assert.False(session.Gameplay.Borrowed()); using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); session.WorldGlobals.Editor = 1; Assert.Equal(-1f, session.WorldBombRegular.Handle(parent, 99, 1, .1f)); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(0, session.WorldBombSearchReservations);
    }
    /// <summary>실제 peer observer의 예외는 현재 시전 접두를 보존/반납하고 다음 실제 송신/로컬 수신이 복구된다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombRegularUsesActualMutableSourceAndRecoversAfterObserverFailure()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); PrepareBombRegular(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var sent = new List<byte[]>(); using var source = MeltdownSource(session, sent); var actors = BeginActualBombCast(scene, "bombExplodeSmall"); bool fail = true; int observers = 0; var failure = new IOException("실제 장기 주문 송신 observer 중단"); session.PlayerRecords[2 * 180 + 0x50] |= 1;
        source.Dispatch.ObservePacket(0x5f, (packet, writing) => { Assert.Equal(210, packet.Length); Assert.Equal(1, scene.Surface.Storage.BombSearchReservations()); Assert.Equal(100, scene.Surface.Storage.BombSearchBuffer().Length); Assert.True(session.Gameplay.RuntimeCallActive(session)); observers++; if (fail) throw failure; NativeCarrierPacketReceivers.ObserveBombEffectPacket(packet, writing, null); });
        IOException? caught = null;
        // 자연 예약/count로 첫 실제 송신에 도달하고 원문 예외 접두만 관측한다.
        for (int tick = 0; tick < 2000 && caught is null; tick++) { session.PlayerProcessClock.Now = actors.Cast.Time(); try { actors.Cast.RunFrame(); } catch (IOException error) { caught = error; } }
        Assert.Same(failure, caught); Assert.Equal(0, session.WorldBombSearchReservations); Assert.Equal(0, session.WorldBombEffectReservations); Assert.NotEqual(0u, session.Kernel.Find(actors.Cast)); Assert.False(session.Gameplay.RuntimeCallActive(session)); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..])); fail = false; RunActualBombCast(session, actors.Cast);
        byte[] effect = Assert.Single(sent, packet => packet[1] == 0x5f); Assert.Equal(effect.Length, BinaryPrimitives.ReadUInt16LittleEndian(effect.AsSpan(2))); Assert.Equal(14, effect.Length); Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(effect.AsSpan(6))); ushort[] targets = [BinaryPrimitives.ReadUInt16LittleEndian(effect.AsSpan(10)), BinaryPrimitives.ReadUInt16LittleEndian(effect.AsSpan(12))]; Assert.Contains((ushort)actors.Target, targets); Assert.Contains((ushort)actors.Caster, targets); Assert.Equal(2, observers); Assert.Equal(9000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(actors.Target)[26..])); source.CloseOwnedConnections(); source.CloseListener();
    }
    /// <summary>16VT 밖 실제anim 정기는 기존 World 분배로 계속 진행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombRegularKeepsActualNonBombWorldRegularDispatch()
    {
        using var scene = new BombStrikeContext(); PrepareBombRegular(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); session.EmitGunImpact(50, 60, 1, .04f); int sid = Assert.Single(SummonLiveType(session, 160)); RegularProcess process = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(sid, 1)); session.PlayerProcessClock.Now = process.Time(); process.RunFrame(); Assert.Equal(1u, process.Count()); Assert.Equal(.04f, process.Payload()); Assert.Equal(0, session.WorldBombSearchReservations);
    }
}
