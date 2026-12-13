using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 실제 Native Session의 비행 Frame/총 시각·피격·빔과 수명 결합을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>창 없는 실제 장치 조합이며 실제 Game의 비행 Pop/자연 공격 재현과 구별한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>도움말은 자산 원본이 아닌 현재 월드의 사거리·피해 표를 사용하고 반납 뒤 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void QuickHelpReadsLiveGunRangeAndDamageTables()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        Assert.Throws<InvalidOperationException>(() => session.ReadCurrentQuickHelpType(definitions, 71));
        PrepareWindWorld(scene);
        session.WorldGunTargetTypes[71].Range = 123.5f; session.WorldGunHitTypes[71].DamagePerSecond = 17.25f;
        scene.Types[71].Cost = 55f;
        var info = session.ReadCurrentQuickHelpType(definitions, 71);
        Assert.Equal(123.5f, info.Range); Assert.Equal(17.25f, info.Damage); Assert.Equal(55f, info.Cost);
        var damage = session.WorldGunHitTypes; scene.Audio.BindFlyerWorld(session, () => false);
        Assert.Same(damage, session.WorldGunHitTypes); Assert.Equal(17.25f, session.ReadCurrentQuickHelpType(definitions, 71).Damage);
        session.WorldGunTargetTypes[71].Range = 88f; session.WorldGunHitTypes[71].DamagePerSecond = 3f;
        info = session.ReadCurrentQuickHelpType(definitions, 71); Assert.Equal(88f, info.Range); Assert.Equal(3f, info.Damage);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ReadCurrentQuickHelpType(definitions, 188));
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.ReadCurrentQuickHelpType(definitions, 71));
    }

    /// <summary>현재 표적과 같은 실제 음향 owner의 비행 장치만 준비한다.</summary>
    private static void PrepareFlyerWorld(BombStrikeContext scene)
    {
        PrepareWindWorld(scene); scene.Audio.BindFlyerWorld(scene.Session, () => false);
    }
    /// <summary>실제 수신 초기화 이미지를 같은 공통 본체와 Host/Form에 부착한다.</summary>
    private static FlyerProcess AttachWorldRain(BombStrikeContext scene, ushort parent)
    {
        var fields = new FlyerProcessFields(); RawFlyerProcess.InitializeReceived(fields, 1);
        return Assert.IsType<FlyerProcess>(scene.Session.PlayerProcesses.Attach(new FlyerProcess(scene.Session.FlyerBody, fields), scene.Session.GameAux.FlyerProcessTypeBox.Value, parent, 8));
    }
    /// <summary>준비가 같은 현재 Player/Pool/시각/난수/장부를 지우지 않고 반납 뒤 진입을 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeFlyerWorldPreparationKeepsStateAndReusesHost()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; PrepareWindWorld(scene); Assert.Throws<InvalidOperationException>(() => session.WorldFlyerFrame);
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int kernel = session.Kernel.Size(); double now = session.ProcessTime.Value; RawSoundProcessState sound = session.WorldSoundState; sound.TypeFrames[200] = 0xfedcba;
        scene.Audio.BindFlyerWorld(session, () => false); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(kernel, session.Kernel.Size()); Assert.Equal(now, session.ProcessTime.Value); Assert.Same(sound, session.WorldSoundState); Assert.Equal(0xfedcbau, sound.TypeFrames[200]);
        Assert.Same(session.Pool, session.WorldFlyerFrame.Pool); Assert.Same(session.Pool, session.WorldSunFlyerFrame.Pool); Assert.Same(session.Pool, session.WorldFlyerTarget.Pool); Assert.Same(session.Pool, session.FlyerBody.Pool); Assert.Same(session.Pool, session.WorldGunHit.Pool); Assert.Equal(scene.Types[71].DamagePerSecond, session.WorldGunHitTypes[71].DamagePerSecond); Assert.Throws<InvalidOperationException>(() => scene.Audio.BindFlyerWorld(session, () => false));
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldFlyerFrame); Assert.Throws<ObjectDisposedException>(() => session.HitWorldGun(1, 1));
    }
    /// <summary>현재 단일 시각의1/8초 절삭·실제 사제 HP·현재 보충 DPS를 연결한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeFlyerGunTimeAndDamageUseActualCurrentWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareFlyerWorld(scene); HostSession session = scene.Session; int target = PlacePriest(session, scene.Types, 0, 9); RawHp(session, target, 10000); ushort source = checked((ushort)session.BuildPlayerWorldHooks().Create!(138, 1)); session.Pool.AllocatedBytes(source)[34] = 2; session.WorldGlobals.MissionPost = true; session.Gameplay.Authority.Boss = true;
        session.WorldGunHitTypes[138].DamagePerSecond = 40; session.ProcessTime.Value = 1.0625; session.SetWorldGunTime(source); Assert.Equal(1, session.WorldGunHit.Time(source)); session.ProcessTime.Value = 2.5; session.HitWorldGun(source, checked((ushort)target)); Assert.Equal(9940, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(2.5, session.WorldGunHit.Time(source));
        session.WorldGunHitTypes[138].DamagePerSecond = 20; session.ProcessTime.Value = 3; session.HitWorldGun(source, checked((ushort)target)); Assert.Equal(9930, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(3, session.WorldGunHit.Time(source));
    }
    /// <summary>현재 실제 빔/장부와 수신/Host가 같은 맨 오 워 Frame을 선택한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeFlyerRainFrameUsesActualLightningAndHostDispatch()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareFlyerWorld(scene); HostSession session = scene.Session; ushort source = checked((ushort)session.BuildPlayerWorldHooks().Create!(144, 1)); int target = PlacePriest(session, scene.Types, 0, 9); LightningPosition(session, source, 50, 60); FlyerProcess process = AttachWorldRain(scene, source); FlyerProcessFields fields = process.Fields;
        session.ProcessTime.Value = 2; scene.Audio.SetFrame(31); BinaryPrimitives.WriteUInt16LittleEndian(fields.Bytes.AsSpan(12), checked((ushort)target)); BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(80), 1); BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(source)[36..], 6);
        Assert.Equal(0, session.WorldLightning.Size); _ = session.WorldFlyerFrame.RainFrame(fields); Assert.Equal(1, session.WorldLightning.Size); Assert.Equal(31u, session.WorldSoundState.TypeFrames[144]);
        // 같은 현재 Host는 원문 Frame을 실행하며 이동/Pop은 후속 전용 후처리 단위에서 검사한다.
        BinaryPrimitives.WriteUInt16LittleEndian(fields.Bytes.AsSpan(12), 0); BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(84), 1); BinaryPrimitives.WriteDoubleLittleEndian(fields.Bytes.AsSpan(32), 2); BinaryPrimitives.WriteDoubleLittleEndian(fields.Bytes.AsSpan(64), 100); BinaryPrimitives.WriteDoubleLittleEndian(fields.Bytes.AsSpan(96), 100); BinaryPrimitives.WriteDoubleLittleEndian(fields.Bytes.AsSpan(104), 100); fields.Bytes[8] = 0;
        process.RunFrame(); Assert.Equal(0x40, fields.Bytes[8]); Assert.Equal(2, BinaryPrimitives.ReadDoubleLittleEndian(fields.Bytes.AsSpan(32))); Assert.Same(process, session.PlayerProcesses.FromForm(fields.Form())); Assert.Equal(1, session.WorldLightning.Size);
    }
    /// <summary>Rain의 실제 가상98 반환/후행dead 뒤 서버에서만 같은 기한 command1을 실행한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(true)] [InlineData(false)]
    public void NativeFlyerRainHitUsesActualReturnAndDeadline(bool server)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareFlyerWorld(scene); HostSession session = scene.Session; ushort source = checked((ushort)session.BuildPlayerWorldHooks().Create!(144, 1)); session.Pool.AllocatedBytes(source)[34] = 2; FlyerProcess process = AttachWorldRain(scene, source); int target = GeneralTarget(session, 70, 10); session.Pool.AllocatedBytes(target)[34] = 0;
        session.WorldGlobals.MissionPost = true; session.Gameplay.Authority.Server = server; session.Gameplay.Authority.Boss = false; session.WorldGunHitTypes[144].DamagePerSecond = 20; session.ProcessTime.Value = 10; session.SetWorldGunTime(source); BinaryPrimitives.WriteDoubleLittleEndian(process.Fields.Bytes.AsSpan(104), 100); session.ProcessTime.Value = 11;
        session.HitWorldGun(source, checked((ushort)target)); Assert.Equal(server ? 71 : 100, BinaryPrimitives.ReadDoubleLittleEndian(process.Fields.Bytes.AsSpan(104))); Assert.Equal(11, session.WorldGunHit.Time(source)); Assert.Equal(server ? 2 : 0, session.Pool.Slot(target)[11] & 2);
    }
}
