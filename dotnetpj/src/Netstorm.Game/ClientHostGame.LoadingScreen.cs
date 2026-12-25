using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netstorm.Assets;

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
            if (OperatingSystem.IsWindows()) DrawLoadingText(pixels, width, height);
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
            for (int column = 0; column < imageWidth; column++)
            {
                int x = left + column;
                if (x < 0 || x >= width) continue;
                int entry = line[column] * 4;
                pixels[y * width + x] = new Color(palette[entry + 2], palette[entry + 1], palette[entry]);
            }
        }
    }

    /// <summary>Arial 20포인트로 두 줄을 오른쪽 아래에 그린다. 두 줄의 왼쪽은 더 긴 줄에 맞춘다.</summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private void DrawLoadingText(Color[] pixels, int width, int height)
    {
        string language = _startup?.Configuration.Configuration.Get("currentLanguage") ?? "english";
        byte[]? table = _startup?.Files.TryReadAllBytes("d/xlat." + language);
        XlatTable? translation = table is null ? null : XlatTable.FromFileBytes(table);
        string loading = translation?.Translate("Loading") ?? "Loading", wait = translation?.Translate("Please Wait") ?? "Please Wait";
        nint screen = GetDC(0), dc = CreateCompatibleDC(screen);
        nint font = 0, bitmap = 0, previousBitmap = 0, previousFont = 0;
        try
        {
            var info = new BitmapInfoHeader { Size = 40, Width = width, Height = -height, Planes = 1, BitCount = 32 };
            bitmap = CreateDIBSection(dc, ref info, 0, out nint data, 0, 0);
            font = CreateFontW(-(int)Math.Round(LoadingFontPoints * GetDeviceCaps(screen, 90) / 72.0), 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 0, 0, "Arial");
            if (dc == 0 || bitmap == 0 || font == 0) throw new InvalidOperationException("로딩 글자 장치를 만들 수 없습니다");
            previousBitmap = SelectObject(dc, bitmap);
            previousFont = SelectObject(dc, font);
            _ = SetBkMode(dc, 1);
            _ = SetTextColor(dc, 0x00ffffff);
            _ = GetTextExtentPoint32W(dc, loading, loading.Length, out Size first);
            _ = GetTextExtentPoint32W(dc, wait, wait.Length, out Size second);
            int x = Math.Min(width - first.Width, width - second.Width) - LoadingMarginX;
            _ = TextOutW(dc, x, height - first.Height - second.Height - LoadingMarginY, loading, loading.Length);
            _ = TextOutW(dc, x, height - second.Height - LoadingMarginY, wait, wait.Length);
            _ = GdiFlush();
            var drawn = new int[width * height];
            Marshal.Copy(data, drawn, 0, drawn.Length);
            // 글자가 칠해진 화소만 덮는다. 흰 글자의 밝기를 그대로 쓴다.
            for (int index = 0; index < drawn.Length; index++)
            {
                int level = drawn[index] & 0xff;
                if (level == 0) continue;
                Color under = pixels[index];
                pixels[index] = new Color(under.R + (255 - under.R) * level / 255, under.G + (255 - under.G) * level / 255, under.B + (255 - under.B) * level / 255);
            }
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
        public int Size, Width, Height;
        public short Planes, BitCount;
        public int Compression, SizeImage, XPelsPerMeter, YPelsPerMeter, ColorsUsed, ColorsImportant;
    }

    /// <summary>글자 영역 크기다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Size { public int Width, Height; }

    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern int DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint dc, ref BitmapInfoHeader info, uint usage, out nint bits, nint section, uint offset);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern nint CreateFontW(int height, int width, int escapement, int orientation, int weight,
        uint italic, uint underline, uint strikeOut, uint charSet, uint outputPrecision, uint clipPrecision, uint quality, uint pitchAndFamily, string face);
    [DllImport("gdi32.dll")] private static extern int GetDeviceCaps(nint dc, int index);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint handle);
    [DllImport("gdi32.dll")] private static extern int DeleteObject(nint handle);
    [DllImport("gdi32.dll")] private static extern int SetBkMode(nint dc, int mode);
    [DllImport("gdi32.dll")] private static extern uint SetTextColor(nint dc, uint color);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern int GetTextExtentPoint32W(nint dc, string text, int count, out Size size);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern int TextOutW(nint dc, int x, int y, string text, int count);
    [DllImport("gdi32.dll")] private static extern int GdiFlush();
}
