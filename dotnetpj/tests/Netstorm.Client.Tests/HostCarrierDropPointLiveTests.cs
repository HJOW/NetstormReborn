using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// Native Drop 좌표가 현재 장기 세계 크기와 실제 전체 배치·중심을 사용하는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>독립 Farm 배치나 고정 중심 없이 같은 제품 장치의 좌표/수명을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 실제 총 중심과 첫 Client 배치/보상 owner를 준비한다.</summary>
    private static ClientConstructionGlobals PrepareCarrierDropPoint(BombStrikeContext scene)
    {
        scene.Session.BuildGunTargetWorldDevices(Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions); _ = PrepareGemReward(scene); return PrepareConstructionPlacement(scene);
    }
    /// <summary>조립이 현재 Player/풀/난수/Kernel과 장기 세계 크기를 보존하고 중복/다른 owner·반납 뒤 호출을 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierDropPointPreparationPreservesWorldAndLifetime()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldCarrierDropPoint); var owner = PrepareCarrierDropPoint(scene); session.Gameplay.WorldCells.Value = 192;
        byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int size = session.Kernel.Size();
        Assert.Throws<ArgumentException>(() => session.BuildCarrierDropPointWorldDevices(new(scene.Surface.Storage, session.Game, scene.Surface.WallSeconds))); session.BuildCarrierDropPointWorldDevices(owner);
        var body = session.WorldCarrierDropPoint; Assert.Same(session.Pool, body.Pool); Assert.Equal(192, session.WorldCarrierDropPointState.MapLimit); Assert.Equal(192, session.Gameplay.WorldCells.Value); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(size, session.Kernel.Size()); Assert.Throws<InvalidOperationException>(() => session.BuildCarrierDropPointWorldDevices(owner));
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldCarrierDropPoint); Assert.Throws<ObjectDisposedException>(() => body.FindFootprint(112, 0, 50, 60, 0, 0));
    }
    /// <summary>실제 주문 부류는 현재 총 중심을 Snap하고 지도 상한 관문을 별도로 추가하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierDropPointSpellUsesCurrentActualCenterAndSignedMapLimit()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareCarrierDropPoint(scene); session.BuildCarrierDropPointWorldDevices(owner); int parent = PlacePriest(session, scene.Types, 0, 9); uint type = (uint)Enumerable.Range(70, scene.Types.Count - 70).First(kind => (scene.Types[kind].Flags2 & 0x100) != 0);
        Assert.Equal(RawCarrierDropPoint.Snap(session.WorldGunTarget.Center(parent)), session.FindWorldCarrierDropPoint(parent, type)); LightningPosition(session, parent, 71.2f, 80.7f); session.Gameplay.WorldCells.Value = int.MinValue;
        Assert.Equal(RawCarrierDropPoint.Snap(session.WorldGunTarget.Center(parent)), session.FindWorldCarrierDropPoint(parent, type)); Assert.Equal(int.MinValue, session.WorldCarrierDropPointState.MapLimit); Assert.Throws<ArgumentOutOfRangeException>(() => session.FindWorldCarrierDropPoint(parent, 0x1000009e));
    }
    /// <summary>실제 도장의 지면/현재 Player와 전체 Canon 배치를 사용하고 실패점도 같은 상태에서 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeCarrierDropPointFootprintUsesActualFullPlacementAndFailurePoint()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareCarrierDropPoint(scene); session.BuildCarrierDropPointWorldDevices(owner); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        Assert.True(owner.MayPlace(new(112, 0, 50, 60, 0, 0, 0))); uint random = session.Game.State(), free = session.Pool.FreeCount; int size = session.Kernel.Size();
        Assert.Equal((50f, 60f), session.FindWorldCarrierDropFootprint(112, 0, 50, 60, 0, 0)); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(size, session.Kernel.Size());
        session.WorldCarrierDropPointState.InvalidPoint = (-7.25f, -8.5f); Assert.False(owner.MayPlace(new(112, 0, 0, 0, 0, 0, 0))); Assert.Equal((-7.25f, -8.5f), session.FindWorldCarrierDropFootprint(112, 0, 0, 0, 0, 0));
    }
}
