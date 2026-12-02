using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 게임 배치 준비가 농지 전용 파이프라인이 아닌 실제 생성자로 돌아가는지 검증한다.
namespace Netstorm.Client.Tests;

// H-1f1b23a Placement 준비를 검사한다. 2026-12-02 H-1f1b23에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>배치 준비가 실제 Native 공장·풀·소유자로 정상 복귀하고 농지 파이프라인을 빌리지 않는다. 2026-12-02 H-1f1b23에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePlacementPreparationUsesRealConstructorNotFarmPipeline()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        var owner = PrepareConstructionFailure(scene);
        Assert.False(session.ConstructionFailureWorldReady);
        Assert.False(session.ConstructionPlaceWorldReady);
        Assert.Throws<InvalidOperationException>(() => session.WorldConstructionPlace);
        // 농지 전용 파이프라인은 실제 게임 배치 경로에서 빌리지 않는다.
        Assert.Throws<InvalidOperationException>(() => session.FarmPipeline);
        session.BuildConstructionFailureWorldDevices(owner);
        var foreign = new ClientConstructionGlobals(scene.Surface.Storage, new GameRandom(9), () => 0);
        // 같은 장기 owner가 아니면 배치 결합을 거부한다. 실제 배치 설치 전에 확인한다.
        Assert.Throws<ArgumentException>(() => session.BuildConstructionPlaceWorldDevices(foreign, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") }));
        session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") });
        Assert.True(session.ConstructionFailureWorldReady);
        Assert.True(session.ConstructionPlaceWorldReady);
        Assert.Same(session.Pool, session.WorldConstructionPlace.Pool);
        // 실제 게임 배치 파이프라인은 같은 장기 owner에서 한 번 준비되어 매번 다시 만들지 않는다.
        Assert.Same(owner.PlacementPipeline(), owner.PlacementPipeline());
        Assert.Throws<InvalidOperationException>(() => session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") }));
        Assert.True(session.ConstructionPlaceWorldReady);
    }
}
