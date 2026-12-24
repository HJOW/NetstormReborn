using System.Runtime.InteropServices;

namespace Netstorm.Client.Display; // 18차 향상된 에셋을 논리 화면과 나란히 두 배 크기로 그리는 표시 전용 층이다.

/// <summary>
/// 8비트 논리 화면은 그대로 두고 같은 그리기를 두 배 크기로 한 번 더 하는 표시 전용 층이다. 입력·판정·캡처는 이 층을 읽지 않는다.
/// 논리 픽셀마다 두 배 층의 2×2칸과 "그 칸을 그렸을 때의 논리 색"을 함께 기억한다. 표시할 때 논리 화면의 색이 기억한 색과 다르면
/// 이 층을 모르는 경로가 덮어쓴 것이므로 그 칸은 논리 색을 2×2로 키워 쓴다. 그래서 연결하지 않은 그리기도 위치가 어긋나지 않는다.
/// 사용법: <see cref="Shapes"/>에 묶음을 넣으면 켜지고, null이면 꺼진다. 그리기 함수는 <see cref="ActiveFor"/>로 얻어 원본 그리기 직전에 알린다.
/// </summary>
/// <remarks>2026-12-25 DN-ENH-2에서 추가했다. 설계는 docs/enhanced-assets-design-20261222.md다.</remarks>
public sealed class EnhancedLayer
{
    /// <summary>층의 배율이다. 묶음 pack-2x와 같다.</summary>
    public const int Scale = 2;

    /// <summary>층의 값이 색 번호가 아니라 확정 RGB임을 나타내는 최상위 바이트다.</summary>
    public const uint Rgb = 0xff000000u;

    /// <summary>논리 화면의 현재 색을 그대로 키워 쓸 칸이다.</summary>
    private const ushort Stale = 0x100;

    /// <summary>곧 다시 그릴 칸이라 논리 화면에 남은 색을 믿을 수 없는 칸이다.</summary>
    private const ushort Unknown = 0x200;

    /// <summary>현재 스레드에서 화면 잠금 동안만 열리는 층이다.</summary>
    [ThreadStatic] private static EnhancedLayer? _active;

    /// <summary>현재 논리 화면 메모리다.</summary>
    private Memory<byte> _pixels;

    /// <summary>논리 화면의 행 간격과 행 수다.</summary>
    private int _pitch, _height;

    /// <summary>두 배 층이다. 최상위 바이트가 0이면 색 번호, 아니면 확정 색(R이 최하위 바이트)이다.</summary>
    private uint[] _colors = [];

    /// <summary>칸을 마지막으로 그렸을 때의 논리 색이거나 <see cref="Stale"/>·<see cref="Unknown"/>이다.</summary>
    private ushort[] _known = [];

    /// <summary>팔레트를 따르는 확정 색의 최상위 바이트다. 화면 팔레트가 그림의 팔레트와 다르면 논리 색을 쓴다.</summary>
    private const uint BoundRgb = 0xfe000000u;

    /// <summary>마지막으로 그린 팔레트 종속 그림의 팔레트다.</summary>
    private PaletteColor[]? _bound;

    /// <summary>읽은 GIF의 색 번호 배열과 파일 경로의 대응이다. 원본 그림이 사라지면 함께 사라진다. 꺼진 동안 읽은 그림도 기억해 옵션을 켠 즉시 바꿔 그린다.</summary>
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<byte[], string> _paths = [];

    /// <summary>현재 소프트웨어 커서의 두 배 그림과 논리 위치·가려진 바탕이다.</summary>
    private (EnhancedShape Shape, int Left, int Top, ScreenRect Rect, byte[] Background)? _cursor;

    /// <summary>묶음 전체다. 넣으면 셰이프도 함께 켜지고 null이면 꺼진다. GIF·구름·커서도 여기서 찾는다. 2026-12-25 DN-ENH-3</summary>
    public EnhancedAssets? Assets { get; private set; }

    /// <summary>묶음 전체를 켜거나 끈다.</summary>
    /// <param name="assets">검사를 마친 묶음이다. null이면 끈다.</param>
    public void Use(EnhancedAssets? assets) { Assets = assets; Shapes = assets?.Shapes; _cursor = null; }

    /// <summary>색 번호 그림 묶음이다. null이면 층이 꺼져 있다.</summary>
    private EnhancedShapes? _shapes;

    /// <summary>현재 색 번호 그림 묶음이다. 바꾸면 이전 그림을 버리고 다음 그리기부터 적용한다.</summary>
    public EnhancedShapes? Shapes
    {
        get => _shapes;
        set { _shapes = value; if (value is null) { _colors = []; _known = []; } else _known.AsSpan().Fill(Stale); }
    }

    /// <summary>층이 켜져 있는지다.</summary>
    public bool Enabled => _shapes is not null;

    /// <summary>화면을 잠글 때 논리 메모리를 빌리고 이 스레드의 활성 층으로 만든다.</summary>
    /// <param name="pixels">논리 화면 전체다.</param>
    /// <param name="pitch">행 간격이다.</param>
    /// <param name="height">행 수다.</param>
    /// <returns>잠금을 풀 때 <see cref="Exit"/>에 넘길 이전 활성 층이다.</returns>
    public EnhancedLayer? Enter(Memory<byte> pixels, int pitch, int height)
    {
        EnhancedLayer? previous = _active;
        _pixels = pixels; _pitch = pitch; _height = height;
        if (Enabled && _known.Length != pixels.Length)
        {
            _known = new ushort[pixels.Length]; _known.AsSpan().Fill(Stale);
            _colors = new uint[checked(pixels.Length * Scale * Scale)];
        }
        _active = Enabled ? this : null;
        return previous;
    }

    /// <summary>이 스레드의 활성 층을 직접 바꾼다. 곧 되돌릴 그리기를 층에 남기지 않을 때 null을 넣는다.</summary>
    /// <param name="layer">활성으로 둘 층이다.</param>
    /// <returns>이전 활성 층이다.</returns>
    public static EnhancedLayer? Enter(EnhancedLayer? layer)
    {
        EnhancedLayer? previous = _active;
        _active = layer;
        return previous;
    }

    /// <summary>화면 잠금이 끝나면 바깥 활성 층으로 돌아간다.</summary>
    /// <param name="previous"><see cref="Enter"/>가 돌려준 층이다.</param>
    public static void Exit(EnhancedLayer? previous) => _active = previous;

    /// <summary>그리기 대상이 잠긴 실제 화면일 때만 켜진 층을 돌려준다. 독립 버퍼에 그릴 때는 null이다.</summary>
    /// <param name="destination">그리기 대상 버퍼다.</param>
    public static EnhancedLayer? ActiveFor(ReadOnlySpan<byte> destination)
    {
        EnhancedLayer? layer = _active;
        return layer is not null && destination.Length == layer._pixels.Length
            && destination.Overlaps(layer._pixels.Span, out int offset) && offset == 0 ? layer : null;
    }

    /// <summary>불투명하게 한 번에 덮는 영역을 논리 색 그대로 쓰게 한다. 채우기와 원시 복사가 부른다.</summary>
    /// <param name="rect">덮은 영역이다.</param>
    public void Cover(ScreenRect rect) => Mark(rect, Stale);

    /// <summary>곧 배경부터 다시 그릴 영역의 이전 그림을 버린다.</summary>
    /// <param name="rect">다시 그릴 영역이다.</param>
    public void Forget(ScreenRect rect) => Mark(rect, Unknown);

    /// <summary>영역의 상태를 한 값으로 바꾼다.</summary>
    private void Mark(ScreenRect rect, ushort state)
    {
        rect = ScreenGeometry.ClipScreenRect(rect, new(0, 0, _pitch, _height));
        if (rect.Left >= rect.Right) return;
        // 화면 안의 행만 바꾼다.
        for (int y = rect.Top; y < rect.Bottom; y++) _known.AsSpan(y * _pitch + rect.Left, rect.Right - rect.Left).Fill(state);
    }

    /// <summary>
    /// 확대하지 않는 그림 한 장을 두 배 층에 그린다. 논리 화면에 같은 그림을 그리기 직전에 불러야 한다.
    /// </summary>
    /// <param name="destination">아직 그리기 전의 논리 화면이다.</param>
    /// <param name="image">원본 그림이다.</param>
    /// <param name="left">그림 왼쪽 논리 좌표다.</param>
    /// <param name="top">그림 위쪽 논리 좌표다.</param>
    /// <param name="visible">화면 안으로 자른 출력 영역이다.</param>
    /// <param name="colors">색 변환표다. 없으면 null이다.</param>
    /// <param name="shadow">참이면 그림 색 대신 화면 색을 변환한다.</param>
    public void DrawImage(ReadOnlySpan<byte> destination, IndexedImage image, int left, int top, ScreenRect visible, byte[]? colors, bool shadow)
    {
        EnhancedShape? shape = _shapes!.Find(image);
        int firstRow = Math.Max(top, visible.Top), lastRow = (int)Math.Min((long)top + image.Height, visible.Bottom);
        int firstColumn = Math.Max(left, visible.Left), lastColumn = (int)Math.Min((long)left + image.Width, visible.Right);
        // 잘린 실제 그림 영역만 순회한다.
        for (int row = firstRow; row < lastRow; row++)
        {
            int input = (row - top) * image.Width + (firstColumn - left), at = row * _pitch + firstColumn;
            // 한 행의 각 논리 픽셀과 그 2×2칸을 함께 그린다.
            for (int column = firstColumn; column < lastColumn; column++, input++, at++)
            {
                bool opaque = image.Opacity[input] != 0;
                if (shape is null)
                {
                    if (opaque) _known[at] = Stale;
                    continue;
                }
                byte old = destination[at];
                byte ink = !opaque ? old : colors is null ? image.Indices[input] : colors[shadow ? old : image.Indices[input]];
                Block(shape, ((row - top) * shape.Width + (column - left)) * Scale, 1, shape.Width, at, row, column, opaque, old, ink, colors, shadow, false);
            }
        }
    }

    /// <summary>
    /// 배율·뒤집기가 있는 그림의 한 논리 픽셀을 두 배 층에 그린다. 두 배 층의 표본은 같은 표시 사각형을 두 배 그림에 고르게 나눈 위치다.
    /// </summary>
    /// <param name="map">이 그림의 표본 위치다. <see cref="Map"/>으로 만든다.</param>
    /// <param name="x">논리 X다.</param>
    /// <param name="y">논리 Y다.</param>
    /// <param name="opaque">논리 화면에 실제로 쓰는 픽셀인지다.</param>
    /// <param name="old">쓰기 전 논리 색이다.</param>
    /// <param name="ink">쓴 뒤의 논리 색이다. <paramref name="opaque"/>가 거짓이면 <paramref name="old"/>와 같다.</param>
    public void DrawMapped(EnhancedMap map, int x, int y, bool opaque, byte old, byte ink)
    {
        int at = y * _pitch + x;
        if (map.Shape is null) { if (opaque) _known[at] = Stale; return; }
        int column = (x - map.Left) * Scale, row = (y - map.Top) * Scale;
        int u = map.Columns[column], v = map.Rows[row] * map.Shape.Width;
        Block(map.Shape, v + u, map.Columns[column + 1] - u, map.Rows[row + 1] * map.Shape.Width - v, at, y, x, opaque, old, ink, map.Colors, map.Translated, true);
    }

    /// <summary>배율·뒤집기 그림의 두 배 표본 위치를 미리 계산한다.</summary>
    /// <param name="image">원본 그림이다.</param>
    /// <param name="left">표시 사각형의 왼쪽이다.</param>
    /// <param name="top">표시 사각형의 위쪽이다.</param>
    /// <param name="width">표시 사각형의 폭(양 끝 포함)이다.</param>
    /// <param name="height">표시 사각형의 높이(양 끝 포함)다.</param>
    /// <param name="mirrorX">가로로 뒤집혔는지다.</param>
    /// <param name="mirrorY">세로로 뒤집혔는지다.</param>
    /// <param name="colors">색 변환표다.</param>
    /// <param name="translated">참이면 화면 색을 변환한다.</param>
    /// <returns>표본 위치다. 두 배 그림이 없으면 <see cref="EnhancedMap.Shape"/>가 null이다.</returns>
    public EnhancedMap Map(IndexedImage image, int left, int top, int width, int height, bool mirrorX, bool mirrorY, byte[]? colors, bool translated)
    {
        EnhancedShape? shape = _shapes!.Find(image);
        return new(shape, left, top, shape is null ? [] : Axis(width, shape.Width, mirrorX), shape is null ? [] : Axis(height, shape.Height, mirrorY), colors, translated);
    }

    /// <summary>한 축의 두 배 출력 칸마다 두 배 그림의 표본 번호를 만든다.</summary>
    private static int[] Axis(int length, int source, bool mirror)
    {
        var result = new int[length * Scale];
        // 출력 칸의 중심이 가리키는 원본 칸을 고른다.
        for (int i = 0; i < result.Length; i++)
        {
            int at = (int)((2L * i + 1) * source / (2L * result.Length));
            result[i] = mirror ? source - 1 - at : at;
        }
        return result;
    }

    /// <summary>파일에서 읽은 GIF의 경로를 기억한다. 층이 꺼져 있어도 부른다.</summary>
    /// <param name="indices">읽은 그림의 색 번호 배열이다. 그릴 때 같은 배열로 찾는다.</param>
    /// <param name="path">게임 데이터 기준 GIF 경로다.</param>
    public void Attach(byte[] indices, string path) => _paths.AddOrUpdate(indices, path);

    /// <summary><see cref="Attach"/>로 기억한 그림의 두 배 그림을 찾는다. 층이 꺼졌거나 묶음에 없거나 원본 파일이 다르면 null이다.</summary>
    /// <param name="indices">읽은 그림의 색 번호 배열이다.</param>
    public EnhancedPicture? PictureOf(byte[] indices) => Assets is { } assets && _paths.TryGetValue(indices, out string? path) ? assets.Picture(path) : null;

    /// <summary>논리 화면에 방금 그린 그림을 RGB 두 배 그림으로 바꿔 표시한다. 논리 화면에 그린 뒤에 불러야 한다.</summary>
    /// <param name="destination">그림을 그린 논리 화면이다.</param>
    /// <param name="picture">두 배 그림이다.</param>
    /// <param name="left">그림 왼쪽 논리 좌표다.</param>
    /// <param name="top">그림 위쪽 논리 좌표다.</param>
    /// <param name="width">논리 화면에서 차지하는 폭이다.</param>
    /// <param name="height">논리 화면에서 차지하는 높이다.</param>
    /// <param name="visible">실제로 그린 영역이다.</param>
    public void DrawPicture(ReadOnlySpan<byte> destination, EnhancedPicture picture, int left, int top, int width, int height, ScreenRect visible)
    {
        if (!Enabled) return;
        ArgumentNullException.ThrowIfNull(picture);
        ScreenRect area = ScreenGeometry.ClipScreenRect(ScreenGeometry.ClipScreenRect(visible, new(0, 0, _pitch, _height)), new(left, top, checked(left + width), checked(top + height)));
        if (area.Left >= area.Right || area.Top >= area.Bottom) return;
        uint[] colors = picture.Scaled(width * Scale, height * Scale);
        uint tag = picture.Palette is null ? 0 : Rgb ^ BoundRgb;
        if (picture.Palette is not null) _bound = picture.Palette;
        // 실제로 그린 논리 행마다 두 행을 옮긴다.
        for (int y = area.Top; y < area.Bottom; y++)
        {
            int at = y * _pitch + area.Left, source = (y - top) * Scale * width * Scale + (area.Left - left) * Scale;
            // 투명한 칸은 논리 화면의 색을 쓴다.
            for (int x = area.Left; x < area.Right; x++, at++, source += Scale)
            {
                byte ink = destination[at];
                int target = (y * _pitch * Scale + x) * Scale, below = target + _pitch * Scale, lower = source + width * Scale;
                _colors[target] = Tagged(colors[source], tag, ink); _colors[target + 1] = Tagged(colors[source + 1], tag, ink);
                _colors[below] = Tagged(colors[lower], tag, ink); _colors[below + 1] = Tagged(colors[lower + 1], tag, ink);
                _known[at] = ink;
            }
        }
    }

    /// <summary>불투명 색에는 종류 표시를 붙이고 투명 색은 논리 색 번호로 바꾼다.</summary>
    private static uint Tagged(uint color, uint tag, byte ink) => color >> 24 == 0 ? ink : (color | Rgb) ^ tag;

    /// <summary>논리 화면에 방금 복사한 색 번호 원본의 두 배 그림을 그린다. 구름처럼 원본이 실행 중에 움직이는 그림에 쓴다.</summary>
    /// <param name="destination">복사를 마친 논리 화면이다.</param>
    /// <param name="cells">원본 칸마다의 2×2 색 번호(왼쪽 위부터 하위 바이트)다.</param>
    /// <param name="origin">현재 원본 버퍼의 각 칸이 처음에 있던 위치다.</param>
    /// <param name="first">영역 왼쪽 위의 원본 버퍼 위치다.</param>
    /// <param name="sourcePitch">원본 행 간격이다.</param>
    /// <param name="target">복사한 논리 영역이다. 화면 안이어야 한다.</param>
    public void DrawCells(ReadOnlySpan<byte> destination, uint[] cells, int[] origin, int first, int sourcePitch, ScreenRect target)
    {
        // 복사한 행만 처리한다.
        for (int y = target.Top; y < target.Bottom; y++)
        {
            int at = y * _pitch + target.Left, from = first + (y - target.Top) * sourcePitch, upper = (y * _pitch * Scale + target.Left) * Scale, lower = upper + _pitch * Scale;
            // 한 칸이 네 표시 칸을 만든다.
            for (int x = target.Left; x < target.Right; x++, at++, from++, upper += Scale, lower += Scale)
            {
                uint cell = cells[origin[from]];
                _colors[upper] = cell & 255; _colors[upper + 1] = cell >> 8 & 255; _colors[lower] = cell >> 16 & 255; _colors[lower + 1] = cell >> 24;
                _known[at] = destination[at];
            }
        }
    }

    /// <summary>합성한 소프트웨어 커서를 두 배 그림으로 표시한다. 논리 화면에서 지울 때 <see cref="HideCursor"/>를 부른다.</summary>
    /// <param name="shape">두 배 커서 그림이다.</param>
    /// <param name="left">커서 왼쪽 논리 좌표다.</param>
    /// <param name="top">커서 위쪽 논리 좌표다.</param>
    /// <param name="rect">논리 화면에서 덮은 영역이다.</param>
    /// <param name="background">덮기 전의 논리 색이다. 행을 이어 저장한다.</param>
    public void ShowCursor(EnhancedShape shape, int left, int top, ScreenRect rect, byte[] background) => _cursor = Enabled ? (shape, left, top, rect, background) : null;

    /// <summary>두 배 커서를 지운다.</summary>
    public void HideCursor() => _cursor = null;

    /// <summary>논리 픽셀 하나의 2×2칸을 갱신한다.</summary>
    /// <param name="shape">두 배 그림이다.</param>
    /// <param name="input">왼쪽 위 칸의 두 배 그림 위치다.</param>
    /// <param name="stepX">오른쪽 칸까지의 간격이다.</param>
    /// <param name="stepY">아래 칸까지의 간격이다.</param>
    /// <param name="at">논리 화면 위치다.</param>
    /// <param name="y">논리 Y다.</param>
    /// <param name="x">논리 X다.</param>
    /// <param name="opaque">논리 픽셀을 실제로 쓰는지다.</param>
    /// <param name="old">쓰기 전 논리 색이다.</param>
    /// <param name="ink">쓴 뒤의 논리 색이다.</param>
    /// <param name="colors">색 변환표다.</param>
    /// <param name="shadow">참이면 화면 색을 변환한다.</param>
    /// <param name="keyed">참이면 변환 출력의 투명색 255를 건너뛴다.</param>
    private void Block(EnhancedShape shape, int input, int stepX, int stepY, int at, int y, int x, bool opaque, byte old, byte ink, byte[]? colors, bool shadow, bool keyed)
    {
        ushort state = _known[at];
        if (!opaque)
        {
            // 두 배 그림의 윤곽은 원본보다 반 픽셀쯤 넓을 수 있다. 바탕을 모르는 칸에는 넓히지 않는다.
            if (state == Unknown || (shape.Opacity[input] | shape.Opacity[input + stepX] | shape.Opacity[input + stepY] | shape.Opacity[input + stepX + stepY]) == 0) return;
        }
        int target = (y * _pitch * Scale + x) * Scale, below = target + _pitch * Scale;
        if (state != old)
        {
            uint under = state == Unknown && !shadow ? ink : old;
            _colors[target] = _colors[target + 1] = _colors[below] = _colors[below + 1] = under;
        }
        Paint(shape, input, target, ink, colors, shadow, keyed);
        Paint(shape, input + stepX, target + 1, ink, colors, shadow, keyed);
        Paint(shape, input + stepY, below, ink, colors, shadow, keyed);
        Paint(shape, input + stepX + stepY, below + 1, ink, colors, shadow, keyed);
        _known[at] = ink;
    }

    /// <summary>두 배 층의 한 칸을 그린다.</summary>
    private void Paint(EnhancedShape shape, int input, int target, byte ink, byte[]? colors, bool shadow, bool keyed)
    {
        if (shape.Opacity[input] == 0) return;
        byte source = shape.Indices[input];
        if (shadow)
        {
            // 확정 RGB 위의 그림자는 색 변환표를 쓸 수 없으므로 논리 결과 색을 쓴다.
            if (keyed && source == 255) return;
            uint current = _colors[target];
            _colors[target] = current > 255 ? ink : colors![current];
            return;
        }
        byte color = colors is null ? source : colors[source];
        if (keyed && color == 255) return;
        _colors[target] = color;
    }

    /// <summary>논리 화면의 행 이동과 같은 이동을 두 배 층에 한다. 논리 화면을 옮기기 직전이나 직후에 부른다.</summary>
    /// <param name="width">논리 폭이다.</param>
    /// <param name="height">논리 높이다.</param>
    /// <param name="x">영역 왼쪽이다.</param>
    /// <param name="y">영역 위쪽이다.</param>
    /// <param name="regionWidth">영역 폭이다.</param>
    /// <param name="regionHeight">영역 높이다.</param>
    /// <param name="dx">가로 이동량이다.</param>
    /// <param name="dy">세로 이동량이다.</param>
    public void Scroll(int width, int height, int x, int y, int regionWidth, int regionHeight, int dx, int dy)
    {
        if (_known.Length == 0) return;
        ScreenPresentation.ScrollScreenPixels(MemoryMarshal.AsBytes(_known.AsSpan()), _pitch * sizeof(ushort), width * sizeof(ushort), height,
            x * sizeof(ushort), y, regionWidth * sizeof(ushort), regionHeight, dx * sizeof(ushort), dy);
        ScreenPresentation.ScrollScreenPixels(MemoryMarshal.AsBytes(_colors.AsSpan()), _pitch * Scale * sizeof(uint), width * Scale * sizeof(uint), height * Scale,
            x * Scale * sizeof(uint), y * Scale, regionWidth * Scale * sizeof(uint), regionHeight * Scale, dx * Scale * sizeof(uint), dy * Scale);
    }

    /// <summary>논리 화면과 두 배 층을 합쳐 두 배 크기의 RGBA 화면을 만든다. 행마다 나눠 병렬로 처리한다.</summary>
    /// <param name="screen">같은 논리 화면이다.</param>
    /// <param name="output">길이가 (폭×2)×(높이×2)인 RGBA 출력이다.</param>
    public void Compose(Screen screen, uint[] output)
    {
        ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(output);
        int width = screen.Width, height = screen.Height, pitch = screen.Pitch;
        if (output.Length != checked(width * height * Scale * Scale)) throw new ArgumentException("향상 출력 크기 오류", nameof(output));
        var palette = new uint[256];
        // 팔레트를 출력 바이트 순서로 미리 푼다. 없는 칸은 검정이다.
        for (int i = 0; i < palette.Length; i++)
            palette[i] = i < screen.Palette.Length ? screen.Palette[i].Red | (uint)screen.Palette[i].Green << 8 | (uint)screen.Palette[i].Blue << 16 | Rgb : Rgb;
        bool ready = _known.Length == pitch * height;
        var match = new bool[256];
        // 그림의 팔레트와 지금 화면 팔레트가 같은 번호만 확정 색을 그대로 쓴다.
        for (int i = 0; i < match.Length; i++)
            match[i] = _bound is not null && i < screen.Palette.Length && screen.Palette[i].Red == _bound[i].Red && screen.Palette[i].Green == _bound[i].Green && screen.Palette[i].Blue == _bound[i].Blue;
        var cursor = _cursor;
        // 논리 행 하나가 출력 두 행을 만든다. 행끼리는 서로 읽지 않으므로 결과가 순서와 무관하다.
        Parallel.For(0, height, y =>
        {
            ReadOnlySpan<byte> source = screen.Pixels.Slice(y * pitch, width);
            if (cursor is { } pointer && y >= pointer.Rect.Top && y < pointer.Rect.Bottom)
            {
                // 커서가 덮은 칸은 바탕으로 되돌려 합성하고 그 위에 두 배 커서를 그린다.
                byte[] restored = source.ToArray(); int length = pointer.Rect.Right - pointer.Rect.Left;
                pointer.Background.AsSpan((y - pointer.Rect.Top) * length, length).CopyTo(restored.AsSpan(pointer.Rect.Left));
                source = restored;
            }
            ReadOnlySpan<byte> title = screen.TitleLayer.Row(y, width);
            Span<uint> target = output;
            Span<uint> upper = target.Slice(y * Scale * width * Scale, width * Scale), lower = target.Slice((y * Scale + 1) * width * Scale, width * Scale);
            ReadOnlySpan<ushort> known = ready ? _known.AsSpan(y * pitch, width) : default;
            ReadOnlySpan<uint> layerUpper = ready ? _colors.AsSpan(y * Scale * pitch * Scale, width * Scale) : default;
            ReadOnlySpan<uint> layerLower = ready ? _colors.AsSpan((y * Scale + 1) * pitch * Scale, width * Scale) : default;
            // 기억한 색과 같으면 두 배 그림을, 다르면 논리 색을 키워 쓴다.
            for (int x = 0; x < width; x++)
            {
                int at = x * Scale;
                bool current = ready && known[x] == source[x];
                if (!title.IsEmpty && title[x] != 0 && !(current && layerUpper[at] > 255))
                {
                    upper[at] = upper[at + 1] = lower[at] = lower[at + 1] = screen.TitleLayer.Color(y, x);
                    continue;
                }
                if (current)
                {
                    byte ink = source[x]; bool same = match[ink];
                    upper[at] = Resolve(layerUpper[at], palette, ink, same); upper[at + 1] = Resolve(layerUpper[at + 1], palette, ink, same);
                    lower[at] = Resolve(layerLower[at], palette, ink, same); lower[at + 1] = Resolve(layerLower[at + 1], palette, ink, same);
                }
                else upper[at] = upper[at + 1] = lower[at] = lower[at + 1] = palette[source[x]];
            }
            if (cursor is not { } drawn || y < drawn.Rect.Top || y >= drawn.Rect.Bottom) return;
            // 두 배 커서의 두 행을 합성한 그림 위에 덮는다.
            for (int line = 0; line < Scale; line++)
            {
                int from = ((y - drawn.Top) * Scale + line) * drawn.Shape.Width; Span<uint> row = line == 0 ? upper : lower;
                // 화면 안에 남은 칸만 처리한다.
                for (int x = drawn.Rect.Left * Scale; x < drawn.Rect.Right * Scale; x++)
                {
                    int index = from + x - drawn.Left * Scale;
                    if (drawn.Shape.Opacity[index] != 0) row[x] = drawn.Shape.Indices[index] == 0 ? Rgb : 0xffffffffu;
                }
            }
        });
    }

    /// <summary>층의 값을 표시 색으로 바꾼다. 색 번호는 현재 팔레트를 쓰므로 번개·날씨 효과가 그대로 적용된다.</summary>
    /// <param name="value">층의 값이다.</param>
    /// <param name="palette">현재 표시 색표다.</param>
    /// <param name="ink">같은 칸의 논리 색 번호다.</param>
    /// <param name="same">그림의 팔레트와 화면 팔레트에서 이 번호의 색이 같은지다.</param>
    private static uint Resolve(uint value, uint[] palette, byte ink, bool same) =>
        value <= 255 ? palette[value] : value >= Rgb ? value : same ? value | Rgb : palette[ink];
}

/// <summary>배율·뒤집기 그림의 두 배 표본 위치다.</summary>
/// <param name="Shape">두 배 그림이다. 없으면 null이다.</param>
/// <param name="Left">표시 사각형의 왼쪽이다.</param>
/// <param name="Top">표시 사각형의 위쪽이다.</param>
/// <param name="Columns">두 배 출력 열마다의 표본 열이다.</param>
/// <param name="Rows">두 배 출력 행마다의 표본 행이다.</param>
/// <param name="Colors">색 변환표다.</param>
/// <param name="Translated">참이면 화면 색을 변환한다.</param>
/// <remarks>2026-12-25 DN-ENH-2에서 추가했다.</remarks>
public sealed record EnhancedMap(EnhancedShape? Shape, int Left, int Top, int[] Columns, int[] Rows, byte[]? Colors, bool Translated);
