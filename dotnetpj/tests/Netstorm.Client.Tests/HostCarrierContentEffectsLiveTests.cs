using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// Native 내용물 통지의 실제 번개·음향과 같은 Kernel/Form 예약·수명을 창 없이 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 제품 장치에서 내용물 효과의 준비/현재 관문/실제 생성·반납을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>기존 실제 이동/보상과 생산 부모에 제품 음향의 내용물 장치를 붙인다.</summary>
    private static CarrierContentNoticeHooks PrepareCarrierContentEffects(BombStrikeContext scene, Action<CarrierContentNoticeHooks>? configure = null, PriestTakenNoticeHooks? taken = null)
    {
        PrepareBombTargets(scene); scene.Session.BuildGunTargetWorldDevices(Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions); _ = PrepareGemReward(scene); scene.Surface.Construction.BindPlayerBounds(scene.Session.Gameplay);
        CarrierContentNoticeHooks hooks = scene.Audio.CarrierContentHooks(scene.Session); configure?.Invoke(hooks); var devices = ProductionDevices(); devices.CarrierContent = hooks; devices.PriestTaken = taken; scene.Session.BuildProductionWorldDevices(devices); return hooks;
    }
    /// <summary>실제 Kernel 전체에서 현재 부모의 Sound47 객체만 관측한다.</summary>
    private static SoundProcess[] CarrierContentSounds(HostSession session, int parent) => Enumerable.Range(1, checked((int)session.Kernel.Capacity())).Select(index => session.Kernel.Get((uint)index)).OfType<SoundProcess>().Where(process => process.Parent() == parent).ToArray();
    /// <summary>효과 준비가 현재 Player/풀/난수/Kernel을 보존하고 중복/다른 세션·반납 뒤 재사용을 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierContentEffectsPreparationPreservesWorldAndLifetime()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; Assert.False(session.WorldCarrierContentEffectsReady);
        uint random = session.Game.State(), free = session.Pool.FreeCount; int size = session.Kernel.Size(); byte[] players = session.PlayerRecords.ToArray(); var hooks = scene.Audio.CarrierContentHooks(session);
        Assert.True(session.WorldCarrierContentEffectsReady); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(size, session.Kernel.Size()); Assert.Equal(players, session.PlayerRecords);
        Assert.Throws<InvalidOperationException>(() => scene.Audio.CarrierContentHooks(session)); using (var other = new BombStrikeContext()) Assert.Throws<InvalidOperationException>(() => scene.Audio.CarrierContentHooks(other.Session));
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.TypeWord!(158, 0)); Assert.Throws<ArgumentOutOfRangeException>(() => hooks.TypeWord!(0x1000009e, 0x7c));
        Assert.Equal(1u, hooks.Allocate!(40)); Assert.Throws<InvalidOperationException>(() => hooks.Allocate(40)); session.ReleasePlayerRecordViews();
        Assert.Throws<ObjectDisposedException>(() => session.WorldCarrierContentEffectsReady); Assert.Throws<ObjectDisposedException>(() => hooks.Allocate(40)); Assert.Throws<ObjectDisposedException>(() => hooks.Sound!(0));
    }
    /// <summary>예약한 같은 Sound47이 현재 전체 역할/flags10으로 붙고 실제 지연/삭제와 토큰 경계를 유지한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierContentSoundUsesActualReservationFormAndDelay()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var hooks = scene.Audio.CarrierContentHooks(session); int parent = PlacePriest(session, scene.Types, 0, 9), nextClient = session.Pool.FirstFree(true); uint free = session.Pool.FreeCount;
        Assert.Throws<InvalidOperationException>(() => hooks.Allocate!(39)); Assert.Throws<InvalidOperationException>(() => hooks.Create!(1, parent, 0, 0, 12)); Assert.Equal(1u, hooks.Allocate!(40)); Assert.Equal(free, session.Pool.FreeCount);
        Assert.Throws<InvalidOperationException>(() => hooks.Create!(2, parent, 0, 0, 12)); uint token = hooks.Create!(1, parent, 0, 0, 12); var process = Assert.IsType<SoundProcess>(session.PlayerProcesses.FromForm((int)token));
        Assert.Same(process, Assert.Single(CarrierContentSounds(session, parent))); Assert.Equal(12u, process.Flags()); Assert.Equal(session.WorldSoundState.CurrentProcessType(), (uint)session.Pool.Slot((int)token)[10]); Assert.Equal((uint)nextClient, token);
        hooks.Duration!(token, 1.5f); Assert.Equal(1.5, process.StartTime()); Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Duration!(65536, 0)); Assert.Throws<InvalidOperationException>(() => hooks.Duration!((uint)parent, 0));
        session.DestroyWorldObject((int)token, 0); Assert.Empty(CarrierContentSounds(session, parent)); Assert.NotEqual(0, session.Pool.Slot((int)token)[11] & 1);
    }
    /// <summary>실제 내용물 부착이 같은 중심·번개/카메라와 로컬 Sound47을 사용하고 저장/로딩/금지 관문은 효과를 억제한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(true, false, 0u, 0u, 1, 1)]
    [InlineData(false, false, 0u, 0u, 1, 0)]
    [InlineData(true, true, 0u, 0u, 0, 0)]
    [InlineData(true, false, 1u, 0u, 0, 0)]
    [InlineData(true, false, 0u, 1u, 0, 0)]
    public void NativeCarrierContentSpellNoticeUsesActualEffectsAndCurrentGates(bool local, bool saved, uint loading, uint blocked, int bolts, int sounds)
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var hooks = PrepareCarrierContentEffects(scene); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = PlacePriest(session, scene.Types, 0, 9);
        session.Pool.AllocatedBytes(parent)[34] = local ? (byte)session.MissionPlayer.BattleOwner : (byte)2; session.Gameplay.SavedGameBox.Value = saved; session.Gameplay.ContentBombBlockedBox.Value = blocked; session.SetWorldLoadingDepth(loading);
        int type = Enumerable.Range(70, scene.Types.Count - 70).First(kind => (scene.Types[kind].Flags2 & 0x100) != 0); int before = session.WorldLightning.Size;
        int form = session.WorldContentCreate.Create(parent, (uint)type, 0, 1, 0, 0); Assert.Equal(before + bolts, session.WorldLightning.Size); SoundProcess[] processes = CarrierContentSounds(session, parent); Assert.Equal(sounds, processes.Length);
        // 저장 게임과 로딩이 아니면 부모 위의 내용물 표시(정기 0x491)도 0.2초 뒤로 잡힌다. 2026-12-25 2.469에서 추가했다.
        Assert.Equal(!saved && loading == 0, session.PlayerProcesses.FindEvent(parent, 0x491) is not null);
        if (sounds != 0) { Assert.Equal(hooks.TypeWord!((uint)type, 0x6c), processes[0].Sound()); Assert.Equal(1.5, processes[0].StartTime()); Assert.Equal(12u, processes[0].Flags()); }
        session.SetWorldLoadingDepth(0); session.Gameplay.SavedGameBox.Value = false; session.Gameplay.ContentBombBlockedBox.Value = 0; Assert.Equal((uint)type, (uint)BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(form)[18..]));
    }
    /// <summary>실제 사제 집기 수신이 제품 포획 통지와 공통 생성/삭제를 끝까지 실행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierContentPickupCapturesActualPriest()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var released = new List<string>(); var hooks = PrepareCarrierContentEffects(scene, effects => { var freeSound = effects.FreeSound!; effects.FreeSound = name => { released.Add(name); freeSound(name); }; }); session.BuildCarrierPickupWorldDevices(scene.Surface.Construction, new InputQueue()); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int parent = PlacePriest(session, scene.Types, 0, 9), target = session.BuildPlayerWorldHooks().Create!(session.GameAux.PriestTypeBox.Value, 0); session.PriestWorld.SetOwner(target, 2); session.PopWorldObject(target, 50, 60, 9); session.WorldGlobals.MissionPost = true;
        session.ReceiveWorldCarrierPickup(0, 0, PickupPacket(session, parent, target)); int form = session.PriestWorld.Carrier.FindContained(parent, 0x20, session.GameAux.PriestTypeBox.Value, 0); Assert.NotEqual(0, form); Assert.NotEqual(0, session.Pool.Slot(target)[11] & 1);
        bool audible = hooks.GenusAt!(50, 60, 0x400000) == 0 && hooks.TypeAt!(50, 60, session.GameAux.RainWalkerTypeBox.Value) == 0; scene.Surface.Storage.ContentForms().Unpop(form);
        Assert.Equal(audible ? new[] { "priestFree.wav" } : Array.Empty<string>(), released); Assert.Equal(0, session.PriestWorld.Carrier.FindContained(parent, 0x20, session.GameAux.PriestTypeBox.Value, 0)); session.DestroyWorldObject(form, 0);
    }

    /// <summary>전투 중 실제 Carrier의 집기 수신이 참여 상태와 포획 안내를 같은 내용물 Runtime에서 실행한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierPickupRunsPriestTakenNoticeAfterAttachment()
    {
        using var scene = new BombStrikeContext();
        var session = scene.Session;
        var calls = new List<string>();
        var taken = new PriestTakenNoticeHooks
        {
            WallSeconds = () => 42,
            Name = owner => { calls.Add("name:" + owner); return "P" + owner; },
            Sound = name => calls.Add("sound:" + name),
            Tell = text => calls.Add("tell:" + text),
        };
        PrepareCarrierContentEffects(scene, taken: taken);
        var input = new InputQueue();
        session.BuildCarrierPickupWorldDevices(scene.Surface.Construction, input);
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int target = PlacePriest(session, scene.Types, 0, 9);
        uint carrierType = session.GameAux.BulfTypeBox.Value;
        Assert.NotEqual(0u, scene.Types[(int)carrierType].Flags2 & 0x30000);
        int parent = session.BuildPlayerWorldHooks().Create!(carrierType, 0);
        session.PriestWorld.SetOwner(parent, 2);
        session.SetWorldLoadingDepth(1);
        session.PopWorldObject(parent, 50, 60, 9);
        session.SetWorldLoadingDepth(0);
        session.OwnerMode.Battle = true;
        session.WorldGlobals.MissionPost = true;
        session.PriestState.Priests.GetOwnerState()[1] = 0;

        session.ReceiveWorldCarrierPickup(0, 0, PickupPacket(session, parent, target));

        int form = session.PriestWorld.Carrier.FindContained(parent, 0x20, session.GameAux.PriestTypeBox.Value, 0);
        Assert.NotEqual(0, form);
        Assert.NotEqual(0, session.Pool.Slot(target)[11] & 1);
        Assert.Equal(1u, session.PriestState.Priests.GetOwnerState()[1]);
        Assert.Equal(62, session.Gameplay.PriestTakenDeadlines[1]);
        Assert.Equal(new[] { "sound:ourPriestCaptured.wav", "name:1", "name:2",
            "tell:WarnYourPriestTaken(1,P2,P1,~r,~l)" }, calls);
        Assert.False(input.Empty);
        Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
}
