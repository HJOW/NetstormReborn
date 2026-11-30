using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 Source·입력 큐와 같은 내용물 생성/정렬/삭제를 통한 Native Pickup 경로를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 장기 부품/생산 부모와 운반체 집기 수신을 창 없이 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 기존 이동/보상/생산 부모만 준비하며 집기/전송을 실행하지 않는다.</summary>
    private static ClientConstructionGlobals PreparePickupDependencies(BombStrikeContext scene)
    {
        PrepareBombTargets(scene); _ = PrepareGemReward(scene); var owner = scene.Surface.Construction; owner.BindPlayerBounds(scene.Session.Gameplay);
        scene.Session.BuildProductionWorldDevices(ProductionDevices()); return owner;
    }
    /// <summary>원문9BYTE 집기 수신 입력을 부모/대상/현재 TYPE로 작성한다.</summary>
    private static byte[] PickupPacket(HostSession session, int parent, int target)
    {
        byte[] packet = [1, 0x4f, 9, 0, 0, 0, 0, 0, session.Pool.Slot(target)[10]]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), (ushort)target); return packet;
    }
    /// <summary>실제 현재 스톰 크리스탈 역할의 객체를 같은 공장/Pop으로 준비한다.</summary>
    private static int PickupCrystal(BombStrikeContext scene, ushort argument = 77)
    {
        uint type = scene.Session.GameAux.NuggetType; Assert.NotEqual(0u, scene.Types[(int)type].Flags2 & 0x20a000);
        int sid = scene.Session.BuildPlayerWorldHooks().Create!(type, 0); BinaryPrimitives.WriteUInt16LittleEndian(scene.Session.Pool.AllocatedBytes(sid)[12..], argument);
        var random = new GameRandom(scene.Session.Game.State()); float firstDelay = (float)(random.Next(65536) * (1.0 / 65536.0) * 0.3f), secondDelay = (float)(random.Next(65536) * (1.0 / 65536.0) * 0.5f);
        scene.Session.PopWorldObject(sid, 50, 60, 1); Assert.Equal(random.State(), scene.Session.Game.State());
        Assert.Equal(firstDelay, Assert.IsType<RegularProcess>(scene.Session.PlayerProcesses!.FindEvent(sid, 1)).Payload()); Assert.Equal(secondDelay, Assert.IsType<RegularProcess>(scene.Session.PlayerProcesses.FindEvent(sid, 3)).Payload()); return sid;
    }
    /// <summary>준비는 현재 풀/Player/난수/Kernel을 유지하고 같은 실제 owner/생산 부모만 허용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierPickupPreparationPreservesOwnersAndRejectsDuplicateOrForeignOwner()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldCarrierPickup); var owner = PreparePickupDependencies(scene); var input = new InputQueue();
        uint free = session.Pool.FreeCount, random = session.Game.State(); byte[] players = session.PlayerRecords.ToArray(); int count = session.Kernel.Size();
        Assert.Throws<ArgumentException>(() => session.BuildCarrierPickupWorldDevices(new(scene.Surface.Storage, session.Game, scene.Surface.WallSeconds), input));
        session.BuildCarrierPickupWorldDevices(owner, input); Assert.Same(session.Pool, session.WorldCarrierPickup.Pool); Assert.True(session.WorldCarrierPickupState.RefuseHeldPriest); Assert.True(input.Empty);
        Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(players, session.PlayerRecords); Assert.Equal(count, session.Kernel.Size()); Assert.Throws<InvalidOperationException>(() => session.BuildCarrierPickupWorldDevices(owner, input));
        RawCarrierPickup body = session.WorldCarrierPickup; session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldCarrierPickup); Assert.Throws<ObjectDisposedException>(() => body.Discard(0)); Assert.Throws<ObjectDisposedException>(() => session.ReceiveWorldCarrierPickup(0, 0, []));
    }
    /// <summary>수신이 같은 실제 큐/내용물 생성·정렬/원 객체 삭제까지 진행하고 QA를 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierPickupReceiveUsesActualQueueCreationAndWorldDeletion()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PreparePickupDependencies(scene); var input = new InputQueue(); session.BuildCarrierPickupWorldDevices(owner, input); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int parent = PlacePriest(session, scene.Types, 0, 9), target = PickupCrystal(scene); session.WorldGlobals.MissionPost = true; byte[] packet = PickupPacket(session, parent, target);
        session.ReceiveWorldCarrierPickup(uint.MaxValue, uint.MaxValue, packet); var queued = input.Pop(false); Assert.Equal(target, queued.X); Assert.Equal(parent, queued.Y); Assert.NotEqual(0u, queued.Code); Assert.True(input.Empty);
        int form = session.PriestWorld.Carrier.FindContained(parent, 0x20, session.GameAux.NuggetType, 0); Assert.NotEqual(0, form); ReadOnlySpan<byte> raw = session.Pool.Slot(form); Assert.Equal(6, raw[10]); Assert.Equal(77, BinaryPrimitives.ReadUInt16LittleEndian(raw[12..])); Assert.Equal(session.GameAux.NuggetType, (uint)BinaryPrimitives.ReadUInt16LittleEndian(raw[18..])); Assert.NotEqual(0, session.Pool.Slot(target)[11] & 1);
    }
    /// <summary>요청은 실제 서버 Source로만 보내며 등록한 canonical4f F가 현재 Runtime에서 실제 수신한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierPickupRequestUsesActualSourceAndCanonicalReceiver()
    {
        using var scene = new BombStrikeContext(actualTransmission: true); var session = scene.Session; var owner = PreparePickupDependencies(scene); var input = new InputQueue(); session.BuildCarrierPickupWorldDevices(owner, input); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        session.WorldGlobals.MissionPost = true; int parent = PlacePriest(session, scene.Types, 0, 9), target = PickupCrystal(scene); var sent = new List<byte[]>(); using var source = MeltdownSource(session, sent); sent.Clear();
        session.RequestWorldCarrierPickup(parent); byte[] packet = Assert.Single(sent); Assert.Equal(PickupPacket(session, parent, target), packet); Assert.True(input.Empty); Assert.Equal(0, session.Pool.Slot(target)[11] & 3);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, ProductionPacketHooks(session, [])); NativeCarrierPacketReceivers.Install(dispatch, session.Gameplay, scene.Surface.Storage);
        var receive = dispatch.SnapshotReceiver(0x4f); Assert.NotNull(receive); dispatch.InvokeDirect(0x4f, 2, null, packet); Assert.False(input.Empty); Assert.NotEqual(0, session.Pool.Slot(target)[11] & 1);
    }
    /// <summary>Native NB18만 켜고 실제 운반물mask20 보유 중 사제 수신을 큐/생성 전에 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierPickupRejectsHeldCargoPriestBeforeQueueAndCreation()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PreparePickupDependencies(scene); var input = new InputQueue(); session.BuildCarrierPickupWorldDevices(owner, input); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int parent = PlacePriest(session, scene.Types, 0, 9); session.SetWorldLoadingDepth(1); int cargo = session.WorldContentCreate.Create(parent, session.GameAux.NuggetType, 11, 0x20, 0, 0); session.SetWorldLoadingDepth(0);
        int target = session.BuildPlayerWorldHooks().Create!(158, 0); session.PriestWorld.SetOwner(target, 2); session.PopWorldObject(target, 50, 60, 9); session.WorldGlobals.MissionPost = true; uint free = session.Pool.FreeCount;
        session.ReceiveWorldCarrierPickup(0, 0, PickupPacket(session, parent, target)); Assert.True(input.Empty); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(0, session.Pool.Slot(target)[11] & 3); Assert.Equal(cargo, session.PriestWorld.Carrier.FindContained(parent, 0x20, session.GameAux.NuggetType, 0));
    }
    /// <summary>수신 시 현재 boss를 읽고 원문 권한 진단 전에 풀/큐를 변경하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierPickupReadsCurrentAuthorityAtReceive()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PreparePickupDependencies(scene); var input = new InputQueue(); session.BuildCarrierPickupWorldDevices(owner, input); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int parent = PlacePriest(session, scene.Types, 0, 9), target = PickupCrystal(scene); uint free = session.Pool.FreeCount; session.Gameplay.Authority.Boss = false;
        Assert.Throws<InvalidOperationException>(() => session.ReceiveWorldCarrierPickup(0, 0, PickupPacket(session, parent, target))); Assert.True(input.Empty); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(0, session.Pool.Slot(target)[11] & 3); session.Gameplay.Authority.Boss = true;
    }
}
