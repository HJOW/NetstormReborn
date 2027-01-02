using System.Buffers.Binary;
using System.Collections.Concurrent;

// 외부 TTF의 단색 EBDT/EBLC 비트맵 글리프를 읽는다.
namespace Netstorm.Client.Display;

/// <summary>비트맵 글리프의 원본 픽셀과 기준선 위치다. 픽셀은 행 우선 0(투명)/1(글자)이다.</summary>
/// <param name="Width">가로 픽셀 수다.</param>
/// <param name="Height">세로 픽셀 수다.</param>
/// <param name="BearingX">펜 기준 왼쪽 거리다.</param>
/// <param name="BearingY">기준선 위쪽 거리다.</param>
/// <param name="Advance">다음 글자까지의 전진 폭이다.</param>
/// <param name="Ppem">원래 strike의 정수 확대 기준 크기다.</param>
/// <param name="Pixels">Width*Height개의 0/1 픽셀이다.</param>
public readonly record struct EmbeddedBitmapGlyph(int Width, int Height, int BearingX, int BearingY, int Advance, int Ppem, byte[] Pixels);

/// <summary>
/// OpenType Unicode cmap4와 EBLC index1/2·EBDT image2/5의 단색 strike만 해석한다.
/// 사용법: <see cref="Load"/>로 외부 TTF를 한 번 읽어 공유하고, <see cref="Glyph"/>로 문자 하나의 원본 픽셀을 얻는다.
/// 지원 밖 형식·손상·표에 없는 문자는 다른 시스템 글꼴로 대체하지 않고 null/명시 오류로 남긴다.
/// 2026-12-05 1.794에서 cpppj EmbeddedBitmapFont.cpp(갈무리11 비트맵 TTF용)를 DN R8 6차 한국어 글꼴 선행 장치로 옮겼다.
/// </summary>
public sealed class EmbeddedBitmapFont
{
    /// <summary>모든 테이블 뷰보다 오래 유지하는 외부 TTF 바이트 사본이다.</summary>
    private readonly byte[] _bytes;
    /// <summary>검증한 cmap4 서브테이블이다.</summary>
    private readonly ReadOnlyMemory<byte> _cmap;
    /// <summary>검증한 EBLC 테이블이다.</summary>
    private readonly ReadOnlyMemory<byte> _locations;
    /// <summary>검증한 EBDT 테이블이다.</summary>
    private readonly ReadOnlyMemory<byte> _images;
    /// <summary>선택한 48BYTE BitmapSize 레코드 위치다.</summary>
    private readonly int _strike;
    /// <summary>같은 파일의 읽기 전용 글꼴 캐시이며 비트맵이 없는 글꼴도 null로 기억한다.</summary>
    private static readonly ConcurrentDictionary<string, EmbeddedBitmapFont?> Loaded = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>SFNT 테이블 경계와 cmap4·수평 단색 strike를 확인한다.</summary>
    /// <param name="bytes">외부 TTF 전체 바이트다. 생성자가 사본을 소유한다.</param>
    /// <exception cref="InvalidDataException">지원 밖 버전·구간·손상이다.</exception>
    public EmbeddedBitmapFont(ReadOnlySpan<byte> bytes)
    {
        _bytes = bytes.ToArray();
        _locations = Table(_bytes, "EBLC"); _images = Table(_bytes, "EBDT"); ReadOnlyMemory<byte> mappings = Table(_bytes, "cmap");
        if (U32(_locations.Span, 0) != 0x00020000U || U32(_images.Span, 0) != 0x00020000U || U16(mappings.Span, 0) != 0)
            throw new InvalidDataException("외부 비트맵 글꼴의 EBLC/EBDT/cmap 버전 미지원");
        int count = U16(mappings.Span, 2);
        _ = Slice(mappings.Span, 4, count * 8);
        ReadOnlyMemory<byte> selected = default;
        // Unicode BMP cmap4만 선택하고 Windows Unicode 표를 우선한다.
        for (int index = 0; index < count; index++)
        {
            int at = 4 + index * 8, platform = U16(mappings.Span, at), encoding = U16(mappings.Span, at + 2), offset = (int)U32(mappings.Span, at + 4);
            if ((platform == 0 || (platform == 3 && encoding == 1)) && U16(mappings.Span, offset) == 4)
            {
                selected = Slice(mappings.Span, offset, U16(mappings.Span, offset + 2));
                if (platform == 3) break;
            }
        }
        if (selected.IsEmpty || U16(selected.Span, 6) == 0 || (U16(selected.Span, 6) & 1) != 0) throw new InvalidDataException("외부 비트맵 글꼴의 Unicode cmap4 부재/손상");
        _ = Slice(selected.Span, 0, 16 + U16(selected.Span, 6) / 2 * 8); _cmap = selected;
        uint strikes = U32(_locations.Span, 4);
        _ = Slice(_locations.Span, 8, checked((int)strikes * 48));
        int chosen = 0;
        // 실제 제공된 정사각 수평 1비트 strike를 고른다.
        for (int index = 0; index < strikes; index++)
        {
            int at = 8 + index * 48;
            if (_locations.Span[at + 44] != 0 && _locations.Span[at + 44] == _locations.Span[at + 45]
                && _locations.Span[at + 46] == 1 && _locations.Span[at + 47] == 1)
            {
                chosen = at;
                _ = Slice(_locations.Span, (int)U32(_locations.Span, at), (int)U32(_locations.Span, at + 4));
                _ = Slice(_locations.Span, (int)U32(_locations.Span, at), (int)U32(_locations.Span, at + 8) * 8);
                break;
            }
        }
        if (chosen == 0) throw new InvalidDataException("외부 비트맵 글꼴의 수평 단색 strike 부재");
        _strike = chosen;
    }

    /// <summary>외부 파일을 프로세스에서 한 번만 읽고 공유한다. 비트맵 테이블이 없는 글꼴은 null이다.</summary>
    /// <param name="file">TTF 경로다.</param>
    /// <returns>같은 파일의 읽기 전용 글꼴 또는 null이다.</returns>
    public static EmbeddedBitmapFont? Load(string file)
    {
        if (string.IsNullOrEmpty(file)) return null;
        return Loaded.GetOrAdd(Path.GetFullPath(file), path =>
        {
            byte[] bytes = File.ReadAllBytes(path);
            return Table(bytes, "EBLC").IsEmpty ? null : new EmbeddedBitmapFont(bytes);
        });
    }

    /// <summary>BMP 문자 하나의 원본 픽셀과 치수를 돌려준다.</summary>
    /// <param name="codePoint">유니코드 BMP 문자다.</param>
    /// <returns>cmap/strike에 없는 문자면 null이다.</returns>
    public EmbeddedBitmapGlyph? Glyph(uint codePoint)
    {
        if (codePoint > 0xffffU) return null;
        int segments = U16(_cmap.Span, 6) / 2, glyph = 0;
        // 정렬된 끝 코드 중 처음으로 문자를 포함하는 구간만 해석한다.
        for (int index = 0; index < segments; index++)
        {
            if (codePoint > U16(_cmap.Span, 14 + index * 2)) continue;
            int first = U16(_cmap.Span, 16 + segments * 2 + index * 2);
            if (codePoint < first) return null;
            int delta = U16(_cmap.Span, 16 + segments * 4 + index * 2), at = 16 + segments * 6 + index * 2, offset = U16(_cmap.Span, at);
            glyph = offset != 0 ? U16(_cmap.Span, at + offset + ((int)codePoint - first) * 2) : (int)codePoint;
            if (glyph != 0) glyph = (glyph + delta) & 0xffff;
            break;
        }
        if (glyph == 0) return null;
        int array = (int)U32(_locations.Span, _strike);
        uint count = U32(_locations.Span, _strike + 8);
        // 스트라이크의 색인 부분표를 돌며 글리프 번호가 속한 구간을 찾는다.
        for (int index = 0; index < count; index++)
        {
            int at = array + index * 8, first = U16(_locations.Span, at), last = U16(_locations.Span, at + 2);
            if (glyph < first || glyph > last) continue;
            int sub = array + (int)U32(_locations.Span, at + 4), format = U16(_locations.Span, sub), imageFormat = U16(_locations.Span, sub + 2);
            int baseOffset = (int)U32(_locations.Span, sub + 4);
            ReadOnlyMemory<byte> metrics, bits;
            if (format == 1 && imageFormat == 2)
            {
                _ = Slice(_locations.Span, sub + 8, (last - first + 2) * 4);
                int entry = sub + 8 + (glyph - first) * 4, begin = (int)U32(_locations.Span, entry), end = (int)U32(_locations.Span, entry + 4);
                if (end < begin) throw new InvalidDataException("외부 비트맵 글꼴의 역전된 이미지 범위");
                if (begin == end) return null;
                ReadOnlyMemory<byte> image = Slice(_images.Span, baseOffset + begin, end - begin);
                metrics = image[..5]; bits = image[5..];
            }
            else if (format == 2 && imageFormat == 5)
            {
                int size = (int)U32(_locations.Span, sub + 8);
                metrics = Slice(_locations.Span, sub + 12, 8);
                bits = Slice(_images.Span, baseOffset + (glyph - first) * size, size);
            }
            else throw new InvalidDataException("외부 비트맵 글꼴의 index/image 형식 미지원");
            int height = metrics.Span[0], width = metrics.Span[1];
            int bearingX = unchecked((sbyte)metrics.Span[2]), bearingY = unchecked((sbyte)metrics.Span[3]), advance = metrics.Span[4];
            int ppem = _locations.Span[_strike + 45], pixels = checked(width * height);
            _ = Slice(bits.Span, 0, (pixels + 7) / 8);
            byte[] result = new byte[pixels];
            // 행 사이 패딩이 없는 image2/5 연속 비트를 MSB부터 0/1로 푼다.
            for (int pixel = 0; pixel < pixels; pixel++) result[pixel] = (byte)((bits.Span[pixel / 8] >> (7 - pixel % 8)) & 1U);
            return new EmbeddedBitmapGlyph(width, height, bearingX, bearingY, advance, ppem, result);
        }
        return null;
    }

    /// <summary>SFNT 디렉터리에서 태그의 검증된 테이블 뷰를 찾는다. 없는 표는 빈 값이며 잘못된 범위는 거부한다.</summary>
    private static ReadOnlyMemory<byte> Table(ReadOnlySpan<byte> bytes, string tag)
    {
        if (U32(bytes, 0) != 0x00010000U) return default;
        int count = U16(bytes, 4); _ = Slice(bytes, 12, count * 16);
        // TrueType 표 목록에서 태그가 같은 표를 찾아 그 구간을 돌려준다.
        for (int index = 0; index < count; index++)
        {
            int at = 12 + index * 16;
            if (bytes[at] == tag[0] && bytes[at + 1] == tag[1] && bytes[at + 2] == tag[2] && bytes[at + 3] == tag[3])
                return Slice(bytes, (int)U32(bytes, at + 8), (int)U32(bytes, at + 12));
        }
        return default;
    }

    /// <summary>지정 범위가 backing 안에 있는지 확인하고 읽기 전용 뷰를 돌려준다.</summary>
    private static ReadOnlyMemory<byte> Slice(ReadOnlySpan<byte> bytes, int at, int size)
    {
        if (at < 0 || size < 0 || at > bytes.Length || size > bytes.Length - at) throw new InvalidDataException("외부 비트맵 글꼴의 테이블 범위 오류");
        return bytes.Slice(at, size).ToArray();
    }

    /// <summary>OpenType의 2바이트 빅 엔디언 정수를 읽는다. 범위 밖은 명시 오류다.</summary>
    private static int U16(ReadOnlySpan<byte> bytes, int at)
    {
        if (at < 0 || at > bytes.Length - 2) throw new InvalidDataException("외부 비트맵 글꼴의 테이블 범위 오류");
        return (bytes[at] << 8) | bytes[at + 1];
    }
    /// <summary>OpenType의 4바이트 빅 엔디언 정수를 읽는다. 범위 밖은 명시 오류다.</summary>
    private static uint U32(ReadOnlySpan<byte> bytes, int at)
    {
        if (at < 0 || at > bytes.Length - 4) throw new InvalidDataException("외부 비트맵 글꼴의 테이블 범위 오류");
        return ((uint)bytes[at] << 24) | ((uint)bytes[at + 1] << 16) | ((uint)bytes[at + 2] << 8) | bytes[at + 3];
    }
}
