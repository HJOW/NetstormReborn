using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Core.Original;

// Kernel 뒤 치유와 주문 정기를 모두 설치해도 양쪽 실패가 기록되는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>제품의 뒤늦은 두 정기와 최외곽 오류 기록의 결합을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>공유 세션에서 두 실제 정기 분기의 예외가 각각 원문 진단을 지난다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void KernelLogsBothLateHealingAndLateBombRegular()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(deferHealing: true);
        PrepareBombEffect(scene); scene.Surface.BindNativeBombDevices(); _ = PrepareGemReward(scene);
        var session = scene.Session; var messages = new List<string>();
        session.BuildKernelWorldDevices((_, message) => messages.Add(message));
        session.BuildBombHealingWorldDevices(); session.BuildBombRegularWorldDevices();
        int burst = session.BuildPlayerWorldHooks().Create!(70, 2);
        Span<byte> raw = session.Pool.AllocatedBytes(burst);
        BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x502cf0); raw[10] = 255;
        Assert.Throws<ArgumentOutOfRangeException>(() => session.PlayerProcesses.Regular()!(burst, 99, 1, .1f));
        Assert.Contains($"SID{burst} TYPE255 VT00502cf0 event99", Assert.Single(messages));
        int parent = ActivationParent(scene, 0x502370);
        uint count = checked((uint)(scene.Surface.Storage.BombCastTimes()[session.Pool.Slot(parent)[10]] * 20 + 20));
        Assert.Throws<InvalidOperationException>(() => session.PlayerProcesses.Regular()!(parent, 99, count, .1f));
        Assert.Equal(2, messages.Count); Assert.Contains($"SID{parent} TYPE{session.Pool.Slot(parent)[10]} VT00502370 event99", messages[1]);
    }
}
