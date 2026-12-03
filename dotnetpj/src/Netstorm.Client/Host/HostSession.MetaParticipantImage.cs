using Netstorm.Assets;
using Netstorm.Core.Original;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 현재 세션의 지형과 프레임을 빌려 메타 참가자의 독립 미리보기를 만든다.
namespace Netstorm.Client.Host;

/// <summary>참가자 이미지에 실제 세션 소유자를 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>6바이트 참가자 섬을 독립 14×14 지도에 배치하고 장기 팔레트 분류로 렌더링한다.</summary>
    public TerrainBitmapImage BuildMetaParticipantImage(ReadOnlySpan<byte> identity, TypeCatalog types, ShapeDatabase shapes, Func<uint> green)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(shapes); ArgumentNullException.ThrowIfNull(green);
        if (identity.Length != RawIslandBuilder.RawTerritoryRecord) throw new ArgumentException("참가자 섬 기록은 6바이트여야 한다", nameof(identity));
        var islands = TerrainBinding?.Islands ?? throw new InvalidOperationException("참가자 이미지의 현재 지형 바인딩 미연결");
        var map = new ChunkMap(14, 14); var bounds = new ChunkRect(0, 0, 14, 14);
        var builder = new RawIslandBuilder(map, World, islands, WorldFrames, () => GameAux.PuzzlePieceType,
            new RawIslandBuilderState(bounds, 0), reason => throw new InvalidOperationException($"참가자 섬 원문 진단:{reason}"));
        _ = builder.Place(identity, 0, true);
        return ClientEditorIslandBitmap.Build(types, shapes, Pool.Edition, map, 0, bounds, TerrainGlobals, Gameplay.TerrainBitmaps, green);
    }
}
