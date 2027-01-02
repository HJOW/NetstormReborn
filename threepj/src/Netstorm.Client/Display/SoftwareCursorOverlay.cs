// UI 위의 소프트웨어 커서를 현재 논리 표면에 합성하고 다음 프레임 전에 복원한다.
namespace Netstorm.Client.Display;

/// <summary>커서 아래의 실제 픽셀을 보존하며 한 프레임의 그림을 합성한다.</summary>
public sealed class SoftwareCursorOverlay
{
    /// <summary>그림을 합성한 실제 화면이며 없으면 복원할 영역도 없다.</summary>
    private Screen? _screen;
    /// <summary>실제 화면 안에 잘린 이전 커서 영역이다.</summary>
    private ScreenRect _rect;
    /// <summary>합성 직전의 영역 픽셀이며 행을 연속해 저장한다.</summary>
    private byte[]? _background;
    /// <summary>같은 영역의 타이틀 RGB 표시 마스크이며 없으면 마스크가 비어 있다.</summary>
    private byte[]? _backgroundMask;

    /// <summary>커서 영역을 출력하면서 기존 화면 자르기 영역은 보존한다.</summary>
    private static void Present(Screen screen, ScreenRect rect)
    {
        ScreenRect clip = screen.Clip;
        try { screen.Update(rect); }
        finally { screen.SetClip(clip.Left, clip.Top, clip.Right, clip.Bottom); }
    }

    /// <summary>저장된 영역이 있으면 같은 화면의 원래 픽셀을 복원하고 화면에 알린다.</summary>
    public void Remove()
    {
        Screen? screen = _screen; byte[]? background = _background;
        if (screen is null || background is null) return;
        int width = _rect.Right - _rect.Left, height = _rect.Bottom - _rect.Top; byte[] pixels = screen.Lock();
        try
        {
            // 저장 당시와 같은 행 순서로 원래 픽셀을 되돌린다.
            Span<byte> mask = screen.TitleLayer.Mask(pixels);
            // 저장해 둔 커서 아래 픽셀과 타이틀 마스크를 행 순서로 되돌린다.
            for (int y = 0; y < height; y++)
            {
                int offset = (_rect.Top + y) * screen.Pitch + _rect.Left;
                background.AsSpan(y * width, width).CopyTo(pixels.AsSpan(offset, width));
                if (_backgroundMask is not null) { if (mask.IsEmpty) throw new InvalidOperationException("커서 아래 타이틀 마스크가 사라졌습니다"); _backgroundMask.AsSpan(y * width, width).CopyTo(mask.Slice(offset, width)); }
            }
        }
        finally { screen.Unlock(); }
        screen.Enhanced.HideCursor();
        ScreenRect dirty = _rect; _screen = null; _background = null; _backgroundMask = null; Present(screen, dirty);
    }

    /// <summary>이전 커서가 제거된 화면에 현재 그림을 자르고 배경을 저장한 뒤 합성한다.</summary>
    /// <param name="screen">현재 원본 논리 화면이다.</param>
    /// <param name="image">현재 팔레트의 8비트 커서 그림이다.</param>
    /// <param name="position">그림 왼쪽 위의 논리 화면 좌표다.</param>
    /// <param name="enhanced">「향상된 에셋」의 두 배 커서다. 없으면 논리 화면의 커서를 키워 쓴다.</param>
    public void Draw(Screen screen, IndexedImage image, ScreenPoint position, EnhancedShape? enhanced = null)
    {
        ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(image);
        if (_screen is not null) throw new InvalidOperationException("이전 소프트웨어 커서를 먼저 제거해야 합니다");
        if (image.Width < 0 || image.Height < 0 || (long)image.Width * image.Height != image.Indices.Length || image.Opacity.Length != image.Indices.Length) throw new ArgumentException("커서 그림 크기가 맞지 않습니다", nameof(image));
        long right = (long)position.X + image.Width, bottom = (long)position.Y + image.Height;
        int left = (int)Math.Max(0L, position.X), top = (int)Math.Max(0L, position.Y);
        int clippedRight = (int)Math.Min((long)screen.Width, right), clippedBottom = (int)Math.Min((long)screen.Height, bottom);
        if (clippedRight <= left || clippedBottom <= top) return;
        ScreenRect rect = new(left, top, clippedRight, clippedBottom); int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;
        byte[] background = new byte[checked(width * height)]; byte[]? backgroundMask = null; byte[] pixels = screen.Lock();
        try
        {
            Span<byte> mask = screen.TitleLayer.Mask(pixels); if (!mask.IsEmpty) backgroundMask = new byte[background.Length];
            // 덮기 전 실제 화면과 타이틀 표시 마스크를 함께 보관한다.
            for (int y = 0; y < height; y++)
            {
                int offset = (rect.Top + y) * screen.Pitch + rect.Left;
                pixels.AsSpan(offset, width).CopyTo(background.AsSpan(y * width, width));
                if (backgroundMask is not null) mask.Slice(offset, width).CopyTo(backgroundMask.AsSpan(y * width, width));
            }
            // 커서는 다음 프레임 전에 되돌리므로 두 배 층의 바탕 그림을 바꾸지 않는다. 2026-12-25 DN-ENH-2
            EnhancedLayer? layer = EnhancedLayer.Enter(null);
            try { RendererDraw.DrawIndexedImage(pixels, screen.Pitch, screen.Height, image, position.X, position.Y, rect); }
            catch
            {
                // 합성 실패 뒤에도 이미 덮인 행을 원래 픽셀로 복원한다.
                for (int y = 0; y < height; y++)
                {
                    int offset = (rect.Top + y) * screen.Pitch + rect.Left;
                    background.AsSpan(y * width, width).CopyTo(pixels.AsSpan(offset, width));
                    if (backgroundMask is not null) backgroundMask.AsSpan(y * width, width).CopyTo(mask.Slice(offset, width));
                }
                throw;
            }
            finally { EnhancedLayer.Exit(layer); }
        }
        finally { screen.Unlock(); }
        _screen = screen; _rect = rect; _background = background; _backgroundMask = backgroundMask;
        if (enhanced is not null && enhanced.Width == image.Width * EnhancedLayer.Scale && enhanced.Height == image.Height * EnhancedLayer.Scale)
            screen.Enhanced.ShowCursor(enhanced, position.X, position.Y, rect, background);
        Present(screen, rect);
    }
}
