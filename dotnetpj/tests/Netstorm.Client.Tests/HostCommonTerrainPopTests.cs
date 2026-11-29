using Netstorm.Core.Original;

// 실제 Native 공통 Pop과 지형 Pop이 같은 현재 접두/Graph/장부를 실행하는지 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>Editor Objects가 사용하는 공통 Pop을 기존 완료 지형 부모와 같은 실제 입력으로 대조한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>섬/표면의 생성 접두와 Graph를 공통 Pop에서도 실행하고 원시 슬롯·Graph·장부·섬 상태가 지형 Pop과 같아야 한다.</summary>
    [Theory]
    [InlineData(97u)] [InlineData(94u)]
    public void NativeCommonPopMatchesActualTerrainPrefixAndGraph(uint type)
    {
        var (common, commonTypes, commonSurface) = WorldDeletionRootScene(sharedNative: true);
        var (terrain, terrainTypes, terrainSurface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(common); EditorObjectModes(terrain);
            common.WireTerrainPostPopGraph(); terrain.WireTerrainPostPopGraph();
            common.SetWorldLoadingDepth(1); terrain.SetWorldLoadingDepth(1);
            // 공통 Pop이 현재 Player에서 읽는 로컬 소유자를 지형 입력에도 똑같이 준비한다.
            common.TerrainBookkeeping.LocalOwner = 1; terrain.TerrainBookkeeping.LocalOwner = 1;
            TerrainStampHooks commonStamp = common.BuildTerrainStampHooks(commonTypes), terrainStamp = terrain.BuildTerrainStampHooks(terrainTypes);
            int left = commonStamp.Create!(type, 1), right = terrainStamp.Create!(type, 1); Assert.Equal(left, right);
            common.PopWorldObject(left, 50, 60, 0x61); terrainStamp.Pop!(right, 50, 60, 0x61);
            Assert.Equal(terrain.Pool.Slot(right).ToArray(), common.Pool.Slot(left).ToArray());
            Assert.Equal(terrain.Graph.Records, common.Graph.Records);
            Assert.NotEqual(byte.MaxValue, common.Pool.Slot(left)[30]);
            Assert.Equal(terrain.TotalMade.GlobalCounts, common.TotalMade.GlobalCounts);
            Assert.Equal(terrain.TotalMade.LocalCounts, common.TotalMade.LocalCounts);
            Assert.Equal(terrain.IslandRecords, common.IslandRecords);
            Assert.Equal(terrain.IslandChanged, common.IslandChanged); Assert.Equal(terrain.IslandRevision, common.IslandRevision);
            Assert.Equal(terrain.TerrainBookkeeping.Depth, common.TerrainBookkeeping.Depth);
            Assert.Equal(terrainSurface.Storage.LoadingDepth, commonSurface.Storage.LoadingDepth);
            Assert.False(common.NativeLoaded); Assert.False(terrain.NativeLoaded);
        }
        finally { common.ReleasePlayerRecordViews(); terrain.ReleasePlayerRecordViews(); }
    }
}
