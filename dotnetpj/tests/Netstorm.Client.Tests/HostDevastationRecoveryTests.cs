// Devastation 설치의 실패 접두가 주문 장치만 되돌리고 원본 오류를 유지하는지 창 없이 검증한다.
using System.Runtime.Versioning;
using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostPriestWorldLiveTests 형식이 있다.
namespace Netstorm.Client.Tests;

// H-1f3a4a 실패 접두를 검사한다. 2026-12-07 H-1f3a4a에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 실제 지진 진단으로 주문 상태를 준비한다.</summary>
    private static void PrepareDevastationStatus(HostSession session)
    {
        session.BuildBombStatusWorldDevices((expression, file, line) => throw new InvalidOperationException($"Devastation 상태 진단:{expression} {file}:{line}"));
    }

    /// <summary>부분 설치는 같은 세션의 주문 장치만 되돌리고 다시 준비할 수 있다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void DevastationReleaseUnwindsPartialInstallForRetry()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        session.BuildBombTreasonWorldDevices();
        Assert.Throws<InvalidOperationException>(() => session.BuildBombTreasonWorldDevices());
        session.ReleaseNativeDevastationWorld();
        PrepareDevastationStatus(session); session.BuildBombTreasonWorldDevices();
    }

    /// <summary>설치 전 반납은 실패하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void DevastationReleaseWithoutInstallIsHarmless()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        session.ReleaseNativeDevastationWorld();
        PrepareDevastationStatus(session); session.BuildBombTreasonWorldDevices();
        session.ReleaseNativeDevastationWorld();
    }

    /// <summary>세션 없는 Devastation 준비는 설치 전에 거부한다.</summary>
    [Fact]
    public void DevastationPrepareWithoutSessionFailsBeforeInstall()
    {
        using var game = MinimalUserSelectionGame();
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeDevastationWorld());
    }
}
