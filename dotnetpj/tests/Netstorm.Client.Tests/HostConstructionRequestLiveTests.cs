using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Session의 전체 건설 요청·현재 배치·확정을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 요청 본체가 실제 Client와 World를 빌리는 경계다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 전역을 초기화하지 않고 준비하며 선택한 현재 섬 역할을 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionRequestPreparationUsesCurrentOwners()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var owner = PrepareConstructionConfirm(scene, () => { }, new()); uint free = session.Pool.FreeCount, random = session.Game.State(); int processes = session.Kernel.Size(); byte[] players = session.PlayerRecords.ToArray();
        Assert.Throws<ArgumentException>(() => session.BuildConstructionRequestWorldDevices(new(scene.Surface.Storage, session.Game, scene.Surface.WallSeconds))); session.BuildConstructionRequestWorldDevices(owner);
        Assert.Same(session.Pool, session.WorldConstructionRequest.Pool); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(processes, session.Kernel.Size()); Assert.Equal(players, session.PlayerRecords);
        uint original = session.BridgeState.IslandType; session.BridgeState.IslandType = 96; Assert.Equal(96u, session.WorldConstructionRequestState.CurrentIslandType()); session.BridgeState.IslandType = original;
        scene.Surface.Storage.OwnerMode.Fort = true; session.WorldGlobals.Editor = 0; Assert.True(session.WorldConstructionRequestState.CurrentEditor()); scene.Surface.Storage.OwnerMode.Fort = false; session.WorldGlobals.Editor = 1; Assert.False(session.WorldConstructionRequestState.CurrentEditor()); session.WorldGlobals.Editor = 0;
        Assert.Throws<InvalidOperationException>(() => session.BuildConstructionRequestWorldDevices(owner));
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldConstructionRequest);
    }
    /// <summary>실제 배치 검증 뒤 기존 공장·방송·통지로 건물을 놓는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionRequestUsesActualPlacementAndConfirmation()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; int refreshes = 0; var owner = PrepareConstructionConfirm(scene, () => refreshes++, new()); session.BuildConstructionRequestWorldDevices(owner); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        session.Gameplay.Authority.Server = true; session.Gameplay.Authority.Boss = true; session.MissionPlayer.BattleOwner = 1; session.GameAux.MissionSettings[1] = 1; session.GameAux.ConstructionDisplaceGenusBox.Value = 0; scene.Surface.Storage.Types[85].Flags1 &= ~0x400u;
        Assert.True(owner.MayPlace(new(85, 0, 50, 60, 0, 1, 0))); Assert.True(session.RequestWorldConstruction(new(85, 50, 60, 1, 0, 0, 1, 0, 0, 0))); Assert.Equal(1, refreshes);
        int sid = Assert.Single(Enumerable.Range(5, session.Pool.Capacity - 5), id => session.Pool.Slot(id)[10] == 85 && (session.Pool.Slot(id)[11] & 7) == 0); Assert.Equal(1, session.Pool.Slot(sid)[34]);
    }
}
