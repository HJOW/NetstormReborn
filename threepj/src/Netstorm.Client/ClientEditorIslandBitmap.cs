using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 실제 SHP와 독립 지형 context로 참가자·편집 섬의 bitmap을 만든다.
namespace Netstorm.Client;

/// <summary>원본 섬 bitmap의 현재 텍스처와 로컬 난수 렌더링 경계다.</summary>
public static class ClientEditorIslandBitmap
{
    /// <summary>현재 TYPE의 SHP 0을 255로 채운 실제 200×200 텍스처에 그린다.</summary>
    public static TerrainBitmapTexture ReadTexture(TypeCatalog types, ShapeDatabase shapes, uint type)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(shapes);
        if (type < TypeCatalog.RuntimeIndexBase || type - TypeCatalog.RuntimeIndexBase >= types.Types.Count)
            throw new ArgumentOutOfRangeException(nameof(type), "섬 bitmap 현재 texture TYPE 범위");
        TypeInfo asset = types.Types[checked((int)(type - TypeCatalog.RuntimeIndexBase))];
        Netstorm.Client.Display.SquidFrameMetrics header = shapes.SquidMetrics(asset.LoadIndex, 0);
        var texture = new TerrainBitmapTexture { Width = header.Width, Height = header.Height };
        Array.Fill(texture.Pixels, (byte)255);
        if (VfxDraw.DrawShape(texture.Pixels, 200, 200, shapes, asset.LoadIndex, 0, header.HotspotX, header.HotspotY, new(0, 0, 199, 199)) != 0)
            throw new InvalidOperationException("섬 bitmap의 실제 SHP0 출력 실패");
        return texture;
    }

    /// <summary>별도 context와 owner별 로컬 난수로 현재 청크에서 팔레트 bitmap을 생성한다.</summary>
    public static TerrainBitmapImage Build(TypeCatalog types, ShapeDatabase shapes, OriginalEdition edition, ChunkMap chunks, uint owner,
        ChunkRect bounds, TerrainContextGlobals globals, TerrainBitmapState state, Func<uint> green)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(shapes); ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(green);
        if (bounds.Left < 0 || bounds.Top < 0 || bounds.Right > 16 || bounds.Bottom > 16 || bounds.Left > bounds.Right || bounds.Top > bounds.Bottom)
            throw new ArgumentOutOfRangeException(nameof(bounds), "섬 bitmap의 유효 청크 bounds");
        var context = new RawTerrainContext(edition, owner, globals.NoRegion, bounds, globals,
            _ => throw new InvalidOperationException("섬 bitmap 원문 context 진단"));
        new RawTerrainGrowth(context, chunks, globals).RunNormal(); context.MarkEdges('x', (byte)'=');
        var random = new GameRandom(unchecked(owner * 0x10e3u));
        var body = new RawTerrainBitmap(state, () => globals.IslandType, new() { Green = green, Texture = type => ReadTexture(types, shapes, type) });
        return body.Render(context.Codes, (bounds.Right - bounds.Left) * 16, (bounds.Bottom - bounds.Top) * 16, random);
    }
}
