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

    /// <summary>실제 Motion 정지·집기 갈고리가 같은 크랩 본체로 내용물을 포획하고 미리보기·음향을 실행한다.</summary>
    /// <remarks>2026-12-18 2.261에서 RawCarrierSteal.Halt/Try의 제품 결선 검증용으로 추가했다.</remarks>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierStealHaltAndTryUseActualSessionDevices()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        _ = PreparePickupDependencies(scene);
        int sounds = 0;
        session.BuildCarrierStealReceiveWorldDevices(() => { sounds++; _ = scene.Audio.PlayAmbient("crabSteal.wav", 0, 0, 0, 1, 0); });
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        session.Gameplay.Authority.Boss = true;
        session.Gameplay.Player.BattleOwner = 1;
        session.Alliances[1 * 9 + 2] = 0; session.Alliances[2 * 9 + 1] = 0;
        uint crabType = session.GameAux.RainWalkerTypeBox.Value;
        uint donorType = Enumerable.Range(70, scene.Types.Count - 70).Select(index => (uint)index)
            .First(kind => kind != crabType && kind != session.GameAux.EmptyCarrierTypeBox.Value && (scene.Types[(int)kind].Flags2 & 0x210000u) == 0x210000u);
        uint contentType = Enumerable.Range(70, scene.Types.Count - 70).Select(index => (uint)index)
            .First(kind => kind != session.GameAux.PriestTypeBox.Value && (scene.Types[(int)kind].Flags2 & 0x8000u) == 0);
        // 현재 Carrier 검사가 지면 부재 낙하로 가지 않도록 실제 지면 한 칸을 만든다.
        TerrainStampHooks stamp = session.BuildTerrainStampHooks(scene.Types);
        int ground = stamp.Create!(97, 1); stamp.Pop!(ground, 50, 60, 0x02000061);
        int parent = session.BuildPlayerWorldHooks().Create!(crabType, 0);
        session.PriestWorld.SetOwner(parent, 1);
        int donor = session.BuildPlayerWorldHooks().Create!(donorType, 0);
        session.PriestWorld.SetOwner(donor, 2);
        session.SetWorldLoadingDepth(1);
        session.PopWorldObject(parent, 50, 60, 9);
        session.PopWorldObject(donor, 50, 60, 9);
        int form = session.WorldContentCreate.Create(donor, contentType, 0, 0x20, 0, 1);
        session.SetWorldLoadingDepth(0);
        Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 0x492));
        // 첫 세 번은 공유 카운터의 공통 정지, 네 번째는 실제 포획이다.
        Assert.Equal(10u, session.HaltWorldCarrierSteal(parent));
        Assert.Equal(10u, session.HaltWorldCarrierSteal(parent));
        Assert.Equal(10u, session.HaltWorldCarrierSteal(parent));
        Assert.Equal(12u, session.HaltWorldCarrierSteal(parent));
        Assert.Equal(form, session.PriestWorld.Carrier.FindContained(parent, 0x20, contentType, 0));
        Assert.Equal(0, session.PriestWorld.Carrier.FindContained(donor, 0x20, contentType, 0));
        Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 0x491));
        Assert.Equal(1, sounds);
        // Motion의 사제 공통 Halt가 쓰는 Try 진입도 같은 실제 본체를 가리킨다.
        Assert.Equal(10u, session.TryWorldCarrierSteal(parent));
        Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
}
