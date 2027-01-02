namespace Netstorm.Client.Display; // 파일RGB 표 대신 실제 팔레트 색 번호를 보존하는 GIF 장치 경계다.

/// <summary>cpppj/src/client/GifImage.cpp의 일반/배경 판독기.일반 LZW/확장/인터레이스는 재대조한 기존 Assets 판독기를 공유한다.</summary>
public static class GifImage
{
    /// <summary>원본 비율·색 번호·투명도를 유지하며 화면 높이로 최근접 확대한다. 메뉴 표시용 결과는 호출자가 높이별로 보관한다.</summary>
    public static IndexedImage FitToHeight(IndexedImage image, int height)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.Width <= 0 || image.Height <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        if (image.Height == height) return image;
        int width = Math.Max(1, checked((int)(((long)image.Width * height + image.Height / 2) / image.Height))); // 비율 유지 후 반올림한 표시 폭이다.
        var result = new IndexedImage { Width = width, Height = height, Indices = new byte[checked(width * height)], Opacity = new byte[checked(width * height)] }; // 원본과 분리된 표시용 픽셀이다.
        // 각 출력 행의 중심에 가장 가까운 원본 행을 선택한다.
        for (int y = 0; y < height; y++)
        {
            int sourceY = (int)((2L * y + 1) * image.Height / (2L * height)); // 현재 원본 행이다.
            // 같은 원본 픽셀의 색 번호와 투명도를 함께 복사한다.
            for (int x = 0; x < width; x++)
            {
                int source = sourceY * image.Width + (int)((2L * x + 1) * image.Width / (2L * width)), target = y * width + x; // 원본/출력 위치다.
                result.Indices[target] = image.Indices[source]; result.Opacity[target] = image.Opacity[source];
            }
        }
        return result;
    }
    /// <summary>일반GIF의 논리화면·확장/투명·LZW/인터레이스를 읽고 같은 원본0/255 opacity로 연결한다.</summary>
    public static IndexedImage DecodeGif(ReadOnlySpan<byte> bytes)
    {
        var input = Netstorm.Assets.GifImage.Decode(bytes); byte[] opacity = new byte[input.Opaque.Length];
        // CLR bool 저장소를 원본의 실제0/255 BYTE 값으로만 변환한다.
        for (int i = 0; i < opacity.Length; i++) opacity[i] = input.Opaque[i] ? (byte)255 : (byte)0; return new() { Width = input.Width, Height = input.Height, Indices = input.Indices, Opacity = opacity };
    }
    /// <summary>원문407171은 전역표 바로 뒤의 첫descriptor를 요구하고 논리크기/오프셋을 무시한다.보호 파일은 수정하지 않는다.</summary>
    public static IndexedImage DecodeBackgroundGif(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 13) throw new InvalidDataException("BackgroundGif 머리 잘림"); int descriptor = 13 + ((bytes[10] & 0x80) != 0 ? 3 << ((bytes[10] & 7) + 1) : 0); if (descriptor > bytes.Length || bytes.Length - descriptor < 10 || bytes[descriptor] != 0x2c) throw new InvalidDataException("BackgroundGif 첫descriptor 필요"); byte[] normalized = bytes.ToArray(); bytes.Slice(descriptor + 5, 4).CopyTo(normalized.AsSpan(6)); normalized.AsSpan(descriptor + 1, 4).Clear(); return DecodeGif(normalized);
    }
}
