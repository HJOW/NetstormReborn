using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 게임 Builder 준비가 같은 실제 Session의 에너지·취소·배치·Builder 본체를 잇는지 검증한다.
namespace Netstorm.Client.Tests;

// H-1f1b23c Builder 실제 설치를 검사한다. 2026-12-02 H-1f1b23에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>Builder 준비가 실제 에너지·취소·배치 위에서 같은 실제 Builder 본체로 정상 복귀한다. 2026-12-02 H-1f1b23에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBuilderPreparationUsesRealDevicesAndSameOwner()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        var owner = PrepareConstructionFailure(scene);
        PrepareDudeMotion(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildNativeEnergyWorldDevices(definitions);
        session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") });
        // 같은 장기 owner가 아니면 Builder 결합을 거부한다. 실제 설치 전에 확인한다.
        var foreign = new ClientConstructionGlobals(scene.Surface.Storage, new GameRandom(9), () => 0);
        Assert.Throws<ArgumentException>(() => session.BuildConstructionBuilderWorldDevices(foreign, definitions));
        session.BuildConstructionBuilderWorldDevices(owner, definitions);
        RawConstructionBuilder body = session.WorldConstructionBuilder;
        Assert.Same(session.Pool, body.Pool);
        // 기준점이 없으면 생성 없이 5를 돌려준다.
        int target = session.BuildPlayerWorldHooks().Create!(85, 0);
        LightningPosition(session, target, 54, 60);
        Assert.Equal(5, body.Move(1, target, 0, 0));
        Assert.Throws<InvalidOperationException>(() => session.BuildConstructionBuilderWorldDevices(owner, definitions));
    }
}
