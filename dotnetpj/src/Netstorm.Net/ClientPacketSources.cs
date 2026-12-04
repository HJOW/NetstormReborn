// 실제 배송값과 대기 기간의 약한 Source 경로를 분리한다.
namespace Netstorm.Net;

/// <summary>배송 동안 실제 장치 전체와 당시 네트워크 묶음을 같은 참조 수명으로 보유한다.</summary>
public sealed class NativeBattleSource : IDisposable
{
    /// <summary>현재 배송이 유지하는 실제 장치이며 반납 뒤에는 비운다.</summary>
    private object? _device;
    /// <summary>이번 배송이 선택한 실제 묶음이다. Source 재결합으로 다시 계산하지 않는다.</summary>
    private MissionNetwork? _network;
    /// <summary>명목 token이 아닌 같은 실제 장치다. 배송 반납 뒤 사용은 거부한다.</summary>
    public object Device => _device ?? throw new ObjectDisposedException(nameof(NativeBattleSource));
    /// <summary>원래 선택한 TCP/UDP/Composite/Editor/전체 owner 묶음이다.</summary>
    public MissionNetwork Network => _network ?? throw new ObjectDisposedException(nameof(NativeBattleSource));
    /// <summary>이 배송값이 소유한 실제 Source 대여다.</summary>
    private ConnectionDevicePin? _pin;
    /// <summary>이미 선택한 실제 장치/묶음/대여만 받아 새로운 Source를 합성하지 않는다.</summary>
    internal NativeBattleSource(object device, MissionNetwork network, ConnectionDevicePin pin) { _device = device; _network = network; _pin = pin; }
    /// <summary>같은 장치의 새 노드/동기 호출 대여를 제공한다.</summary>
    internal ConnectionDevicePin Pin() => _pin?.Fork() ?? throw new ObjectDisposedException(nameof(NativeBattleSource));
    /// <summary>원래 장치가 아직 살아 있을 때만 같은 실제 제어 블록을 빌린다.</summary>
    internal static ConnectionDevicePin? PinDevice(object device) => device switch
    {
        CompositeMissionTransport current => current.Released ? null : current.Pin(),
        EditorLocalTransport current => current.Released ? null : current.Pin(),
        MetaConnectionTransport current => current.Released ? null : current.Pin(),
        _ => throw new InvalidOperationException("Source의 실제 장치 형식 미연결"),
    };
    /// <summary>현재 실제 장치의 배송값만 만들고 조회로 접속/수신을 실행하지 않는다.</summary>
    internal static NativeBattleSource? BorrowDevice(object device) => device switch
    {
        CompositeMissionTransport current => current.Borrow(), EditorLocalTransport current => current.Borrow(),
        MetaConnectionTransport current => current.Borrow(),
        _ => throw new InvalidOperationException("Source의 실제 배송 장치 미연결"),
    };
    /// <summary>같은 실제 장치의 논리 최종 반납을 조회한다. managed 객체 생존과 구별한다.</summary>
    internal static bool Available(object device) => device switch
    {
        CompositeMissionTransport current => !current.Released, EditorLocalTransport current => !current.Released,
        MetaConnectionTransport current => !current.Released,
        _ => throw new InvalidOperationException("Source의 실제 수명 장치 미연결"),
    };
    /// <summary>배송 참조를 먼저 분리하고 같은 대여 하나만 반납한다.</summary>
    public void Dispose()
    {
        ConnectionDevicePin? pin = _pin; object? device = _device; _pin = null; _device = null; _network = null;
        try { pin?.Dispose(); } finally { GC.KeepAlive(device); }
    }
}

/// <summary>next7 대기에는 원래 배송값의 실제 각 control block만 약하게 기억한다.</summary>
public sealed class WeakNativeBattleSource
{
    /// <summary>원래 실제 장치이며 현재 phase/번호로 복구하지 않는다.</summary>
    private readonly WeakReference<object> _device;
    /// <summary>원래 배송의 TCP 장치다.</summary>
    private readonly WeakReference<LocalTcpTransport>? _tcp;
    /// <summary>원래 배송의 UDP 장치다.</summary>
    private readonly WeakReference<LocalUdpTransport>? _udp;
    /// <summary>원래 배송의 전체 owner다.</summary>
    private readonly WeakReference<object>? _lifetime;
    /// <summary>원래 배송의 복합 coordinator다.</summary>
    private readonly WeakReference<CompositeMissionTransport>? _composite;
    /// <summary>원래 배송의 Editor 양끝 장치다.</summary>
    private readonly WeakReference<EditorLocalTransport>? _editor;
    /// <summary>NULL은 그대로 두고 실제 객체의 약한 정체성만 만든다.</summary>
    private static WeakReference<T>? Weak<T>(T? current) where T : class => current is null ? null : new(current);
    /// <summary>같은 원래 객체가 살아 있는 경우만 복구한다.</summary>
    private static T? Lock<T>(WeakReference<T>? weak) where T : class => weak is not null && weak.TryGetTarget(out T? current) ? current : null;
    /// <summary>배송 중 선택한 각 참조만 캡처하고 대기 동안 강한 참조나 대여를 보유하지 않는다.</summary>
    public WeakNativeBattleSource(NativeBattleSource source)
    {
        ArgumentNullException.ThrowIfNull(source); _device = new(source.Device); MissionNetwork network = source.Network;
        _tcp = Weak(network.Tcp); _udp = Weak(network.Udp); _lifetime = Weak(network.Lifetime);
        _composite = Weak(network.Composite); _editor = Weak(network.Editor);
    }
    /// <summary>원래 장치의 실제 대여와 당시 각 약한 묶음만 복구한다. 현재 SharedNetwork로 바꾸지 않는다.</summary>
    public NativeBattleSource? Lock()
    {
        if (!_device.TryGetTarget(out object? device) || NativeBattleSource.PinDevice(device) is not { } pin) return null;
        return new(device, new() { Tcp = Lock(_tcp), Udp = Lock(_udp), Lifetime = Lock(_lifetime), Composite = Lock(_composite), Editor = Lock(_editor) }, pin);
    }
}

/// <summary>Client 수명의 약한 장부이며 실제 노드의 주소로 최신 Source를 고른다.</summary>
public sealed class ClientPacketSources
{
    /// <summary>같은 실제 장치의 약한 정체성과 종료/배송 효과다.</summary>
    private sealed class Route
    {
        /// <summary>노드를 소유한 실제 장치이며 강하게 캡처하지 않는다.</summary>
        public readonly WeakReference<object> Device;
        /// <summary>App 최종 정리에서 같은 실제 장치의 listener를 닫는다.</summary>
        public readonly Action Shutdown;
        /// <summary>같은 물리 노드일 때만 실제 배송값을 만든다.</summary>
        public readonly Func<PacketConnection, NativeBattleSource?> Select;
        /// <summary>실제 선택 장치만 저장하며 구성 시 접속/반납 효과는 실행하지 않는다.</summary>
        public Route(object device, Action shutdown, Func<PacketConnection, NativeBattleSource?> select)
        { Device = new(device); Shutdown = shutdown; Select = select; }
    }
    /// <summary>공개 순서를 유지하며 끝난 약한 장부만 제거한다.</summary>
    private readonly List<Route> _routes = [];
    /// <summary>바인딩한 같은 장기 Registry이며 다른 표의 경로를 거부한다.</summary>
    private RawConnectionRegistry? _registry;
    /// <summary>실제 장치가 아직 살아 있는지 확인한다.</summary>
    private static bool Alive(Route route) => route.Device.TryGetTarget(out object? device) && NativeBattleSource.Available(device);
    /// <summary>노드가 등록될 때부터 같은 Source 대여를 유지하도록 실제 Registry에 연결한다.</summary>
    public void BindRegistry(RawConnectionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        if (_registry is not null && !ReferenceEquals(_registry, registry)) throw new InvalidOperationException("다른 Registry로 Source 장부 재바인딩");
        _registry = registry; registry.BindDevicePin(PinFor, true);
    }
    /// <summary>현재 표와 장치가 같은지 검사하고 이미 끝난 약한 경로만 제거한다.</summary>
    private void Add(object device, RawConnectionRegistry registry, Route route)
    {
        if (!NativeBattleSource.Available(device) || (_registry is not null && !ReferenceEquals(_registry, registry)))
            throw new ArgumentException("실제 Source/Registry 경로 불일치", nameof(device));
        _routes.RemoveAll(item => !Alive(item)); _routes.Add(route);
    }
    /// <summary>실제 복합 전송 생성 뒤 listener/Client 등록 전에 약한 경로를 공개한다.</summary>
    public void Publish(CompositeMissionTransport source)
    {
        ArgumentNullException.ThrowIfNull(source); var weak = new WeakReference<CompositeMissionTransport>(source);
        Add(source, source.Registry, new(source,
            () => { if (weak.TryGetTarget(out var current) && !current.Released) current.CloseRoom(); },
            node => weak.TryGetTarget(out var current) && !current.Released && current.OwnsConnection(node) ? current.Borrow() : null));
    }
    /// <summary>기존 Editor 장치 자체를 공개한다. 다른 Composite/로그인 성공 값으로 바꾸지 않는다.</summary>
    public void Publish(EditorLocalTransport source)
    {
        ArgumentNullException.ThrowIfNull(source); var weak = new WeakReference<EditorLocalTransport>(source);
        Add(source, source.Registry, new(source,
            () => { if (weak.TryGetTarget(out var current) && !current.Released) current.CloseListener(); },
            node => weak.TryGetTarget(out var current) && !current.Released && current.OwnsConnection(node) ? current.Borrow() : null));
    }
    /// <summary>실제 메타 TCP·UDP 소유자를 같은 연결 객체로 선택하도록 공개한다.</summary>
    public void Publish(MetaConnectionTransport source)
    {
        ArgumentNullException.ThrowIfNull(source); var weak = new WeakReference<MetaConnectionTransport>(source);
        Add(source, source.Registry, new(source,
            () => { if (weak.TryGetTarget(out var current) && !current.Released) current.CloseListener(); },
            node => weak.TryGetTarget(out var current) && !current.Released && current.OwnsConnection(node) ? current.Borrow() : null));
    }
    /// <summary>같은 물리 노드로 선택한 실제 장치의 대여만 등록/동기 호출 수명에 넘긴다.</summary>
    private ConnectionDevicePin? PinFor(PacketConnection connection)
    {
        using NativeBattleSource? source = Resolve(connection); return source?.Pin();
    }
    /// <summary>현재 실제 노드 주소와 일치한 최신 장치만 배송값으로 빌린다.</summary>
    public NativeBattleSource? Resolve(PacketConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        // 원문처럼 최신 실제 Source를 먼저 선택하며 sender/phase로 추정하지 않는다.
        for (int index = _routes.Count - 1; index >= 0; index--) if (_routes[index].Select(connection) is { } selected) return selected;
        return null;
    }
    /// <summary>당시 모든 실제 Source를 보유한 채 노드→각 장치 listener 순서로 정리하고 마지막에 약한 장부를 비운다.</summary>
    public void Shutdown(Action closeNodes)
    {
        ArgumentNullException.ThrowIfNull(closeNodes); Route[] routes = _routes.ToArray(); var selected = new List<NativeBattleSource>();
        try
        {
            // closeNodes가 순환을 끊기 전에 당시 실제 장치를 모두 보유한다.
            foreach (Route route in routes) if (route.Device.TryGetTarget(out object? device) && NativeBattleSource.BorrowDevice(device) is { } current) selected.Add(current);
            closeNodes();
            // 원래 경로의 효과만 순서대로 호출하며 callback이 추가한 경로와 구별한다.
            foreach (Route route in routes) route.Shutdown();
            _routes.Clear();
        }
        finally
        {
            // 정상/예외에서 실제 배송 대여 하나씩만 반납한다.
            foreach (NativeBattleSource source in selected) source.Dispose();
        }
    }
}
