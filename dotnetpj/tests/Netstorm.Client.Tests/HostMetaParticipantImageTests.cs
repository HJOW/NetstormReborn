using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 실제 자산과 세션을 사용하여 참가자 미리보기의 지도·장기 상태를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 세션과 별도 참가자 지도 사이의 소유권 검사다.</summary>
public sealed class HostMetaParticipantImageTests
{
    /// <summary>실제 프레임과 지형을 준비하며 섬 소유자 효과는 미리보기에서 호출되면 실패한다.</summary>
    private static HostSession Prepare(ClientGameplayGlobals gameplay, HostStartupScene startup)
    {
        var session = new HostSession(new Kernel(), new GameRandom(17), new CrtRandom(), sharedGameplay: gameplay);
        session.FillWorldFrames(MissionFortLoad.LoadTypeDefinitions(startup.Files));
        session.BuildTerrainBinding(MissionFortLoad.LoadTypeTable(startup.Files).Types, session.TerrainDiagnostics, new()
        {
            SetResidenceOwner = (_, _) => throw new InvalidOperationException("미리보기에서 월드 owner 변경 금지"),
            Assertion = reason => throw new InvalidOperationException($"실제 섬 진단:{reason}"),
        });
        return session;
    }

    /// <summary>실제 기록의 위치 nibble을 무시하며 월드와 난수를 보존하고 다음 세션에서도 분류를 재사용한다.</summary>
    [Fact]
    public void UsesActualSessionWithoutChangingWorldAndRetainsClassification()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var types = new TypeCatalog(startup.Files);
        var shapes = new ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp")); var game = new ClientGameplayGlobals();
        var first = Prepare(game, startup); ref ChunkEntry worldChunk = ref first.World.At(2, 2);
        worldChunk.Island = 9; worldChunk.Side = (sbyte)'Z'; worldChunk.Record = [1, 2, 3, 4, 5, 6];
        byte[] islands = first.IslandRecords.ToArray(); uint random = first.Game.State();
        byte[] identity = [0, 1, 0x11, 37, 0, 0]; int greenCalls = 0;
        TerrainBitmapImage a = first.BuildMetaParticipantImage(identity, types, shapes, () => { greenCalls++; return 7; });
        identity[2] = 0xee;
        TerrainBitmapImage b = first.BuildMetaParticipantImage(identity, types, shapes, () => throw new InvalidOperationException("분류 재조회 금지"));
        Assert.Equal((224, 224), (a.Width, a.Height)); Assert.Equal(a.Pixels, b.Pixels); Assert.Contains(a.Pixels, value => value != 0);
        Assert.Equal(islands, first.IslandRecords); Assert.Equal(random, first.Game.State()); Assert.Equal(1, greenCalls);
        Assert.Equal((byte)9, worldChunk.Island); Assert.Equal((sbyte)'Z', worldChunk.Side); Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, worldChunk.Record);
        first.ReleasePlayerRecordViews(); var second = Prepare(game, startup);
        TerrainBitmapImage c = second.BuildMetaParticipantImage(identity, types, shapes, () => throw new InvalidOperationException("세션 교체 뒤 분류 재조회 금지"));
        Assert.Equal(a.Pixels, c.Pixels); Assert.Equal((byte)7, game.TerrainBitmaps.Classified['x']); second.ReleasePlayerRecordViews();
    }

    /// <summary>미연결 지형과 잘못된 기록은 빈 이미지를 만들지 않고 실패한다.</summary>
    [Fact]
    public void RejectsMissingBindingAndMalformedIdentity()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var types = new TypeCatalog(startup.Files);
        var shapes = new ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp")); var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom());
        Assert.Throws<ArgumentException>(() => session.BuildMetaParticipantImage(new byte[5], types, shapes, () => 7));
        Assert.Throws<InvalidOperationException>(() => session.BuildMetaParticipantImage(new byte[6], types, shapes, () => 7)); session.ReleasePlayerRecordViews();
    }
}
