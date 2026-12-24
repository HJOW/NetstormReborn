using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Netstorm.Assets.Enhanced;

namespace Netstorm.Client.Display; // 18차 향상된 에셋의 색 번호 그림을 원본 SHP 프레임에 대응시킨다.

/// <summary>두 배 크기의 색 번호 그림 한 장이다. 원본 프레임의 폭·높이·기준점을 정확히 두 배로 키운 것이다.</summary>
/// <param name="Width">폭(원본의 두 배)이다.</param>
/// <param name="Height">높이(원본의 두 배)다.</param>
/// <param name="Indices">팔레트 번호다.</param>
/// <param name="Opacity">투명 0, 불투명 255다.</param>
public sealed record EnhancedShape(int Width, int Height, byte[] Indices, byte[] Opacity);

/// <summary>
/// 향상 묶음의 shapes.nsep를 블록·프레임으로 찾는 저장소다. 그림은 처음 쓸 때 한 번만 푼다.
/// 사용법: <c>new EnhancedShapes(shapes.nsep 바이트, _shapes.shp의 SHA-256)</c> 뒤 <see cref="Find"/>로 원본 그림의 두 배 그림을 찾는다.
/// 원본 SHP가 묶음을 만들 때와 다르면(모드가 바꾼 경우 등) 찾지 못한 것으로 처리해 원본 그림을 쓴다.
/// </summary>
/// <remarks>2026-12-25 DN-ENH-2에서 추가했다.</remarks>
public sealed class EnhancedShapes
{
    /// <summary>블록·프레임별 압축 항목이다.</summary>
    private readonly Dictionary<(int Block, int Frame), NsepEntry> _entries = [];

    /// <summary>푼 그림이다. 풀지 못한 항목은 null로 남긴다.</summary>
    private readonly Dictionary<(int Block, int Frame), EnhancedShape?> _images = [];

    /// <summary>SHP 저장소마다 묶음의 원천과 같은 파일인지 한 번만 확인한 결과다.</summary>
    private readonly ConditionalWeakTable<ShapeDatabase, object> _sources = [];

    /// <summary>묶음을 만들 때 쓴 SHP의 SHA-256(소문자 16진)이다.</summary>
    private readonly string _sourceSha256;

    /// <summary>묶음 항목 표를 읽는다. 배율이 2가 아니거나 형식이 손상되면 <see cref="InvalidDataException"/>이다.</summary>
    /// <param name="file">shapes.nsep 내용이다.</param>
    /// <param name="sourceSha256">원천 _shapes.shp의 SHA-256(소문자 16진)이다.</param>
    public EnhancedShapes(byte[] file, string sourceSha256)
    {
        ArgumentNullException.ThrowIfNull(file); ArgumentNullException.ThrowIfNull(sourceSha256);
        var (scale, entries) = Nsep.Read(file);
        if (scale != EnhancedLayer.Scale) throw new InvalidDataException("향상 셰이프의 배율이 2가 아니다: " + scale);
        _sourceSha256 = sourceSha256;
        // 같은 번호가 두 번 나오면 손상으로 본다.
        foreach (NsepEntry entry in entries)
            if (!_entries.TryAdd((entry.Block, entry.Frame), entry)) throw new InvalidDataException("향상 셰이프 항목 중복");
    }

    /// <summary>담긴 항목 수다.</summary>
    public int Count => _entries.Count;

    /// <summary>원본 SHP에서 푼 그림의 두 배 그림을 찾는다. 글꼴·합성 그림처럼 출처가 다르면 null이다.</summary>
    /// <param name="image">원본 크기의 그림이다.</param>
    /// <returns>두 배 그림이거나 null이다.</returns>
    public EnhancedShape? Find(IndexedImage image)
    {
        if (image.Shapes is not { } source || !Same(source)) return null;
        var key = (image.ShapeBlock, image.ShapeFrame);
        if (_images.TryGetValue(key, out EnhancedShape? shape)) return shape;
        shape = null;
        if (_entries.TryGetValue(key, out NsepEntry? entry) && entry.Width == image.Width * EnhancedLayer.Scale && entry.Height == image.Height * EnhancedLayer.Scale)
        {
            Netstorm.Assets.IndexedImage decoded = IndexRle.Decode(entry.Payload, entry.Width, entry.Height);
            byte[] opacity = new byte[decoded.Opaque.Length];
            // 참/거짓 마스크를 합성기와 같은 0/255로 바꾼다.
            for (int i = 0; i < opacity.Length; i++) opacity[i] = decoded.Opaque[i] ? (byte)255 : (byte)0;
            shape = new(decoded.Width, decoded.Height, decoded.Indices, opacity);
        }
        _images.Add(key, shape);
        return shape;
    }

    /// <summary>SHP 저장소가 묶음의 원천과 같은 내용인지 본다. 결과는 저장소마다 기억한다.</summary>
    private bool Same(ShapeDatabase source) => (bool)_sources.GetValue(source,
        database => string.Equals(Convert.ToHexStringLower(SHA256.HashData(database.Bytes)), _sourceSha256, StringComparison.Ordinal));
}
