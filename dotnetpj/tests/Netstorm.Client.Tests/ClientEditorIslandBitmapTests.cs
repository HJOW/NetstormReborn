using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Tests;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 원본 자산과 실제 지형 성장으로 독립 섬 bitmap을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 TYPE·SHP와 로컬 난수 기반의 섬 bitmap 검사다.</summary>
public sealed class ClientEditorIslandBitmapTests
{
    /// <summary>원본 x86 전체 부모의 12행을 실제 SHP와 전체 픽셀로 대조한다.</summary>
    [Fact]
    public void WholeParentMatchesOriginalX86Pixels()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var types = new TypeCatalog(startup.Files);
        var shapes = new ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp"));
        string[][] rows = X86Fixture.Read("island-bitmap-parent"); Assert.Equal(13, rows.Length);
        // 각 원본 행의 청크 입력만 재구성하고 기대 픽셀은 기계어 결과를 그대로 쓴다.
        foreach (string[] row in rows.Skip(1))
        {
            var chunks = new ChunkMap(14, 14); uint profile = X86Fixture.UInt(row[6]);
            (int X, int Y)[] points = profile == 0 ? [] : profile == 1 ? [(2, 2)] : [(2, 2), (3, 2), (2, 3), (3, 3)];
            // 원본 입력의 동일한 청크·방향·seed를 순서대로 설정한다.
            for (int index = 0; index < points.Length; index++)
            {
                ref ChunkEntry chunk = ref chunks.At(points[index].X, points[index].Y);
                chunk.Island = 0; chunk.Side = (sbyte)('A' + index); chunk.Record = [0, 1, 0x22, (byte)(37 + index), 0, 0];
            }
            var state = new TerrainBitmapState { Initialized = 1 }; state.Classified['x'] = 43;
            var bounds = new ChunkRect(X86Fixture.Int(row[2]), X86Fixture.Int(row[3]), X86Fixture.Int(row[4]), X86Fixture.Int(row[5]));
            TerrainBitmapImage image = ClientEditorIslandBitmap.Build(types, shapes, OriginalEdition.Patch1078, chunks, X86Fixture.UInt(row[1]), bounds, new(), state,
                () => throw new InvalidOperationException("캐시된 녹색 재조회 금지"));
            Assert.Equal((X86Fixture.Int(row[8]), X86Fixture.Int(row[9])), (image.Width, image.Height));
            Assert.Equal(X86Fixture.Bytes(row[11]), image.Pixels);
        }
    }

    /// <summary>실제 자산의 texture와 단일 청크 지형을 두 번 그려 같은 결과와 최초 녹색 캐시를 확인한다.</summary>
    [Fact]
    public void ActualAssetsAndChunksProduceStableBitmap()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var types = new TypeCatalog(startup.Files);
        var shapes = new ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp"));
        var texture = ClientEditorIslandBitmap.ReadTexture(types, shapes, 97);
        Assert.InRange(texture.Width, 2, 200); Assert.InRange(texture.Height, 2, 200); Assert.Contains(texture.Pixels, value => value != 255);
        var chunks = new ChunkMap(14, 14); ref ChunkEntry chunk = ref chunks.At(3, 3);
        chunk.Island = 0; chunk.Side = (sbyte)'A'; chunk.Record[3] = 42;
        var globals = new TerrainContextGlobals(); var state = new TerrainBitmapState(); int greens = 0;
        TerrainBitmapImage first = ClientEditorIslandBitmap.Build(types, shapes, OriginalEdition.Patch1078, chunks, 0, new(0, 0, 14, 14), globals, state, () => { greens++; return 7; });
        TerrainBitmapImage second = ClientEditorIslandBitmap.Build(types, shapes, OriginalEdition.Patch1078, chunks, 0, new(0, 0, 14, 14), globals, state, () => throw new InvalidOperationException("녹색 재조회 금지"));
        Assert.Equal((224, 224), (first.Width, first.Height)); Assert.Equal(first.Pixels, second.Pixels); Assert.Contains(first.Pixels, value => value != 0);
        Assert.Equal(1, greens); Assert.Equal(1u, state.Initialized); Assert.Equal((byte)7, state.Classified['x']);
        Assert.Equal((byte)0, chunks.At(3, 3).Island); Assert.Equal((byte)42, chunks.At(3, 3).Record[3]);
    }

    /// <summary>실제 타입 범위와 청크 경계를 벗어나면 원본 context를 만들기 전에 실패한다.</summary>
    [Fact]
    public void RejectsOutOfRangeTypeAndBounds()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var types = new TypeCatalog(startup.Files);
        var shapes = new ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp"));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientEditorIslandBitmap.ReadTexture(types, shapes, 69));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientEditorIslandBitmap.Build(types, shapes, OriginalEdition.Patch1078,
            new ChunkMap(), 0, new(-1, 0, 14, 14), new(), new(), () => 7));
    }
}
