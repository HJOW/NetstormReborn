using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 고정 수신이 같은 실제 주문·붕괴 본체를 호출하는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Native 고정 F와 실제 효과 및 Runtime 수명 결합을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 장기 저장소와 같은 게임을 사용하는 Carrier 고정 수신 표를 만든다.</summary>
    private static RawPacketDispatch DevastationPacketDispatch(BombStrikeContext scene)
    {
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        NativeCarrierPacketReceivers.Install(dispatch, scene.Session.Gameplay, scene.Surface.Storage); return dispatch;
    }

    /// <summary>활성화가 현재 정기를 붙이고 고정 효과가 같은 주문 부모와 예약을 반납한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierFixedBombReceiversUseActualActivationAndEffect()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); RawPacketDispatch dispatch = DevastationPacketDispatch(scene);
        using var lease = dispatch.Registrations.BindSession(session); NativeCarrierPacketReceivers.Bind(dispatch, 0x5c); NativeCarrierPacketReceivers.Bind(dispatch, 0x5f);
        int parent = ActivationParent(scene, 0x5026a0); int caster = session.BuildPlayerWorldHooks().Create!(158, 2);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[12..], (ushort)caster); session.WorldGlobals.Editor = 1; session.ProcessTime.Value = 17.25;
        byte[] activation = ActivationPacket(parent); activation[1] = 0x75;
        dispatch.SnapshotReceiver(0x5c)!.Invoke(8, null, activation);
        RegularProcess process = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(parent, 0)); Assert.Equal(17.25, process.Time());
        byte[] effect = BombEffectPacket(parent); effect[1] = 0x76; dispatch.SnapshotReceiver(0x5f)!.Invoke(8, null, effect);
        Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(0, session.WorldBombEffectReservations); Assert.False(session.Gameplay.RuntimeCallActive(session));
        lease.Detach(); runtime.Dispose(); Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x5c, 8, null, activation));
    }

    /// <summary>고정 붕괴 효과와 요청이 같은 실제 음향·애니메이션·부모 삭제를 수행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierFixedMeltdownReceiversUseActualEffectsAndRequest()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(actualTransmission: true); var sounds = new List<string>(); PrepareMeltdown(scene, sounds);
        HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        RawPacketDispatch dispatch = DevastationPacketDispatch(scene); using var lease = dispatch.Registrations.BindSession(session);
        NativeCarrierPacketReceivers.Bind(dispatch, 0x75); NativeCarrierPacketReceivers.Bind(dispatch, 0x76);
        int parent = GeneralTarget(session, 180, 10000); LightningPosition(session, parent, 50, 60); session.WorldGlobals.Editor = 1;
        uint before = session.TotalMade.GlobalCounts[160]; byte[] effect = MeltdownEffect(parent, 1); effect[1] = 0x5c;
        dispatch.SnapshotReceiver(0x75)!.Invoke(8, null, effect); Assert.Equal(before + 3, session.TotalMade.GlobalCounts[160]); Assert.Single(sounds);
        byte[] request = MeltdownRequest(parent); request[1] = 0x5f; dispatch.SnapshotReceiver(0x76)!.Invoke(8, null, request);
        Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(2, sounds.Count); Assert.False(session.Gameplay.RuntimeCallActive(session));
        lease.Detach(); runtime.Dispose(); Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x76, 8, null, request));
    }
}
