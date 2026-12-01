using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 내용물 부모에서 고정 의식 선택 수신의 교체와 반납을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>동일 Session의 Native 의식 선택 수신 검증이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>고정 6b 수신이 기존 선택만 실제 삭제하고 새 선택을 같은 부모에 부착한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeRitualChoiceReplacesActualContainedForm()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); _ = PreparePickupDependencies(scene); HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = PlacePriest(session, scene.Types, 0, 9);
        session.SetWorldLoadingDepth(1); int old = session.WorldContentCreate.Create(parent, 71, 0, 4, 0, 1);
        int keep = session.WorldContentCreate.Create(parent, 72, 0, 16, 0, 1); session.SetWorldLoadingDepth(0);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, ProductionPacketHooks(session, []));
        NativeCarrierPacketReceivers.Install(dispatch, session.Gameplay, scene.Surface.Storage); using var lease = dispatch.Registrations.BindSession(session);
        NativeCarrierPacketReceivers.Bind(dispatch, 0x6b); byte[] packet = new byte[10]; packet[1] = 0x50;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(6), 73);
        dispatch.SnapshotReceiver(0x6b)!.Invoke(7, null, packet);
        int replacement = session.PriestWorld.Carrier.FindContained(parent, 4, 73, 0);
        Assert.NotEqual(0, replacement); Assert.NotEqual(old, replacement); Assert.NotEqual(0, session.Pool.Slot(old)[11] & 1);
        Assert.Equal(keep, session.PriestWorld.Carrier.FindContained(parent, 16, 72, 0)); Assert.False(session.Gameplay.RuntimeCallActive(session));
        lease.Detach(); runtime.Dispose(); Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x6b, 7, null, packet));
    }
}
