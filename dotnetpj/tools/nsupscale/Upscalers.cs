using Netstorm.Assets;

// 화면 확대 필터의 네임스페이스다. 이 파일에는 IndexMethod, Upscalers, Source 형식이 있다.
namespace Netstorm.Upscale;

/// <summary>색 번호를 새로 만들지 않는 결정적 2배 확대 방식이다. (2.386, DN-UPTOOL-3)</summary>
public enum IndexMethod
{
    /// <summary>한 칸을 2×2로 복제한다.</summary>
    Nearest,
    /// <summary>EPX/Scale2x 규칙이다.</summary>
    Epx,
    /// <summary>MMPX(McGuire·Gagiu 2021) 규칙이다.</summary>
    Mmpx,
}

/// <summary>
/// 색 번호 그림의 2배 확대다. 출력의 모든 칸은 원본 칸 E 와 상하좌우 B·D·F·H 중 하나를 그대로 옮기므로
/// 색 번호와 투명 여부가 새로 생기지 않는다(소유자 색 범위 치환·그림자·섬광이 그대로 동작).
/// 그림 밖은 가장자리 칸을 연장한 것으로 본다(지형 타일 이음새를 지키기 위해).
/// 사용법: <c>IndexedImage big = Upscalers.Scale2x(image, IndexMethod.Mmpx, palette);</c> (2.386)
/// </summary>
public static class Upscalers
{
    /// <summary>비교용 값에서 투명 칸이다. 불투명 칸은 색 번호 0~255 를 그대로 쓴다.</summary>
    private const int Clear = -1;

    /// <summary>2배 확대 결과를 만든다. 팔레트는 MMPX 의 밝기 비교에만 쓴다.</summary>
    public static IndexedImage Scale2x(IndexedImage image, IndexMethod method, Palette palette)
    {
        var source = new Source(image, palette);
        int width = image.Width * 2;
        var indices = new byte[width * image.Height * 2];
        var opaque = new bool[indices.Length];
        Span<int> block = stackalloc int[4];
        // 원본 칸마다 2×2 출력을 정한다.
        for (int y = 0; y < image.Height; y++)
        {
            // 원본 화소마다 선택한 방식으로 2×2 화소를 만든다.
            for (int x = 0; x < image.Width; x++)
            {
                switch (method)
                {
                    case IndexMethod.Nearest:
                        block.Fill(source.At(x, y));
                        break;
                    case IndexMethod.Epx:
                        Epx(source, x, y, block);
                        break;
                    case IndexMethod.Mmpx:
                        Mmpx(source, x, y, block);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(method));
                }
                // J(왼쪽 위)·K(오른쪽 위)·L(왼쪽 아래)·M(오른쪽 아래) 순서로 쓴다.
                for (int k = 0; k < 4; k++)
                {
                    int target = (y * 2 + k / 2) * width + x * 2 + k % 2;
                    if (block[k] == Clear) continue;
                    indices[target] = (byte)block[k];
                    opaque[target] = true;
                }
            }
        }
        return new IndexedImage(width, image.Height * 2, indices, opaque);
    }

    /// <summary>EPX/Scale2x 규칙: 두 이웃이 같고 반대쪽과 다를 때 그 모서리를 이웃 색으로 채운다.</summary>
    private static void Epx(Source source, int x, int y, Span<int> block)
    {
        int b = source.At(x, y - 1), d = source.At(x - 1, y), e = source.At(x, y), f = source.At(x + 1, y), h = source.At(x, y + 1);
        block[0] = d == b && b != f && d != h ? d : e;
        block[1] = b == f && b != d && f != h ? f : e;
        block[2] = d == h && d != b && h != f ? d : e;
        block[3] = h == f && d != h && b != f ? f : e;
    }

    // ------------------------------------------------------------------------------------------------------------
    // 아래 Mmpx 의 규칙은 MMPX 저자들의 참고 구현(C99 판: github.com/ITotalJustice/mmpx 의 mmpx.c)을 옮긴 것이다.
    //
    //   Copyright 2020 Morgan McGuire & Mara Gagiu. Available under the MIT license.
    //   https://casual-effects.com/research/McGuire2021PixelArt/index.html
    //
    //   Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated
    //   documentation files (the "Software"), to deal in the Software without restriction, including without limitation
    //   the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software,
    //   and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
    //   The above copyright notice and this permission notice shall be included in all copies or substantial portions
    //   of the Software. THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND.
    //
    // 바꾼 점: 색 대신 색 번호(투명은 -1)를 비교하고, 그림 밖 좌표는 네 방향 모두 가장자리로 고정한다.
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>MMPX 규칙으로 한 칸의 2×2 출력을 정한다.</summary>
    private static void Mmpx(Source s, int x, int y, Span<int> block)
    {
        int a = s.At(x - 1, y - 1), b = s.At(x, y - 1), c = s.At(x + 1, y - 1);
        int d = s.At(x - 1, y), e = s.At(x, y), f = s.At(x + 1, y);
        int g = s.At(x - 1, y + 1), h = s.At(x, y + 1), i = s.At(x + 1, y + 1);
        int j = e, k = e, l = e, m = e;
        // 3×3 이 모두 같으면 바꿀 것이 없다.
        if (a != e || b != e || c != e || d != e || f != e || g != e || h != e || i != e)
        {
            int q = s.At(x - 2, y), r = s.At(x + 2, y), p = s.At(x, y - 2), t = s.At(x, y + 2);
            long bl = s.Luma(b), dl = s.Luma(d), el = s.Luma(e), fl = s.Luma(f), hl = s.Luma(h);

            // 1:1 기울기
            if (d == b && d != h && d != f && (el >= dl || e == a) && Any(e, a, c, g) && (el < dl || a != d || e != p || e != q)) j = d;
            if (b == f && b != d && b != h && (el >= bl || e == c) && Any(e, a, c, i) && (el < bl || c != b || e != p || e != r)) k = b;
            if (h == d && h != f && h != b && (el >= hl || e == g) && Any(e, a, g, i) && (el < hl || g != h || e != t || e != q)) l = h;
            if (f == h && f != b && f != d && (el >= fl || e == i) && Any(e, c, g, i) && (el < fl || i != h || e != r || e != t)) m = f;

            // 교차
            if (e != f && All(e, c, i, d, q) && f == b && f == h && f != s.At(x + 3, y)) k = m = f;
            if (e != d && All(e, a, g, f, r) && d == b && d == h && d != s.At(x - 3, y)) j = l = d;
            if (e != h && All(e, g, i, b, p) && h == d && h == f && h != s.At(x, y + 3)) l = m = h;
            if (e != b && All(e, a, c, h, t) && b == d && b == f && b != s.At(x, y - 3)) j = k = b;
            if (bl < el && All(e, g, h, i, t) && None(e, a, d, c, f)) j = k = b;
            if (hl < el && All(e, a, b, c, p) && None(e, d, g, i, f)) l = m = h;
            if (fl < el && All(e, a, d, g, q) && None(e, b, c, i, h)) k = m = f;
            if (dl < el && All(e, c, f, i, r) && None(e, b, a, g, h)) j = l = d;

            // 2:1 기울기. 같은 묶음의 두 줄은 차례로 실행되므로 둘째 줄은 첫 줄이 바꾼 값을 읽는다.
            if (h != b)
            {
                if (h != a && h != e && h != c)
                {
                    if (h == g && h == f && h == r && h != d && h != s.At(x + 2, y - 1)) l = m;
                    if (h == i && h == d && h == q && h != f && h != s.At(x - 2, y - 1)) m = l;
                }
                if (b != i && b != g && b != e)
                {
                    if (b == a && b == f && b == r && b != d && b != s.At(x + 2, y + 1)) j = k;
                    if (b == c && b == d && b == q && b != f && b != s.At(x - 2, y + 1)) k = j;
                }
            }
            if (f != d)
            {
                if (d != i && d != e && d != c)
                {
                    if (d == a && d == h && d == t && d != b && d != s.At(x + 1, y + 2)) j = l;
                    if (d == g && d == b && d == p && d != h && d != s.At(x + 1, y - 2)) l = j;
                }
                if (f != e && f != a && f != g)
                {
                    if (f == c && f == h && f == t && f != b && f != s.At(x - 1, y + 2)) k = m;
                    if (f == i && f == b && f == p && f != h && f != s.At(x - 1, y - 2)) m = k;
                }
            }
        }
        block[0] = j;
        block[1] = k;
        block[2] = l;
        block[3] = m;
    }

    /// <summary>value 가 셋 중 하나와 같은지 본다.</summary>
    private static bool Any(int value, int a, int b, int c) => value == a || value == b || value == c;

    /// <summary>value 가 넷 모두와 같은지 본다.</summary>
    private static bool All(int value, int a, int b, int c, int d) => value == a && value == b && value == c && value == d;

    /// <summary>value 가 넷 모두와 다른지 본다.</summary>
    private static bool None(int value, int a, int b, int c, int d) => value != a && value != b && value != c && value != d;

    /// <summary>가장자리를 연장해 읽는 원본 그림이다.</summary>
    private readonly struct Source(IndexedImage image, Palette palette)
    {
        /// <summary>(x, y)의 비교용 값이다. 범위 밖 좌표는 가장 가까운 칸으로 고정한다.</summary>
        public int At(int x, int y)
        {
            x = Math.Clamp(x, 0, image.Width - 1);
            y = Math.Clamp(y, 0, image.Height - 1);
            int offset = y * image.Width + x;
            return image.Opaque[offset] ? image.Indices[offset] : Clear;
        }

        /// <summary>참고 구현의 밝기식 (R+G+B+1)×(256−알파)다. 투명은 알파 0, 불투명은 255 다.</summary>
        public long Luma(int value)
        {
            if (value == Clear) return 256;
            Rgb color = palette[value];
            return color.R + color.G + color.B + 1;
        }
    }
}
