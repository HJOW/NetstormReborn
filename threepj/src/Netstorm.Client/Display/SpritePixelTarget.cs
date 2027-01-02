namespace Netstorm.Client.Display; // 원본 인덱스 화면의 픽셀 출력 경계다.

/// <summary>현재 타입에 연결한 SHP 저장소/블록. alias는 호출 시점에 조회한다.</summary>
/// <param name="Database">현재 셰이프 저장소.</param>
/// <param name="Block">실제 블록 번호.</param>
public readonly record struct PreviewShapeBinding(ShapeDatabase Database, int Block);

/// <summary>그림·선·막대를 픽셀로 그리는 대신 받아 가는 쪽이다. 3D 화면이 그림 조각을 모을 때 쓴다. 2027-01-02 TP-2에서 추가했다.</summary>
public interface ISpriteSink
{
    /// <summary>그림 하나를 받는다.</summary>
    /// <param name="image">해독한 그림이다.</param>
    /// <param name="frame">그림의 기준점 자료다.</param>
    /// <param name="request">타입·번호·위치·방식이다.</param>
    /// <param name="colors">적용할 색 대응표다. 없으면 null이며, 배열은 다음 호출에서 바뀔 수 있다.</param>
    void Image(IndexedImage image, ShapeFrame frame, SpriteShapeRequest request, byte[]? colors);
    /// <summary>선택 표시의 선 하나를 받는다.</summary>
    void Line(ScreenPoint first, ScreenPoint last, uint color);
    /// <summary>체력 막대의 사각형 하나를 받는다.</summary>
    void Fill(ScreenRect rect, uint color);
}

/// <summary>실제 SHP 합성·직교 선택선·막대를 잘린 8비트 화면에 출력한다.
/// 근거: cpppj/src/client/SpriteDraw.cpp 의 SpritePixelTarget. 명시 변환 표는 그림 마스크 아래 대상 화면 색에 적용한다.</summary>
public sealed class SpritePixelTarget
{
    /// <summary>원본 팔레트 인덱스 출력 버퍼.</summary>
    private readonly byte[] _pixels;
    /// <summary>한 행의 실제 바이트 간격.</summary>
    private readonly int _pitch;
    /// <summary>실제 행 수.</summary>
    private readonly int _height;
    /// <summary>표면 경계와 교차한 half-open 클립.</summary>
    private readonly ScreenRect _clip;
    /// <summary>alias를 포함한 현재 타입 바인딩.</summary>
    private readonly Func<uint, PreviewShapeBinding>? _shape;
    /// <summary>픽셀 대신 그림을 받아 갈 쪽이다. 없으면 이 표면에 그린다.</summary>
    public ISpriteSink? Sink { get; init; }
    /// <summary>모드·타입·소유자의 실제 변환 표.</summary>
    private readonly Func<SpriteShapeMode, uint, uint, byte[]>? _colors;
    /// <summary>마지막으로 설정한 소유자 색 문맥.</summary>
    private byte[]? _current;
    /// <summary>저장소/블록/프레임별 디코딩 그림 캐시.</summary>
    private readonly Dictionary<(ShapeDatabase, int, uint), IndexedImage> _images;

    /// <summary>표면/클립을 검증하고 현재 그림·색 조회 경계를 빌린다. 저장소는 출력기보다 오래 살아야 한다.</summary>
    public SpritePixelTarget(byte[] pixels, int pitch, int height, ScreenRect clip,
        Func<uint, PreviewShapeBinding>? shape, Func<SpriteShapeMode, uint, uint, byte[]>? colors,
        Dictionary<(ShapeDatabase, int, uint), IndexedImage>? images = null)
    {
        // 장기 출력기는 해독한 그림을 여러 대상이 같이 쓰도록 표를 넘긴다. (2026-12-27 DN 2.482)
        _images = images ?? [];
        ArgumentNullException.ThrowIfNull(pixels);
        if (pitch <= 0 || height <= 0 || (long)pitch * height > pixels.Length || clip.Left > clip.Right || clip.Top > clip.Bottom)
            throw new ArgumentException("Sprite Draw 표면/클립 오류");
        _pixels = pixels; _pitch = pitch; _height = height;
        _clip = ScreenGeometry.ClipScreenRect(clip, new(0, 0, pitch, height));
        _shape = shape; _colors = colors;
    }

    /// <summary>게임 조회와 가상 처리기는 보존하고 그림·선·막대 경계만 이 표면에 연결한 사본을 만든다.</summary>
    public SpriteDrawHooks Hooks(SpriteDrawHooks? rules = null) => new()
    {
        SetOwnerColors = (type, owner) => (_colors ?? throw new ArgumentException("Sprite Draw 색 경계 누락"))(SpriteShapeMode.Owner, type, owner).AsSpan().CopyTo(_current ??= new byte[256]),
        Shape = Shape,
        Line = Line,
        Fill = Fill,
        VirtualFrame = rules?.VirtualFrame,
        VirtualDraw = rules?.VirtualDraw,
        Surface = rules?.Surface,
        ConstructionActive = rules?.ConstructionActive,
        Resource = rules?.Resource,
        Timers = rules?.Timers,
        StatusProcesses = rules?.StatusProcesses,
        TypeHitPoints = rules?.TypeHitPoints,
    };

    /// <summary>같은 그림 요청을 일그러뜨려 그린다. 발밑 기준점을 고정한 채 배율을 적용하고 가로 띠마다 좌우로 민다.</summary>
    /// <param name="request">원래 그림 요청이다.</param>
    /// <param name="shape"><see cref="KeepIslandDistortion.Of"/>가 계산한 모양이다.</param>
    /// <remarks>일반·소유자 그림에만 색을 섞고 그림자·파괴 표시는 원래 색표를 쓴다. 2026-12-29 DN 2.495(DN-KYIS-04)에서 21차 캠페인의 적에 쓰려고 추가했다.</remarks>
    public void ShapeDistorted(SpriteShapeRequest request, KeepIslandShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (Resolve(request, out IndexedImage image, out ShapeFrame frame, out byte[]? colors) is false) return;
        bool tinted = request.Mode is SpriteShapeMode.Plain or SpriteShapeMode.Owner; if (tinted) colors = shape.Colors(colors);
        if (shape.Flat) { Shape(request, image, frame, colors); return; } // 최상위 다리는 색만 바꾼 원래 그리기다. 2026-12-29 DN 2.507(DN-KYIS-09)
        // 가장 가까운 정수로 반올림한다(.5는 올림).
        static int Round(double value) => (int)Math.Floor(value + 0.5);
        double tall = shape.ScaleY / 65536.0;
        var position = new ScreenPoint(Round(request.Position.X + shape.HotspotX * (1 - shape.ScaleX / 65536.0)), Round(request.Position.Y + shape.HotspotY * (1 - tall)));
        int top = Math.Max(_clip.Top, (int)Math.Floor(position.Y + frame.Rect.Top * tall) - 1), bottom = Math.Min(_clip.Bottom, (int)Math.Ceiling(position.Y + (frame.Rect.Bottom + 1) * tall) + 1);
        int origin = request.Position.Y + shape.HotspotY;
        // 띠의 번호를 발밑에서 세므로 다시 그리는 영역이 달라도 같은 줄은 같은 만큼 밀린다.
        for (int band = (int)Math.Floor((top - origin) / (double)KeepIslandDistortion.Strip); origin + band * KeepIslandDistortion.Strip < bottom; band++)
        {
            int row = band * KeepIslandDistortion.Strip, from = Math.Max(top, origin + row), to = Math.Min(bottom, origin + row + KeepIslandDistortion.Strip);
            if (from >= to) continue;
            var place = new ScreenPoint(position.X + shape.Sway(row), position.Y); var clip = new ScreenRect(_clip.Left, from, _clip.Right, to);
            if (tinted) VfxTransform.DrawScaledVfxImage(_pixels, _pitch, _height, image, frame, place, shape.ScaleX, shape.ScaleY, clip, colors);
            else VfxTransform.DrawTranslatedVfxImage(_pixels, _pitch, _height, image, frame, place, shape.ScaleX, shape.ScaleY, clip, colors!);
        }
    }

    /// <summary>원색·소유자색은 그림을 합성하고 명시 표는 마스크 아래 현재 화면색에 적용한다.</summary>
    private void Shape(SpriteShapeRequest request)
    {
        if (Resolve(request, out IndexedImage image, out ShapeFrame frame, out byte[]? colors)) Shape(request, image, frame, colors);
    }

    /// <summary>찾은 그림을 요청의 방식대로 그린다.</summary>
    /// <remarks>색만 바꾼 그리기가 함께 쓰도록 2026-12-29 DN 2.507(DN-KYIS-09)에서 나눴다.</remarks>
    private void Shape(SpriteShapeRequest request, IndexedImage image, ShapeFrame frame, byte[]? colors)
    {
        if (Sink is not null) { Sink.Image(image, frame, request, colors); return; }
        if ((request.Mode is SpriteShapeMode.Plain or SpriteShapeMode.Owner) && request.Scaled)
            VfxTransform.DrawScaledVfxImage(_pixels, _pitch, _height, image, frame, request.Position, request.ScaleX, request.ScaleY, _clip, colors);
        else if (request.Mode is SpriteShapeMode.Plain or SpriteShapeMode.Owner)
            RendererDraw.DrawIndexedImage(_pixels, _pitch, _height, image,
                unchecked(request.Position.X + frame.Rect.Left), unchecked(request.Position.Y + frame.Rect.Top), _clip, colors);
        else
            VfxTransform.DrawTranslatedVfxImage(_pixels, _pitch, _height, image, frame, request.Position,
                request.Scaled ? request.ScaleX : 0x10000, request.Scaled ? request.ScaleY : 0x10000, _clip, colors!);
    }

    /// <summary>요청의 그림·프레임·색표를 찾는다. 그리지 않는 특수 프레임이면 거짓이다.</summary>
    /// <remarks>2026-12-29 DN 2.495에서 보통 그리기와 일그러진 그리기가 함께 쓰도록 나눴다.</remarks>
    private bool Resolve(SpriteShapeRequest request, out IndexedImage image, out ShapeFrame frame, out byte[]? colors)
    {
        PreviewShapeBinding binding = (_shape ?? throw new ArgumentException("Sprite Draw SHP 경계 누락"))(request.Type);
        if (binding.Database is null) throw new ArgumentException("Sprite Draw SHP 바인딩 누락");
        IReadOnlyList<ShapeBlock> blocks = binding.Database.Blocks();
        if (binding.Block < 0 || binding.Block >= blocks.Count || request.Frame >= blocks[binding.Block].Frames.Count)
            throw new ArgumentOutOfRangeException(nameof(request), "Sprite Draw 프레임 오류");
        frame = blocks[binding.Block].Frames[(int)request.Frame]; colors = null;
        if (frame.IsSpecial()) { image = null!; return false; }
        var key = (binding.Database, binding.Block, request.Frame);
        if (!_images.TryGetValue(key, out IndexedImage? found))
        {
            found = binding.Database.Decode(binding.Block, (int)request.Frame);
            _images.Add(key, found);
        }
        image = found;
        if (request.Mode == SpriteShapeMode.Owner) colors = _current ?? throw new InvalidOperationException("Sprite Draw 소유자 색 미설정");
        else if (request.Mode != SpriteShapeMode.Plain) colors = (_colors ?? throw new ArgumentException("Sprite Draw 색 경계 누락"))(request.Mode, request.Type, 0);
        return true;
    }

    /// <summary>양 끝 포함 직교선을 원래 끝점에서 정규화하고 자른다. 대각선은 이 출력의 계약 밖이다.</summary>
    private void Line(ScreenPoint first, ScreenPoint last, uint color)
    {
        if (Sink is not null) { Sink.Line(first, last, color); return; }
        if (first.X != last.X && first.Y != last.Y) throw new ArgumentException("Sprite Draw 직교선 오류");
        if (first.Y == last.Y)
        {
            if (first.Y < _clip.Top || first.Y >= _clip.Bottom) return;
            int low = Math.Max(Math.Min(first.X, last.X), _clip.Left);
            int high = Math.Min(Math.Max(first.X, last.X), _clip.Right - 1);
            // 양 끝을 포함하는 가로선의 실제 남은 구간만 쓴다.
            for (int x = low; x <= high; x++) _pixels[first.Y * _pitch + x] = unchecked((byte)color);
        }
        else
        {
            if (first.X < _clip.Left || first.X >= _clip.Right) return;
            int low = Math.Max(Math.Min(first.Y, last.Y), _clip.Top);
            int high = Math.Min(Math.Max(first.Y, last.Y), _clip.Bottom - 1);
            // 양 끝을 포함하는 세로선의 실제 남은 구간만 쓴다.
            for (int y = low; y <= high; y++) _pixels[y * _pitch + first.X] = unchecked((byte)color);
        }
    }

    /// <summary>끝 제외 fill로 막대/배경을 채운다. 빈 영역과 역전 영역에는 쓰지 않는다.</summary>
    private void Fill(ScreenRect rect, uint color)
    {
        if (Sink is not null) { Sink.Fill(rect, color); return; }
        ScreenRect visible = ScreenGeometry.ClipScreenRect(rect, _clip);
        // 교차 영역의 실제 행만 방문한다.
        for (int y = visible.Top; y < visible.Bottom; y++)
        {
            // 각 행의 끝 좌표를 제외한 픽셀만 쓴다.
            for (int x = visible.Left; x < visible.Right; x++) _pixels[y * _pitch + x] = unchecked((byte)color);
        }
    }
}
