using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 공통5f 수신을 현재 자원/TYPE와 실제 피해·삭제·예약 타이머에 결합해 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>창 없는 실제 Native 장치의 전체 효과 수신/해제 경계다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 같은 정의/음향과 실제 활성화 뒤 전체 효과 수신을 준비한다.</summary>
    private static void PrepareBombEffect(BombStrikeContext scene)
    {
        PrepareBombTargets(scene); scene.Session.BuildBombActivationWorldDevices(); scene.Audio.BindBombEffectWorld(scene.Session, Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions);
    }
    /// <summary>원문5f의 부모WORD·대상수DWORD와 대상WORD 순서를 작성한다.</summary>
    private static byte[] BombEffectPacket(int parent, params int[] targets)
    {
        byte[] packet = new byte[10 + targets.Length * 2]; packet[0] = 1; packet[1] = 0x5f; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), (ushort)packet.Length); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(6), targets.Length);
        // 수신자가 실제 읽을 낮은WORD만 같은 순서로 기록한다.
        for (int index = 0; index < targets.Length; index++) BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(10 + index * 2), (ushort)targets[index]); return packet;
    }

    /// <summary>효과 표는 활성화보다 먼저 실제 음향을 읽고 후단 설치에서 같은 표를 재사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombEffectTypesPrepareBeforeActivationAndReuseSounds()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        int lookups = 0;
        session.PrepareBombEffectTypes(definitions, _ => { lookups++; return 0x7abu; });
        Assert.True(lookups > 0); Assert.Throws<InvalidOperationException>(() => session.WorldBombEffect);
        PrepareBombTargets(scene); session.BuildBombActivationWorldDevices();
        session.BuildBombEffectWorldDevices(definitions, _ => throw new InvalidOperationException("준비한 음향 재조회"), (_, _, _, _, _, _) => { });
        int block = Enumerable.Range(0, definitions.Count).First(index => !string.IsNullOrEmpty(definitions[index].String("fireSound")));
        Assert.Equal(0x7abu, session.WorldBombEffectTypes[block + 70].Sound);
    }

    /// <summary>주문 정기가 이미 설치되면 다른 Devastation 준비보다 앞에서 중복을 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeDevastationPreflightRejectsExistingRegular()
    {
        using var scene = new BombStrikeContext();
        scene.Session.EnsureDevastationNotConnected(); PrepareBombRegular(scene);
        var error = Assert.Throws<InvalidOperationException>(scene.Session.EnsureDevastationNotConnected);
        Assert.Equal("Devastation Session 중복 설치", error.Message);
    }
    /// <summary>조립의 현재 값 보존과 같은 누적/현재 비용·시간/반납을 확인한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombEffectPreparationKeepsActualOwnersAndCurrentTypeFields()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldBombEffect); PrepareBombTargets(scene); session.BuildBombActivationWorldDevices();
        byte[] players = session.PlayerRecords.ToArray(); uint free = session.Pool.FreeCount, random = session.Game.State(); int count = session.Kernel.Size(); var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions; scene.Audio.BindBombEffectWorld(session, definitions);
        Assert.Same(session.Pool, session.WorldBombEffect.Pool); Assert.Same(session.GameAux.ResourcePoolBox, session.WorldBombEffectState.SharedSpentCounter); Assert.Equal(players, session.PlayerRecords); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(count, session.Kernel.Size()); Assert.Equal(0, session.WorldBombEffectReservations); Assert.Throws<InvalidOperationException>(() => scene.Audio.BindBombEffectWorld(session, definitions));
        scene.Types[117].Cost = 27.75f; scene.Surface.Storage.BombEffectTimes()[117] = -9; session.WorldBombTimerType.Value = 0x1000039; session.Gameplay.Authority.Boss = false; Assert.Equal(27.75f, session.WorldBombEffectTypes[117].ReadCost()); Assert.Equal(-9, session.WorldBombEffectTypes[117].ReadDelay()); Assert.Equal(0x1000039u, session.WorldBombEffectState.ReadProcessType()); Assert.Equal(0u, session.WorldBombEffectState.ReadBoss()); session.WorldBombTimerType.Value = 57;
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldBombEffect); Assert.Throws<ObjectDisposedException>(() => session.ReceiveWorldBombEffect([]));
    }
    /// <summary>실제 세 폭발 자산의 전체 수신은 피해/지면 뒤 부모를 삭제하고 같은 예약을 반납한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData("bombExplodeSmall")] [InlineData("bombExplodeMedium")] [InlineData("bombExplodeLarge")]
    public void NativeBombEffectReceivesActualBlastDamageAndParentDeletion(string name)
    {
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var (target, qa) = StrikeActors(scene); int parent = TargetBombParent(scene, name, qa); session.WorldGlobals.MissionPost = true; session.WorldGlobals.Editor = 1; session.Alliances[10] = 0;
        session.ReceiveWorldBombEffect(BombEffectPacket(parent, target)); Assert.Equal(9000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(0, session.WorldBombEffectReservations); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PreDepth); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PostDepth);
    }
    /// <summary>현재 시전 비용과 최초 로딩 삭제 비용을 구별해 같은 자원 DWORD에 누적하며, 보상의 지연 생성 순서와 signed 절삭·wrap 및493 종료를 확인한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false, 37.75f, 236u)] [InlineData(true, 37.75f, 236u)]
    [InlineData(false, -3.75f, 196u)] [InlineData(true, -3.75f, 196u)]
    public void NativeBombEffectStopsActualCastsAndAccumulatesSharedCurrentCost(bool prepareRewardFirst, float currentCost, uint expectedPool)
    {
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var (carrier, qa) = StrikeActors(scene); int parent = TargetBombParent(scene, "bombHeal", carrier), kind = session.Pool.Slot(parent)[10];
        var loadedTypes = scene.Surface.Storage.Source()!.LoadedTypes; Assert.NotNull(loadedTypes); Assert.Equal(200f, loadedTypes[kind].Cost);
        // CPP RawSurfaceReward/SquidReward처럼 삭제 비용은 최초 표의200이다. 보상을 미리 만들지 않아도 현재 TYPE 변경과 독립적이어야 한다.
        if (prepareRewardFirst) Assert.Equal(200, scene.Surface.Storage.Reward().TypeCostUnits((uint)kind));
        scene.Types[kind].Cost = currentCost; Assert.Equal(currentCost, session.WorldBombEffectTypes[kind].ReadCost()); session.GameAux.StoreResourcePoolBits(uint.MaxValue); session.WorldGlobals.Editor = 1;
        RegularProcess first = Assert.IsType<RegularProcess>(session.PlayerProcesses.AddRegular(carrier, 0x493, 1)), second = Assert.IsType<RegularProcess>(session.PlayerProcesses.AddRegular(carrier, 0x493, 1)), other = Assert.IsType<RegularProcess>(session.PlayerProcesses.AddRegular(carrier, 0x494, 1));
        // 0xffffffff에 현재 비용의 절삭37 또는-3을 더한 뒤 부모 삭제의200을 더하므로 최종 값은236 또는196이다.
        session.ReceiveWorldBombEffect(BombEffectPacket(parent)); Assert.Null(session.PlayerProcesses.FindEvent(carrier, 0x493)); Assert.Equal(0u, session.Kernel.Find(first)); Assert.Equal(0u, session.Kernel.Find(second)); Assert.NotEqual(0u, session.Kernel.Find(other)); Assert.Equal(expectedPool, session.GameAux.ResourcePoolBits()); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(0, session.WorldBombEffectReservations);
        Assert.Equal(200, scene.Surface.Storage.Reward().TypeCostUnits((uint)kind)); Assert.Equal(200f, loadedTypes[kind].Cost); Assert.Equal(currentCost, scene.Types[kind].Cost);
    }
    /// <summary>원본 빈c0 네 가상 표는 실제 소환 자격을 다시 호출하지 않고 수신/부모 삭제만 마친다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(0x5026a0u)] [InlineData(0x502778u)] [InlineData(0x502840u)] [InlineData(0x5025d8u)]
    public void NativeBombEffectPreservesOriginalEmptyEffectsWithoutResummoning(uint table)
    {
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); var (target, qa) = StrikeActors(scene); int parent = ActivationParent(scene, table); BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[12..], (ushort)qa); session.WorldGlobals.Editor = 1; uint rain = session.TotalMade.GlobalCounts[144], wind = session.TotalMade.GlobalCounts[138];
        session.ReceiveWorldBombEffect(BombEffectPacket(parent, target)); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(rain, session.TotalMade.GlobalCounts[144]); Assert.Equal(wind, session.TotalMade.GlobalCounts[138]); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(0, session.WorldBombEffectReservations);
    }
    /// <summary>실제 현재 거주 구역에 같은57 예약 객체를 부착하고 현재 효과 시간 뒤 상태/자신을 해제한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(0x502510u, 117, 0x10)] [InlineData(0x502ff8u, 118, 0x20)]
    public void NativeBombEffectAttachesActualStatusTimerToCurrentResidence(uint table, int kind, int mask)
    {
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); StampDudeMotionGround(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int residence = session.BuildPlayerWorldHooks().Create!(89, 1); session.SetFortObjectOwner(residence, 1); session.SetWorldLoadingDepth(1); session.PopWorldObject(residence, 55, 61, 9); session.SetWorldLoadingDepth(0); Assert.Contains((uint)residence, session.SidLists.Residences.Items().ToArray());
        int target = session.WorldDudeSpawn.Spawn(50, 60, 1), qa = session.BuildPlayerWorldHooks().Create!(158, 2), parent = ActivationParent(scene, table); BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[12..], (ushort)qa);
        session.ProcessTime.Value = 10; scene.Surface.Storage.BombEffectTimes()[kind] = 3; session.WorldGlobals.Editor = 1; session.Alliances[10] = 0; session.ReceiveWorldBombEffect(BombEffectPacket(parent, target));
        BombEffectTimerProcess timer = Assert.Single(Enumerable.Range(1, (int)session.Kernel.Capacity()).Select(id => session.Kernel.Get((uint)id)).OfType<BombEffectTimerProcess>()); Assert.Equal(residence, timer.Parent()); Assert.Equal(new uint[] { (uint)target }, timer.Fields.Members); Assert.Equal(13, timer.Fields.EndTime); Assert.Equal(mask, session.Pool.Slot(target)[40] & mask); Assert.Equal(0, session.WorldBombEffectReservations); int form = timer.Form(); Assert.Throws<InvalidOperationException>(() => timer.InitializeReserved(0, [], 0));
        // 거주 구역/다른 정기는 진행하지 않고 같은 실제 타이머 Frame의 만료만 확인한다.
        session.ProcessTime.Value = 14; timer.RunFrame(); Assert.Equal(0, session.Pool.Slot(target)[40] & mask); Assert.Null(session.PlayerProcesses.FromForm(form)); Assert.NotEqual(0, session.Pool.Slot(form)[11] & 3);
    }
    /// <summary>실제 다리 경계 예외 뒤 대상 예약은 반납하고 부모는 보존하며 다음 수신을 허용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombEffectFailureReleasesTargetMemoryAndKeepsActualPrefix()
    {
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int qa = session.BuildPlayerWorldHooks().Create!(158, 2), parent = TargetBombParent(scene, "bombExplodeSmall", qa), target = session.BuildPlayerWorldHooks().Create!(82, 2); LightningPosition(session, target, 70, 60); scene.Types[session.Pool.Slot(parent)[10]].Range = 0; BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(target)[36..], uint.MaxValue);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ReceiveWorldBombEffect(BombEffectPacket(parent, target))); Assert.Equal(0, session.WorldBombEffectReservations); Assert.Equal(0, session.Pool.Slot(parent)[11] & 3); session.Gameplay.Authority.Boss = false; session.WorldGlobals.Editor = 1; session.ReceiveWorldBombEffect(BombEffectPacket(parent, target)); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.Equal(0, session.WorldBombEffectReservations);
    }
    /// <summary>원문free/dead는 연결되지 않은VT에서도 부작용 없이 반환한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData((byte)1)] [InlineData((byte)2)]
    public void NativeBombEffectFreeDeadRequestDoesNotAllocateOrReadTargets(byte state)
    {
        using var scene = new BombStrikeContext(); PrepareBombEffect(scene); HostSession session = scene.Session; int parent = ActivationParent(scene, 0x502370); Span<byte> raw = session.Pool.AllocatedBytes(parent); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x12345678); raw[11] = state; uint random = session.Game.State(), free = session.Pool.FreeCount; int count = session.Kernel.Size();
        byte[] packet = [1, 0x5f, 6, 0, (byte)parent, (byte)(parent >> 8)]; session.ReceiveWorldBombEffect(packet); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(count, session.Kernel.Size()); Assert.Equal(0, session.WorldBombEffectReservations); raw[11] = 4; BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x502370);
    }
}
