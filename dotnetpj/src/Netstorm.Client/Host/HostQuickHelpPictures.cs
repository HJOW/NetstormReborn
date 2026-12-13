using Netstorm.Client.Gump;

namespace Netstorm.Client.Host; // 전용 도움말 그림을 같은 공통 수집과 실제 자산에 연결한다.

/// <summary>도움말의 실제 ImageGump 생성·그림과 독립 출력 수명을 소유한다.</summary>
public sealed class HostQuickHelpPictures : IDisposable
{
    /// <summary>그림이 속한 같은 공통 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>실제 그림 노드의 도움말 소유자다.</summary>
    private readonly HostQuickHelpNodes _nodes;
    /// <summary>같은 최초 TYPE와 SHP의 이미지 어댑터다.</summary>
    private readonly ImageGumpAssets _assets;
    /// <summary>현재 실제 owner와 TYPE 색표를 매 출력에 읽는다.</summary>
    private readonly Func<(uint Owner, uint[] Maps)> _owner;
    /// <summary>현재 실제 색표 토큰을 해석한다.</summary>
    private readonly Func<uint, byte[]> _colors;
    /// <summary>원본 이미지 처리기의 현재 출력 상태다.</summary>
    private readonly ImageGumpState _state = new();
    /// <summary>공통 노드와 실제 자산에 연결한 원본 이미지 처리기다.</summary>
    private readonly ImageGump _image;
    /// <summary>현재 화면 출력 동안만 유효한 픽셀 장치다.</summary>
    private ImageGumpHooks? _active;
    /// <summary>공통 출력기에 등록한 독립 수명 번호다.</summary>
    private readonly uint _registration;
    /// <summary>반납된 출력 장치를 다시 사용하지 않는다.</summary>
    private bool _disposed;

    /// <summary>같은 트리의 도움말 노드와 현재 실제 자산·소유색을 연결한다.</summary>
    /// <param name="nodes">전용 창의 현재 노드 소유자다.</param>
    /// <param name="assets">본문과 공유하는 최초 TYPE·SHP 자산이다.</param>
    /// <param name="owner">현재 owner와 실제 TYPE별 색표 토큰 배열이다.</param>
    /// <param name="colors">실제 색표 토큰의 현재 256바이트다.</param>
    public HostQuickHelpPictures(HostQuickHelpNodes nodes, MarkupGameAssets assets,
        Func<(uint Owner, uint[] Maps)> owner, Func<uint, byte[]> colors)
    {
        ArgumentNullException.ThrowIfNull(nodes); ArgumentNullException.ThrowIfNull(assets);
        _nodes = nodes; _tree = nodes.Tree; _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _colors = colors ?? throw new ArgumentNullException(nameof(colors));
        var bindings = new List<ImageGumpAssetBinding>();
        // 원본 자산이 존재하는 실제 TYPE과 프레임만 연결한다.
        for (int index = 0; index < assets.Definitions.Count; index++)
        {
            int type = index + 70; var record = assets.LoadedTypes[type];
            bindings.Add(new() { Type = (uint)type, Block = index, FrameCount = assets.Definitions[index].FrameTable().Codes.Count,
                Flags = record.Flags1, HotspotX = record.HotspotX, HotspotY = record.HotspotY });
        }
        _assets = new ImageGumpAssets(assets.Shapes, bindings);
        var hooks = new ImageGumpHooks { Node = token => _nodes.Owns(token) ? _tree.Node(token) as ImageGumpNode : null,
            Position = _tree.Collection.Position, Attach = _tree.Tree.Attach,
            Draw = request => (_active?.Draw ?? throw new InvalidOperationException("도움말 그림 실제 출력 문맥 없음"))(request),
            Color = token => (_active?.Color ?? throw new InvalidOperationException("도움말 그림 실제 색표 문맥 없음"))(token) };
        ImageGumpAssets.BindImageGumpAssets(hooks, _assets); _image = new(_tree.Create, _tree.Factory, _state, hooks);
        _registration = _tree.ExternalDrawing.RegisterExternalGumps(new() { Owns = Owns, Draw = Draw });
    }

    /// <summary>현재 살아 있는 도움말 소유 그림만 공통 출력에서 선택한다.</summary>
    /// <param name="token">공통 Gump 토큰이다.</param>
    /// <returns>현재 도움말 그림이면 참이다.</returns>
    private bool Owns(uint token) => !_disposed && _nodes.Owns(token) && _tree.Node(token) is ImageGumpNode node && (node.Flags & 0x10000u) == 0;

    /// <summary>같은 창이 할당한 그림을 실제 TYPE·프레임으로 생성한다.</summary>
    /// <param name="token">도움말이 할당한 실제 노드다.</param>
    /// <param name="type">현재 실제 TYPE이다.</param>
    /// <param name="frame">실제 SHP 프레임이다.</param>
    /// <param name="mode">원본 그림 모드다.</param>
    public void Construct(uint token, uint type, uint frame, uint mode)
    {
        if (_disposed || !_nodes.Owns(token) || _tree.Node(token) is not ImageGumpNode) throw new ArgumentException("도움말 그림의 현재 소유 노드 필요", nameof(token));
        _image.Construct(token, type, frame, mode);
    }

    /// <summary>같은 잠긴 픽셀 표면에서 현재 소유색과 원본 이미지 본체를 실행한다.</summary>
    private void Draw(uint token, GumpPixelTarget target, GumpGlyphColorState colors, GumpBackgroundDraw background)
    {
        if (!Owns(token)) throw new InvalidOperationException("도움말 그림 출력 수명 종료");
        var current = _owner(); _state.LocalOwner = current.Owner; _state.OwnerMaps = current.Maps;
        if (_active is not null) throw new InvalidOperationException("도움말 그림 출력 재진입");
        _active = new ImageGumpPixelTarget(target, _assets, colors.VfxColors, _colors).Hooks();
        try { _image.Draw(token); } finally { _active = null; }
    }

    /// <summary>자신의 출력 등록만 반납하고 다른 UI 출력은 보존한다.</summary>
    public void Dispose()
    {
        if (_disposed) return; _tree.ExternalDrawing.UnregisterExternalGumps(_registration); _disposed = true;
    }
}
