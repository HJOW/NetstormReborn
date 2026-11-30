using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 실제 공장/공통Pop/Host로 비행 그림자·정기·소리와 자연 Frame 검색을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 Native 비행 생성/후처리 결합이며 실제 Game 플레이 재현과 구별한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 현재 부모 체인의 첫 같은 역할 프로세스를 찾는다.</summary>
    private static int WorldFlyerForm(HostSession session, int parent, uint type) => new RawContainedLookup(session.Pool, session.DestroyWorldObject).Find(parent, type);
    /// <summary>서버 Rain/Wind와 클라이언트 Sun의 실제 첫Pop·그림자/정기/소리 중복을 검사한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(144)] [InlineData(138)] [InlineData(73)]
    public void NativeFlyerFirstPopCreatesActualShadowAndReservedChildren(int type)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareFlyerWorld(scene); HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); ushort source = checked((ushort)session.BuildPlayerWorldHooks().Create!((uint)type, 1));
        if (type == 73) session.Gameplay.Authority.Server = false;
        session.Pool.AllocatedBytes(source)[34] = 2; session.ProcessTime.Value = 1.5; session.PopWorldObject(source, 50, 60, 0);
        Assert.Equal(1.5, session.WorldGunHit.Time(source)); Assert.Equal(0u, session.TerrainBookkeeping.Depth); Assert.Equal(0, session.Pool.Slot(source)[11] & 4); ushort shadow = BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(source)[8..]);
        if ((scene.Types[type].Flags1 & 0x400000) != 0)
        {
            Assert.NotEqual((ushort)0, shadow); ReadOnlySpan<byte> raw = session.Pool.Slot(shadow); Assert.Equal(type, raw[10]); Assert.NotEqual(0, raw[40] & 8); Assert.Equal(session.WorldFrames[type].Codes.Count, BinaryPrimitives.ReadInt32LittleEndian(raw[36..]));
            var offset = type == 138 ? (X: 0f, Y: 0f) : type == 73 ? (X: -.6f, Y: 3.5f) : (X: .5f, Y: .5f); Assert.Equal((float)(50.0 + offset.X), BinaryPrimitives.ReadSingleLittleEndian(raw[14..])); Assert.Equal((float)(60.0 + offset.Y), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
        }
        int form = WorldFlyerForm(session, source, session.GameAux.FlyerProcessTypeBox.Value);
        if (type == 144) Assert.IsType<FlyerProcess>(session.PlayerProcesses.FromForm(form));
        if (type == 138)
        {
            Assert.Equal(0, form); RegularProcess regular = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(source, 0)); Assert.Equal(.25f, regular.Payload());
            session.CreateWorldWindFlyerProcess(source, 0); form = WorldFlyerForm(session, source, session.GameAux.FlyerProcessTypeBox.Value); var process = Assert.IsType<FlyerProcess>(session.PlayerProcesses.FromForm(form)); Assert.Equal(0x509f98u, BinaryPrimitives.ReadUInt32LittleEndian(process.Fields.Bytes));
        }
        int soundForm = WorldFlyerForm(session, source, session.GameAux.SoundProcessTypeBox.Value);
        if (type == 73) { SoundProcess sound = Assert.IsType<SoundProcess>(session.PlayerProcesses.FromForm(soundForm)); Assert.Equal(1u, sound.Flags()); Assert.Equal(scene.Surface.Storage.ActiveSounds()[73], sound.Alternate()); }
        int kernel = session.Kernel.Size(); session.RepopWorldObject(source, 0); Assert.Equal(kernel, session.Kernel.Size()); Assert.Equal(form, WorldFlyerForm(session, source, session.GameAux.FlyerProcessTypeBox.Value)); Assert.Equal(soundForm, WorldFlyerForm(session, source, session.GameAux.SoundProcessTypeBox.Value)); Assert.Equal(shadow, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(source)[8..])); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
    /// <summary>실제 첫Pop이 만든 Rain Host의 자연 Frame이 현재 finder/Player로 사제를 고르고 같은 의존을 만든다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeFlyerRainNaturalFrameUsesActualFinderAndDependHost()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareFlyerWorld(scene); HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int target = PlacePriest(session, scene.Types, 0, 9); RawHp(session, target, 10000); ushort source = checked((ushort)session.BuildPlayerWorldHooks().Create!(144, 1)); session.Pool.AllocatedBytes(source)[34] = 2; BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x54), 1u << 2);
        session.PopWorldObject(source, 50, 60, 0); Assert.False(session.MayTargetWorldGun(source, target)); session.UnpopWorldObject(source, 0); session.PopWorldObject(source, 49.25f, 59.5f, 0); Assert.Equal(49.25f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(source)[14..])); Assert.True(session.MayTargetWorldGun(source, target), $"source={Convert.ToHexString(session.Pool.Slot(source))} target={Convert.ToHexString(session.Pool.Slot(target))} group={scene.Types[144].Group} range={session.WorldGunTargetTypes[144].Range} flags={scene.Types[158].Flags1:x}/{scene.Types[158].Flags2:x} mask={session.WorldGunTargetState.AllyMask(session.Pool.Slot(source)[34]):x}"); int form = WorldFlyerForm(session, source, session.GameAux.FlyerProcessTypeBox.Value); FlyerProcess process = Assert.IsType<FlyerProcess>(session.PlayerProcesses.FromForm(form)); session.ProcessTime.Value = 1;
        session.RunPinnedWorldFrame(process.RunFrame); Assert.Equal(target, BinaryPrimitives.ReadUInt16LittleEndian(process.Fields.Bytes.AsSpan(12))); Assert.True(session.WorldDependencies.Has(target, form)); Assert.Equal(0u, session.TerrainBookkeeping.Depth); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
}
