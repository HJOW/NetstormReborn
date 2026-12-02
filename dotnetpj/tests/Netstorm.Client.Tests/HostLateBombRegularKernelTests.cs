using System.Runtime.Versioning;
using Netstorm.Core.Original;

// Kernel이 먼저 설치된 뒤 주문 정기가 같은 오류 기록 안쪽으로 들어가는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 공유 Kernel과 주문 정기의 설치 순서를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>주문 정기보다 먼저 Kernel을 설치해도 뒤늦은 주문 오류를 기록한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void KernelCanPrecedeBombRegularAndLogsItsFailure()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        PrepareBombEffect(scene); scene.Surface.BindNativeBombDevices(); _ = PrepareGemReward(scene);
        var session = scene.Session; var messages = new List<string>();
        Assert.Throws<InvalidOperationException>(() => session.WorldBombRegular);
        session.BuildKernelWorldDevices((_, message) => messages.Add(message));
        session.BuildBombRegularWorldDevices();
        int parent = ActivationParent(scene, 0x502370);
        uint count = checked((uint)(scene.Surface.Storage.BombCastTimes()[session.Pool.Slot(parent)[10]] * 20 + 20));
        Assert.Throws<InvalidOperationException>(() => session.PlayerProcesses.Regular()!(parent, 99, count, .1f));
        Assert.Contains($"SID{parent} TYPE{session.Pool.Slot(parent)[10]} VT00502370 event99", Assert.Single(messages));
    }
}
