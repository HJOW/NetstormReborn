using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Native 지면 위의 단일/지역 배치와 같은 장기 너겟 보충 경로를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 공장·현재 난수·소유권·Pop/후처리와 모드 지연을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>기존 실제 지형 stamp 경로로 지정한 한 칸 지면만 생성/등록한다.</summary>
    private static void NuggetGround(BombStrikeContext scene, float x = 50, float y = 60)
    {
        var stamp = scene.Session.BuildTerrainStampHooks(scene.Types); int ground = stamp.Create!(97, 1); stamp.SetOwner!(ground, 0);
        int frame = scene.Session.WorldFrames[97].Codes.Select((code, index) => (code, index)).First(entry => (entry.code.Flags & 4) == 0).index;
        BinaryPrimitives.WriteInt32LittleEndian(scene.Session.Pool.AllocatedBytes(ground)[36..], frame); stamp.Pop!(ground, x, y, 0x02000061); stamp.SetRegion!(ground, 0);
    }
    /// <summary>원문 단일 배치가 현재 지면을 판정하고 실제112 생성/HP/중립 owner/Pop·장기 정기를 실행한다.112에는 임의 프레임 플래그가 없어 공유 난수를 소비하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeNuggetSinglePlacementUsesActualFactoryOwnerPopAndSharedFrameRandom()
    {
        using var scene = new BombStrikeContext(); var owner = PrepareConstructionPlacement(scene); using var runtime = HostMissionRuntime.Create(scene.Session, scene.Surface.Storage); scene.Session.Gameplay.Authority.Boss = false; NuggetGround(scene); var local = new GameRandom(123); uint shared = scene.Session.Game.State();
        int sid = checked((int)owner.PlaceRandomSingle(local, new(112, 50, 60, -1, 0, 1))); Assert.True(sid > 1, $"sid={sid}; spot={scene.Surface.Storage.Spots[60 * 256 + 50]:x}; map={scene.Surface.Storage.Hash.BorrowEntries(0)[60 * 256 + 50]}; may={owner.MayPlace(new(112, 0, 50, 60, 0, 0, 0))}; ground={owner.PlacementState().Terrain.GroundComplete}; permission={owner.PlacementState().Terrain.Permission}; can={owner.PlacementState().Terrain.CanPlaceGround}; relation={owner.PlacementState().Placement.BlockedRelation}; foot={scene.Types[112].FootX},{scene.Types[112].FootY}; flags={scene.Types[112].Flags1:x},{scene.Types[112].Flags2:x}"); ReadOnlySpan<byte> raw = scene.Session.Pool.Slot(sid);
        Assert.Equal(112, raw[10]); Assert.Equal(0, raw[34]); Assert.Equal(50f, BinaryPrimitives.ReadSingleLittleEndian(raw[14..])); Assert.Equal(60f, BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); Assert.Equal(0, raw[11] & 7); Assert.Equal(123u, local.State()); Assert.Equal(shared, scene.Session.Game.State());
        Assert.NotNull(scene.Session.PlayerProcesses.FindEvent(sid, 0)); Assert.NotNull(scene.Session.PlayerProcesses.FindEvent(sid, 1)); Assert.Same(scene.Surface.IslandModes, owner.FinishOwnerState);
        scene.Session.GameAux.TerrainType = 96; scene.Session.GameAux.EdgeFarmType = 120; Assert.Equal(96u, owner.RandomPlacementState().ReadIslandType()); Assert.Equal(120u, owner.RandomPlacementState().ReadEdgeFarmType());
    }
    /// <summary>비권한 지역0 seed의 실제 반복 배치도 같은 Factory/Pop을 사용하고 게임 난수를 재설정하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeNuggetRegionBatchUsesSameActualSinglePlacement()
    {
        using var scene = new BombStrikeContext(); var owner = PrepareConstructionPlacement(scene); using var runtime = HostMissionRuntime.Create(scene.Session, scene.Surface.Storage); scene.Session.Gameplay.Authority.Boss = false; scene.Session.WorldGlobals.MissionPost = false; NuggetGround(scene);
        scene.Surface.Storage.Chunks.At(0, 0).Island = 0; scene.Surface.Storage.Chunks.At(0, 0).Record = [0, 0, 0, 7, 0, 0]; uint shared = scene.Session.Game.State();
        owner.PlaceBattleNuggets(new(50, 60, 51, 61), 1); int sid = Assert.Single(SummonLiveType(scene.Session, 112)); Assert.Equal(50f, BinaryPrimitives.ReadSingleLittleEndian(scene.Session.Pool.Slot(sid)[14..])); Assert.Equal(60f, BinaryPrimitives.ReadSingleLittleEndian(scene.Session.Pool.Slot(sid)[18..])); Assert.Equal(shared, scene.Session.Game.State());
    }
    /// <summary>실제 보충 부모가 같은 Bounds/현재 span에서 구한 위치로 실제 오벨리스크 하나를 만든다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeNuggetReplenishmentUsesActualBoundsSeedAndPlacement()
    {
        using var scene = new BombStrikeContext(); _ = PrepareGemReward(scene); var owner = PrepareConstructionPlacement(scene); using var runtime = HostMissionRuntime.Create(scene.Session, scene.Surface.Storage);
        scene.Session.Gameplay.Authority.Boss = true; scene.Session.WorldGlobals.MissionPost = false; scene.Session.WorldGlobals.Editor = 0; scene.Surface.Storage.OwnerMode.Fort = false; scene.Surface.Storage.OwnerMode.Battle = true; scene.Session.GameAux.WorldGeyserMargin = 0;
        byte[] record = [0, 0, 0, 0, 0, 0]; scene.Surface.Storage.Chunks.At(0, 0).Island = 0; scene.Surface.Storage.Chunks.At(0, 0).Record = record;
        var area = owner.PlayerBounds().OriginPlacement(record); int left = area.Left * 16 + 16, top = area.Top * 16 + 16, width = area.Right * 16 - left, height = area.Bottom * 16 - top; var expected = new GameRandom(RawFortFinishOwner.TimeSeed(scene.Surface.WallSeconds()));
        float y = top + (height > 0 ? expected.Next((uint)height) : 0), x = left + (width > 0 ? expected.Next((uint)width) : 0); NuggetGround(scene, x, y);
        var rewardRandom = new GameRandom(scene.Session.Game.State()); _ = rewardRandom.Next(10000); owner.ReplenishNuggets(); Assert.Equal(rewardRandom.State(), scene.Session.Game.State()); int sid = Assert.Single(SummonLiveType(scene.Session, 112)); Assert.Equal(x, BinaryPrimitives.ReadSingleLittleEndian(scene.Session.Pool.Slot(sid)[14..])); Assert.Equal(y, BinaryPrimitives.ReadSingleLittleEndian(scene.Session.Pool.Slot(sid)[18..])); Assert.NotEqual(0, BinaryPrimitives.ReadUInt16LittleEndian(scene.Session.Pool.Slot(sid)[12..]));
    }
}

/// <summary>첫 Client 단계의 모드 관문에서 Source/큰 Bounds를 요구하지 않는지 확인한다.</summary>
public sealed partial class ClientSurfaceRootFirstDevicesTests
{
    /// <summary>Single/Fort/Editor의 자연 반환은 자산·World·새 Player·난수 쓰기를 선택하지 않는다.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void NativeNuggetModeGatesDoNotReadAssetsOrConstructBounds(int mode)
    {
        using var scene = new Scene(); scene.InstallFirst(); scene.Game.Authority.Boss = true; scene.Game.World.MissionPost = mode == 0; scene.Surface.Storage.OwnerMode.Fort = mode == 1; scene.Game.World.Editor = mode == 2 ? 9u : 0;
        uint playerBase = scene.Game.PlayerRecords.Base, random = scene.Random.State(), free = scene.Surface.Storage.Pool.FreeCount; scene.Surface.Construction.ReplenishNuggets(); Assert.Empty(scene.Surface.Storage.Types); Assert.Equal(playerBase, scene.Game.PlayerRecords.Base); Assert.Equal(random, scene.Random.State()); Assert.Equal(free, scene.Surface.Storage.Pool.FreeCount); Assert.Equal(0, scene.Surface.Kernel.Size());
    }
}
