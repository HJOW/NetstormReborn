using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 같은 실제 Host 공간과 경로의 운반체 회피를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 이동 장치와 회피의 설치·효과·수명을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>회피가 같은 사제 경로를 시작하고 깊이와 경로 교체를 보존한다.</summary>
    [Fact]
    public void CarrierEscapeStartsAndReplacesActualPriestPath()
    {
        var (session, _, priest, _, packets) = MotionScene();
        Assert.Throws<InvalidOperationException>(() => session.EscapeWorldCarrier(priest, .5f, 2));
        session.BuildCarrierEscapeWorldDevices();
        Assert.Throws<InvalidOperationException>(() => session.BuildCarrierEscapeWorldDevices());
        Assert.Equal(1001u, session.EscapeWorldCarrier(priest, .5f, 2));
        RawPathRuntime first = Assert.IsType<RawPathRuntime>(session.CurrentPathRuntime(priest));
        Assert.Equal(1, first.MoveAwayDepth); Assert.NotEmpty(packets);
        Assert.Equal(1001u, session.EscapeWorldCarrier(priest, .5f, 2));
        RawPathRuntime second = Assert.IsType<RawPathRuntime>(session.CurrentPathRuntime(priest));
        Assert.NotSame(first, second); Assert.Equal(2, second.MoveAwayDepth);
        session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => session.EscapeWorldCarrier(priest, .5f, 2));
    }
    /// <summary>제품 Motion 효과의 회피도 같은 현재 경로 생성기와 깊이를 사용한다.</summary>
    [Fact]
    public void MotionRootCarrierEscapeUsesSameActualPath()
    {
        var (session, _, priest, _, _) = MotionScene();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        HostMotionEffects effects = session.BuildMotionRootEffects(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        Assert.Throws<InvalidOperationException>(() => effects.Carrier.Escape!(priest, .5f, 2));
        session.BuildCarrierEscapeWorldDevices();
        Assert.Equal(1001u, effects.Carrier.Escape!(priest, .5f, 2));
        Assert.Equal(1, Assert.IsType<RawPathRuntime>(session.CurrentPathRuntime(priest)).MoveAwayDepth);
        session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => effects.Carrier.Escape!(priest, .5f, 2));
    }
}
