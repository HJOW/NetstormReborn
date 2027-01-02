using System.Runtime.InteropServices;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 같은 월드 자산과 세션 조회를 일반 객체의 픽셀 출력에 묶는다.
namespace Netstorm.Client.Display;

/// <summary>수집한 일반 객체를 실제 가상표와 현재 상태로 화면에 그린다.</summary>
public sealed class SpriteWorldRenderer
{
    /// <summary>현재 월드의 실제 객체 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 월드의 현재 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>TYPE 순서의 실제 셰이프 헤더다.</summary>
    private readonly IReadOnlyList<SquidDisplayShape> _shapes;
    /// <summary>파일에서 읽은 TYPE 정의다.</summary>
    private readonly IReadOnlyList<RiftTypeDefinition> _definitions;
    /// <summary>TYPE 순서의 실제 프레임 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>실제 SHP 파일 저장소다.</summary>
    private readonly ShapeDatabase _database;
    /// <summary>현재 카메라·소유자·선택 전역이다.</summary>
    private readonly SpriteDrawState _state;
    /// <summary>공통 Client의 실제 현재 색표다.</summary>
    private readonly SpriteColorBinding _colors;
    /// <summary>같은 세션의 HP·공간·프로세스 조회다.</summary>
    private readonly SpriteDrawHooks _rules;
    /// <summary>실제 TYPE 순서의 표시 헤더 사본이다.</summary>
    private readonly SpriteTypeView[] _views;
    /// <summary>같은 풀의 가상 프레임 조회기다.</summary>
    private readonly SpriteVirtualFrames _virtualFrames;
    /// <summary>현재 표면에 출력하는 실제 다리 추가 그림이다.</summary>
    private readonly Action<int, ScreenPoint, byte[], int, int, ScreenRect>? _bridge;
    /// <summary>현재 표면에 출력하는 실제 메타 추가 그림이다.</summary>
    private readonly Action<int, ScreenPoint, byte[], int, int, ScreenRect>? _meta;
    /// <summary>레인 신전 상승음의 실제 재생 장치다.</summary>
    private readonly Action? _templeAscend;

    /// <summary>같은 월드의 자산·현재 상태·조회 장치를 빌려 출력기를 조립한다.</summary>
    /// <param name="pool">현재 월드 객체 풀이다.</param>
    /// <param name="types">현재 TYPE 표다.</param>
    /// <param name="shapes">TYPE 순서의 실제 셰이프 헤더다.</param>
    /// <param name="definitions">파일 자산 TYPE 정의다.</param>
    /// <param name="frames">TYPE별 실제 프레임 코드다.</param>
    /// <param name="database">실제 SHP 파일이다.</param>
    /// <param name="state">현재 세션의 표시 전역이다.</param>
    /// <param name="colors">같은 Client 공통 색표 조회다.</param>
    /// <param name="rules">같은 세션의 HP·공간·프로세스 조회다.</param>
    /// <param name="bridge">실제 다리 추가 그림이다.</param>
    /// <param name="meta">실제 메타 추가 그림이다.</param>
    /// <param name="templeAscend">실제 레인 신전 상승음 재생이다.</param>
    /// <remarks>cpppj RawCampaignFactoryDisplay의 native Draw 경로를 현재 표면에 묶는다.</remarks>
    public SpriteWorldRenderer(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<SquidDisplayShape> shapes,
        IReadOnlyList<RiftTypeDefinition> definitions, IReadOnlyList<RiftTypeFrames> frames, ShapeDatabase database,
        SpriteDrawState state, SpriteColorBinding colors, SpriteDrawHooks rules,
        Action<int, ScreenPoint, byte[], int, int, ScreenRect>? bridge = null,
        Action<int, ScreenPoint, byte[], int, int, ScreenRect>? meta = null, Action? templeAscend = null)
    {
        _pool = pool ?? throw new ArgumentNullException(nameof(pool));
        _types = types ?? throw new ArgumentNullException(nameof(types));
        _shapes = shapes ?? throw new ArgumentNullException(nameof(shapes));
        _definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
        _frames = frames ?? throw new ArgumentNullException(nameof(frames));
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _colors = colors ?? throw new ArgumentNullException(nameof(colors));
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        if (types.Count != shapes.Count || types.Count != frames.Count) throw new ArgumentException("객체 표시 TYPE·셰이프·프레임 수 불일치");
        _views = SpriteAssetViews.Build(shapes, definitions);
        _virtualFrames = new SpriteVirtualFrames(pool, definitions, frames);
        _bridge = bridge;
        _meta = meta;
        _templeAscend = templeAscend;
    }

    /// <summary>객체 그림을 픽셀 대신 받아 갈 쪽이다. 3D 화면에서만 설치한다. 픽셀 선택 판정에는 영향이 없다.</summary>
    public ISpriteSink? Sink { get; set; }
    /// <summary>21차 캠페인 적의 겉모습이다. 평소 null이라 다른 미션의 그리기는 그대로다.</summary>
    /// <remarks>2026-12-29 DN 2.495(DN-KYIS-04)에서 추가했다.</remarks>
    public KeepIslandDistortion? Distortion { get; set; }
    /// <summary>마비 표시를 숨길 객체의 판정이다. 평소 null이며 21차 캠페인에서 업그레이드 중인 유닛에만 쓴다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public Func<int, bool>? StatusHidden { get; set; }
    /// <summary>지금 그리는 객체의 일그러진 모양이다. 보통 객체면 null이다.</summary>
    private KeepIslandShape? _distorted;

    /// <summary>현재 dirty 클립과 화면을 빌려 수집한 객체 하나를 출력한다.</summary>
    /// <param name="entry">SID 주소 토큰을 포함한 현재 수집 항목이다.</param>
    /// <param name="pixels">현재 8비트 화면이다.</param>
    /// <param name="pitch">화면 한 행의 바이트 간격이다.</param>
    /// <param name="height">화면의 행 수다.</param>
    /// <param name="clip">현재 dirty 클립이다.</param>
    public void Draw(RenderCollectionEntry entry, byte[] pixels, int pitch, int height, ScreenRect clip)
    {
        int sid = (int)(entry.Token / (uint)_pool.SlotStride); _distorted = Distortion?.Of(sid); _state.StatusHidden = StatusHidden?.Invoke(sid) == true;
        // 같은 화면·클립이면 앞 객체에 쓴 장치를 그대로 쓴다. 한 프레임의 수천 객체가 장치를 새로 만들지 않게 한다. (2026-12-27 DN 2.482)
        if (_drawing is { } ready && ReferenceEquals(_drawingPixels, pixels) && _drawingSurface == (pitch, height, clip)) { ready.Draw(entry); return; }
        var target = new SpritePixelTarget(pixels, pitch, height, clip,
            SpriteAssetViews.BindShapes(_database, _definitions.Count, _state), _colors.Color, _images) { Sink = Sink };
        SpriteDrawHooks hooks = target.Hooks(_rules);
        // 장치를 여러 객체가 이어 쓰므로 그릴 때마다 현재 객체의 모양을 본다.
        Action<SpriteShapeRequest> shape = hooks.Shape!; hooks.Shape = request => { if (_distorted is { } distorted) target.ShapeDistorted(request, distorted); else shape(request); };
        Action<int, ScreenPoint>? bridge = _bridge is null ? null : (part, point) => _bridge(part, point, pixels, pitch, height, clip);
        Action<int, ScreenPoint>? meta = _meta is null ? null : (part, point) => _meta(part, point, pixels, pitch, height, clip);
        var additional = new SpriteVirtualAdditional(_pool, _frames, hooks.Shape!, bridge, meta,
            _types, _definitions, () => _state.LocalPlayer, _shapes, _templeAscend);
        hooks.VirtualFrame = _virtualFrames.Read;
        hooks.VirtualDraw = additional.Draw;
        _drawing = new SpriteDraw(_pool, _types, _views, _state, hooks, 0); _drawingPixels = pixels; _drawingSurface = (pitch, height, clip);
        _drawing.Draw(entry);
    }

    /// <summary>해독한 셰이프 그림을 화면·클립이 바뀌어도 이어 쓰는 표다.</summary>
    private readonly Dictionary<(ShapeDatabase, int, uint), IndexedImage> _images = [];
    /// <summary>마지막 화면·클립에 묶어 만든 객체 그리기 장치다.</summary>
    private SpriteDraw? _drawing;
    /// <summary>마지막 장치가 빌린 화면 배열이다.</summary>
    private byte[]? _drawingPixels;
    /// <summary>마지막 장치의 행 간격·높이·클립이다.</summary>
    private (int Pitch, int Height, ScreenRect Clip) _drawingSurface;

    /// <summary>현재 객체의 몸통 그림이 차지하는 화면 영역을 읽는다. 공장·썬더 캐논·간헐천은 작은 추가 그림 대신 본체 프레임을 쓴다.</summary>
    /// <param name="sid">같은 실제 풀의 현재 객체다.</param>
    /// <param name="camera">현재 카메라 스냅샷이다.</param>
    /// <returns>화면 영역이며, 그림이 없거나 화면에 그리지 않는 프레임이면 null이다.</returns>
    /// <remarks>2026-12-29 DN 2.502에서 MCP 객체 조회용으로 추가했다. cpppj GameWorld::Bounds와 RefreshCampaignObjects의 visible 판정에 해당한다. 상태를 바꾸지 않는다.</remarks>
    public ScreenRect? BodyBounds(int sid, RawCameraViewState camera)
    {
        ArgumentNullException.ThrowIfNull(camera); ReadOnlySpan<byte> raw = _pool.Slot(sid); int type = raw[10], block = type - 70;
        if (block < 0 || block >= _definitions.Count) return null; // 파일 자산이 없는 내부 TYPE이다.
        int frame = Math.Max(System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(raw[36..]), 0); var pictures = _database.Blocks()[block].Frames;
        if (frame >= pictures.Count || pictures[frame].IsSpecial()) return null;
        uint table = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(raw); bool factory = table is 0x509148 or 0x509210; // 공장과 전초기지의 실제 가상 표다.
        if (type is 122 or 131 || factory) { int body = _virtualFrames.Read(sid); if (body >= 0) frame = body; }
        if (frame >= _shapes[type].Frames.Count || frame >= pictures.Count) return null;
        OriginalTypeRecord record = _types[type]; ScreenPoint point = RawCameraView.Project(camera, BitConverter.ToSingle(raw[14..]), BitConverter.ToSingle(raw[18..]));
        int left = point.X - record.HotspotX, top = point.Y - record.HotspotY;
        // 공장과 신전은 애니메이션 조각이 작으므로 표시 헤더의 전체 영역을, 나머지는 실제 그림 영역을 쓴다. 가운데를 눌렀을 때의 지도 칸까지 cpppj와 같아야 채집 명령이 통한다.
        if (factory || table is 0x519860 or 0x5196f0 or 0x519918 || record.AssetName.Equals("rainVortex", StringComparison.OrdinalIgnoreCase))
        {
            SquidDisplayFrame header = _shapes[type].Frames[frame]; left -= header.HotspotX; top -= header.HotspotY; return new(left, top, left + header.Width, top + header.Height);
        }
        ShapeRect picture = pictures[frame].Rect; return new(left + picture.Left, top + picture.Top, left + picture.Right + 1, top + picture.Bottom + 1);
    }

    /// <summary>현재 객체를 별도 200×200 원본 선택 버퍼에 그려 화면점의 실제 픽셀을 판정한다.</summary>
    /// <param name="sid">같은 실제 풀의 현재 객체다.</param>
    /// <param name="x">현재 논리 화면의 X다.</param>
    /// <param name="y">현재 논리 화면의 Y다.</param>
    /// <param name="camera">원본과 같은 현재 카메라 스냅샷이다.</param>
    /// <param name="localPlayer">추가 그림이 읽을 현재 로컬 소유자다.</param>
    /// <returns>색 255가 아닌 실제 선택 픽셀이 있으면 참이다.</returns>
    public bool Hit(int sid, int x, int y, RawCameraViewState camera, uint localPlayer)
    {
        ArgumentNullException.ThrowIfNull(camera);
        _state.LocalPlayer = localPlayer;
        // 선택 버퍼는 RawObjectHit가 만든 같은 전체 배열이며 사본이나 화면 버퍼로 바꾸지 않는다.
        static byte[] Buffer(Memory<byte> pixels)
        {
            if (!MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)pixels, out ArraySegment<byte> segment)
                || segment.Array is null || segment.Offset != 0 || segment.Count != 40000 || segment.Array.Length != 40000)
                throw new InvalidOperationException("픽셀 선택의 같은 200×200 버퍼 필요");
            return segment.Array;
        }
        var hooks = new ObjectHitHooks
        {
            Frame = _virtualFrames.Read,
            Plain = (type, frame, px, py, memory) =>
            {
                if (frame < 0) throw new ArgumentOutOfRangeException(nameof(frame), "픽셀 선택 기본 그림의 음수 프레임");
                var target = new SpritePixelTarget(Buffer(memory), 200, 200, new(0, 0, 200, 200),
                    number => new(_database, checked((int)number - 70)), _colors.Color);
                target.Hooks().Shape!(new(type, (uint)frame, new(px, py), SpriteShapeMode.Plain));
            },
            Additional = (objectId, px, py, memory) =>
            {
                byte[] pixels = Buffer(memory); var clip = new ScreenRect(0, 0, 200, 200);
                var target = new SpritePixelTarget(pixels, 200, 200, clip, SpriteAssetViews.BindShapes(_database, _definitions.Count, _state), _colors.Color);
                Action<int, ScreenPoint>? bridge = _bridge is null ? null : (id, point) => _bridge(id, point, pixels, 200, 200, clip);
                Action<int, ScreenPoint>? meta = _meta is null ? null : (id, point) => _meta(id, point, pixels, 200, 200, clip);
                var additional = new SpriteVirtualAdditional(_pool, _frames, target.Hooks().Shape!, bridge, meta,
                    _types, _definitions, () => _state.LocalPlayer, _shapes, _templeAscend);
                additional.Draw(objectId, new(px, py));
            },
        };
        return new RawObjectHit(_pool, _types, _shapes, hooks).Hit(sid, x, y, camera);
    }
}
