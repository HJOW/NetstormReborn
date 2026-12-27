using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;

// 현재 공통 Gump 트리와 실제 한 줄 문자·객체 참조를 메타 이름표에 연결한다.
namespace Netstorm.Client;

/// <summary>메타 구역 이름표의 실제 문자 노드와 소유 수명이다.</summary>
public sealed class ClientMetaSceneLabelDevices
{
    /// <summary>현재 원본 진단을 제공하는 같은 장기 Surface다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>현재 공통 Gump 트리다.</summary>
    private readonly Func<GumpButtonTree> _tree;
    /// <summary>현재 같은 트리의 문자 장치다.</summary>
    private readonly Func<HostHtmlText> _text;
    /// <summary>현재 같은 트리의 GumpForm 연결이다.</summary>
    private readonly Func<HostHtmlMenus> _menus;
    /// <summary>현재 언어의 표시 바이트 문자열이다.</summary>
    private readonly Func<string, string> _translate;
    /// <summary>이 소유자가 실제 노드를 할당한 트리만 보관한다.</summary>
    private readonly HashSet<GumpButtonTree> _owners = [];

    /// <summary>장기 Surface와 현재 UI 조회 함수를 보관한다.</summary>
    public ClientMetaSceneLabelDevices(ClientSurfaceGlobals surface, Func<GumpButtonTree> tree, Func<HostHtmlText> text,
        Func<HostHtmlMenus> menus, Func<string, string> translate)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface));
        _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        _text = text ?? throw new ArgumentNullException(nameof(text));
        _menus = menus ?? throw new ArgumentNullException(nameof(menus));
        _translate = translate ?? throw new ArgumentNullException(nameof(translate));
    }

    /// <summary>장면 조립 시 이름표가 같은 실제 표면을 사용하는지 확인한다.</summary>
    internal bool UsesSurface(ClientSurfaceGlobals surface) => ReferenceEquals(_surface, surface);

    /// <summary>선택된 문자 장치가 같은 현재 트리를 소유하는지 확인한다.</summary>
    private HostHtmlText Text(GumpButtonTree tree)
    {
        HostHtmlText text = _text();
        if (!ReferenceEquals(text.Tree, tree)) throw new InvalidOperationException("메타 이름표 문자와 현재 Gump 트리 불일치");
        return text;
    }

    /// <summary>선택된 객체 연결이 같은 현재 트리를 소유하는지 확인한다.</summary>
    private HostHtmlMenus Menus(GumpButtonTree tree)
    {
        HostHtmlMenus menus = _menus();
        if (!ReferenceEquals(menus.Tree, tree)) throw new InvalidOperationException("메타 이름표 객체와 현재 Gump 트리 불일치");
        return menus;
    }

    /// <summary>현재 트리에서 실제 한 줄 노드를 할당하고 원본 생성자를 호출한다.</summary>
    private uint CreateText()
    {
        GumpButtonTree tree = _tree(); HostHtmlText text = Text(tree); _owners.Add(tree);
        return tree.WithNodeOwner(this, () => text.Single.Construct(tree.AllocateNode(new TextGumpNode()), 0, 0, 0, 0));
    }

    /// <summary>현재 트리에서 참가자의 실제 다중 줄 이름표를 원본의 0 크기·글꼴·색으로 만든다.</summary>
    public uint CreateParticipantName()
    {
        GumpButtonTree tree = _tree(); HostHtmlText text = Text(tree); _owners.Add(tree);
        return tree.WithNodeOwner(this, () => text.Widgets.Construct(tree.AllocateNode(new ScrollingTextGumpNode()), 0, 0, 0, 0));
    }

    /// <summary>현재 실제 다중 줄 이름표의 선택 가능 상태를 바꾼다.</summary>
    public void SetParticipantSelectable(uint token, uint value)
    {
        GumpButtonTree tree = _tree(); Text(tree).Widgets.SetSelectable(token, unchecked((int)value));
    }

    /// <summary>현재 실제 다중 줄 이름표의 스크롤 상태를 바꾼다.</summary>
    public void SetParticipantScrollable(uint token, uint value)
    {
        GumpButtonTree tree = _tree(); Text(tree).Widgets.SetScrollable(token, value);
    }

    /// <summary>현재 실제 노드와 선택된 문자·객체 가상 효과를 제공한다.</summary>
    public NativeMetaSceneLabelsHooks Hooks()
    {
        return new()
        {
            Label = new()
            {
                CreateText = CreateText, FindSerial = serial => _tree().Reference(serial), Assertion = _surface.Storage.AssertDisplay,
                Push = token => (_tree().TreeHooks.Push ?? throw new InvalidOperationException("메타 이름표의 실제 Push 없음"))(token),
                ClearText = token => { GumpButtonTree tree = _tree(); Text(tree).Single.Clear(token); },
                FitText = (token, width, height) => { GumpButtonTree tree = _tree(); Text(tree).Single.Fit(token, width, height); },
                Gump = token => _tree().Node(token) ?? throw new ArgumentOutOfRangeException(nameof(token), "메타 이름표의 실제 노드 없음"),
                Reference = (token, sid) =>
                {
                    GumpButtonTree tree = _tree(); Menus(tree).Widgets.Reference(token, sid);
                    (tree.Node(token) ?? throw new InvalidOperationException("메타 이름표 객체 연결 뒤 노드 없음")).Flags |= 0x2000u;
                },
                Attach = (token, x, y, parent, mode) => (_tree().TreeHooks.Attach ?? throw new InvalidOperationException("메타 이름표의 실제 Attach 없음"))(token, x, y, parent, mode),
            },
            Translate = _translate,
            AppendText = (token, value, context, length) =>
            {
                GumpButtonTree tree = _tree();
                Text(tree).Single.AppendText(token, Encoding.Latin1.GetBytes(Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1(value) + "\0"), context, length);
            },
        };
    }

    /// <summary>소유한 등록 노드만 지연 삭제한 뒤 생성 전 잔여를 반납한다.</summary>
    public void Close()
    {
        // 노드를 실제로 할당한 각 트리의 등록 순서와 기존 지연 삭제를 보존한다.
        foreach (GumpButtonTree tree in _owners)
        {
            // 루트0을 제외하고 같은 소유자의 살아 있는 등록 노드만 지운다.
            foreach (uint token in tree.Create.Entries.Skip(1).ToArray())
                if (token != 0 && ReferenceEquals(tree.NodeOwner(token), this) && tree.Node(token) is { } node && (node.Flags & 0x10000u) == 0)
                    tree.Lifetime.Kill(token);
            tree.Lifetime.Cleanup();
            // 공통 파생 삭제가 반납하지 않은 미등록 생성만 같은 트리에서 반납한다.
            foreach (uint token in tree.OwnedNodes(this)) tree.ReleaseUnregistered(token);
        }
        _owners.Clear();
    }
}
