using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netstorm.Assets;
using Netstorm.Client.Display;

// 원본의 시작 로딩 화면(두루마리 그림과 우하단 Loading/Please Wait)을 첫 초기화 전에 한 번 보여 준다.
// 근거: cpppj ClientMain.cpp의 PaintLoadingLogical(원본 00436260). 2026-12-19 2.325에서 DN-START-LOAD-1로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>무거운 초기화 동안 흰 빈 창 대신 원본 로딩 화면이 보이게 한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>원본 배치 값이다. 글자 크기(포인트), 오른쪽 여백, 아래 여백이다.</summary>
    private const int LoadingFontPoints = 20, LoadingMarginX = 10, LoadingMarginY = 0x14;

    /// <summary>논리 화면 크기의 로딩 화면을 만들어 창에 한 번 내보낸다. 실패해도 초기화는 계속한다.</summary>
    private void PresentNativeLoadingScreen()
    {
        if (_batch is null) return;
        try
        {
            int width = _driver.Screen.Width, height = _driver.Screen.Height;
            var pixels = new Color[width * height];
            Array.Fill(pixels, Color.Black);
            DrawLoadingBitmap(pixels, width, height);
            int textLeft = DrawLoadingText(pixels, width, height);
            if (OperatingSystem.IsWindows() && DlssUpscaler.FilesInstalled)
            {
                // NVIDIA 라이선스가 시작 화면과 크레딧의 표기를 요구한다. 왼쪽 아래에 작게 쓴다. 2027-01-02 DN-DLSS-3(2.527)
                ProductPresentation.GraphicsNotice = DlssUpscaler.Notice;
                DrawLoadingOutlineText(pixels, width, height, DlssUpscaler.Notice, "", false, LoadingTextHeight() / 2, textLeft - 2 * LoadingMarginX, left: true);
            }
            using var texture = new Texture2D(GraphicsDevice, width, height);
            texture.SetData(pixels);
            Rectangle client = Window.ClientBounds;
            var output = HostPresentation.IntegerFitRect(width, height, Math.Max(1, client.Width), Math.Max(1, client.Height));
            // MonoGame은 첫 반복 직전까지 창을 숨겨 두므로 여기서 먼저 보인다. 그러지 않으면 로딩이 끝난 뒤에야 창이 나타난다.
            // 숨은 창에 한 번 그려 두고 보인 뒤 다시 그려서 흰 빈 창이 보이는 시간을 줄인다. (2026-12-25 DN 2.465)
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) ShowSdlWindow();
                GraphicsDevice.Clear(Color.Black);
                _batch.Begin(samplerState: SamplerState.PointClamp);
                _batch.Draw(texture, new Rectangle(output.Left, output.Top, output.Right - output.Left, output.Bottom - output.Top), Color.White);
                _batch.End();
                GraphicsDevice.Present();
            }
        }
        catch (Exception error) when (error is InvalidDataException or InvalidOperationException or ExternalException)
        {
            ErrorLog.Note("시작 로딩 화면 생략: " + error.Message);
        }
    }

    /// <summary>SDL2의 창 표시 함수 형식이다.</summary>
    /// <param name="window">SDL 창 포인터다.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void SdlShowWindow(nint window);

    /// <summary>숨겨진 게임 창을 바로 보인다. 이미 보이는 창에는 아무 일도 하지 않으며, SDL2를 찾지 못하면 종전처럼 나중에 나타난다.</summary>
    /// <remarks>2026-12-25 DN 2.465에서 추가했다. 창 핸들은 MonoGame이 이미 쓰는 SDL 창이다.</remarks>
    private void ShowSdlWindow()
    {
        if (!OperatingSystem.IsWindows()) { SdlLibrary.Show(Window.Handle); return; } // 2026-12-27 R10-10(2.489)
        if (!NativeLibrary.TryLoad("SDL2", typeof(Microsoft.Xna.Framework.Game).Assembly, null, out nint library)) return;
        try
        {
            if (NativeLibrary.TryGetExport(library, "SDL_ShowWindow", out nint show)) Marshal.GetDelegateForFunctionPointer<SdlShowWindow>(show)(Window.Handle);
        }
        finally { NativeLibrary.Free(library); }
    }

    /// <summary>원본 RT_BITMAP147(8bpp, 아래 행부터)을 화면 가운데에 원래 크기로 그린다.</summary>
    private static void DrawLoadingBitmap(Color[] pixels, int width, int height)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Loading147.bmp")
            ?? throw new InvalidDataException("로딩 그림 자원이 없습니다");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        ReadOnlySpan<byte> file = memory.ToArray();
        int bits = BinaryPrimitives.ReadInt32LittleEndian(file[10..]), header = BinaryPrimitives.ReadInt32LittleEndian(file[14..]);
        int imageWidth = BinaryPrimitives.ReadInt32LittleEndian(file[18..]), imageHeight = BinaryPrimitives.ReadInt32LittleEndian(file[22..]);
        if (file[0] != 'B' || file[1] != 'M' || BinaryPrimitives.ReadInt16LittleEndian(file[28..]) != 8 || imageWidth <= 0 || imageHeight <= 0)
            throw new InvalidDataException("로딩 그림 형식이 다릅니다");
        ReadOnlySpan<byte> palette = file.Slice(14 + header, 256 * 4);
        int stride = (imageWidth + 3) & ~3, left = (width - imageWidth) / 2, top = (height - imageHeight) / 2;
        // 파일은 아래 행부터 있으므로 위 행부터 옮긴다. 화면 밖은 자른다.
        for (int row = 0; row < imageHeight; row++)
        {
            int y = top + row;
            if (y < 0 || y >= height) continue;
            ReadOnlySpan<byte> line = file.Slice(bits + (imageHeight - 1 - row) * stride, imageWidth);
            // 비트맵 한 행의 열을 화면 안에서만 옮긴다.
            for (int column = 0; column < imageWidth; column++)
            {
                int x = left + column;
                if (x < 0 || x >= width) continue;
                int entry = line[column] * 4;
                pixels[y * width + x] = new Color(palette[entry + 2], palette[entry + 1], palette[entry]);
            }
        }
    }

    /// <summary>두 줄의 문구를 현재 언어의 글꼴로 오른쪽 아래에 그린다.</summary>
    /// <param name="pixels">로딩 화면 픽셀이다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <remarks>한국어는 갈무리11, 일본어는 Noto Sans JP, 그 밖은 Arial이다. 글꼴 파일이 없으면 Arial 경로로 돌아간다.
    /// 근거: cpppj 1579의 PaintLoadingLogical. 2026-12-26 DN 2.475(DN-CP1579-1-01, DN-LANG-3-04)에서 언어별 글꼴을 나눴다.</remarks>
    /// <returns>그린 글자의 왼쪽 위치다. 왼쪽 아래의 NVIDIA 표기가 여기까지 쓸 수 있다. 2027-01-03 DN-DPI-1(2.531)에서 추가했다.</returns>
    private int DrawLoadingText(Color[] pixels, int width, int height)
    {
        string language = _startup?.Configuration.Configuration.Get("currentLanguage") ?? "english";
        byte[]? table = _startup?.Files.TryReadAllBytes("d/xlat." + language);
        XlatTable? translation = table is null ? null : XlatTable.FromFileBytes(table);
        string loading = translation?.Translate("Loading") ?? "Loading", wait = translation?.Translate("Please Wait") ?? "Please Wait";
        if (language == RootLanguageNumbers.Names[RootLanguageNumbers.Korean] && DrawLoadingBitmapText(pixels, width, height, loading, wait) is { } bitmapLeft) return bitmapLeft;
        if (!OperatingSystem.IsWindows()) { DrawLoadingFreeType(pixels, width, height, loading, wait); return width; } // NVIDIA 표기는 Windows에만 있다.
        string? japanese = language == RootLanguageNumbers.Names[RootLanguageNumbers.Japanese] ? JapaneseFontFamily.FindFile(AppContext.BaseDirectory) : null;
        return DrawLoadingOutlineText(pixels, width, height, loading, wait, japanese is not null && WindowsBitmapFont.RegisterPrivateFile(japanese), LoadingTextHeight(),
            LoadingTextFit.TextLimit(width, LoadingMarginX));
    }

    /// <summary>GDI가 없는 운영체제에서 외부 Noto Sans JP로 두 줄을 그린다. 글꼴이 없으면 그리지 않는다.</summary>
    /// <param name="pixels">로딩 화면 픽셀이다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="loading">첫 줄이다.</param>
    /// <param name="wait">둘째 줄이다.</param>
    /// <remarks>2026-12-27 R10-07(2.489)에서 추가했다. 줄 배치는 GDI 경로와 같다.</remarks>
    private static void DrawLoadingFreeType(Color[] pixels, int width, int height, string loading, string wait)
    {
        if (JapaneseFontFamily.FindFile(AppContext.BaseDirectory) is not { } file || FreeTypeFont.DrawText(file, LoadingTextHeight(), loading) is not { } first
            || FreeTypeFont.DrawText(file, LoadingTextHeight(), wait) is not { } second) return;
        int x = Math.Min(width - first.Width, width - second.Width) - LoadingMarginX;
        // 덮임만큼 흰색을 섞는다.
        void Blend((byte[] Coverage, int Width, int Height) line, int top)
        {
            // 글자 줄의 행을 돌며 덮임 값을 화면에 섞는다.
            for (int row = 0; row < line.Height; row++)
                // 글자 줄의 열을 돌며 덮인 화소를 흰색과 섞는다.
                for (int column = 0; column < line.Width; column++)
                {
                    int level = line.Coverage[row * line.Width + column], px = x + column, py = top + row;
                    if (level != 0 && px >= 0 && px < width && py >= 0 && py < height) pixels[py * width + px] = Color.Lerp(pixels[py * width + px], Color.White, level / 255f);
                }
        }
        Blend(first, height - first.Height - second.Height - LoadingMarginY); Blend(second, height - second.Height - LoadingMarginY);
    }

    /// <summary>원본 20포인트의 현재 화면 픽셀 높이다. 화면 배율을 알 수 없는 운영체제에서는 96dpi로 본다.</summary>
    /// <remarks>2026-12-26 DN 2.475에서 비트맵 글꼴과 GDI 글꼴이 함께 쓰도록 나눴다.
    /// 화면 배율을 스스로 처리하므로 배율이 125%면 120을 읽어 글자도 그만큼 커진다(cpppj와 같다). 2027-01-03 DN-DPI-1(2.531)</remarks>
    private static int LoadingTextHeight()
    {
        int dpi = 96;
        if (OperatingSystem.IsWindows())
        {
            nint screen = GetDC(0);
            try { dpi = GetDeviceCaps(screen, 90); } finally { _ = ReleaseDC(0, screen); }
        }
        return (int)Math.Round(LoadingFontPoints * dpi / 72.0);
    }

    /// <summary>외부 갈무리11 비트맵으로 두 줄을 그린다.</summary>
    /// <param name="pixels">로딩 화면 픽셀이다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="loading">첫 줄이다.</param>
    /// <param name="wait">둘째 줄이다.</param>
    /// <returns>그린 글자의 왼쪽 위치다. 글꼴 파일이나 글자가 없어 그리지 못했으면 null이다.</returns>
    /// <remarks>2026-12-26 DN 2.475(DN-CP1579-1-01)에서 추가했다.</remarks>
    private static int? DrawLoadingBitmapText(Color[] pixels, int width, int height, string loading, string wait)
    {
        string file = Path.Combine(AppContext.BaseDirectory, KoreanFontFamily.RegularFile.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(file) || EmbeddedBitmapFont.Load(file) is not { } font) return null;
        int textHeight = LoadingTextHeight();
        if (LoadingBitmapLine.Create(font, loading, textHeight) is not { } first || LoadingBitmapLine.Create(font, wait, textHeight) is not { } second) return null;
        int limit = LoadingTextFit.TextLimit(width, LoadingMarginX);
        // 자리보다 넓으면 높이를 낮춰 다시 만든다. 획을 지키는 정수 배율이라 비율로 한 번에 맞출 수 없다. 2027-01-03 DN-DPI-1(2.531)
        while (Math.Max(first.Width, second.Width) > limit && textHeight > 1)
        {
            textHeight--;
            first = LoadingBitmapLine.Create(font, loading, textHeight)!; second = LoadingBitmapLine.Create(font, wait, textHeight)!;
        }
        int x = Math.Min(width - first.Width, width - second.Width) - LoadingMarginX;
        FillLoadingLine(pixels, width, height, x, height - first.Height - second.Height - LoadingMarginY, first);
        FillLoadingLine(pixels, width, height, x, height - second.Height - LoadingMarginY, second);
        return x;
    }

    /// <summary>한 줄의 글자 네모를 흰색으로 채운다. 화면 밖은 자른다.</summary>
    /// <param name="pixels">로딩 화면 픽셀이다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="x">줄의 왼쪽이다.</param>
    /// <param name="y">줄의 위쪽이다.</param>
    /// <param name="line">그릴 줄이다.</param>
    /// <remarks>2026-12-26 DN 2.475(DN-CP1579-1-01)에서 추가했다.</remarks>
    private static void FillLoadingLine(Color[] pixels, int width, int height, int x, int y, LoadingBitmapLine line)
    {
        // 네모마다 화면과 겹치는 행을 한 번에 칠한다.
        foreach ((int left, int top, int size) in line.Ink)
        {
            int start = Math.Max(0, x + left), end = Math.Min(width, x + left + size);
            // 화면 안에 걸친 행에 흰색 가로 막대를 채운다.
            for (int row = Math.Max(0, y + top); row < Math.Min(height, y + top + size) && start < end; row++) Array.Fill(pixels, Color.White, row * width + start, end - start);
        }
    }

    /// <summary>GDI 윤곽선 글꼴로 두 줄을 그린다. 두 줄의 왼쪽은 더 긴 줄에 맞춘다.</summary>
    /// <param name="pixels">로딩 화면 픽셀이다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="loading">첫 줄이다.</param>
    /// <param name="wait">둘째 줄이다.</param>
    /// <param name="japanese">참이면 등록해 둔 Noto Sans JP, 거짓이면 Arial을 쓴다.</param>
    /// <param name="textHeight">글자의 픽셀 높이다.</param>
    /// <param name="limit">글자가 쓸 수 있는 폭이다. 넘으면 글자를 줄인다. 2027-01-03 DN-DPI-1(2.531)에서 추가했다.</param>
    /// <param name="left">참이면 왼쪽 아래, 거짓이면 원본처럼 오른쪽 아래에 쓴다.</param>
    /// <returns>그린 글자의 왼쪽 위치다.</returns>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static int DrawLoadingOutlineText(Color[] pixels, int width, int height, string loading, string wait, bool japanese, int textHeight, int limit, bool left = false)
    {
        nint screen = GetDC(0), dc = CreateCompatibleDC(screen);
        nint font = 0, bitmap = 0, previousBitmap = 0, previousFont = 0;
        try
        {
            var info = new BitmapInfoHeader { Size = 40, Width = width, Height = -height, Planes = 1, BitCount = 32 };
            bitmap = CreateDIBSection(dc, ref info, 0, out nint data, 0, 0);
            // 일본어의 7과 0x20은 OUT_TT_ONLY_PRECIS와 FF_SWISS다.
            // 정한 높이의 글꼴을 만든다. 글자가 넓어 줄일 때 한 번 더 부른다.
            nint Font(int size) => japanese
                ? CreateFontW(-size, 0, 0, 0, FontStore.RegularWeight, 0, 0, 0, 1, 7, 0, 0, 0x20, JapaneseFontFamily.Name)
                : CreateFontW(-size, 0, 0, 0, FontStore.RegularWeight, 0, 0, 0, 1, 0, 0, 0, 0, "Arial");
            font = Font(textHeight);
            if (dc == 0 || bitmap == 0 || font == 0) throw new InvalidOperationException("로딩 글자 장치를 만들 수 없습니다");
            previousBitmap = SelectObject(dc, bitmap);
            previousFont = SelectObject(dc, font);
            _ = SetBkMode(dc, 1);
            _ = SetTextColor(dc, 0x00ffffff);
            _ = GetTextExtentPoint32W(dc, loading, loading.Length, out Size first);
            _ = GetTextExtentPoint32W(dc, wait, wait.Length, out Size second);
            int fitted = LoadingTextFit.Height(textHeight, Math.Max(first.Width, second.Width), limit);
            if (fitted != textHeight)
            {
                // 자리보다 넓으면 들어가는 높이의 글꼴로 바꿔 다시 잰다.
                _ = SelectObject(dc, previousFont); _ = DeleteObject(font);
                font = Font(fitted); _ = SelectObject(dc, font);
                _ = GetTextExtentPoint32W(dc, loading, loading.Length, out first);
                _ = GetTextExtentPoint32W(dc, wait, wait.Length, out second);
            }
            int x = left ? LoadingMarginX : Math.Min(width - first.Width, width - second.Width) - LoadingMarginX;
            _ = TextOutW(dc, x, height - first.Height - second.Height - LoadingMarginY, loading, loading.Length);
            _ = TextOutW(dc, x, height - second.Height - LoadingMarginY, wait, wait.Length);
            _ = GdiFlush();
            var drawn = new int[width * height];
            Marshal.Copy(data, drawn, 0, drawn.Length);
            // 글자가 칠해진 화소만 덮는다. Windows의 글꼴 다듬기(ClearType)는 색마다 밝기가 다르므로 세 색을 따로 옮긴다. (2026-12-26 DN 2.475)
            for (int index = 0; index < drawn.Length; index++)
            {
                int level = drawn[index] & 0xffffff;
                if (level == 0) continue;
                int red = level >> 16, green = level >> 8 & 0xff, blue = level & 0xff;
                Color under = pixels[index];
                pixels[index] = new Color(under.R + (255 - under.R) * red / 255, under.G + (255 - under.G) * green / 255, under.B + (255 - under.B) * blue / 255);
            }
            return x;
        }
        finally
        {
            if (previousFont != 0) _ = SelectObject(dc, previousFont);
            if (previousBitmap != 0) _ = SelectObject(dc, previousBitmap);
            if (font != 0) _ = DeleteObject(font);
            if (bitmap != 0) _ = DeleteObject(bitmap);
            if (dc != 0) _ = DeleteDC(dc);
            _ = ReleaseDC(0, screen);
        }
    }

    /// <summary>32비트 DIB 머리다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        /// <summary>BITMAPINFOHEADER의 구조체 크기와 그림 폭·높이다.</summary>
        public int Size, Width, Height;
        /// <summary>색 평면 수와 화소당 비트 수다.</summary>
        public short Planes, BitCount;
        /// <summary>압축 방식, 그림 바이트 수, 해상도, 색 수다.</summary>
        public int Compression, SizeImage, XPelsPerMeter, YPelsPerMeter, ColorsUsed, ColorsImportant;
    }

    /// <summary>글자 영역 크기다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    /// <summary>GDI가 글자 영역의 폭과 높이를 돌려주는 구조체다.</summary>
    private struct Size { public int Width, Height; }

    /// <summary>창의 화면 DC를 얻는 Win32 함수다.</summary>
    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    /// <summary>GetDC로 얻은 DC를 반납하는 Win32 함수다.</summary>
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
    /// <summary>지정한 DC와 호환되는 메모리 DC를 만드는 GDI 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    /// <summary>메모리 DC를 삭제하는 GDI 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern int DeleteDC(nint dc);
    /// <summary>직접 접근할 수 있는 비트맵을 만드는 GDI 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint dc, ref BitmapInfoHeader info, uint usage, out nint bits, nint section, uint offset);
    /// <summary>지정한 속성의 글꼴을 만드는 GDI 함수다.</summary>
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern nint CreateFontW(int height, int width, int escapement, int orientation, int weight,
        uint italic, uint underline, uint strikeOut, uint charSet, uint outputPrecision, uint clipPrecision, uint quality, uint pitchAndFamily, string face);
    /// <summary>DPI 같은 장치의 성능 값을 조회하는 GDI 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern int GetDeviceCaps(nint dc, int index);
    /// <summary>DC에 GDI 객체를 선택하고 이전 객체를 돌려주는 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint handle);
    /// <summary>GDI 객체를 삭제하는 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern int DeleteObject(nint handle);
    /// <summary>글자 배경을 칠할지 투명하게 둘지 정하는 GDI 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern int SetBkMode(nint dc, int mode);
    /// <summary>DC의 글자 색을 정하는 GDI 함수다.</summary>
    [DllImport("gdi32.dll")] private static extern uint SetTextColor(nint dc, uint color);
    /// <summary>문자열이 현재 글꼴로 차지하는 크기를 재는 GDI 함수다.</summary>
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern int GetTextExtentPoint32W(nint dc, string text, int count, out Size size);
    /// <summary>DC의 지정 위치에 문자열을 그리는 GDI 함수다.</summary>
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern int TextOutW(nint dc, int x, int y, string text, int count);
    /// <summary>밀린 GDI 그리기를 모두 반영해 비트맵 화소를 읽을 수 있게 한다.</summary>
    [DllImport("gdi32.dll")] private static extern int GdiFlush();
}
