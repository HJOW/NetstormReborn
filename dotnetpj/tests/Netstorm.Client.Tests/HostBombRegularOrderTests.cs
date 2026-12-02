using System.Runtime.Versioning;
using Netstorm.Core.Original;

// 원문과 같이 효과 수신보다 주문 정기를 먼저 설치하는 순서를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 공유 Session에서 주문 정기와 효과 수신의 선후 관계를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>정기를 먼저 설치한 뒤 같은 실제 효과 수신과 Kernel 진단을 연결한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void BombRegularCanPrecedeEffectWithoutLosingKernelLogging()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        PrepareBombTargets(scene); scene.Session.BuildBombActivationWorldDevices();
        scene.Surface.BindNativeBombDevices(); _ = PrepareGemReward(scene);
        var session = scene.Session; var messages = new List<string>();
        session.BuildKernelWorldDevices((_, message) => messages.Add(message));
        session.BuildBombRegularWorldDevices();
        Assert.Throws<InvalidOperationException>(() => session.WorldBombEffect);
        scene.Audio.BindBombEffectWorld(session, Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions);
        Assert.Same(scene.Surface.Storage.BombRegular(), session.WorldBombRegular);
        int parent = ActivationParent(scene, 0x502370);
        uint count = checked((uint)(scene.Surface.Storage.BombCastTimes()[session.Pool.Slot(parent)[10]] * 20 + 20));
        Assert.Throws<InvalidOperationException>(() => session.PlayerProcesses.Regular()!(parent, 99, count, .1f));
        Assert.Contains($"SID{parent} TYPE{session.Pool.Slot(parent)[10]} VT00502370 event99", Assert.Single(messages));
    }
}
