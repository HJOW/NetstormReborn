using System.Runtime.InteropServices;
using Netstorm.Client.Display;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 FreeTypeFont, Glyph 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>GDI가 없는 운영체제에서 배포 fonts 폴더의 윤곽선 글꼴을 시스템 FreeType으로 그린다.</summary>
/// <remarks>글꼴은 항상 외부 Noto Sans JP다. 라틴 글자도 들어 있어 Arial 캐시가 없는 크기의 대체로 쓴다.
/// 2026-12-27 R10-07(2.489)에서 추가했다. 라이브러리나 글꼴이 없으면 null을 돌려줘 호출자가 글자만 생략한다.</remarks>
public static class FreeTypeFont
{
    /// <summary>시스템 라이브러리 이름이다.</summary>
    private const string Library = "libfreetype.so.6";
    /// <summary>글자를 1비트로 그리는 표지와 회색조로 그리는 표지다.</summary>
    private const int RenderMono = 4 | 2 << 16, RenderGray = 4;
    /// <summary>64비트 FT_FaceRec의 단위·상승·하강·글리프 칸 위치다.</summary>
    private const int UnitsOffset = 136, AscenderOffset = 138, DescenderOffset = 140, GlyphOffset = 152;
    /// <summary>64비트 FT_GlyphSlotRec의 전진 폭·비트맵·왼쪽·위쪽 위치다.</summary>
    private const int AdvanceOffset = 128, BitmapOffset = 152, LeftOffset = 192, TopOffset = 196;

    /// <summary>라이브러리를 시작한다.</summary>
    [DllImport(Library)] private static extern int FT_Init_FreeType(out nint library);
    /// <summary>글꼴 파일을 연다.</summary>
    [DllImport(Library)] private static extern int FT_New_Face(nint library, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, nint index, out nint face);
    /// <summary>em 크기를 픽셀로 정한다.</summary>
    [DllImport(Library)] private static extern int FT_Set_Pixel_Sizes(nint face, uint width, uint height);
    /// <summary>가변 글꼴 축 값을 16.16 고정소수로 정한다.</summary>
    [DllImport(Library)] private static extern int FT_Set_Var_Design_Coordinates(nint face, uint count, nint[] values);
    /// <summary>기울임 변환을 정한다.</summary>
    [DllImport(Library)] private static extern void FT_Set_Transform(nint face, nint[]? matrix, nint delta);
    /// <summary>한 글자를 읽고 그린다.</summary>
    [DllImport(Library)] private static extern int FT_Load_Char(nint face, nuint code, int flags);
    /// <summary>글자가 글꼴에 있는지 본다. 없으면 0이다.</summary>
    [DllImport(Library)] private static extern uint FT_Get_Char_Index(nint face, nuint code);

    /// <summary>한 글꼴을 여러 스레드가 함께 바꾸지 않게 하는 잠금이다.</summary>
    private static readonly object Gate = new();
    /// <summary>글꼴 파일별로 한 번만 연 핸들이다. 0은 실패다.</summary>
    private static readonly Dictionary<string, nint> Faces = [];

    /// <summary>한 글자의 픽셀 덮임과 배치다.</summary>
    /// <param name="Coverage">0~255 덮임이다.</param>
    /// <param name="Width">비트맵 폭이다.</param>
    /// <param name="Rows">비트맵 높이다.</param>
    /// <param name="Left">기준점에서 비트맵 왼쪽까지다.</param>
    /// <param name="Top">기준선에서 비트맵 위까지다.</param>
    /// <param name="Advance">전진 폭이다.</param>
    public readonly record struct Glyph(byte[] Coverage, int Width, int Rows, int Left, int Top, int Advance);

    /// <summary>글꼴을 열어 크기·굵기·기울임을 맞춘다.</summary>
    /// <param name="file">글꼴 파일이다.</param>
    /// <param name="height">양수는 글자 칸 높이, 음수는 em 높이다. GDI의 뜻과 같다.</param>
    /// <param name="weight">굵기다. 0은 보통 400이다.</param>
    /// <param name="italic">기울임 여부다.</param>
    /// <returns>핸들과 상승·칸 높이 픽셀이다. 열지 못하면 핸들이 0이다.</returns>
    private static (nint Face, int Ascent, int Height) Select(string file, int height, int weight, bool italic)
    {
        if (!Faces.TryGetValue(file, out nint face))
        {
            try { face = File.Exists(file) && FT_Init_FreeType(out nint library) == 0 && FT_New_Face(library, file, 0, out nint opened) == 0 ? opened : 0; }
            catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { ErrorLog.Note("FreeType 사용 불가: " + error.Message); }
            Faces[file] = face;
        }
        if (face == 0) return default;
        int units = (ushort)Marshal.ReadInt16(face, UnitsOffset), up = Marshal.ReadInt16(face, AscenderOffset), down = -Marshal.ReadInt16(face, DescenderOffset);
        if (units == 0 || up + down <= 0) return default;
        double em = height < 0 ? -height : Math.Max(1, Math.Round((double)height * units / (up + down)));
        _ = FT_Set_Var_Design_Coordinates(face, 1, [(nint)(weight is < 1 or > 900 ? 400 : weight) << 16]);
        FT_Set_Transform(face, italic ? [0x10000, 0x3600, 0, 0x10000] : null, 0);
        if (FT_Set_Pixel_Sizes(face, 0, (uint)em) != 0) return default;
        int ascent = (int)Math.Round(up * em / units);
        return (face, ascent, ascent + (int)Math.Round(down * em / units));
    }

    /// <summary>이 글꼴 파일을 열 수 있는지 본다. 라이브러리나 파일이 없으면 거짓이다.</summary>
    /// <param name="file">글꼴 파일이다.</param>
    public static bool CanOpen(string file) { lock (Gate) return Select(file, -12, 400, false).Face != 0; }

    /// <summary>현재 크기로 한 글자를 그린다.</summary>
    /// <param name="face">글꼴 핸들이다.</param>
    /// <param name="code">유니코드 번호다.</param>
    /// <param name="mono">참이면 1비트, 거짓이면 회색조다.</param>
    private static Glyph? Draw(nint face, uint code, bool mono)
    {
        if (FT_Get_Char_Index(face, code) == 0 || FT_Load_Char(face, code, mono ? RenderMono : RenderGray) != 0) return null;
        nint slot = Marshal.ReadIntPtr(face, GlyphOffset);
        int rows = Marshal.ReadInt32(slot, BitmapOffset), width = Marshal.ReadInt32(slot, BitmapOffset + 4), pitch = Marshal.ReadInt32(slot, BitmapOffset + 8);
        nint buffer = Marshal.ReadIntPtr(slot, BitmapOffset + 16); byte[] coverage = new byte[rows * width];
        // 1비트 행은 높은 비트부터 왼쪽 픽셀이다.
        for (int y = 0; y < rows; y++)
            // 글리프 비트맵을 1바이트 덮임 값 배열로 옮긴다.
            for (int x = 0; x < width; x++)
                coverage[y * width + x] = mono ? (byte)((Marshal.ReadByte(buffer, y * pitch + x / 8) & 0x80 >> x % 8) != 0 ? 255 : 0) : Marshal.ReadByte(buffer, y * pitch + x);
        return new(coverage, width, rows, Marshal.ReadInt32(slot, LeftOffset), Marshal.ReadInt32(slot, TopOffset), (int)(Marshal.ReadInt64(slot, AdvanceOffset) + 32 >> 6));
    }

    /// <summary>글자를 색 번호 캔버스에 놓고 밑줄·취소선을 더한다.</summary>
    /// <param name="glyph">놓을 글자다.</param>
    /// <param name="pixels">캔버스다.</param>
    /// <param name="pitch">캔버스 한 행의 바이트 수다.</param>
    /// <param name="x">글자 기준점의 가로 위치다.</param>
    /// <param name="ascent">기준선의 세로 위치다.</param>
    /// <param name="width">쓸 수 있는 폭이다.</param>
    /// <param name="rows">쓸 수 있는 높이다.</param>
    /// <param name="ink">글자 색 번호다.</param>
    /// <param name="underline">밑줄 여부다.</param>
    /// <param name="strikeout">취소선 여부다.</param>
    private static void Place(Glyph glyph, byte[] pixels, int pitch, int x, int ascent, int width, int rows, byte ink, bool underline, bool strikeout)
    {
        // 그림 범위 안의 점에만 글자 색을 찍는다.
        void Put(int column, int row) { if (column >= 0 && column < width && row >= 0 && row < rows) pixels[row * pitch + column] = ink; }
        // 덮인 픽셀만 옮긴다.
        for (int row = 0; row < glyph.Rows; row++)
            // 글리프의 덮인 열만 화면 위치에 찍는다.
            for (int column = 0; column < glyph.Width; column++) if (glyph.Coverage[row * glyph.Width + column] != 0) Put(x + glyph.Left + column, ascent - glyph.Top + row);
        // 줄은 전진 폭 전체에 한 픽셀로 긋는다.
        for (int column = 0; column < glyph.Advance; column++) { if (underline) Put(x + column, ascent + 1); if (strikeout) Put(x + column, ascent - ascent / 3); }
    }

    /// <summary>확장 글자 한 자를 GDI 경로와 같은 배치로 그린다.</summary>
    /// <param name="request">글꼴·크기·글자 요청이다.</param>
    /// <returns>그린 픽셀이다. 글자나 글꼴이 없으면 null이다.</returns>
    public static OutlineGlyphPixels? DrawOutlineGlyph(OutlineGlyphRequest request)
    {
        lock (Gate)
        {
            (nint face, int ascent, int height) = Select(request.File, request.Height, request.Weight, request.Italic);
            if (face == 0 || Draw(face, request.CodePoint, true) is not { } glyph) return null;
            int shift = Math.Max(0, request.LatinAscent - ascent), width = glyph.Advance + 2, rows = Math.Max(height, request.LatinHeight) + 1 + shift;
            if (glyph.Advance <= 0 || width > WindowsBitmapFont.CanvasWidth || rows >= WindowsBitmapFont.CanvasHeight) return null;
            byte[] pixels = new byte[WindowsBitmapFont.CanvasWidth * WindowsBitmapFont.CanvasHeight]; Array.Fill(pixels, WindowsBitmapFont.Background);
            Place(glyph, pixels, WindowsBitmapFont.CanvasWidth, 0, shift + ascent, width, rows, WindowsBitmapFont.Ink, request.Underline, request.Strikeout);
            return new(pixels, WindowsBitmapFont.CanvasWidth, width, rows, glyph.Advance);
        }
    }

    /// <summary>한 문장을 회색조로 그린다. 로딩 화면이 쓴다.</summary>
    /// <param name="file">글꼴 파일이다.</param>
    /// <param name="emHeight">em 높이 픽셀이다.</param>
    /// <param name="text">그릴 문장이다.</param>
    /// <returns>덮임·폭·높이다. 글꼴이 없으면 null이다.</returns>
    public static (byte[] Coverage, int Width, int Height)? DrawText(string file, int emHeight, string text)
    {
        lock (Gate)
        {
            (nint face, int ascent, int height) = Select(file, -emHeight, 400, false); if (face == 0) return null;
            Glyph[] glyphs = [.. text.EnumerateRunes().Select(rune => Draw(face, (uint)rune.Value, false)).Where(glyph => glyph.HasValue).Select(glyph => glyph!.Value)];
            int width = glyphs.Sum(glyph => glyph.Advance), x = 0; if (width == 0) return null; byte[] coverage = new byte[width * height];
            // 글자를 전진 폭만큼 옮기며 더 진한 덮임을 남긴다.
            foreach (Glyph glyph in glyphs)
            {
                // 글자마다 덮임 값을 줄 버퍼에 큰 값으로 합친다.
                for (int row = 0; row < glyph.Rows; row++)
                    // 글리프 한 행의 열을 돌며 범위 안의 덮임 값을 합친다.
                    for (int column = 0; column < glyph.Width; column++)
                    {
                        int left = x + glyph.Left + column, top = ascent - glyph.Top + row;
                        if (left >= 0 && left < width && top >= 0 && top < height) coverage[top * width + left] = Math.Max(coverage[top * width + left], glyph.Coverage[row * glyph.Width + column]);
                    }
                x += glyph.Advance;
            }
            return (coverage, width, height);
        }
    }

    /// <summary>CP1252의 0x80~0x9F가 뜻하는 유니코드다. 0은 비어 있는 칸이다.</summary>
    private static readonly ushort[] Windows1252 =
    [
        0x20ac, 0, 0x201a, 0x192, 0x201e, 0x2026, 0x2020, 0x2021, 0x2c6, 0x2030, 0x160, 0x2039, 0x152, 0, 0x17d, 0,
        0, 0x2018, 0x2019, 0x201c, 0x201d, 0x2022, 0x2013, 0x2014, 0x2dc, 0x2122, 0x161, 0x203a, 0x153, 0, 0x17e, 0x178,
    ];

    /// <summary>동봉 캐시에 없는 라틴 글꼴을 외부 Noto Sans JP로 만든다.</summary>
    /// <param name="height">요청 글자 칸 높이다.</param>
    /// <param name="weight">굵기다.</param>
    /// <param name="style">글꼴 모양이다.</param>
    /// <returns>원본 네 표와 글자 그림이 있는 글꼴이다.</returns>
    /// <remarks>Arial·Courier New와 글자 폭이 다르다. 동봉 캐시가 있는 크기는 이 경로로 오지 않는다.</remarks>
    public static BitmapFont Generate(int height, int weight, FontStyle style)
    {
        string file = JapaneseFontFamily.FindFile(AppContext.BaseDirectory) ?? throw new FileNotFoundException("대체 글꼴 fonts/NotoSansJP-VariableFont_wght.ttf가 없습니다");
        lock (Gate)
        {
            // Noto는 줄 높이가 커서 칸 높이로 맞추면 글자와 공백이 작아진다. Arial의 상승 0.905·하강 0.212 비율로 em과 기준선을 정한다.
            int em = Math.Max(1, (int)Math.Round(height / 1.117)), ascent = (int)Math.Round(em * 0.905), cell = height;
            (nint face, _, _) = Select(file, -em, weight, style == FontStyle.Italic);
            if (face == 0) throw new InvalidOperationException("FreeType(libfreetype.so.6)으로 글꼴을 만들 수 없습니다");
            return WindowsBitmapFont.BuildCache(cell, ascent, (byte code, byte[] pixels) =>
            {
                uint unicode = code is >= 0x80 and < 0xa0 ? Windows1252[code - 0x80] : code;
                Glyph glyph = unicode >= 32 && Draw(face, unicode, true) is { } drawn ? drawn : new([], 0, 0, 0, 0, Math.Max(1, cell / 3));
                int before = Math.Min(0, glyph.Left), body = Math.Max(1, Math.Max(glyph.Advance, glyph.Left + glyph.Width) - before);
                Place(glyph, pixels, WindowsBitmapFont.CanvasWidth, -before, ascent, body + 2, cell + 1, WindowsBitmapFont.Ink, style == FontStyle.Underline, style == FontStyle.Strikeout);
                return (before, body, glyph.Advance - before - body);
            });
        }
    }
}
