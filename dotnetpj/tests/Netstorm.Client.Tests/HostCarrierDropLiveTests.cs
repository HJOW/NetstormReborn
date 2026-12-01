using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Net;

// 같은 Native 내용물·실제 Source와 메뉴 부모의 Cast/Drop 요청을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 Session 조립과 현재 전역으로 요청을 보내는 경계다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>이미 실제 집기·공통 명령을 준비하고 UI만 명시한다.</summary>
    private static void PrepareCarrierDropRequest(BombStrikeContext scene, CarrierDropPresentation presentation)
    {
        var owner = PreparePickupDependencies(scene); scene.Session.BuildCarrierPickupWorldDevices(owner, new InputQueue()); scene.Session.BuildObjectCommandWorldDevices(); scene.Session.BuildCarrierDropWorldDevices(presentation);
    }
    /// <summary>조립은 기존 실제 상태를 보존하고 같은 현재 Player와 반납 경계를 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierDropPreparationAndCurrentMenu()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var selected = new List<uint>(); PrepareCarrierDropRequest(scene, new() { Select = (sid, _, _) => selected.Add(sid) });
        Assert.Throws<InvalidOperationException>(() => session.BuildCarrierDropWorldDevices(new())); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = PlacePriest(session, scene.Types, 0, 9);
        session.Gameplay.Player.BattleOwner = 1; session.Gameplay.WorldCells.Value = 192; Assert.Equal(1u, session.CommandWorldCarrierDrop(parent, 0x03000073, parent)); Assert.Equal(new[] { (uint)parent }, selected); Assert.Equal(1u, session.WorldCarrierDropState.LocalOwner); Assert.Equal(192, session.WorldCarrierDropState.MapLimit);
        session.Gameplay.Player.BattleOwner = 2; Assert.Equal(0u, session.CommandWorldCarrierDrop(parent, 0x03000073, parent)); Assert.Single(selected); Assert.Equal(2u, session.WorldCarrierDropState.LocalOwner);
        runtime.Dispose(); session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.CommandWorldCarrierDrop(parent, 0x03000073, parent));
    }
    /// <summary>실제 내용물 요청은 같은 9번 Source에 정확한 9바이트를 보낸다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierDropRequestUsesActualContentAndSource()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(actualTransmission: true); HostSession session = scene.Session; PrepareCarrierDropRequest(scene, new()); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int parent = PlacePriest(session, scene.Types, 0, 9); uint type = session.GameAux.NuggetType; Assert.Equal(0u, scene.Types[(int)type].Flags2 & 0x100); session.SetWorldLoadingDepth(1); int content = session.WorldContentCreate.Create(parent, type, 77, 0x20, 0, 0); session.SetWorldLoadingDepth(0);
        var sent = new List<byte[]>(); using var source = MeltdownSource(session, sent); sent.Clear(); session.RequestWorldCarrierDrop(parent, content); byte[] packet = Assert.Single(sent);
        Assert.Equal(9, packet.Length); Assert.Equal(1, packet[0]); Assert.Equal(0x50, packet[1]); Assert.Equal(9, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(2))); Assert.Equal(parent, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4))); Assert.Equal(content, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(6))); Assert.Equal(session.Pool.Slot(content)[22] == 0 ? 0 : 1, packet[8]); Assert.Equal(0, session.Pool.Slot(content)[11] & 3);
    }
    /// <summary>주문 요청은 현재 비용·실제 SP·공유 정기와 선택을 원문 순서로 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierDropSpellRequestUsesActualSpTimerAndPresentation()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(actualTransmission: true); HostSession session = scene.Session; var popups = new List<(int Cost, int X, int Y)>(); var selected = new List<uint>();
        PrepareCarrierDropRequest(scene, new() { Popup = (cost, x, y, _) => popups.Add((cost, x, y)), Select = (sid, _, _) => selected.Add(sid) });
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = PlacePriest(session, scene.Types, 0, 9);
        uint type = (uint)Enumerable.Range(70, scene.Types.Count - 70).First(i => (scene.Types[i].Flags2 & 0x100) != 0); scene.Types[(int)type].Cost = 100; int cost = session.Reward.TypeCostUnits(type);
        session.SetWorldLoadingDepth(1); int content = session.WorldContentCreate.Create(parent, type, 0, 1, 0, 0); session.SetWorldLoadingDepth(0); session.Gameplay.Player.BattleOwner = 1; session.Sp.Set(1, BitConverter.SingleToUInt32Bits(5000));
        var sent = new List<byte[]>(); using var source = MeltdownSource(session, sent); sent.Clear(); session.RequestWorldCarrierDrop(parent, content);
        Assert.Equal(5000f - cost, BitConverter.UInt32BitsToSingle(session.Sp.Get(1))); Assert.Equal(new[] { 0u }, selected); Assert.Equal(cost, Assert.Single(popups).Cost);
        RegularProcess timer = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(parent, 0x493)); Assert.Equal(.1f, timer.Payload()); Assert.Equal(0x50, Assert.Single(sent)[1]);
    }
    /// <summary>서버 주문 수신은 실제 좌표·공장·Pop과 활성화 정기를 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierDropSpellReceiveUsesActualCreationAndActivation()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var queued = new List<(uint Code, uint Type, uint Flags)>(); PrepareCarrierDropRequest(scene, new() { Queue = (code, type, flags) => queued.Add((code, type, flags)) });
        var owner = scene.Surface.Construction; _ = owner.PlacementPipeline(); var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions); session.BuildCarrierDropPointWorldDevices(owner); session.BuildBombActivationWorldDevices(); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int parent = PlacePriest(session, scene.Types, 0, 9); session.Gameplay.Player.BattleOwner = 1; session.Gameplay.Authority.Server = true; session.Sp.Set(1, BitConverter.SingleToUInt32Bits(5000));
        uint type = (uint)Enumerable.Range(70, scene.Types.Count - 70).First(i => (scene.Types[i].Flags2 & 0x100) != 0 && OriginalConstructors.Recipe(scene.Types[i].ConstructorAddress)?.Vtable == 0x502370);
        session.SetWorldLoadingDepth(1); int content = session.WorldContentCreate.Create(parent, type, 0, 1, 0, 0); session.SetWorldLoadingDepth(0);
        byte[] packet = [1, 0x50, 9, 0, 0, 0, 0, 0, 0]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), (ushort)content);
        session.ReceiveWorldCarrierDrop(1, packet); Assert.Equal((0x030000b2u, type, 0u), Assert.Single(queued));
        int born = Enumerable.Range(5, session.Pool.Capacity - 5).First(sid => session.Pool.Slot(sid)[10] == type && (session.Pool.Slot(sid)[11] & 7) == 0);
        Assert.Equal(parent, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(born)[12..])); Assert.Equal(1, session.Pool.Slot(born)[34]); Assert.NotNull(session.PlayerProcesses.FindEvent(born, 0)); Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 0x493));
    }
    /// <summary>일반 내용물의 직접 및 고정 패킷 수신이 실제 건설 요청·통지·내용물 삭제까지 진행한다.</summary>
    [Theory, InlineData(false), InlineData(true), SupportedOSPlatform("windows")]
    public void NativeCarrierDropOrdinaryReceiveUsesActualConstructionRequest(bool canonical)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var owner = PreparePickupDependencies(scene); var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildGunTargetWorldDevices(definitions); _ = owner.PlacementPipeline(); session.BuildCarrierDropPointWorldDevices(owner); session.BuildCarrierPickupWorldDevices(owner, new InputQueue()); session.BuildObjectCommandWorldDevices();
        var queued = new List<uint>(); session.BuildCarrierDropWorldDevices(new() { Queue = (_, type, _) => queued.Add(type), Escape = (_, _, _) => { } }); scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildConstructionFailureWorldDevices(owner); session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") });
        int refreshes = 0; session.BuildConstructionNoticeWorldDevices(owner, () => refreshes++); session.BuildConstructionConfirmWorldDevices(owner, new()); session.BuildConstructionRequestWorldDevices(owner);
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = PlacePriest(session, scene.Types, 0, 9); session.Gameplay.Player.BattleOwner = 1; session.Gameplay.Authority.Server = true; session.Gameplay.Authority.Boss = true; session.GameAux.MissionSettings[1] = 1; session.GameAux.ConstructionDisplaceGenusBox.Value = 0;
        uint type = session.GameAux.NuggetType; session.SetWorldLoadingDepth(1); int content = session.WorldContentCreate.Create(parent, type, 77, 0x20, 0, 0); session.SetWorldLoadingDepth(0); byte[] packet = [1, 0x50, 9, 0, 0, 0, 0, 0, 0]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), (ushort)content);
        if (canonical)
        {
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, ProductionPacketHooks(session, [])); NativeCarrierPacketReceivers.Install(dispatch, session.Gameplay, scene.Surface.Storage);
            Assert.NotNull(dispatch.SnapshotReceiver(0x50)); dispatch.InvokeDirect(0x50, 1, null, packet); Assert.False(session.Gameplay.RuntimeCallActive(session));
        }
        else session.ReceiveWorldCarrierDrop(1, packet);
        Assert.Equal(new[] { type }, queued); Assert.Equal(1, refreshes); Assert.NotEqual(0, session.Pool.Slot(content)[11] & 3);
        int sid = Assert.Single(Enumerable.Range(5, session.Pool.Capacity - 5), id => session.Pool.Slot(id)[10] == type && (session.Pool.Slot(id)[11] & 7) == 0); Assert.Equal(77, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(sid)[12..]));
    }
}
