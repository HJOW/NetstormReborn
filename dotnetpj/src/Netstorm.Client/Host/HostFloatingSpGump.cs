using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// 비용 표시가 실제 공통 트리·텍스트·시계와 같은 수명을 사용하도록 조립한다.
namespace Netstorm.Client.Host;

/// <summary>원본 비용 표시를 현재 Gump 트리와 텍스트 장치에 연결한다.</summary>
public sealed class HostFloatingSpGump
{
    /// <summary>생성·프레임·지연 삭제가 공유하는 공통 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>현재 텍스트 및 원본 서식 장치다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>현재 객체 Form 참조를 만드는 메뉴 장치다.</summary>
    private readonly HostHtmlMenus _menus;
    /// <summary>원본 비용 표시 본체다.</summary>
    private readonly FloatingSpGump _gump;
    /// <summary>새 표시와 삭제가 화면 변경을 알리는 실제 호출자다.</summary>
    private readonly Action _changed;

    /// <summary>같은 트리와 텍스트, 게임 시계, 화면 갱신을 빌린다.</summary>
    internal HostFloatingSpGump(HostHtmlText text, HostHtmlMenus menus, Func<double> now, Func<uint, ScreenPoint> project, Action changed)
    {
        ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(menus); ArgumentNullException.ThrowIfNull(now); ArgumentNullException.ThrowIfNull(project); ArgumentNullException.ThrowIfNull(changed);
        if (!ReferenceEquals(text.Tree, menus.Tree)) throw new ArgumentException("비용 표시의 같은 Gump 트리 필요");
        _tree = text.Tree; _text = text; _menus = menus; _changed = changed; _tree.BindWorldProjection(project);
        _gump = new FloatingSpGump(_tree.Create, new()
        {
            Node = token => _tree.Node(token) as FloatingSpGumpNode, Now = now,
            Allocate = bytes => bytes == 0xb8 ? _tree.AllocateNode(new FloatingSpGumpNode()) : throw new ArgumentOutOfRangeException(nameof(bytes)),
            ConstructText = token => { _ = _text.Single.Construct(token, 0, 0, 0, 0); }, ClearText = _text.Single.Clear,
            FitText = token => _text.Single.Fit(token),
            StyledText = (token, value) => { FloatingSpGumpNode node = RequireNode(token); _text.Style.Parse(ref node.Head, Encoding.ASCII.GetBytes(value), node.TextContext); },
            Idle = _tree.Lifetime.SetIdle, Redraw = (token, erase) => (_tree.FrameHooks.Redraw ?? throw new InvalidOperationException("비용 표시 실제 화면 갱신 미연결"))(token, erase),
            Kill = token => { _tree.Lifetime.Kill(token); _changed(); },
            Attach = (token, x, y, parent, mode) => (_tree.TreeHooks.Attach ?? throw new InvalidOperationException("비용 표시 실제 부착 미연결"))(token, x, y, parent, mode),
            Reference = (token, reference) => { _menus.Widgets.Reference(token, reference); RequireNode(token).Flags |= 0x2000; },
            DeleteText = _text.Single.DeleteScalar,
        });
        Action<uint>? previous = _tree.FrameHooks.Idle;
        _tree.FrameHooks.Idle = token =>
        {
            if (_tree.Node(token) is FloatingSpGumpNode) _gump.Idle(token);
            else if (previous is not null) previous(token);
            else throw new InvalidOperationException("Gump 가상 idle 처리기 없음");
        };
    }

    /// <summary>실제 공통 저장소의 현재 파생 노드를 다시 조회한다.</summary>
    private FloatingSpGumpNode RequireNode(uint token) => _tree.Node(token) as FloatingSpGumpNode ?? throw new InvalidOperationException("비용 표시 실제 노드 없음");
    /// <summary>현재 참조 또는 화면 위치에 원본 비용 표시를 만들고 화면 변경을 알린다.</summary>
    public uint Show(int cost, int x, int y, uint reference = 0) { uint token = _gump.Show(cost, x, y, reference); _changed(); return token; }
}
