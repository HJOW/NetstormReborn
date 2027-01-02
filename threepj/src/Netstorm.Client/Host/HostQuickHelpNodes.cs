using Netstorm.Client.Gump;

namespace Netstorm.Client.Host; // 전용 도움말 창의 실제 파생 노드와 부분 생성 수명을 소유한다.

/// <summary>QuickHelp 원본 크기에 대응하는 공통 트리 노드를 할당하고 같은 수명으로 반환한다.</summary>
public sealed class HostQuickHelpNodes
{
    /// <summary>다른 창과 공유하는 실제 Gump 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>같은 창·본문 트리인지 확인할 때 공통 소유자를 빌린다.</summary>
    internal GumpButtonTree Tree => _tree;
    /// <summary>HTML 본문의 별도 소유·표시 장치다.</summary>
    private readonly HostQuickHelpBodies _bodies;
    /// <summary>이 창 할당자가 확보한 본문만 추적해 다른 창의 본문은 보존한다.</summary>
    private readonly HashSet<uint> _bodyTokens = [];

    /// <summary>같은 공통 트리와 도움말 본문 소유자를 결합한다.</summary>
    /// <param name="tree">창 노드를 보관할 실제 공통 트리다.</param>
    /// <param name="bodies">같은 트리의 실제 HTML 본문 소유자다.</param>
    public HostQuickHelpNodes(GumpButtonTree tree, HostQuickHelpBodies bodies)
    {
        ArgumentNullException.ThrowIfNull(tree); ArgumentNullException.ThrowIfNull(bodies);
        if (!ReferenceEquals(tree, bodies.Tree)) throw new ArgumentException("도움말 창과 본문의 공통 트리 불일치", nameof(bodies));
        _tree = tree; _bodies = bodies;
    }

    /// <summary>원본 객체 크기에 대응하는 실제 파생 노드를 아직 생성하지 않은 상태로 확보한다.</summary>
    /// <param name="bytes">원본 new 요청의 객체 크기다.</param>
    /// <returns>공통 소유 표에 등록된 실제 노드 토큰이다.</returns>
    public uint Allocate(int bytes)
    {
        if (bytes == 0x40a4)
        {
            uint body = _tree.WithNodeOwner(_bodies, () => _tree.AllocateNode(new HtmlBodyGumpNode()));
            _bodyTokens.Add(body); return body;
        }
        return _tree.WithNodeOwner(this, () => _tree.AllocateNode(bytes switch
        {
            0xd0 => new QuickHelpContentNode(), 0x170 => new StoneButtonGumpNode(), 0xb4 => new ImageGumpNode(),
            0xb8 => new GumpBackgroundNode(), 0xc4 => new GumpDecorationNode(), 0xd8 => new ScrollingTextGumpNode(),
            _ => throw new ArgumentOutOfRangeException(nameof(bytes), "도움말 창 노드 크기 오류")
        }));
    }

    /// <summary>창이 소유한 현재 노드인지 공통 소유 표에서 확인한다.</summary>
    /// <param name="token">조회할 노드 토큰이다.</param>
    /// <returns>이 창 소유자의 현재 노드면 참이다.</returns>
    public bool Owns(uint token) => ReferenceEquals(_tree.NodeOwner(token), this);

    /// <summary>창·본문의 등록 노드와 미등록 부분 생성 노드를 공통 수명으로 반환한다.</summary>
    public void CloseAll()
    {
        // 같은 공통 수명에서 등록된 창과 그 자식을 먼저 지연 삭제한다.
        foreach (uint token in _tree.OwnedNodes(this))
            if (_tree.Create.Entries.Contains(token) && _tree.Node(token) is { } node && (node.Flags & 0x10000u) == 0) _tree.Lifetime.Kill(token);
        // 이 창이 확보한 본문도 실제 등록 여부에 따라 같은 삭제 경로로 넘긴다.
        foreach (uint token in _bodyTokens)
            if (_tree.Create.Entries.Contains(token) && _tree.Node(token) is { } node && (node.Flags & 0x10000u) == 0) _tree.Lifetime.Kill(token);
        _tree.Lifetime.Cleanup();
        // 실제 생성 전에 실패한 노드만 공통 저장소에서 직접 반환한다.
        foreach (uint token in _tree.OwnedNodes(this))
        {
            if (_tree.Create.Entries.Contains(token)) throw new InvalidOperationException("도움말 창 등록 노드 잔류");
            _tree.ReleaseUnregistered(token);
        }
        // 등록 전에 실패한 이 창의 본문만 직접 반환한다.
        foreach (uint token in _bodyTokens)
        {
            if (_tree.Node(token) is null) continue;
            if (_tree.Create.Entries.Contains(token)) throw new InvalidOperationException("도움말 창 본문 등록 노드 잔류");
            _tree.ReleaseUnregistered(token);
        }
        _bodyTokens.Clear();
    }
}
