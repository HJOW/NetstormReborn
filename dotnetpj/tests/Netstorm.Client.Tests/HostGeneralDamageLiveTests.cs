using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 게임창 없이 실제 자산·공간·Host를 사용해 일반/신전 피해 결선과 선택 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 실제 피격 본체와 현재 전역/프로세스/반납 경계를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 섬/Frame과 사제 피해 뒤 일반/건설 피해를 준비하며 외부 경고만 관측한다.</summary>
    private static void PrepareGeneralDamageScene(BurningContext scene, Func<double>? wall = null, Action? remove = null, Action? sound = null, Action? text = null)
    {
        PreparePriestDamageScene(scene); scene.Session.BuildPriestDamageWorldDevices();
        scene.Session.BuildGeneralDamageWorldDevices(wall ?? (() => 0), remove ?? (() => throw new InvalidOperationException("예상 밖 경고 제거")),
            sound ?? (() => throw new InvalidOperationException("예상 밖 경고음")), text ?? (() => throw new InvalidOperationException("예상 밖 경고문")));
    }
    /// <summary>실제 공장으로 만든 미등록 표적에 피격용 HP만 지정한다.</summary>
    private static int GeneralTarget(HostSession session, uint type, int hp = 100)
    {
        int sid = session.BuildPlayerWorldHooks().Create!(type, 2); RawHp(session, sid, hp); return sid;
    }
    /// <summary>설치가 Player/난수/풀을 쓰지 않으며 현재 NoDamage와 클라이언트 생존 HP1을 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void GeneralDamageInstallationAndCurrentGlobalsUseSameWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session;
        PreparePriestDamageScene(scene); session.BuildPriestDamageWorldDevices();
        byte[] before = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount;
        session.BuildGeneralDamageWorldDevices(() => throw new Exception("설치 중 시계"), () => throw new Exception(), () => throw new Exception(), () => throw new Exception());
        Assert.Same(session.Pool, session.WorldGeneralDamage.Pool); Assert.Same(session.Pool, session.WorldDamageBindings.Pool);
        Assert.Equal(before, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount);
        Assert.Throws<InvalidOperationException>(() => session.BuildGeneralDamageWorldDevices(() => 0, () => { }, () => { }, () => { }));
        int victim = GeneralTarget(session, 70), attacker = GeneralTarget(session, 128); session.Pool.AllocatedBytes(attacker)[34] = 2;
        session.GameAux.MissionSettings[2] = 0x80000000; Assert.Equal(1u, session.DamageWorldResult(victim, 10, attacker)); Assert.Equal(100, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(victim)[26..]));
        session.GameAux.MissionSettings[2] = 0; session.Gameplay.Authority.Server = false;
        Assert.Equal(1u, session.DamageWorldResult(victim, 1000, attacker)); Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(victim)[26..]));
        BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(victim), 0x12345678);
        Assert.Throws<InvalidOperationException>(() => session.WorldGeneralDamage.BaseHit(victim, 1, 2, attacker)); Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(victim)[26..]));
    }
    /// <summary>현재 지면/Player 주 섬과 벽 시계로 제거→음향→Tell를 실행하며 경고 억제도 현재값을 읽는다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void GeneralIslandWarningUsesCurrentWorldAndExactOrder(bool post)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; List<string> calls = []; double wall = 100;
        PrepareGeneralDamageScene(scene, () => { calls.Add("clock"); return wall; }, () => calls.Add("remove"), () => calls.Add("sound"), () => calls.Add("text"));
        TerrainStampHooks stamp = session.BuildTerrainStampHooks(scene.Types); int ground = stamp.Create!(97, 1); stamp.Pop!(ground, 50, 60, 0x02000061);
        BinaryPrimitives.WriteInt32LittleEndian(session.PlayerRecords.AsSpan(180 + 0x78), BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(ground)[8..]));
        int victim = GeneralTarget(session, 71); Span<byte> raw = session.Pool.AllocatedBytes(victim); raw[34] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 50); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 60);
        scene.Types[71].DamageEffect = 0; session.WorldGlobals.MissionPost = post;
        Assert.True(session.WorldGeneralDamage.Hit(victim, 1, 0, 0));
        Assert.Equal(post ? new[] { "clock", "sound", "text", "clock" } : new[] { "clock", "remove", "sound", "text", "clock" }, calls); Assert.Equal(130, session.WorldGeneralDamageState.WarningTime);
        calls.Clear(); wall = 110; Assert.True(session.WorldGeneralDamage.Hit(victim, 1, 0, 0)); Assert.Equal(new[] { "clock", "clock" }, calls); Assert.Equal(140, session.WorldGeneralDamageState.WarningTime);
        calls.Clear(); wall = 150; session.MissionPlayer.BattleOwner = 2; Assert.True(session.WorldGeneralDamage.Hit(victim, 1, 0, 0)); Assert.Empty(calls);
    }
    /// <summary>선택된 경고음 실패는 이미 실행한 제거를 보존하며 HP/기한/후행Tell를 쓰지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void GeneralWarningFailureKeepsOriginalPrefix()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; List<string> calls = [];
        PrepareGeneralDamageScene(scene, () => 100, () => calls.Add("remove"), () => throw new IOException("경고음"), () => calls.Add("text"));
        session.WorldGlobals.MissionPost = false;
        TerrainStampHooks stamp = session.BuildTerrainStampHooks(scene.Types); int ground = stamp.Create!(97, 1); stamp.Pop!(ground, 50, 60, 0x02000061);
        BinaryPrimitives.WriteInt32LittleEndian(session.PlayerRecords.AsSpan(180 + 0x78), BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(ground)[8..]));
        int victim = GeneralTarget(session, 71); Span<byte> raw = session.Pool.AllocatedBytes(victim); raw[34] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 50); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 60);
        Assert.Throws<IOException>(() => session.WorldGeneralDamage.Hit(victim, 1, 0, 0)); Assert.Equal(new[] { "remove" }, calls); Assert.Equal(0, session.WorldGeneralDamageState.WarningTime); Assert.Equal(100, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(victim)[26..]));
    }
    /// <summary>같은 실제 저HP가 연소 Form을 만들고 HP 회복 뒤 같은 Refresh가 반납한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void GeneralDamageUsesActualBurningFormLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; PrepareGeneralDamageScene(scene);
        int type = Enumerable.Range(70, 118).First(i => i != 135 && scene.Types[i].DamageEffect != 0 && (scene.Types[i].Flags1 & 0x10) != 0 && scene.Types[i].MaxHitPoints > 2);
        int victim = GeneralTarget(session, (uint)type, session.Reward.TypeHitPoints((uint)type) / 2);
        Assert.True(session.WorldGeneralDamage.Hit(victim, 1, 0, 0)); Assert.Equal(1, session.WorldBurning.Size);
        RawHp(session, victim, session.Reward.TypeHitPoints((uint)type)); Assert.True(session.WorldGeneralDamage.Hit(victim, 0, 0, 0)); Assert.Equal(0, session.WorldBurning.Size);
    }
    /// <summary>현재 건설 역할과 실제30 Form만 선택해 끝+10/dirty4를 바꾸고 HP·시작·소리는 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void VortexDamageUsesActualContainedConstructionAndCurrentRole()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; PrepareGeneralDamageScene(scene);
        int parent = GeneralTarget(session, 124); session.Pool.AllocatedBytes(parent)[40] |= 1;
        // 시작/표시 본체는 기존 진행 검사에서 검증한다. 여기서는 실제 Host에 붙인30 Form의 지연 경계만 입력한다.
        var progress = new ConstructionProcess(session.WorldConstructionProgress, new() { Start = 2, End = 10, Sound = 123 });
        session.PlayerProcesses.Attach(progress, 30, parent, 0x10); uint sound = progress.Fields.Sound;
        progress.Fields.Dirty = 0x82; session.ProcessTime.Value = 20;
        session.GameAux.ConstructionProcessTypeBox.Value = 31; Assert.Equal(1u, session.DamageWorldResult(parent, -3, 0)); Assert.Equal(10, progress.Fields.End);
        session.GameAux.ConstructionProcessTypeBox.Value = 30; Assert.Equal(1u, session.DamageWorldResult(parent, -3, 0));
        Assert.Equal(30, progress.Fields.End); Assert.Equal(2, progress.Fields.Start); Assert.Equal(0x86, progress.Fields.Dirty); Assert.Equal(sound, progress.Fields.Sound); Assert.Equal(100, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(parent)[26..])); Assert.Same(progress, session.PlayerProcesses.FromForm(progress.Form()));
    }
    /// <summary>실제 윈드 타워 VT는 현재 프레임 방어를 선택하며 현재 Arc 공격자에서는 프레임 조회를 생략한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void GeneralDamageWindDefenseReadsCurrentFramesAfterAttackerExclusion()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; PrepareGeneralDamageScene(scene);
        int victim = GeneralTarget(session, 142), attacker = GeneralTarget(session, 128); scene.Types[142].DamageEffect = 0;
        scene.Types[128].Flags2 = 0; session.WorldFrames[142] = new([]);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.DamageWorldResult(victim, 1, attacker)); Assert.Equal(100, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(victim)[26..]));
        session.Pool.AllocatedBytes(attacker)[10] = 149;
        Assert.Equal(1u, session.DamageWorldResult(victim, 1, attacker)); Assert.Equal(99, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(victim)[26..]));
    }
    /// <summary>공통 Host/Player 반납 뒤 저장해 둔 분배기와 일반 본체도 HP를 쓰지 못한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void GeneralDamageRejectsBothRetiredWorldPaths(bool players)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; PrepareGeneralDamageScene(scene);
        int victim = GeneralTarget(session, 70); var general = session.WorldGeneralDamage; var bindings = session.WorldDamageBindings;
        if (players) session.ReleasePlayerRecordViews(); else session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => session.WorldGeneralDamage); Assert.Throws<ObjectDisposedException>(() => session.WorldDamageBindings); Assert.Throws<ObjectDisposedException>(() => session.DamageWorldResult(victim, 0, 0));
        Assert.Throws<ObjectDisposedException>(() => general.BaseHit(victim, 1, 0, 0)); Assert.Throws<ObjectDisposedException>(() => bindings.DamageResult(victim, 1, 0)); Assert.Equal(100, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(victim)[26..]));
    }
}
