using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Core.Original;

// 늦게 설치된 힐 버스트 정기도 실제 Kernel의 최외곽 오류 기록을 지난다.
namespace Netstorm.Client.Tests;

/// <summary>공유 Host에서 후속 정기와 진단의 순서와 원 예외를 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>Kernel 뒤 힐을 설치해도 힐 버스트의 예외가 같은 최외곽 기록에 도달한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void LateHealingBurstFailureStillReachesKernelLog()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(deferHealing: true);
        PrepareKernelRegistration(scene);
        var session = scene.Session; var logs = new List<string>();
        session.BuildKernelWorldDevices((_, message) => logs.Add(message));
        session.BuildBombHealingWorldDevices();
        int sid = session.BuildPlayerWorldHooks().Create!(70, 2);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x502cf0); raw[10] = 255;
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => session.PlayerProcesses.Regular()!(sid, 99, 1, .1f));
        Assert.Contains("TYPE 범위", error.Message);
        Assert.Contains($"SID{sid} TYPE255 VT00502cf0 event99", Assert.Single(logs));
    }
}
