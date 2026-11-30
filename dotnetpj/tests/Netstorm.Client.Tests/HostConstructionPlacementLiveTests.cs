using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Core.Original;

// 실제 Native 풀/자산/Player를 빌린 전체 게임 배치와 현재 장기 상태를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>농지 적재용 사본 없이 실제 전체 배치를 준비하고 World 없는 현재 호출도 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 첫 Client 보상 owner에 실제 Player backing과 전체 게임 배치만 준비한다.</summary>
    private static ClientConstructionGlobals PrepareConstructionPlacement(BombStrikeContext scene)
    {
        scene.Surface.BindNativeGemRewardDevices(scene.Session.Game); var owner = scene.Surface.Construction; owner.BindPlayerBounds(scene.Session.Gameplay); _ = owner.PlacementPipeline(); return owner;
    }
    /// <summary>전체 조립은 현재 Player/풀·시계/난수·Kernel을 보존하고 같은 장기 Canon 진단을 빌린다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionPlacementPreparationPreservesActualOwners()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int processes = session.Kernel.Size(); double time = session.ProcessTime.Value;
        var owner = PrepareConstructionPlacement(scene); Assert.Same(owner.PlacementPipeline(), owner.PlacementPipeline()); Assert.Same(session.Pool, owner.PlacementPipeline().Pool);
        Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(processes, session.Kernel.Size()); Assert.Equal(time, session.ProcessTime.Value);
        Assert.Same(scene.Surface.Storage.PlacementAssets().Geometry.DecoderDiagnostics, owner.PlacementState().Geometry.DecoderDiagnostics); Assert.NotSame(scene.Surface.Storage.PlacementAssets().Geometry.PatternTypes, owner.PlacementState().Geometry.PatternTypes);
        Assert.Equal(1u, owner.PlacementAnchor().GraphReady); Assert.Equal(1u, owner.PlacementState().Permission.UseAlliances); Assert.NotSame(session.SidLists.Outposts, owner.PlacementAdditional());
    }
    /// <summary>현재 전체 전역을 매 요청 읽고 원문 강제 허용 관문에서만 픽셀/후반 검사를 건너뛴다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionPlacementUsesCurrentPlayerAlliancesModesAndPatternRoles()
    {
        using var scene = new BombStrikeContext(); var owner = PrepareConstructionPlacement(scene); var session = scene.Session; var state = owner.PlacementState();
        session.GameAux.MissionSettings[1] = 0x80000000; session.Gameplay.Player.BattleOwner = 2; session.Gameplay.World.Editor = 7; session.Gameplay.PlayerRecords.Alliances[4 * 9 + 2] = 0x80000002;
        owner.PlacementAnchor().GraphReady = 0; session.Gameplay.FullDeckBox.Value = 0x80000001; session.Gameplay.Authority.Server = false; session.GameAux.ConstructionDisplaceGenusBox.Value = 0xfedcba98;
        session.GameAux.WindBlockerTypeBox.Value = 141; BinaryPrimitives.WriteUInt32LittleEndian(scene.Surface.Storage.Islands.Records, 8); state.Placement.BlockedRelation = 99;
        Assert.True(owner.MayPlace(new(152, 152, 0, 0, 0, 2, 1))); Assert.Equal(0u, state.Placement.BlockedRelation); Assert.Equal(2, state.Placement.LocalPlayer); Assert.Equal(7u, state.Permission.Editor); Assert.Equal(0u, state.Permission.GraphReady);
        Assert.Equal(0x80000002u, state.Permission.Alliances[4 * 9 + 2]); Assert.Equal(state.Permission.Alliances, state.Preview.Alliances); Assert.Equal(0u, state.Collision.ClientMode); Assert.Equal(0xfedcba98u, state.Collision.ReadIgnoredGenus()); Assert.Equal(141u, state.Geometry.PatternTypes[7]); Assert.Equal(8u, state.Relations.IslandCount); Assert.Equal(0x80000001u, state.Anchor.IgnoreRestrictionsValue);
        session.Gameplay.FullDeckBox.Value = 0; Assert.Equal(0u, state.Anchor.IgnoreRestrictionsValue); session.GameAux.MissionSettings[1] = 0; Assert.False(owner.MayPlace(new(152, 152, 0, 0, 0, 2, 1)));
        session.Gameplay.PlayerRecords.Alliances[4 * 9 + 2] = 0; session.Gameplay.World.Editor = 0; owner.PlacementAnchor().GraphReady = 1; session.Gameplay.Authority.Server = true; session.GameAux.WindBlockerTypeBox.Value = 142;
        _ = owner.MayPlace(new(152, 152, 0, 0, 0, 2, 1)); Assert.Equal(0u, state.Permission.Alliances[4 * 9 + 2]); Assert.Equal(0u, state.Permission.Editor); Assert.Equal(1u, state.Permission.GraphReady); Assert.Equal(1u, state.Collision.ClientMode);
    }
    /// <summary>실제 자산 기하/미리보기/지형이 빈 월드 배치를 거부하고 현재 강제 옵션만 허용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionPlacementRunsActualCanonAndTerrainOnVoid()
    {
        using var scene = new BombStrikeContext(); var owner = PrepareConstructionPlacement(scene); var session = scene.Session; session.GameAux.MissionSettings[1] = 0;
        Assert.False(owner.MayPlace(new(152, 152, 50, 60, 0, 1, 1))); Assert.False(owner.PlacementState().Terrain.GroundComplete);
        session.GameAux.MissionSettings[1] = 1; Assert.True(owner.MayPlace(new(152, 152, 50, 60, 0, 1, 1))); session.GameAux.MissionSettings[1] = 0; Assert.False(owner.MayPlace(new(152, 152, 50, 60, 0, 1, 1)));
        Assert.Throws<ArgumentException>(() => owner.MayPlace(new(0, 0, 50, 60, 0, 1, 1))); Assert.Throws<ArgumentException>(() => owner.MayPlace(new(152, 152, float.NaN, 60, 0, 1, 1)));
    }
    /// <summary>Session 반납 뒤에도 같은 Client의 추가목록/상태/현재 옵션으로 World 없는 원문 호출을 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionPlacementSurvivesSessionReleaseWithoutHoldingItsRuntime()
    {
        using var scene = new BombStrikeContext(); var owner = PrepareConstructionPlacement(scene); var pipeline = owner.PlacementPipeline(); var list = owner.PlacementAdditional(); list.Entries = [17, 23]; list.Count = 2; owner.PlacementAnchor().GraphReady = 0;
        scene.Session.ReleasePlayerRecordViews(); scene.Session.GameAux.MissionSettings[1] = 1; scene.Session.Gameplay.World.Editor = 9;
        Assert.True(owner.MayPlace(new(152, 152, 0, 0, 0, 1, 1))); Assert.Equal(9u, owner.PlacementState().Permission.Editor); Assert.Equal(0u, owner.PlacementAnchor().GraphReady); Assert.Same(list, owner.PlacementAdditional()); Assert.Equal(new uint[] { 17, 23 }, list.Items().ToArray()); Assert.Same(pipeline, owner.PlacementPipeline()); Assert.False(scene.Session.Gameplay.Borrowed());
    }
}
