using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 원문 ClientRegionOwnerTests의 장기 다리 사건과 실제 현재 Host/가상 삭제를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 Native 자산/공장·현재 권한/모드·공통 삭제와 정기 결합 검증이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 장기 본체 조회는 Player/풀/난수/Kernel을 초기화하지 않는다.</summary>
    [Fact]
    public void NativeBridgeEventsKeepOwnersAndCurrentUnknownEventBits()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true); var storage = surface.Storage; uint free = session.Pool.FreeCount, random = session.Game.State(); byte[] players = session.PlayerRecords.ToArray(); int kernel = session.Kernel.Size(); RawBridgeEvents body = session.WorldBridgeEvents;
        Assert.Same(body, storage.BridgeRegular()); Assert.Same(session.Pool, body.Pool); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(players, session.PlayerRecords); Assert.Equal(kernel, session.Kernel.Size());
        int parent = session.BuildPlayerWorldHooks().Create!(82, 2); Span<byte> raw = session.Pool.AllocatedBytes(parent); raw[10] = 255; raw[34] = 255; BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], uint.MaxValue); float value = BitConverter.UInt32BitsToSingle(0x7fc12345); Assert.Equal(0x7fc12345u, BitConverter.SingleToUInt32Bits(storage.HandleDefaultRegular(parent, 17, uint.MaxValue, value))); Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(parent)[36..])); session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldBridgeEvents);
    }
    /// <summary>현재 boss0과 디버그 유지가 TYPE/프레임/공간/삭제를 읽기 전에 끝난다.</summary>
    [Fact]
    public void NativeBridgeEventsReadCurrentAuthorityAndDebugBeforeObjectFields()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true); RawBridgeEvents body = session.WorldBridgeEvents; int parent = session.BuildPlayerWorldHooks().Create!(82, 2); session.Pool.AllocatedBytes(parent)[10] = 255; session.Gameplay.Authority.Boss = false; uint free = session.Pool.FreeCount;
        Assert.Equal(0, body.Handle(parent, RawBridgeEvents.DestroyEvent, 0, 1)); Assert.Equal(0, body.Handle(parent, RawBridgeEvents.FallEvent, 0, 1)); body.ConvertEnd(parent, 0, 0); Assert.Equal(free, session.Pool.FreeCount);
        session.Gameplay.Authority.Boss = true; surface.Storage.NativeDestroyMode = surface.Storage.NativeDestroyMode with { DebugKeep = true }; body.ConvertEnd(parent, 0, 0); Assert.Equal(free, session.Pool.FreeCount); surface.Storage.NativeDestroyMode = surface.Storage.NativeDestroyMode with { DebugKeep = false }; Assert.Throws<ArgumentOutOfRangeException>(() => body.ConvertEnd(parent, 0, 0)); session.ReleasePlayerRecordViews();
    }
    /// <summary>본문 생성 뒤 바뀐 현재 권한/editor를 읽고 실제 client 다리의 가상 삭제를 수행한다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeBridgeEventsDeleteThroughActualCurrentNativeMode()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; scene.Surface.BindNativeSurfaceLifetime(scene.Audio.PlayEffectAt); using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); using var pin = session.Gameplay.PinCurrentRuntime(session);
        int parent = session.BuildPlayerWorldHooks().Create!(82, 2); session.WorldGlobals.Editor = 1; session.Gameplay.Authority.Boss = false; RawBridgeEvents body = session.WorldBridgeEvents; uint free = session.Pool.FreeCount;
        Assert.Equal(0, body.Handle(parent, RawBridgeEvents.DestroyEvent, 99, .25f)); Assert.Equal(free, session.Pool.FreeCount); session.Gameplay.Authority.Boss = true; Assert.Equal(-1, body.Handle(parent, RawBridgeEvents.DestroyEvent, 99, .25f));
        // 삭제한 다리 한 칸 반환과 실제 파편의 Form/더미/감시 두 칸 확보를 함께 센다.
        Assert.Equal(free - 3, session.Pool.FreeCount); Assert.NotEqual(0, session.Pool.Slot(parent)[11] & RawSidPool.FreeBit); Assert.Equal(1, session.WorldShrapnel.Size); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PreDepth); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PostDepth);
    }
    /// <summary>실제 Host 정기는 현재 boss0에서 부모를 남기고 실제 Regular만 종료한다.</summary>
    [Fact]
    public void NativeBridgeRegularHostEndsOnlyItsEventOnCurrentAuthorityZero()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true); session.BuildBridgeEventWorldDevices(); int parent = session.BuildPlayerWorldHooks().Create!(82, 2); session.Gameplay.Authority.Boss = false; Span<byte> raw = session.Pool.AllocatedBytes(parent); raw[40] = 8; raw[11] &= 0xfb; uint free = session.Pool.FreeCount; RegularProcess process = Assert.IsType<RegularProcess>(session.PlayerProcesses.AddRegular(parent, RawBridgeEvents.DestroyEvent, .25f, 0x52));
        process.RunFrame(); Assert.Null(session.PlayerProcesses.FindEvent(parent, RawBridgeEvents.DestroyEvent)); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(0, session.Pool.Slot(parent)[11] & 1); session.ReleasePlayerRecordViews();
    }
    /// <summary>실제 L은 보존하고 J의 빈 이웃 검색은 실제 삭제로 이어지는 두 분기를 확인한다.</summary>
    [Theory]
    [InlineData('L', false)]
    [InlineData('J', true)]
    [SupportedOSPlatform("windows")]
    public void NativeBridgeEventsConvertCurrentFrameAndEmptyNeighbors(char letter, bool deleted)
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; scene.Surface.BindNativeSurfaceLifetime(scene.Audio.PlayEffectAt); using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); using var pin = session.Gameplay.PinCurrentRuntime(session);
        int parent = session.BuildPlayerWorldHooks().Create!(82, 2); LightningPosition(session, parent, 50, 60); session.WorldGlobals.Editor = 1; int frame = session.WorldFrames[82].Run((byte)letter).First; Assert.True(frame >= 0); BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(parent)[36..], frame); uint free = session.Pool.FreeCount;
        Assert.Equal(-1, session.WorldBridgeEvents.Handle(parent, RawBridgeEvents.FallEvent, uint.MaxValue, 0)); Assert.Equal(deleted ? free - 3 : free, session.Pool.FreeCount); Assert.Equal(deleted ? 1 : 0, session.WorldShrapnel.Size);
        if (!deleted) Assert.Equal(frame, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(parent)[36..])); else Assert.NotEqual(0, session.Pool.Slot(parent)[11] & RawSidPool.FreeBit);
        Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PreDepth); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PostDepth);
    }
    /// <summary>호출 시 현재 VT가 base로 바뀌면 같은 Host는 payload의 예약을 유지한다.</summary>
    [Fact]
    public void NativeBridgeRegularHostReadsCurrentVtable()
    {
        var (session, _, _) = WorldDeletionRootScene(sharedNative: true); session.BuildBridgeEventWorldDevices(); Assert.Throws<InvalidOperationException>(session.BuildBridgeEventWorldDevices); int parent = session.BuildPlayerWorldHooks().Create!(82, 2); session.Gameplay.Authority.Boss = false; Span<byte> raw = session.Pool.AllocatedBytes(parent); raw[40] = 8; raw[11] &= 0xfb;
        RegularProcess process = Assert.IsType<RegularProcess>(session.PlayerProcesses.AddRegular(parent, RawBridgeEvents.DestroyEvent, .25f, 0x52)); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x50eb98); process.RunFrame(); Assert.Same(process, session.PlayerProcesses.FindEvent(parent, RawBridgeEvents.DestroyEvent)); Assert.Equal(1u, process.Count()); Assert.Equal(.25f, process.Payload()); session.ReleasePlayerRecordViews();
    }
}
