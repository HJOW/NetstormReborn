using System.Buffers.Binary;

namespace Netstorm.Client.Display; // 원본 인덱스와 분리된 메뉴 표시 색을 소유한다.

/// <summary>cpppj/src/client/MenuTitleColor.cpp의 비압축24비트 BMP와 BGRA 원본이다.</summary>
public sealed class MenuTitleImage
{
    /// <summary>원본 가로 픽셀 수다.</summary>
    public required int Width { get; init; }
    /// <summary>원본 세로 픽셀 수다.</summary>
    public required int Height { get; init; }
    /// <summary>위에서 아래로 정렬한 불투명 BGRA 색이다.</summary>
    public required uint[] Colors { get; init; }

    /// <summary>같은 GIF 이름의 선택적2x.bmp를 읽는다. 누락 시 원본 GIF 표시를 유지한다.</summary>
    public static MenuTitleImage? LoadOptional(string gifPath, Func<string, bool> exists, Func<string, byte[]> read)
    {
        int extension = gifPath.LastIndexOf('.'); // 설정의 실제 이름에서만 확장자를 바꾼다.
        if (extension < 0) return null;
        string path = gifPath[..extension] + "2x.bmp"; // 원본 GIF와 같은 VFS의 별도 자산이다.
        return exists(path) ? Decode(read(path)) : null;
    }

    /// <summary>손상/과대/압축 BMP를 거부하며 행 패딩과 상하 방향을 정규화한다.</summary>
    public static MenuTitleImage Decode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 54 || bytes[0] != 'B' || bytes[1] != 'M') throw new InvalidDataException("타이틀 BMP 머리 오류");
        uint offset = BinaryPrimitives.ReadUInt32LittleEndian(bytes[10..]), header = BinaryPrimitives.ReadUInt32LittleEndian(bytes[14..]); // 데이터와 DIB 위치다.
        int width = BinaryPrimitives.ReadInt32LittleEndian(bytes[18..]), signedHeight = BinaryPrimitives.ReadInt32LittleEndian(bytes[22..]); // 원본 방향을 포함한 치수다.
        if (header < 40 || 14L + header > offset || width is < 1 or > 4096 || signedHeight is 0 or < -4096 or > 4096
            || BinaryPrimitives.ReadUInt16LittleEndian(bytes[26..]) != 1 || BinaryPrimitives.ReadUInt16LittleEndian(bytes[28..]) != 24
            || BinaryPrimitives.ReadUInt32LittleEndian(bytes[30..]) != 0) throw new InvalidDataException("타이틀은4096 이하 비압축24비트 BMP 필요");
        int height = Math.Abs(signedHeight), stride = (width * 3 + 3) & ~3; // 4바이트 패딩을 포함한 원본 행이다.
        if (offset > bytes.Length || (long)stride * height > bytes.Length - offset) throw new InvalidDataException("타이틀 BMP 픽셀 잘림");
        uint[] colors = new uint[width * height]; // 외부 파일을 빌리지 않는 소유 픽셀이다.
        // bottom-up/top-down을 모두 위에서 아래로 읽는다.
        for (int y = 0; y < height; y++)
        {
            int row = (int)offset + stride * (signedHeight < 0 ? y : height - 1 - y); // 현재 원본 행이다.
            // BGR에 불투명 알파를 붙이며 팔레트로 양자화하지 않는다.
            for (int x = 0; x < width; x++)
            {
                int at = row + x * 3; // 원본 픽셀의 첫 바이트다.
                colors[y * width + x] = bytes[at] | ((uint)bytes[at + 1] << 8) | ((uint)bytes[at + 2] << 16) | 0xff000000u;
            }
        }
        return new() { Width = width, Height = height, Colors = colors };
    }
}

/// <summary>cpppj/src/client/MenuTitleColor.cpp의 실제 표면별 RGB/불투명 UI 가림 마스크다.</summary>
public sealed class MenuTitleLayer
{
    /// <summary>현재 실제 표면의 전체 메모리다.</summary>
    private Memory<byte> _pixels;
    /// <summary>행 패딩과 실제 행 수다.</summary>
    private int _pitch, _height;
    /// <summary>뒤 UI가 덮은 위치는0, 보이는 타이틀은255다.</summary>
    private byte[] _mask = [];
    /// <summary>마스크와 같은 pitch의 원본 RGB다.</summary>
    private uint[] _colors = [];
    /// <summary>현재 표면을 빌리고 다른 메모리/치수면 이전 표시를 버린다.</summary>
    public void Bind(Memory<byte> pixels, int pitch, int height)
    {
        if (pitch <= 0 || height <= 0 || (long)pitch * height != pixels.Length) throw new ArgumentException("타이틀 표면 범위 오류");
        if (!Matches(pixels.Span) || _pitch != pitch || _height != height) { _mask = []; _colors = []; }
        _pixels = pixels; _pitch = pitch; _height = height;
    }
    /// <summary>독립 사본/부분 표면에는 실제 화면의 가림을 적용하지 않는다.</summary>
    public bool Matches(ReadOnlySpan<byte> pixels) => !_pixels.IsEmpty && pixels.Length == _pixels.Length && pixels.Overlaps(_pixels.Span, out int offset) && offset == 0;
    /// <summary>같은 표면일 때만 현재 가림 버퍼를 빌린다.</summary>
    public Span<byte> Mask(ReadOnlySpan<byte> pixels) => Matches(pixels) ? _mask : Span<byte>.Empty;
    /// <summary>표시할 타이틀 픽셀이 남았는지 확인한다.</summary>
    public bool Visible => _mask.AsSpan().ContainsAnyExcept((byte)0);
    /// <summary>기존 GIF와 같은 비율 반올림과 픽셀 중심 최근접 표본으로 현재 클립만 그린다.</summary>
    public void Paint(MenuTitleImage image, ScreenPoint position, int height, ScreenRect clip)
    {
        if (_pixels.IsEmpty || height <= 0 || image.Width <= 0 || image.Height <= 0 || (long)image.Width * image.Height != image.Colors.Length) throw new ArgumentException("타이틀 그림/표면 필요");
        if (_mask.Length == 0) { _mask = new byte[_pixels.Length]; _colors = new uint[_pixels.Length]; }
        int width = Math.Max(1, checked((int)(((long)image.Width * height + image.Height / 2) / image.Height))); // 기존 GIF와 같은 표시 폭이다.
        clip = ScreenGeometry.ClipScreenRect(ScreenGeometry.ClipScreenRect(clip, new(0, 0, _pitch, _height)), new(position.X, position.Y, checked(position.X + width), checked(position.Y + height)));
        // 현재 클립 안의 행만 갱신한다.
        for (int y = clip.Top; y < clip.Bottom; y++)
        {
            int sy = (int)((2L * (y - position.Y) + 1) * image.Height / (2L * height)); // 중심 표본의 원본 행이다.
            // 원본 RGB를 같은 위치에 보존한다.
            for (int x = clip.Left; x < clip.Right; x++)
            {
                int sx = (int)((2L * (x - position.X) + 1) * image.Width / (2L * width)), at = y * _pitch + x; // 원본/대상 위치다.
                _mask[at] = 255; _colors[at] = image.Colors[sy * image.Width + sx];
            }
        }
        // 「향상된 에셋」이 켜져 있으면 같은 BMP를 두 배 크기로 표본해 함께 표시한다. 2026-12-25 DN-ENH-3
        EnhancedLayer.ActiveFor(_pixels.Span)?.DrawPicture(_pixels.Span, EnhancedPicture.From(image), position.X, position.Y, width, height, clip);
    }
    /// <summary>다시 그릴 영역의 이전 타이틀만 지운다.</summary>
    public void Clear(ScreenRect clip)
    {
        if (_mask.Length == 0) return;
        clip = ScreenGeometry.ClipScreenRect(clip, new(0, 0, _pitch, _height));
        // dirty 밖의 색은 유지한다.
        for (int y = clip.Top; y < clip.Bottom; y++) if (clip.Left < clip.Right) _mask.AsSpan(y * _pitch + clip.Left, clip.Right - clip.Left).Clear();
    }
    /// <summary>한 행의 가림 표시를 빌린다. 타이틀을 그린 적이 없으면 비어 있다. 두 배 출력 합성에 쓴다. 2026-12-25 DN-ENH-2</summary>
    /// <param name="y">행 번호다.</param>
    /// <param name="width">읽을 폭이다.</param>
    public ReadOnlySpan<byte> Row(int y, int width) => _mask.Length == 0 ? default : _mask.AsSpan(y * _pitch, width);
    /// <summary>한 픽셀의 타이틀 색을 출력 바이트 순서(R이 최하위)로 돌려준다.</summary>
    /// <param name="y">행 번호다.</param>
    /// <param name="x">열 번호다.</param>
    public uint Color(int y, int x) { uint color = _colors[y * _pitch + x]; return color & 0xff00ff00u | (color >> 16 & 255) | (color & 255) << 16; }
    /// <summary>부분 업로드/전체 캡처의 RGBA에 UI가 가리지 않은 RGB만 합친다.</summary>
    public void CompositeRgba(Span<byte> rgba, ScreenRect rect)
    {
        if (_mask.Length == 0) return;
        int width = rect.Right - rect.Left; // 출력에는 행 패딩이 없다.
        if (rect.Left < 0 || rect.Top < 0 || rect.Right > _pitch || rect.Bottom > _height || (long)width * (rect.Bottom - rect.Top) * 4 != rgba.Length) throw new ArgumentException("타이틀 합성 표면 범위 오류");
        // 부분 영역의 실제 표면 위치와 출력 위치를 구별한다.
        for (int y = rect.Top; y < rect.Bottom; y++)
        {
            // 보이는 색에만 불투명 RGBA를 쓴다.
            for (int x = rect.Left; x < rect.Right; x++)
            {
                int source = y * _pitch + x; // 패딩 포함 실제 위치다.
                if (_mask[source] == 0) continue;
                int target = ((y - rect.Top) * width + x - rect.Left) * 4; uint color = _colors[source]; // 패딩 없는 출력 위치/색이다.
                rgba[target] = (byte)(color >> 16); rgba[target + 1] = (byte)(color >> 8); rgba[target + 2] = (byte)color; rgba[target + 3] = 255;
            }
        }
    }
}

/// <summary>실제 Screen 잠금 동안만 같은 UI 스레드에 가림 마스크를 공개한다.</summary>
public sealed class MenuTitleScope : IDisposable
{
    /// <summary>다른 UI 스레드의 화면과 섞이지 않는 현재 계층이다.</summary>
    [ThreadStatic] private static MenuTitleLayer? _active;
    /// <summary>중첩 잠금 전에 활성화된 바깥 계층이다.</summary>
    private readonly MenuTitleLayer? _previous;
    /// <summary>현재 Draw 계층을 빌린다.</summary>
    public MenuTitleScope(MenuTitleLayer layer) { _previous = _active; _active = layer; }
    /// <summary>현재 활성 계층이며 화면 잠금 밖에서는 null이다.</summary>
    public static MenuTitleLayer? Active => _active;
    /// <summary>같은 실제 메모리에만 가림 버퍼를 반환한다.</summary>
    public static Span<byte> Mask(ReadOnlySpan<byte> pixels) => _active is null ? Span<byte>.Empty : _active.Mask(pixels);
    /// <summary>예외를 포함해 바깥 Draw 계층으로 돌아간다.</summary>
    public void Dispose() => _active = _previous;
}
