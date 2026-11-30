using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 자산/공간/Host의 사제 피격과 같은 감시·연소를 게임창 없이 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 사제 피해의 실제 장기 하위 결선과 현재 보기/반납을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>제품 factory처럼 현재 섬 후처리/Frame·그래프와 피해 전역을 사제 피격 앞에 준비한다.</summary>
    private static void PreparePriestDamageScene(BurningContext scene)
    {
        HostSession session = scene.Session;
        session.BuildIslandPostPopDevices(scene.Types, session.WorldFrames); session.WireTerrainPostPopGraph();
        session.BuildDamageOwnerWorldDevices((_, _) => throw new InvalidOperationException("AI 없는 소유자 로그"));
    }
    /// <summary>설치는 현재값을 보존하고 실제 중복 회복 Form들을 같은 Host/Kernel에서 모두 취소한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void PriestDamageUsesSameWorldAndCancelsEveryCurrentRecovery()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session;
        PreparePriestDamageScene(scene);
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount;
        session.BuildPriestDamageWorldDevices(); Assert.Same(session.Pool, session.WorldPriestDamage.Pool); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount);
        Assert.IsAssignableFrom<IPriestDependentHost>(session.WorldDependencies); Assert.Throws<InvalidOperationException>(() => session.BuildPriestDamageWorldDevices());
        int priest = PlacePriest(session, scene.Types, 0, 9), maximum = session.Reward.MaxHitPoints(priest); RawHp(session, priest, maximum);
        // 같은 사건이 여러 번 붙어 있어도 첫 항목을 반복 찾아 실제 Form을 전부 반납해야 한다.
        List<int> forms = [];
        foreach (uint ev in new uint[] { 0x25c, 0x25d, 0x25c, 0x25d }) forms.Add(session.PlayerProcesses.AddRegular(priest, ev, 0)!.Form());
        Assert.True(session.HitWorldPriest(priest, 10, 0, 0)); Assert.Equal(maximum - 10, session.PriestWorld.PriestState.CurrentHitPoints(priest));
        Assert.Null(session.PlayerProcesses.FindEvent(priest, 0x25c)); Assert.Null(session.PlayerProcesses.FindEvent(priest, 0x25d));
        // 기존 회복 사건602는 취소 대상604/605와 구별한다.
        Assert.NotNull(session.PlayerProcesses.FindEvent(priest, 602));
        // 취소된 모든 실제 Form 번호가 같은 풀의 빈 슬롯으로 돌아갔는지 확인한다.
        foreach (int form in forms) Assert.NotEqual(0, session.Pool.Slot(form)[11] & RawSidPool.FreeBit);
    }
    /// <summary>설치 뒤 바꾼 현재 코드 표와 defaultFrame을 원문 취소/실제 프레임 쓰기가 즉시 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void PriestDamageBorrowsCurrentFramesAndDefaultRatherThanSnapshot()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session;
        PreparePriestDamageScene(scene); session.BuildPriestDamageWorldDevices();
        int priest = PlacePriest(session, scene.Types, 0, 9); RawHp(session, priest, session.Reward.MaxHitPoints(priest));
        session.WorldFrames[158] = new RiftTypeFrames([new((byte)'A', 0, 0, 0), new((byte)'K', 0, 0, 0), new((byte)'A', 0, 0, 0)]);
        scene.Types[158].DefaultFrame = 2; BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(priest)[36..], 1);
        int form = session.PlayerProcesses.AddRegular(priest, 0x25c, 0)!.Form(); Assert.Null(session.PlayerProcesses.FindEvent(priest, 0x25d));
        Assert.True(session.HitWorldPriest(priest, 0, 0, 0)); Assert.Null(session.PlayerProcesses.FindEvent(priest, 0x25c)); Assert.NotEqual(0, session.Pool.Slot(form)[11] & RawSidPool.FreeBit); Assert.Equal(2, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(priest)[36..]));
    }
    /// <summary>실제 HP setter의 공간 전환·연소 생성 뒤 같은 감시 쌍 통지/제거와 HP1 반환을 확인한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void PriestDamageAtOneUsesActualSpaceBurningAndDependencyHost()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session;
        PreparePriestDamageScene(scene); session.BuildPriestDamageWorldDevices();
        int priest = PlacePriest(session, scene.Types, 0, 9), anchor = session.BuildPlayerWorldHooks().Create!(70, 2); int maximum = session.Reward.MaxHitPoints(priest); RawHp(session, priest, maximum);
        scene.Types[158].DamageEffect = 1; var observer = new UpgradeDependencyObserver(); session.PlayerProcesses.Attach(observer, 47, anchor, 0x10); DependFormPair pair = session.WorldDependencies.Create(priest, observer.Form());
        Assert.False(session.HitWorldPriest(priest, maximum + 1, 0, 0)); Assert.Equal(1, session.PriestWorld.PriestState.CurrentHitPoints(priest)); Assert.Equal(0, session.Pool.Slot(priest)[11] & RawSidPool.VoidBit); Assert.Equal(1, session.WorldBurning.Size);
        Assert.Equal(new[] { (2u, (uint)pair.WatchedForm, (uint)priest) }, observer.Notices); Assert.False(session.WorldDependencies.Has(priest, observer.Form())); Assert.NotEqual(0, session.Pool.Slot(pair.WatchedForm)[11] & RawSidPool.FreeBit); Assert.NotEqual(0, session.Pool.Slot(pair.WatcherForm)[11] & RawSidPool.FreeBit);
    }
    /// <summary>공통 Host 또는 Player 반납 뒤에는 이전 본체를 보관한 caller도 실제 효과를 실행할 수 없다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void PriestDamageRejectsBothWorldRetirementPaths(bool players)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session;
        PreparePriestDamageScene(scene); session.BuildPriestDamageWorldDevices();
        int priest = PlacePriest(session, scene.Types, 0, 9); RawPriestDamage borrowed = session.WorldPriestDamage;
        if (players) session.ReleasePlayerRecordViews(); else session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => session.WorldPriestDamage); Assert.Throws<ObjectDisposedException>(() => session.HitWorldPriest(priest, 0, 0, 0)); Assert.Throws<ObjectDisposedException>(() => session.BuildPriestDamageWorldDevices()); Assert.Throws<ObjectDisposedException>(() => borrowed.Hit(priest, 0, 0, 0));
    }
}
