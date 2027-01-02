using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// 객체 안내를 기존 문자·공통 트리에 별도 소유자로 연결한다.
namespace Netstorm.Client.Host;

/// <summary>객체 안내의 실제 노드·문자열·출력 등록 수명을 소유한다.</summary>
public sealed class HostObjectHintGump : IDisposable
{
    /// <summary>같은 실제 공통 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>같은 실제 문자·스타일 장치다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>현재 화면 변경을 알리는 장치다.</summary>
    private readonly Action _changed;
    /// <summary>현재 객체 Form 참조를 연결한다.</summary>
    private readonly Action<uint, uint> _reference;
    /// <summary>안내 문자열의 실제 소유 표다.</summary>
    private readonly Dictionary<uint, string> _strings = [];
    /// <summary>Text 생성이 끝난 현재 노드다.</summary>
    private readonly HashSet<uint> _constructed = [];
    /// <summary>마지막 문자열 토큰이다.</summary>
    private uint _nextString;
    /// <summary>공통 출력 등록 토큰이다.</summary>
    private readonly uint _drawing;
    /// <summary>같은 실제 안내 본체다.</summary>
    private readonly ProductionHintGump _hint;
    /// <summary>소유자 반납 여부다.</summary>
    private bool _disposed;

    /// <summary>같은 문자·시계·객체 참조와 공통 화면 갱신을 연결한다.</summary>
    public HostObjectHintGump(HostHtmlText text, Func<double> now, Action<uint, uint> reference, Action changed)
    {
        ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(reference); ArgumentNullException.ThrowIfNull(changed);
        _text = text; _tree = text.Tree; _reference = reference; _changed = changed;
        _hint = new(_tree.Create, text.ProductionHints, new()
        {
            Node = Node, Now = now,
            Allocate = bytes => bytes == 0xb8 ? _tree.WithNodeOwner(this, () => _tree.AllocateNode(new ProductionHintNode())) : throw new ArgumentOutOfRangeException(nameof(bytes)),
            ConstructText = token => { _text.Single.Construct(token, 0, 0, 6, 0); _constructed.Add(token); },
            Kill = token => { _tree.Lifetime.Kill(token); _changed(); },
            Duplicate = value => { if (_nextString == uint.MaxValue) throw new OverflowException("객체 안내 문자열 토큰 소진"); uint token = ++_nextString; _strings.Add(token, value); return token; },
            String = token => _strings[token], Free = token => { if (!_strings.Remove(token)) throw new InvalidOperationException("객체 안내 문자열 중복 반납"); },
            Translate = value => value, Style = Style, Fit = _text.Single.Fit, Idle = _tree.Lifetime.SetIdle,
            Bounds = _tree.Collection.Bounds, Position = _tree.Collection.Position, Draw = (head, point) => _text.Style.Draw(head, point),
            Attach = (token, x, y, parent, mode) => (_tree.TreeHooks.Attach ?? throw new InvalidOperationException("객체 안내 실제 부착 미연결"))(token, x, y, parent, mode),
            DeleteText = _text.Single.DeleteScalar,
        });
        var weak = new WeakReference<HostObjectHintGump>(this);
        // 토큰의 안내 창을 가진 살아 있는 소유자를 돌려주며 없으면 null이다.
        HostObjectHintGump? Resolve(uint token) => weak.TryGetTarget(out var owner) && !owner._disposed && owner.Node(token) is not null ? owner : null;
        ProductionInventoryBindings.BindHint(_tree.FrameHooks, _tree.LifetimeHooks, token => Resolve(token)?._hint);
        var release = _tree.LifetimeHooks.Release ?? throw new InvalidOperationException("객체 안내 실제 반납 미연결");
        _tree.LifetimeHooks.Release = token => { if (weak.TryGetTarget(out var owner)) owner._constructed.Remove(token); release(token); };
        _drawing = _tree.ExternalDrawing.RegisterExternalGumps(new()
        {
            Text = token => Resolve(token)?.Node(token), Owns = token => Resolve(token) is not null,
            Draw = (token, _, _, _) => (Resolve(token) ?? throw new InvalidOperationException("객체 안내 출력 owner 반납됨"))._hint.Draw(token),
        });
    }

    /// <summary>현재 소유한 실제 파생 노드만 반환한다.</summary>
    public ProductionHintNode? Node(uint token) => ReferenceEquals(_tree.NodeOwner(token), this) ? _tree.Node(token) as ProductionHintNode : null;
    /// <summary>현재 소유한 문자열 개수를 반환한다.</summary>
    public int StringCount => _strings.Count;
    /// <summary>같은 스타일 트리에 번역된 표시 바이트를 파싱한다.</summary>
    private void Style(uint token, string value)
    {
        var node = Node(token) ?? throw new InvalidOperationException("객체 안내 현재 문자 노드 없음");
        _text.Style.Parse(ref node.Head, Encoding.Latin1.GetBytes(HostSaveFortDialog.DisplayLatin1(value)), node.TextContext);
    }
    /// <summary>이미 투영한 화면점과 같은 객체에 안내를 생성한다.</summary>
    public uint Show(uint objectId, ScreenPoint point, string translated)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var previous = _tree.OwnedNodes(this).ToHashSet();
        try
        {
            uint token = _tree.WithNodeOwner(this, () => _hint.ShowObject(objectId, point, translated, _reference));
            _changed(); return token;
        }
        catch
        {
            // 부분 생성으로 남은 자기 노드만 기존 실제 수명으로 반납한다.
            foreach (uint owned in _tree.OwnedNodes(this))
            {
                if (previous.Contains(owned)) continue;
                if (_constructed.Contains(owned)) _tree.Lifetime.Kill(owned);
                else _tree.ReleaseUnregistered(owned);
            }
            _tree.Lifetime.Cleanup();
            throw;
        }
    }
    /// <summary>자기 노드와 문자열을 먼저 정리하고 출력 등록을 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        // 등록된 자기 노드는 공통 지연 삭제로 처리한다.
        foreach (uint token in _tree.OwnedNodes(this))
        {
            if (!_constructed.Contains(token)) _tree.ReleaseUnregistered(token);
            else if (Node(token) is { } node && (node.Flags & 0x10000) == 0) _tree.Lifetime.Kill(token);
        }
        _tree.Lifetime.Cleanup();
        // 등록 전 부분 생성 노드도 소유자 범위에서만 반납한다.
        foreach (uint token in _tree.OwnedNodes(this)) _tree.ReleaseUnregistered(token);
        _tree.ExternalDrawing.UnregisterExternalGumps(_drawing); _disposed = true;
    }
}
