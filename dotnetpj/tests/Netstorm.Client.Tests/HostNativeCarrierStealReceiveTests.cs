using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 같은 실제 Form 수명에서 크랩 고정 수신을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>크랩 내용물 이동 수신과 세션 수명을 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>기존 Form을 실제로 옮기고 새 부모의 미리보기 정기와 전역 음향을 실행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierStealMovesActualFormAndStartsPreview()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); _ = PreparePickupDependencies(scene); HostSession session = scene.Session;
        int sounds = 0; session.BuildCarrierStealReceiveWorldDevices(() => { sounds++; _ = scene.Audio.PlayAmbient("crabSteal.wav", 0, 0, 0, 1, 0); });
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int donor = PlacePriest(session, scene.Types, 0, 9);
        int recipient = session.BuildPlayerWorldHooks().Create!(158, 0); session.SetWorldLoadingDepth(1);
        int form = session.WorldContentCreate.Create(donor, 71, 0, 4, 0, 1); session.SetWorldLoadingDepth(0);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, ProductionPacketHooks(session, []));
        NativeCarrierPacketReceivers.Install(dispatch, session.Gameplay, scene.Surface.Storage); using var lease = dispatch.Registrations.BindSession(session);
        NativeCarrierPacketReceivers.Bind(dispatch, 0x60); byte[] packet = new byte[10]; packet[1] = 0x5c;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)recipient); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), (ushort)form);
        dispatch.SnapshotReceiver(0x60)!.Invoke(99, null, packet);
        Assert.Equal(0, session.PriestWorld.Carrier.FindContained(donor, 4, 71, 0)); Assert.Equal(form, session.PriestWorld.Carrier.FindContained(recipient, 4, 71, 0));
        Assert.NotNull(session.PlayerProcesses.FindEvent(recipient, 0x491)); Assert.Equal(1, sounds); Assert.False(session.Gameplay.RuntimeCallActive(session));
        lease.Detach(); runtime.Dispose(); Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x60, 99, null, packet));
    }
}
