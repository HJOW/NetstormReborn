using System.Globalization;
using Netstorm.Core.Original;

// 원본 비용 표시가 실제 텍스트·노드·시계를 공유하도록 복원한다.
namespace Netstorm.Client.Gump;

/// <summary>같은 기본 텍스트 노드에 비용 표시의 이동 상태를 둔다.</summary>
public sealed class FloatingSpGumpNode : TextGumpNode
{
    /// <summary>현재 프레임의 세로 이동량이다.</summary>
    public float Velocity { get; set; }
    /// <summary>시간 차이에 적용할 이동량 변화다.</summary>
    public float Acceleration { get; set; }
    /// <summary>원본 생성자가 쓰지 않는 패딩이다.</summary>
    public uint Padding { get; set; }
    /// <summary>이전 프레임에 읽은 게임 시각이다.</summary>
    public double Stamp { get; set; }
}

/// <summary>같은 실제 텍스트·트리·시계 및 지연 반납 장치다.</summary>
public sealed class FloatingSpGumpHooks
{
    /// <summary>현재 파생 노드를 조회한다.</summary>
    public Func<uint, FloatingSpGumpNode?>? Node { get; init; }
    /// <summary>현재 게임 시각이다.</summary>
    public Func<double>? Now { get; init; }
    /// <summary>요청 크기의 실제 노드를 할당한다.</summary>
    public Func<int, uint>? Allocate { get; init; }
    /// <summary>기본 텍스트를 생성한다.</summary>
    public Action<uint>? ConstructText { get; init; }
    /// <summary>현재 텍스트를 지운다.</summary>
    public Action<uint>? ClearText { get; init; }
    /// <summary>현재 텍스트 크기를 맞춘다.</summary>
    public Action<uint>? FitText { get; init; }
    /// <summary>화면 밖 표시를 지연 삭제한다.</summary>
    public Action<uint>? Kill { get; init; }
    /// <summary>실제 텍스트 해석기로 서식을 작성한다.</summary>
    public Action<uint, string>? StyledText { get; init; }
    /// <summary>현재 idle 등록을 변경한다.</summary>
    public Action<uint, bool>? Idle { get; init; }
    /// <summary>현재 노드의 가상 다시 그리기다.</summary>
    public Action<uint, bool>? Redraw { get; init; }
    /// <summary>현재 루트와 위치에 실제 노드를 부착한다.</summary>
    public Action<uint, float, float, uint, uint>? Attach { get; init; }
    /// <summary>참조가 있을 때만 대상 객체에 부착한다.</summary>
    public Action<uint, uint>? Reference { get; init; }
    /// <summary>기존 텍스트 scalar 소멸과 반납이다.</summary>
    public Func<uint, uint, uint>? DeleteText { get; init; }
}

/// <summary>비용 문자 생성과 원본 시간·위치 갱신을 처리한다.</summary>
public sealed class FloatingSpGump
{
    /// <summary>PATCH 10.78의 원본 가상 표 식별자다.</summary>
    private const uint Vtable = 0x0050688c;
    /// <summary>현재 화면 크기와 루트 등록표다.</summary>
    private readonly GumpCreateState _create;
    /// <summary>현재 실제 텍스트·수명·시계 장치다.</summary>
    private readonly FloatingSpGumpHooks _hooks;

    /// <summary>PATCH와 실제 필수 장치를 확인하고 참조는 복사하지 않는다.</summary>
    public FloatingSpGump(GumpCreateState create, FloatingSpGumpHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(create); ArgumentNullException.ThrowIfNull(hooks);
        if (create.Collection.Edition != OriginalEdition.Patch1078 || hooks.Node is null || hooks.Now is null || hooks.Allocate is null
            || hooks.ConstructText is null || hooks.ClearText is null || hooks.FitText is null || hooks.StyledText is null
            || hooks.Idle is null || hooks.Redraw is null || hooks.Kill is null || hooks.Attach is null || hooks.DeleteText is null)
            throw new ArgumentException("비용 표시의 실제 Gump/시계 연결 필요");
        _create = create; _hooks = hooks;
    }

    /// <summary>효과 뒤 다시 조회한 현재 파생 노드만 사용한다.</summary>
    private FloatingSpGumpNode Node(uint token) => token != 0 ? _hooks.Node!(token) ?? throw new InvalidOperationException("비용 표시 실제 노드 없음") : throw new InvalidOperationException("비용 표시 실제 노드 없음");

    /// <summary>기본 텍스트와 원본 서식·idle을 순서대로 설치한다.</summary>
    public uint Construct(uint token, int cost, float acceleration)
    {
        _ = Node(token); _hooks.ConstructText!(token); Node(token).Vtable = Vtable; Node(token).Stamp = 0;
        Node(token).Acceleration = acceleration; Node(token).Velocity = 0; _hooks.ClearText!(token);
        _hooks.StyledText!(token, "~3~E~y" + cost.ToString(CultureInfo.InvariantCulture) + "~[IfortGump.3]"); _hooks.FitText!(token); _hooks.Idle!(token, true);
        Node(token).Stamp = _hooks.Now!(); Node(token).Depth = 0xffffffd8; return token;
    }

    /// <summary>실제 노드를 만들고 참조 또는 화면 좌표를 원본 루트에 부착한다.</summary>
    public uint Show(int cost, int x, int y, uint reference = 0)
    {
        uint token = _hooks.Allocate!(0xb8); if (token == 0) throw new OutOfMemoryException("비용 표시 실제 노드 할당 실패"); Construct(token, cost, -2f);
        float px = x, py = y;
        if (reference != 0) { (_hooks.Reference ?? throw new InvalidOperationException("비용 표시 실제 객체 참조 미연결"))(token, reference); px = py = 0; }
        _hooks.Attach!(token, px, py, _create.Collection.Root, 0); return token;
    }

    /// <summary>현재 시각 차이와 좌표·속도를 원본 순서로 갱신하고 화면 밖은 지연 삭제한다.</summary>
    public void Idle(uint token)
    {
        double now = _hooks.Now!(), elapsed = now - Node(token).Stamp; Node(token).Stamp = now; _hooks.Redraw!(token, false);
        float y = (float)((double)Node(token).Velocity + Node(token).Y); Node(token).Y = y;
        if (y < 0.0 || Node(token).X < 0.0 || (double)_create.ScreenWidth < Node(token).X || (double)_create.ScreenHeight < y)
        {
            _hooks.Idle!(token, false); _hooks.Kill!(token); return;
        }
        _hooks.Redraw!(token, false); double change = (double)Node(token).Acceleration * elapsed;
        Node(token).Velocity = (float)(change + Node(token).Velocity);
    }

    /// <summary>기존 텍스트의 scalar 소멸자에 실제 반납 플래그를 전달한다.</summary>
    public uint DeleteScalar(uint token, uint flags) => _hooks.DeleteText!(token, flags);
}
