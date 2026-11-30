using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 Native 이름표·표적·Player·실제피해/Runtime으로 장기 Wind를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 장기 정기·현재 표적/피해·재결합/반납의 결합 검증이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 실제 정의owner의 현재표적과 장기후단만 설치한다.</summary>
    private static void PrepareWindWorld(BombStrikeContext scene)
    {
        var source = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()); scene.Session.BuildGunTargetWorldDevices(source.Definitions); scene.Surface.BindNativeAttackDevices();
    }
    /// <summary>준비는무초기화이며현재토큰은같은이름표재결합에서보존하고다른이름표는거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeWindWorldPreparationKeepsActualDataAndSoundIdentity()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldGunTarget); byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int kernel = session.Kernel.Size(); uint[] sounds = scene.Surface.Storage.ActiveSounds(); sounds[138] = 0xabcdef;
        PrepareWindWorld(scene); _ = scene.Audio.BindPriest(session); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(kernel, session.Kernel.Size()); Assert.Same(sounds, scene.Surface.Storage.ActiveSounds()); Assert.Equal(0xabcdefu, sounds[138]); Assert.Same(session.Pool, session.WorldGunTarget.Pool); Assert.Same(scene.Surface.Storage.WindFlyer(), scene.Surface.Storage.WindFlyer());
        Assert.Throws<ArgumentException>(() => scene.Surface.Storage.BindAttackSound(new SoundList(OriginalEdition.Patch1078), (_, _, _) => throw new InvalidOperationException("미선택 소리"))); var definitions = ((IRawSurfaceSpellAssetSource)scene.Surface.Storage.Source()!).Definitions; Assert.Throws<InvalidOperationException>(() => session.BuildGunTargetWorldDevices(definitions));
    }
    /// <summary>현재실제Player54/50·친군사격과현재전체TYPE의DPS/공중모드를다시읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeWindWorldReadsCurrentPlayerAndDamageFields()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareWindWorld(scene); HostSession session = scene.Session; PlayerWorldHooks world = session.BuildPlayerWorldHooks(); int source = world.Create!(138, 1), target = world.Create!(158, 1), flyer = world.Create!(144, 1); LightningPosition(session, source, 49.25f, 59.5f); LightningPosition(session, target, 50, 60); session.Pool.AllocatedBytes(source)[34] = 2; session.Pool.AllocatedBytes(target)[34] = 1; RawHp(session, target, 10000);
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x54), 1u << 2); Assert.True(session.MayTargetWorldGun(source, target)); BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x54), (1u << 2) | (1u << 1)); Assert.False(session.MayTargetWorldGun(source, target)); session.GameAux.MissionSettings[3] = 1; Assert.True(session.MayTargetWorldGun(source, target)); session.PlayerRecords[2 * 180 + 0x50] = 0x20; Assert.Equal(0x20u, session.WorldGunTargetState.ReadPlayerFlags(2));
        scene.Types[138].DamagePerSecond = 13.5f; scene.Types[138].UseAirDamage = -2; scene.Types[138].AirDamagePerSecond = 99; Assert.Equal(13.5f, scene.Surface.Storage.AttackDamageRate(source, target)); Assert.Equal(99f, scene.Surface.Storage.AttackDamageRate(source, flyer)); scene.Types[138].UseAirDamage = 0; Assert.Equal(13.5f, scene.Surface.Storage.AttackDamageRate(source, flyer));
    }
    /// <summary>실제표면의사제HP를장기정기가줄이고실제Runtime반납뒤큰효과를거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeWindRegularUsesActualDamageAndCurrentRuntimePin()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareWindWorld(scene); HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int target = PlacePriest(session, scene.Types, 0, 9); RawHp(session, target, 10000); int source = session.BuildPlayerWorldHooks().Create!(138, 1); LightningPosition(session, source, 49.25f, 59.5f); session.Pool.AllocatedBytes(source)[34] = 2; scene.Types[138].DamagePerSecond = 40; scene.Types[138].UseAirDamage = 0; session.WorldGlobals.MissionPost = true; session.Gameplay.Authority.Boss = true; BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x54), 1u << 2);
        RawWindFlyer body = scene.Surface.Storage.WindFlyer(); Assert.Equal(.25f, scene.Surface.Storage.HandleDefaultRegular(source, 0, 1, .25f)); Assert.Equal(9990, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.False(session.Gameplay.RuntimeCallActive(session));
        runtime.Dispose(); Assert.True(runtime.Released); Assert.Same(body, scene.Surface.Storage.WindFlyer()); int hp = BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..]); uint random = session.Game.State(); Assert.ThrowsAny<InvalidOperationException>(() => body.Attack((ushort)source, .25f)); Assert.Equal(hp, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(random, session.Game.State());
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldGunTarget);
    }
}
