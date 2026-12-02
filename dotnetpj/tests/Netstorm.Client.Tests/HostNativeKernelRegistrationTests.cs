using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 공유 Kernel/Host의 초기 등록·현재 정기 실패·반납 범위를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>초기 독립 세션 검사0.894를 실제 Native 준비/공유 수명으로 확장한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>최종 등록 전에 같은 실제 주문/보상 후단을 준비한다.</summary>
    private static void PrepareKernelRegistration(BombStrikeContext scene)
    {
        PrepareBombRegular(scene); _ = PrepareGemReward(scene);
    }
    /// <summary>등록은 현재 사슬·공유 프로세스/시계·난수/Player를 유지하며 이번 Session만 반납한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeKernelRegistrationPreservesSharedHostAndForeignProcess()
    {
        using var scene = new BombStrikeContext(); PrepareKernelRegistration(scene); HostSession session = scene.Session; var foreign = new BaseProcess(); uint foreignPid = session.Kernel.Add(foreign), random = session.Game.State(), free = session.Pool.FreeCount; byte[] players = session.PlayerRecords.ToArray(); double now = session.PlayerProcessClock.Now; int count = session.Kernel.Size(); var messages = new List<string>();
        Assert.False(session.NativeKernelRegistered); session.BuildKernelWorldDevices((_, text) => messages.Add(text)); Assert.True(session.NativeKernelRegistered); Assert.Same(session.PlayerProcesses, scene.Surface.Processes.Host()); Assert.Same(session.Kernel, scene.Surface.Processes.Kernel());
        Assert.Equal(count, session.Kernel.Size()); Assert.Equal(foreignPid, session.Kernel.Find(foreign)); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(players, session.PlayerRecords); Assert.Equal(now, session.PlayerProcessClock.Now); Assert.Empty(messages);
        Assert.Throws<InvalidOperationException>(() => session.BuildKernelWorldDevices((_, _) => { })); session.ReleasePlayerRecordViews(); Assert.False(session.NativeKernelRegistered); Assert.Same(foreign, session.Kernel.Get(foreignPid)); Assert.Same(session.PlayerProcesses, scene.Surface.Processes.Host()); session.Kernel.Remove(foreignPid);
    }
    /// <summary>등록 전 실제 보상 후단이 없으면 Kernel/난수/풀을 변경하지 않고 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeKernelRegistrationRequiresActualPreparedRegularChain()
    {
        using var scene = new BombStrikeContext(); uint free = scene.Session.Pool.FreeCount, random = scene.Session.Game.State(); int count = scene.Session.Kernel.Size();
        Assert.Throws<InvalidOperationException>(() => scene.Session.BuildKernelWorldDevices((_, _) => { })); Assert.False(scene.Session.NativeKernelRegistered); Assert.Equal(free, scene.Session.Pool.FreeCount); Assert.Equal(random, scene.Session.Game.State()); Assert.Equal(count, scene.Session.Kernel.Size());
    }
    /// <summary>선택된 실제 Native 실패의 현재 SID/TYPE/VT·사건/비트 payload와 원 예외를 보존한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void NativeKernelRegistrationReportsCurrentRegularAndPreservesFailure(bool failingLog)
    {
        using var scene = new BombStrikeContext(); PrepareKernelRegistration(scene); var session = scene.Session; int parent = ActivationParent(scene, 0x502370); var messages = new List<(int Level, string Text)>();
        uint count = checked((uint)(scene.Surface.Storage.BombCastTimes()[session.Pool.Slot(parent)[10]] * 20 + 20));
        RegularHandler previous = session.PlayerProcesses.Regular()!; Exception expected = Assert.Throws<InvalidOperationException>(() => previous(parent, 99, count, .1f));
        session.BuildKernelWorldDevices((level, text) => { messages.Add((level, text)); if (failingLog) throw new IOException("진단 출력 중단"); });
        Exception actual = Assert.Throws<InvalidOperationException>(() => session.PlayerProcesses.Regular()!(parent, 99, count, .1f)); Assert.Equal(expected.Message, actual.Message); var message = Assert.Single(messages); Assert.Equal(0x1d, message.Level); Assert.Contains($"SID{parent} TYPE{session.Pool.Slot(parent)[10]} VT00502370 event99 count{count} payload3dcccccd", message.Text); Assert.Contains(" raw42=", message.Text); Assert.False(session.Gameplay.Borrowed()); Assert.Equal(0, session.WorldBombSearchReservations);
    }
}
