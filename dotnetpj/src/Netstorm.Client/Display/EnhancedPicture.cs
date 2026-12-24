using System.Runtime.CompilerServices;

namespace Netstorm.Client.Display; // 18차 향상된 에셋의 RGB 그림(안내 화면·타이틀)을 두 배 층에 맞게 준비한다.

/// <summary>
/// 두 배 층에 그릴 RGB 그림 한 장이다. 색 번호 그림과 달리 확정 색을 쓴다.
/// 사용법: 묶음의 PNG는 <see cref="EnhancedAssets.Picture"/>로, 메뉴 타이틀 BMP는 <see cref="From"/>으로 얻어 <see cref="EnhancedLayer.DrawPicture"/>에 넘긴다.
/// </summary>
/// <remarks>2026-12-25 DN-ENH-3에서 추가했다.</remarks>
public sealed class EnhancedPicture
{
    /// <summary>같은 타이틀 BMP에서 만든 그림을 다시 쓴다. BMP가 사라지면 함께 사라진다.</summary>
    private static readonly ConditionalWeakTable<MenuTitleImage, EnhancedPicture> Titles = [];

    /// <summary>마지막으로 쓴 크기의 그림이다. 화면을 다시 그릴 때마다 표본을 계산하지 않게 한다.</summary>
    private (int Width, int Height, uint[] Colors) _scaled;

    /// <summary>그림을 만든다.</summary>
    /// <param name="width">폭이다.</param>
    /// <param name="height">높이다.</param>
    /// <param name="colors">R이 최하위 바이트인 RGBA다. 알파 0은 투명이다.</param>
    /// <param name="palette">이 색을 만든 256색이다. null이면 화면 팔레트와 무관하게 항상 이 색을 쓴다.</param>
    public EnhancedPicture(int width, int height, uint[] colors, PaletteColor[]? palette)
    {
        ArgumentNullException.ThrowIfNull(colors);
        if (width < 1 || height < 1 || colors.Length != (long)width * height || palette is not null && palette.Length != 256) throw new ArgumentException("향상 그림의 크기 오류");
        Width = width; Height = height; Colors = colors; Palette = palette;
    }

    /// <summary>폭이다.</summary>
    public int Width { get; }

    /// <summary>높이다.</summary>
    public int Height { get; }

    /// <summary>R이 최하위 바이트인 RGBA다.</summary>
    public uint[] Colors { get; }

    /// <summary>색을 만든 팔레트다. 화면 팔레트의 같은 번호가 이 색과 다르면 그 칸은 논리 화면의 색을 쓴다.</summary>
    public PaletteColor[]? Palette { get; }

    /// <summary>메뉴 타이틀의 고해상도 BMP를 그림으로 바꾼다. 같은 BMP는 한 번만 바꾼다.</summary>
    /// <param name="title">BGRA 타이틀이다.</param>
    public static EnhancedPicture From(MenuTitleImage title) => Titles.GetValue(title, image =>
        new(image.Width, image.Height, [.. image.Colors.Select(color => color & 0xff00ff00u | (color >> 16 & 255) | (color & 255) << 16)], null));

    /// <summary>지정한 크기의 색을 돌려준다. 크기가 다르면 이웃 네 칸을 섞는다. 결과는 다음 크기 변경까지 유효하다.</summary>
    /// <param name="width">필요한 폭이다.</param>
    /// <param name="height">필요한 높이다.</param>
    public uint[] Scaled(int width, int height)
    {
        if (width == Width && height == Height) return Colors;
        if (_scaled.Width == width && _scaled.Height == height) return _scaled.Colors;
        if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
        var output = new uint[checked(width * height)];
        (int First, int Second, uint Weight)[] columns = Axis(Width, width), rows = Axis(Height, height);
        // 출력 행끼리는 서로 읽지 않는다.
        Parallel.For(0, height, y =>
        {
            var (top, bottom, down) = rows[y];
            // 가로·세로 가중치는 각각 0~256이다.
            for (int x = 0; x < width; x++)
            {
                var (left, right, across) = columns[x];
                uint a = Colors[top * Width + left], b = Colors[top * Width + right], c = Colors[bottom * Width + left], d = Colors[bottom * Width + right];
                // 투명 칸의 색은 의미가 없으므로 경계에서는 가까운 한 칸만 쓴다.
                if ((a & b & c & d) >> 24 != 255) { output[y * width + x] = down < 128 ? across < 128 ? a : b : across < 128 ? c : d; continue; }
                uint color = 0xff000000u;
                // 세 채널을 같은 반올림으로 섞는다.
                for (int shift = 0; shift <= 16; shift += 8)
                {
                    uint upper = (a >> shift & 255) * (256 - across) + (b >> shift & 255) * across, lower = (c >> shift & 255) * (256 - across) + (d >> shift & 255) * across;
                    color |= (upper * (256 - down) + lower * down + 32768 >> 16) << shift;
                }
                output[y * width + x] = color;
            }
        });
        _scaled = (width, height, output);
        return output;
    }

    /// <summary>한 축의 출력 칸마다 섞을 두 입력 칸과 두 번째 칸의 가중치(0~256)를 만든다.</summary>
    private static (int First, int Second, uint Weight)[] Axis(int source, int target)
    {
        var result = new (int, int, uint)[target];
        // 출력 칸 중심의 입력 위치를 256분의 1 단위로 구한다.
        for (int i = 0; i < target; i++)
        {
            long at = Math.Clamp(((2L * i + 1) * source * 128 / target) - 128, 0, (source - 1L) * 256);
            int first = (int)(at >> 8);
            result[i] = (first, Math.Min(first + 1, source - 1), (uint)(at & 255));
        }
        return result;
    }
}
