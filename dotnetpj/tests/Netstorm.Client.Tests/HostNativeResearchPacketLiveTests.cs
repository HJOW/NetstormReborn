using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 고정 58h가 현재 실제 연구 본체와 로컬 전송 수명을 공유하는지 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 생산 장면에서 Native 연구 수신과 예측 내용을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>예측 연구를 로컬 큐로 보내 고정 F가 같은 Session의 서버 연구로 확정하고 대여를 반납한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeResearchPacketUsesCurrentSessionAndActualLocalQueue()
    {
        if (!OperatingSystem.IsWindows()) return;
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new Kernel(), () => 0);
        using var scene = new BurningContext(sharedSurface: surface); HostSession session = scene.Session;
        using var runtime = HostMissionRuntime.Create(session, surface.Storage, scene);
        int parent = UpgradeFactory(scene); game.Authority.Boss = true;
        var table = new PacketRegistrationTable(OriginalEdition.Patch1078); var recorded = new List<byte[]>();
        using var wire = ProductionTransport(session, table, recorded); RawPacketDispatch dispatch = wire.Dispatch;
        NativeConstructionPacketReceivers.Install(dispatch, game, surface.Storage);
        session.BuildProductionWorldDevices(ProductionDevices((channel, packet) => Assert.True(wire.Send((int)channel, packet))));
        using PacketRegistrationLease lease = table.BindSession(session);
        NativeConstructionPacketReceivers.BindFactoryResearchReceiver(dispatch);
        var finder = new RawCarrierPreDestroy(session.Pool, new(), new()
        {
            ValidateDamageable = (_, _) => throw new InvalidOperationException("조회 검사에서 삭제 준비"),
            DamageablePre = (_, _) => throw new InvalidOperationException("조회 검사에서 파괴"),
            DependentFound = () => throw new InvalidOperationException("조회 검사에서 파괴 후처리"),
        });
        uint before = session.ProductionDirty;
        Assert.Equal(1u, session.WorldResearch.Input(parent, 0x03000080, (71u << 16) | (uint)parent));
        int predicted = finder.FindContained(parent, 16, 71, 0); Assert.InRange(predicted, 5, 14999);
        wire.Flush(); Assert.Equal(1, wire.Poll());
        int actual = finder.FindContained(parent, 16, 71, 0); Assert.True(actual >= 15000); Assert.NotEqual(predicted, actual);
        Assert.Equal(before + 3, session.ProductionDirty); Assert.True(session.WorldProduction.Contains(71));
        Assert.Single(recorded); Assert.Equal(0u, wire.Server.Depth); Assert.False(game.RuntimeCallActive(session));
        Assert.True(dispatch.Registration(0x58).Leased); lease.Detach();
        Assert.False(dispatch.Registration(0x58).Leased); Assert.Equal(0x00453d70u, dispatch.SnapshotReceiver(0x58)!.NativeEntry);
        session.ReleasePlayerProcesses(); Assert.Throws<InvalidOperationException>(() => session.WorldResearch);
    }
}
