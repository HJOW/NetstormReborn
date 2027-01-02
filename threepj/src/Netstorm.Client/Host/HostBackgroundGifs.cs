using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 같은 공통 트리의 GIF 노드와 독립 원시 픽셀을 실제 입력·출력·소멸에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 GIF 파일을 읽고 두 치수의 선행 출력과 독립 이미지를 반환한다.</summary>
public delegate IndexedImage BackgroundGifImageLoad(string path, ref int width, ref int height);

/// <summary>RawBackgroundGifControls.cpp의 현재 소유 노드·일시 Draw·공통 scalar 수명이다.</summary>
public sealed class HostBackgroundGifs : IDisposable
{
    /// <summary>실제 장기 노드/입력/수명 소유자다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>현재 소유한 같은 실제 파생 토큰이다.</summary>
    private readonly HashSet<uint> _nodes = [];
    /// <summary>File 부모의 정상 Decode를 마친 독립 소유 이미지다.</summary>
    private readonly Dictionary<uint, IndexedImage> _bitmaps = [];
    /// <summary>같은 GIF 토큰의 수명으로 소유하는 선택적 RGB다.</summary>
    private readonly Dictionary<uint, MenuTitleImage> _colorTitles = [];
    /// <summary>다른 문자열/입력과 구별한 이미지 별칭의 다음 값이다.</summary>
    private uint _nextBitmap = 0x72000000;
    /// <summary>가상 Draw 동안만 유효한 같은 잠긴 표면이다.</summary>
    private GumpPixelTarget? _activePixels;
    /// <summary>공통 출력 등록의 독립 반납 식별자다.</summary>
    private readonly uint _drawing;
    /// <summary>공통 장치 대여의 반납 여부다.</summary>
    private bool _disposed;
    /// <summary>현재 파일 요청이 화면 높이에 맞출 titleMenu인지 나타낸다. 승패·인트로 배경에는 적용하지 않는다.</summary>
    private bool _fitTitleLoad;
    /// <summary>같은 기본/파생 본체로 사용하는 원문 GIF 처리기다.</summary>
    public BackgroundGifGump Backend { get; }
    /// <summary>게임값을 바꾸지 않는 현재 실제 이미지 수다.</summary>
    public int ImageCount => _bitmaps.Count;
    /// <summary>같은 실제 파생만 조회하고 생성/할당을 앞당기지 않는다.</summary>
    public BackgroundGifGumpNode? Node(uint token) => _nodes.Contains(token) ? _tree.Node(token) as BackgroundGifGumpNode : null;
    /// <summary>현재 소유한 원시 이미지의 색 번호를 읽는다.</summary>
    public IndexedImage Bitmap(uint token) => _bitmaps.TryGetValue(token, out var value) ? value : throw new ArgumentOutOfRangeException(nameof(token), "GIF 실제 원시 메모리 없음");
    /// <summary>같은 파일/설정/기본 입력을 빌리고 독립 이미지 로더와 원시 큐는 도달 위치에서 호출한다.</summary>
    public HostBackgroundGifs(GumpButtonTree tree, ConfigInterface config, Func<string, bool> exists, BackgroundGifImageLoad load, Func<uint, uint, uint, uint, uint> baseHandle, Action<uint, uint, uint> dispatch, Func<uint, long, byte>? outside = null, Func<string, byte[]>? readTitle = null)
    {
        _tree = tree ?? throw new ArgumentNullException(nameof(tree)); ArgumentNullException.ThrowIfNull(config); ArgumentNullException.ThrowIfNull(exists); ArgumentNullException.ThrowIfNull(load); ArgumentNullException.ThrowIfNull(baseHandle); ArgumentNullException.ThrowIfNull(dispatch);
        var hooks = new BackgroundGifGumpHooks
        {
            Node = Node, Base = tree.Node, PathSpec = name => { _fitTitleLoad = name == "titleMenu"; return config.PathSpec("BackgroundGifSpec", name); }, Exists = exists,
            Load = (string path, ref int width, ref int height) =>
            {
                IndexedImage image = load(path, ref width, ref height); // 원본 해독의 성공 뒤에만 표시 치수를 변경한다.
                if (_fitTitleLoad && tree.Create.ScreenHeight > 0) { image = GifImage.FitToHeight(image, tree.Create.ScreenHeight); width = image.Width; height = image.Height; }
                MenuTitleImage? color = _fitTitleLoad && readTitle is not null ? MenuTitleImage.LoadOptional(path, exists, readTitle) : null; // 등록 전에 손상 자산을 거부한다.
                uint token = StoreBitmap(image);
                if (color is not null) _colorTitles.Add(token, color);
                return token;
            }, ReleaseBitmap = token => { _colorTitles.Remove(token); if (token == 0 || !_bitmaps.Remove(token)) throw new InvalidOperationException("GIF 같은 소유 메모리 반납 불일치"); },
            Attach = (token, x, y, parent, mode) => (tree.TreeHooks.Attach ?? throw new InvalidOperationException("GIF 실제 가상 Attach 없음"))(token, x, y, parent, mode), BaseHandle = baseHandle, Dispatch = dispatch,
            Copy = request =>
            {
                GumpPixelTarget target = _activePixels ?? throw new InvalidOperationException("GIF 실제 Draw 문맥 없음"); IndexedImage image = Bitmap(request.Bitmap);
                target.RawBitmap(image.Indices, request.Stride, (long)request.Source.Top * request.Stride + request.Source.Left,
                    new(request.Source.Right - request.Source.Left, request.Source.Bottom - request.Source.Top), request.Position,
                    new(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue), outside is null ? null : offset => outside(request.Bitmap, offset));
                target.EnhancedPicture(image, new(request.Position.X - request.Source.Left, request.Position.Y - request.Source.Top),
                    new(request.Position.X, request.Position.Y, request.Position.X + request.Source.Right - request.Source.Left, request.Position.Y + request.Source.Bottom - request.Source.Top));
                if (_colorTitles.TryGetValue(request.Bitmap, out var color)) target.TitleImage(color, request.Position, image.Height);
            },
        };
        BackgroundGifGump.BindBackgroundGifGumpDevices(hooks, tree.Factory, tree.Lifetime, tree.Collection); Backend = new(new(), hooks);
        var weak = new WeakReference<HostBackgroundGifs>(this);
        // 반납된 owner를 가상 장치가 계속 보유하지 않고 기존 파생 분배를 보존한다.
        HostBackgroundGifs? Resolve(uint token) => weak.TryGetTarget(out var value) && !value._disposed && value.Node(token) is not null ? value : null;
        var events = tree.EventHooks.Handle; var input = tree.InputHooks.Handle; var scalar = tree.LifetimeHooks.DeletingDestructor; var release = tree.LifetimeHooks.Release;
        tree.EventHooks.Handle = (t, c, a, b) => Resolve(t) is { } owner ? owner.Backend.Handle(t, c, a, b) : (events ?? throw new InvalidOperationException("GIF 이전 사건 분배 없음"))(t, c, a, b);
        tree.InputHooks.Handle = (t, c, a, b) => Resolve(t) is { } owner ? owner.Backend.Handle(t, c, a, b) : (input ?? throw new InvalidOperationException("GIF 이전 직접 입력 없음"))(t, c, a, b);
        tree.LifetimeHooks.DeletingDestructor = (t, flags) => { if (Resolve(t) is { } owner) { owner.Backend.Destruct(t); if ((flags & 1) != 0) (tree.LifetimeHooks.Release ?? throw new InvalidOperationException("GIF 공통 반납 없음"))(t); } else (scalar ?? throw new InvalidOperationException("GIF 이전 scalar 없음"))(t, flags); };
        tree.LifetimeHooks.Release = token => { if (weak.TryGetTarget(out var owner)) owner._nodes.Remove(token); (release ?? throw new InvalidOperationException("GIF 이전 반납 없음"))(token); };
        _drawing = tree.ExternalDrawing.RegisterExternalGumps(new() { Owns = t => Resolve(t) is not null, Draw = (t, target, _, _) => (Resolve(t) ?? throw new InvalidOperationException("GIF 출력 owner 없음")).Draw(t, target) });
    }
    /// <summary>완료된 실제 이미지의 독립 소유 토큰을 생성한다. bitmap 공개는 원문 정상 Load 뒤에만 일어난다.</summary>
    private uint StoreBitmap(IndexedImage image)
    {
        if (_nextBitmap == 0x72ffffff) throw new OverflowException("GIF 이미지 주소 별칭 소진"); uint token = _nextBitmap++; _bitmaps.Add(token, image); return token;
    }
    /// <summary>기본 생성 전부터 같은 실제 파생 저장소를 소유한다.</summary>
    public uint Allocate() { ObjectDisposedException.ThrowIf(_disposed, this); uint token = _tree.AllocateNode(new BackgroundGifGumpNode()); _nodes.Add(token); return token; }
    /// <summary>원문 전체 생성자를 같은 공통 노드에 실행한다.</summary>
    public uint Create(string name) => Backend.Construct(Allocate(), name);
    /// <summary>실제 출력 문맥의 재진입만 거부하고 정상/예외 뒤 원래 장치를 반납한다.</summary>
    public void Draw(uint token, GumpPixelTarget target)
    {
        if (_activePixels is not null) throw new InvalidOperationException("GIF Draw 재진입 불가"); _activePixels = target; try { Backend.Draw(token); } finally { _activePixels = null; }
    }
    /// <summary>미부착 창도 실제 등록표에서 Kill/Cleanup하고 생성 전 잔여만 직접 반납한다.</summary>
    public void Close()
    {
        // 원문은 등록0을 제외하고 현재 노드/죽음 표식을 매 칸 다시 읽는다.
        for (int id = 1; id < _tree.Create.Entries.Length; id++) { uint token = _tree.Create.Entries[id]; if (Node(token) is { } node && (node.Flags & 0x10000) == 0) _tree.Lifetime.Kill(token); }
        _tree.Lifetime.Cleanup();
        // 기본 생성 전의 미등록 실패만 공통 소유자에 반납한다.
        foreach (uint token in _nodes.ToArray()) { if (_tree.Create.Entries.Contains(token)) throw new InvalidOperationException("GIF 정리 뒤 등록 노드 잔류"); _tree.ReleaseUnregistered(token); _nodes.Remove(token); }
    }
    /// <summary>원문 노드·이미지를 먼저 반납한 뒤 자기 출력 등록만 해제한다.</summary>
    public void Dispose() { if (_disposed) return; Close(); _tree.ExternalDrawing.UnregisterExternalGumps(_drawing); _disposed = true; }
}
