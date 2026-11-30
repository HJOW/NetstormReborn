using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 실제 Native 장부를 World 교체·실제 소리·두 비행 프레임이 복사 없이 공유하는지 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 장기 SoundState의 무초기화·반납·실제 타입별 소리 억제 결합이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 음소거 음향 재결합과 현재 역할/진단이 같은 Native 장부를 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeSoundStateRebindingKeepsSameFrameStampsAndCurrentGlobals()
    {
        if (!OperatingSystem.IsWindows()) return;
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false);
        try
        {
            RawSoundProcessState state = session.WorldSoundState; Assert.Same(surface.Storage.SoundState(), state); state.Frame = 77; state.TypeFrames[138] = 66; byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(); int kernel = session.Kernel.Size();
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data); using var audio = new HostMissionAudio(new HostStartupScene(data), () => 0); audio.PushMute(); _ = audio.BindPriest(session); _ = audio.BindPriest(session);
            Assert.Same(state, session.WorldSoundState); Assert.Equal(77u, state.Frame); Assert.Equal(66u, state.TypeFrames[138]); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(kernel, session.Kernel.Size()); audio.SetFrame(78); Assert.Equal(78u, state.Frame);
            session.GameAux.SoundProcessTypeBox.Value = 0x100002f; Assert.Equal(0x100002fu, state.CurrentProcessType()); Assert.Same(session.GameAux.SoundProcessTypeBox, state.SharedProcessType);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
    /// <summary>실제 Host 반납 뒤 장기장부는 남고 이전 Session 조회는 거부하며 다음 Session도 같은 상태를 빌린다.</summary>
    [Fact]
    public void NativeSoundStateSurvivesActualSessionReplacement()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false); RawSoundProcessState state = session.WorldSoundState; state.Frame = 99; state.TypeFrames[144] = 98; var templates = session.Templates;
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldSoundState); Assert.Same(state, surface.Storage.SoundState()); Assert.Equal(99u, state.Frame); Assert.Equal(98u, state.TypeFrames[144]);
        var next = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates, sharedWorldFrames: surface.Storage.Frames.PhysicalArray);
        try
        {
            // 실제 Game 준비와 같은 현재 공장/공간/요새 장치 뒤에만 Player Host를 빌린다.
            var storage = surface.Storage; next.BuildTerrainPopDevices(storage.Types, storage.Shapes, storage.FactoryExecutor(), storage.Hash, storage.Spots); next.BuildFortObjectDevices(storage.Types, next.WorldFrames, storage.FactoryExecutor(), storage.BuildingExecutor());
            _ = next.BuildPlayerWorldHooks(); Assert.Same(state, next.WorldSoundState); Assert.Equal(99u, next.WorldSoundState.Frame); Assert.Equal(98u, next.WorldSoundState.TypeFrames[144]);
        }
        finally { next.ReleasePlayerRecordViews(); }
    }
    /// <summary>실제 Sound47의 현재stamp를 같은188칸 Memory뷰가 읽어 Wind/맨 오 워 중복소리를 억제한다.</summary>
    [Fact]
    public void NativeSoundProcessAndBothFlyersShareActualStampMemory()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false); RawSoundProcessState state = session.WorldSoundState; state.Frame = 77; state.TypeFrames[200] = 0xabcdef; int sounds = 0, windSounds = 0, rainSounds = 0, launches = 0;
        try
        {
            var sound = new SoundProcessSystem(session.PlayerProcesses, state, new()
            {
                WallSeconds = () => 1, PlayLoopAt = (_, _, _, _) => throw new InvalidOperationException("미선택 반복 소리"), PlayOnceAt = (_, _, _, _, _) => { sounds++; return 1; }, Play = (_, _, _, _, _, _) => throw new InvalidOperationException("미선택 전역 소리"), Stop = _ => throw new InvalidOperationException("미선택 반복 정지"), IsPlaying = _ => throw new InvalidOperationException("미선택 반복 조회"),
            });
            PlayerWorldHooks world = session.BuildPlayerWorldHooks(); int windParent = world.Create!(138, 2), rainParent = world.Create!(144, 2); LightningPosition(session, windParent, 50, 60); LightningPosition(session, rainParent, 50, 60);
            // 두 실제Sound47이 같은Host의 실제RunFrame에서 각각 현재TYPE stamp를 쓴다.
            foreach (int parent in new[] { windParent, rainParent }) { SoundProcess process = Assert.IsType<SoundProcess>(sound.Add(parent, 1, 0, SoundProcess.PlayAt | SoundProcess.PlayOnce)); process.RunFrame(); }
            Assert.Equal(2, sounds); Assert.Equal(77u, state.TypeFrames[138]); Assert.Equal(77u, state.TypeFrames[144]);
            var wind = new RawWindFlyer(session.Pool, surface.Storage.Hash, types, state.TypeFrames.AsMemory(0, 188), new uint[188], () => 1, () => false, () => state.Frame, new() { Sound = (_, _, _) => windSounds++ }); Assert.Equal(.25f, wind.Handle((ushort)windParent, 0, 80, .25f)); Assert.Equal(0, windSounds);
            var fields = new FlyerProcessFields(); BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(56), (uint)rainParent); BinaryPrimitives.WriteUInt16LittleEndian(fields.Bytes.AsSpan(12), (ushort)windParent); BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(80), 1); BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(rainParent)[36..], 6);
            var frame = new RawFlyerFrame(session.Pool, types, new FlyerFrameType[188], state.TypeFrames.AsMemory(0, 188), new() { Server = () => true, Boss = () => true, Now = () => 1, Frame = () => state.Frame, SunType = new() { Value = 73 }, WindType = session.GameAux.WindFlyerTypeBox, RainType = session.GameAux.RainFlyerTypeBox, SunAviaryProcess = new() { Value = 32 }, SoundProcess = session.GameAux.SoundProcessTypeBox }, new() { Launch = (_, _, _) => launches++, Sound = (_, _, _) => rainSounds++, RunCount = _ => 16 });
            Assert.Equal(7, frame.RainFrame(fields)); Assert.Equal(1, launches); Assert.Equal(0, rainSounds); Assert.Equal(0xabcdefu, state.TypeFrames[200]);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
