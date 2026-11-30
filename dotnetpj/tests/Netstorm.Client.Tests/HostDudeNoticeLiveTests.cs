using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Native 장기 Dude task/부모/정기와 현재 finder·연소·지면 효과를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 보호 자산·Host·현재 전역과 실제 Runtime의 창 없는 결합 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 실제 자산 정체성으로 현재 반응/World 정기와 큰 이동 대여를 연결한다.</summary>
    private static void PrepareDudeNotice(BombStrikeContext scene)
    {
        scene.Surface.BindNativeDudeDevices(); var source = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()); scene.Session.BuildDudeNoticeWorldDevices(source.Definitions);
    }
    /// <summary>실제 지형 도장과 같은 공장/소유자/Pop으로 걷는 Dude를 만든다.</summary>
    private static int PlaceNoticeDude(BombStrikeContext scene)
    {
        TerrainStampHooks stamp = scene.Session.BuildTerrainStampHooks(scene.Types); int ground = stamp.Create!(97, 1); stamp.Pop!(ground, 50, 60, 0x02000061); return scene.Session.WorldDudeSpawn.Spawn(50, 60, 1);
    }
    /// <summary>준비와 장기 조회는 Player/난수/풀/Kernel·현재 두 역할을 초기화하지 않는다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeDudeNoticeKeepsCurrentOwnersAndLongBodies()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; RawSurfaceStorage storage = scene.Surface.Storage; Assert.Throws<InvalidOperationException>(() => session.WorldDudeNotice);
        storage.GameAux().DudeProviderIndexBox.Value = 123; storage.GameAux().DudePathTypeBox.Value = 91; uint free = session.Pool.FreeCount, random = session.Game.State(); byte[] players = session.PlayerRecords.ToArray(); int kernel = session.Kernel.Size(); PrepareDudeNotice(scene);
        Assert.Same(storage.DudeTask(), session.WorldDudeTask); Assert.Same(storage.DudeBehavior(), session.WorldDudeBehavior); Assert.Same(storage.DudeRegular(), session.WorldDudeRegular); Assert.Same(session.Pool, session.WorldDudeNotice.Pool); Assert.Same(session.Pool, session.WorldDudeBehavior.Pool); Assert.Same(session.SidLists.Dudes, session.WorldDudeBehavior.Population);
        Assert.Equal(123u, storage.GameAux().DudeProviderIndexBox.Value); Assert.Equal(91u, storage.GameAux().DudePathTypeBox.Value); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(players, session.PlayerRecords); Assert.Equal(kernel, session.Kernel.Size());
        Assert.Equal((float)Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(storage.Source()).Definitions[0].Number("speed")!.Value, session.WorldDudeSpeeds[70].Speed);
        Assert.Throws<InvalidOperationException>(() => PrepareDudeNotice(scene)); session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldDudeNotice); Assert.Throws<ObjectDisposedException>(() => session.WorldDudeBehavior); Assert.Throws<ObjectDisposedException>(() => session.WorldDudeRegular); Assert.Throws<ObjectDisposedException>(() => session.EmitGroundGunImpact(50, 60));
    }
    /// <summary>현재 전체 poll 사건과 미지 사건은 잘못된 TYPE/프레임 앞에서 원문 값으로 끝난다.</summary>
    [Fact]
    public void NativeDudeRegularReadsCurrentPollBeforeParentFields()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true); int parent = session.BuildPlayerWorldHooks().Create!(70, 2); Span<byte> raw = session.Pool.AllocatedBytes(parent); raw[10] = 255; BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], uint.MaxValue); surface.Storage.GameAux().DamageRegularEventBox.Value = 0x1001a2b;
        float value = BitConverter.UInt32BitsToSingle(0x7fc12345); Assert.Equal(0, surface.Storage.HandleDefaultRegular(parent, 0x1001a2b, uint.MaxValue, value)); Assert.Equal(0x7fc12345u, BitConverter.SingleToUInt32Bits(surface.Storage.HandleDefaultRegular(parent, 17, uint.MaxValue, value))); session.ReleasePlayerRecordViews();
    }
    /// <summary>장기 공급원 순환은 본문 생성 뒤 변경한 같은 signed DWORD를 읽고 실제 task에 기록한다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeDudeRegularSharesCurrentProviderIndexAndHostTask()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; ClientSurfaceGlobals surface = scene.Surface; int parent = session.WorldDudeSpawn.Spawn(50, 60, 1); RawDudeRegular body = session.WorldDudeRegular; RawPostPopList providers = session.SidLists.Providers; providers.Count = 2; providers.Storage[0] = 0; providers.Storage[1] = 0; surface.Storage.GameAux().DudeProviderIndexBox.Value = 1; var random = new GameRandom(session.Game.State()); random.Next(1);
        Assert.Equal(.1f, body.Wander((ushort)parent, 0, false)); Assert.Equal(0u, surface.Storage.GameAux().DudeProviderIndexBox.Value); Assert.Equal(random.State(), session.Game.State()); Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 0x5103)); Assert.Same(surface.Storage.DudeTask(), session.WorldDudeTask);
        surface.Storage.GameAux().DudeProviderIndexBox.Value = 0; Assert.Equal(.1f, body.Wander((ushort)parent, 0, false)); Assert.Equal(1u, surface.Storage.GameAux().DudeProviderIndexBox.Value); session.ReleasePlayerRecordViews();
    }
    /// <summary>현재 finder는 같은 Regular를 notice로 재예약하고 실제 Burning14를 한 번 만든다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeDudeNoticeFindsCurrentDudeAndCreatesActualBurningOnce()
    {
        using var scene = new BombStrikeContext(); PrepareDudeNotice(scene); HostSession session = scene.Session; int parent = PlaceNoticeDude(scene); session.PlayerProcessClock.Now = 123.25; session.WorldDudeTask.Set(parent, 0x5102, 2); RegularProcess regular = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(parent, 0x5102));
        session.WorldDudeNotice.Around(50, 60); Assert.Equal(0x5107, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(parent)[12..])); Assert.Same(regular, session.PlayerProcesses.FindEvent(parent, 0x5107)); Assert.Equal(123.25, regular.Time()); Assert.Equal(0u, regular.Count()); Assert.Equal(1, session.WorldBurning.Size);
        int burning = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException("검사 반응 조회에서 삭제")).Find(parent, 14); Assert.NotEqual(0, burning); uint free = session.Pool.FreeCount, random = session.Game.State(); session.WorldDudeNotice.Around(50, 60); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(1, session.WorldBurning.Size);
    }
    /// <summary>억제 중에도 실제 주변 반응 뒤 난수100을 소비하고 비억제 때 실제 anim/D정기를 만든다.</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    [SupportedOSPlatform("windows")]
    public void NativeDudeGroundImpactUsesCurrentNoticeAndActualAnimation(bool suppressed)
    {
        using var scene = new BombStrikeContext(); PrepareDudeNotice(scene); HostSession session = scene.Session; int parent = PlaceNoticeDude(scene); session.WorldDudeNotice.Around(50, 60); uint randomBefore = session.Game.State(); var random = new GameRandom(randomBefore); random.Next(100); uint free = session.Pool.FreeCount; int kernel = session.Kernel.Size(); session.WorldGunImpactState.Suppressed = suppressed ? 1u : 0;
        session.EmitGroundGunImpact(50, 60); Assert.Equal(random.State(), session.Game.State()); Assert.Equal(0x5107, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(parent)[12..])); Assert.Equal(1, session.WorldBurning.Size); Assert.Equal(kernel + (suppressed ? 0 : 1), session.Kernel.Size()); Assert.Equal(suppressed ? free : free - 2, session.Pool.FreeCount);
    }
    /// <summary>실제 현재 지도 전환은 FALL task/이동 종류를 Runtime에서 읽고 같은 Host 정기에 도달한다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeDudeBehaviorUsesActualTaskMovementAndWorldRegular()
    {
        using var scene = new BombStrikeContext(); PrepareDudeNotice(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = session.WorldDudeSpawn.Spawn(50, 60, 1); Assert.True(session.WorldDudeBehavior.CheckSpace(parent)); RegularProcess regular = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(parent, 0x5105)); Assert.Equal(0x5105, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(parent)[12..]));
        float before = BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(parent)[18..]); regular.RunFrame(); Assert.Equal(before + .0625f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(parent)[18..])); Assert.Same(regular, session.PlayerProcesses.FindEvent(parent, 0x5105)); Assert.Equal(.05f, regular.Payload());
    }
}
