using Netstorm.Client.Display;

namespace Netstorm.Client.Gump; // 현재 VFX 클립에 실제 버튼/그림/비트맵/채우기 픽셀을 쓰는 영역이다.

/// <summary>원본 Gump 그림/선 출력을 같은8비트 표면의 현재 VFX 클립에 연결한다.
/// 근거: cpppj/src/client/GumpDraw.h·GumpDraw.cpp 의 GumpPixelTarget.
/// C++ span의 빌린 표면은 Memory로 보유해 부분 버퍼와 guard도 복사 없이 사용할 수 있다.</summary>
public sealed class GumpPixelTarget
{
    /// <summary>현재 잠긴 표면의 끝 제외 VFX 클립이다. 파생 원시 영상도 같은 실제 클립을 빌린다.</summary>
    public ScreenRect CurrentClip => Clip();
    /// <summary>행 간격을 포함한 빌린 실제 출력 영역.</summary>
    private readonly Memory<byte> _pixels;
    /// <summary>한 행의 바이트 간격.</summary>
    private readonly int _pitch;
    /// <summary>실제 행 수.</summary>
    private readonly int _height;
    /// <summary>매 요청에서 다시 읽는 공유 클립.</summary>
    private readonly GumpDrawState _state;

    /// <summary>표면 용량을64비트로 검증하고 현재 상태를 빌린다. pitch는 실제 행 간격이다.</summary>
    public GumpPixelTarget(Memory<byte> pixels, int pitch, int height, GumpDrawState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (pitch < 1 || height < 1 || (long)pitch * height > pixels.Length) throw new ArgumentException("Gump 픽셀 표면 용량 오류", nameof(pixels));
        _pixels = pixels; _pitch = pitch; _height = height; _state = state;
    }

    /// <summary>현재 inclusive VFX 끝점+1을64비트로 계산해 실제 표면 안의 half-open 영역으로 바꾼다.</summary>
    private ScreenRect Clip()
    {
        ScreenRect clip = _state.VfxClip;
        return new((int)Math.Clamp((long)clip.Left, 0, _pitch), (int)Math.Clamp((long)clip.Top, 0, _height),
            (int)Math.Clamp((long)clip.Right + 1, 0, _pitch), (int)Math.Clamp((long)clip.Bottom + 1, 0, _height));
    }

    /// <summary>양 끝 포함 직교/대각선 선을 입력 순서대로 출력한다. 각 선에서 현재 클립을 읽고 대각선은 실제 VFX 분수/클립을 사용한다.</summary>
    public void Lines(ReadOnlySpan<GumpLine> lines)
    {
        Span<byte> mask = MenuTitleScope.Mask(_pixels.Span); // 같은 실제 표면의 가림이다.
        EnhancedLayer? layer = EnhancedLayer.ActiveFor(_pixels.Span); // 불투명 UI가 덮은 칸은 두 배 층에서도 덮는다. 2026-12-25 DN-ENH-2
        // 원래 선 호출 순서를 유지해 뒤 선이 모서리를 덮게 한다.
        foreach (GumpLine line in lines)
        {
            if (line.First.X != line.Last.X && line.First.Y != line.Last.Y)
            {
                VfxLine.DrawVfxLine(_pixels.Span, _pitch, _height, Clip(), line.First, line.Last, line.Color);
                if (!mask.IsEmpty) VfxLine.DrawVfxLine(mask, _pitch, _height, Clip(), line.First, line.Last, 0);
                continue;
            }
            ScreenRect clip = Clip();
            long left = Math.Max(clip.Left, Math.Min(line.First.X, line.Last.X)); long top = Math.Max(clip.Top, Math.Min(line.First.Y, line.Last.Y));
            long right = Math.Min(clip.Right, (long)Math.Max(line.First.X, line.Last.X) + 1); long bottom = Math.Min(clip.Bottom, (long)Math.Max(line.First.Y, line.Last.Y) + 1);
            if (left >= right || top >= bottom) continue;
            layer?.Cover(new((int)left, (int)top, (int)right, (int)bottom));
            // 모든 주소를 실제 표면 안으로 제한한 유효 행만 채운다.
            for (long y = top; y < bottom; y++)
            {
                _pixels.Span.Slice((int)(y * _pitch + left), (int)(right - left)).Fill(unchecked((byte)line.Color));
                if (!mask.IsEmpty) mask.Slice((int)(y * _pitch + left), (int)(right - left)).Clear();
            }
        }
    }

    /// <summary>실제 투명 마스크/선택적 소스 색 치환으로 해제 그림을 현재 클립에 합성한다. position은 왼쪽 위다.</summary>
    public void Image(IndexedImage image, ScreenPoint position, byte[]? colors = null) =>
        RendererDraw.DrawIndexedImage(_pixels.Span, _pitch, _height, image, position.X, position.Y, Clip(), colors);

    /// <summary>「향상된 에셋」이 켜져 있으면 방금 복사한 GIF를 두 배 그림으로 표시한다. <see cref="RawBitmap"/> 뒤에 부른다. 2026-12-25 DN-ENH-3</summary>
    /// <param name="image">복사한 GIF다.</param>
    /// <param name="position">그림의 (0,0)이 놓인 화면 좌표다.</param>
    /// <param name="drawn">실제로 복사한 화면 영역이다.</param>
    public void EnhancedPicture(IndexedImage image, ScreenPoint position, ScreenRect drawn)
    {
        if (EnhancedLayer.ActiveFor(_pixels.Span) is { } layer && layer.PictureOf(image.Indices) is { } picture)
            layer.DrawPicture(_pixels.Span, picture, position.X, position.Y, image.Width, image.Height, ScreenGeometry.ClipScreenRect(drawn, Clip()));
    }

    /// <summary>실제 Screen에만 RGB를 추가하며 원문 독립 표면은 기존 GIF를 유지한다.</summary>
    public void TitleImage(MenuTitleImage image, ScreenPoint position, int height)
    {
        if (MenuTitleScope.Active is { } layer && layer.Matches(_pixels.Span)) layer.Paint(image, position, height, Clip());
    }

    /// <summary>공유 클립을 바꾸지 않고 전체 Gump 경계와 현재 표면의 교차 영역에서 선을 그린다.</summary>
    public void LinesClipped(ReadOnlySpan<GumpLine> lines, ScreenRect bounds)
    {
        var clipped = new GumpDrawState { Clip = _state.Clip, VfxClip = _state.VfxClip };
        GumpDraw.SetGumpDrawClip(clipped, ScreenGeometry.ClipScreenRect(bounds, Clip()));
        new GumpPixelTarget(_pixels, _pitch, _height, clipped).Lines(lines);
    }

    /// <summary>소스를 행 경계 없는 평면 주소로 읽는다. 가려진 guard는 읽지 않고 보이는 할당 밖 바이트만 outside 경계에서 요구한다.</summary>
    public void RawBitmap(ReadOnlySpan<byte> source, int stride, long sourceBase, ScreenPoint size, ScreenPoint destination, ScreenRect bounds, Func<long, byte>? outside = null)
    {
        Span<byte> mask = MenuTitleScope.Mask(_pixels.Span); // 불투명 원시 복사의 가림이다.
        if (stride <= 0) throw new ArgumentException("원시 bitmap의 양수 행 간격 필요", nameof(stride));
        if (size.X <= 0 || size.Y <= 0) return;
        ScreenRect clip = ScreenGeometry.ClipScreenRect(bounds, Clip());
        long left = Math.Max(clip.Left, destination.X); long top = Math.Max(clip.Top, destination.Y);
        long right = Math.Min(clip.Right, (long)destination.X + size.X); long bottom = Math.Min(clip.Bottom, (long)destination.Y + size.Y);
        if (left < right && top < bottom) EnhancedLayer.ActiveFor(_pixels.Span)?.Cover(new((int)left, (int)top, (int)right, (int)bottom));
        // 보이는 행만 원본 stride로 읽고 남은 여백은 그대로 둔다.
        for (long y = top; y < bottom; y++)
        {
            // 음수 sourceBase도 최종 평면 주소가 할당 안이면 그대로 읽는다.
            for (long x = left; x < right; x++)
            {
                long delta = (y - destination.Y) * stride + (x - destination.X);
                if (sourceBase > long.MaxValue - delta) throw new OverflowException("원시 bitmap 소스 주소 넘침");
                long offset = sourceBase + delta; byte value;
                if (offset >= 0 && offset < source.Length) value = source[(int)offset];
                else
                {
                    if (outside is null) throw new ArgumentOutOfRangeException(nameof(source), $"원시 bitmap의 보이는 할당 밖 BYTE 공급 필요: 주소={offset}, 할당={source.Length}, 시작={sourceBase}, 크기={size.X}x{size.Y}, 목적={destination.X},{destination.Y}");
                    value = outside(offset);
                }
                _pixels.Span[(int)(y * _pitch + x)] = value;
                if (!mask.IsEmpty) mask[(int)(y * _pitch + x)] = 0;
            }
        }
    }

    /// <summary>원본 signed16.16 직교 배율/축 반전의 끝점/표본을 실제 VFX 변환기로 같은 현재 표면에 그린다.</summary>
    public void ScaledImage(IndexedImage image, ShapeFrame frame, ScreenPoint position, int scaleX, int scaleY, byte[]? colors = null)
    {
        VfxTransform.DrawScaledVfxImage(_pixels.Span, _pitch, _height, image, frame, position, scaleX, scaleY, Clip(), colors);
        Span<byte> mask = MenuTitleScope.Mask(_pixels.Span); // 동일 변환 커널로 실제 불투명 부분만 가린다.
        if (!mask.IsEmpty) VfxTransform.DrawScaledVfxImage(mask, _pitch, _height, image, frame, position, scaleX, scaleY, Clip(), new byte[256]);
    }

    /// <summary>현재 클립 안의 half-open 사각형을 채운다. checker는 절대 화면 x/y 홀짝이 다른 픽셀만 쓴다.</summary>
    public void Fill(ScreenRect rect, uint color, bool checker = false)
    {
        Span<byte> mask = MenuTitleScope.Mask(_pixels.Span); // 같은 절대 체크 위상을 적용한다.
        ScreenRect visible = ScreenGeometry.ClipScreenRect(rect, Clip()); byte ink = unchecked((byte)color);
        if (visible.Left >= visible.Right || visible.Top >= visible.Bottom) return;
        if (!checker) EnhancedLayer.ActiveFor(_pixels.Span)?.Cover(visible);
        // 실제 표면의 유효 행만 갱신한다.
        for (int y = visible.Top; y < visible.Bottom; y++)
        {
            int row = y * _pitch;
            if (!checker)
            {
                _pixels.Span.Slice(row + visible.Left, visible.Right - visible.Left).Fill(ink);
                if (!mask.IsEmpty) mask.Slice(row + visible.Left, visible.Right - visible.Left).Clear();
            }
            else
            {
                // 잘린 영역에서도 원본 화면 절대 좌표의 체크 위상을 유지한다.
                for (int x = visible.Left; x < visible.Right; x++) if (((uint)x ^ (uint)y) % 2 != 0) { _pixels.Span[row + x] = ink; if (!mask.IsEmpty) mask[row + x] = 0; }
            }
        }
    }
}
