using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 Native World의 건설 Builder 준비와 실제 기준점·경로를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 게임 창 없이 같은 실제 생성기와 에너지·경로를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 Builder의 선행 장치를 제품과 같은 순서로 준비한다.</summary>
    [SupportedOSPlatform("windows")]
    private static ClientConstructionGlobals PrepareNativeBuilder(BombStrikeContext scene)
    {
        var owner = PrepareConstructionFailure(scene); PrepareDudeMotion(scene); var session = scene.Session;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildNativeEnergyWorldDevices(definitions); session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new()
        {
            SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"),
            TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"),
            Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소"),
        });
        return owner;
    }
    /// <summary>준비는 기존 상태를 유지하고 기준점이 없으면 생성 없이 5를 반환하며 반납 뒤 이전 몸체도 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBuilderPreparationAndMissingAnchorPreserveWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareNativeBuilder(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        uint free = session.Pool.FreeCount, random = session.Game.State(); int processes = session.Kernel.Size(); byte[] players = session.PlayerRecords.ToArray();
        Assert.Throws<ArgumentException>(() => session.BuildConstructionBuilderWorldDevices(new(scene.Surface.Storage, session.Game, scene.Surface.WallSeconds), definitions));
        session.BuildConstructionBuilderWorldDevices(owner, definitions); RawConstructionBuilder body = session.WorldConstructionBuilder;
        Assert.Same(session.Pool, body.Pool); Assert.Equal(0x50444200u, session.BuilderApproachMask.Value);
        Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(processes, session.Kernel.Size()); Assert.Equal(players, session.PlayerRecords);
        Assert.Throws<InvalidOperationException>(() => session.BuildConstructionBuilderWorldDevices(owner, definitions));
        int target = session.BuildPlayerWorldHooks().Create!(85, 0); LightningPosition(session, target, 54, 60); free = session.Pool.FreeCount;
        Assert.Equal(5, body.Move(1, target, 0, 0)); Assert.Equal(free, session.Pool.FreeCount);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => body.Move(1, target, 0, 0)); Assert.Throws<ObjectDisposedException>(() => session.WorldConstructionBuilder);
    }

    /// <summary>Teleport 표시 후처리가 없을 때 실제 생성 접두를 유지하고 경로 성공으로 취급하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBuilderPreservesCreatedPrefixWhenTeleportPostPopIsMissing()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareNativeBuilder(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.BuildConstructionBuilderWorldDevices(owner, definitions); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); StampDudeMotionGround(scene);
        int anchor = scene.Surface.Storage.Hash.Cell(0, 50, 60); Assert.NotEqual(0, anchor);
        session.Pool.AllocatedBytes(anchor)[34] = 1; scene.Surface.Storage.PostPopState.OwnerFactories[1].Append(anchor);
        scene.Surface.Storage.Types[85].Flags2 |= 6; scene.Surface.Storage.Types[85].FootX = 1; scene.Surface.Storage.Types[85].FootY = 1;
        int target = session.BuildPlayerWorldHooks().Create!(85, 0); LightningPosition(session, target, 54, 60);
        Assert.Equal((uint)anchor, owner.LocateAnchor(1, 85, 54, 60)); int builder = session.Pool.FirstFree(true); session.PlayerProcessClock.Now = 10;
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.WorldConstructionBuilder.Move(1, target, 0, 0));
        Assert.Contains("Teleport 선택 생성 접두 미연결", error.Message); Assert.Equal(session.PathStartState.TeleportType, session.Pool.Slot(builder)[10]); Assert.Equal(1, session.Pool.Slot(builder)[34]);
        Assert.Null(session.CurrentPathRuntime(builder));
    }
}
