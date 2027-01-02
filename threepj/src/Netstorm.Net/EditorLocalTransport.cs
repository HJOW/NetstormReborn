using System.Buffers.Binary;
using Netstorm.Core.Original;

// 같은 Client 표와 고정 노드를 빌리는 State1/3의 로그인 없는 로컬 전송이다.
namespace Netstorm.Net;

/// <summary>cpppj client/EditorLocalTransport.cpp의 listener/client9/음수 수락 끝과 실제 비동기 큐를 소유한다.</summary>
public sealed partial class EditorLocalTransport : IDisposable
{
    /// <summary>원문 연결 생성자의 unbuffered 초기 비트다.</summary>
    private const uint InitialFlags = 0x24;
    /// <summary>아직 연결 완료 통지를 실행하지 않은 비트다.</summary>
    private const uint Connecting = 0x20;
    /// <summary>원문 종료 요청 비트다.</summary>
    private const uint Closed = 0x40;
    /// <summary>실제 Assign 뒤 송신 집합을 사용하는 비트다.</summary>
    private const uint Buffered = 2;
    /// <summary>합성 연결/종료 통지가 쓰는 같은 수신 헤더 폭이다.</summary>
    private const int HeaderSize = 4;
    /// <summary>현재 Client의 실제 외부 효과다. 인계 시 같은 노드/큐를 유지하고 바꾼다.</summary>
    private PacketDispatchHooks _hooks;
    /// <summary>실제 현재 서버 권한 getter이며 Open에서 성공 값으로 바꾸지 않는다.</summary>
    private readonly Func<bool> _serverMode;
    /// <summary>로그인 없는 두 끝이 빌리는 같은 Player9 물리다.</summary>
    public ReadOnlyMemory<byte> Players { get; }
    /// <summary>단독 미션과 같은 원문 프레임 분배/등록 장치만 재사용한다. 그 장치의 Open/Login/큐는 쓰지 않는다.</summary>
    private readonly LocalMissionTransport _dispatcher;
    /// <summary>같은 실제 Client 연결표다. 다른 Source의 별칭도 함께 존재할 수 있다.</summary>
    public RawConnectionRegistry Registry { get; }
    /// <summary>실제 송수신이 공유하는 현재 등록/observer 표다.</summary>
    public RawPacketDispatch Dispatch => _dispatcher.Dispatch;
    /// <summary>client9와 구별되는 고정 listener 저장소다.</summary>
    public PacketConnection Listener { get; } = new();
    /// <summary>등록9의 고정 저장소이며 Open에서도 객체 주소를 바꾸지 않는다.</summary>
    public PacketConnection Client { get; } = new();
    /// <summary>실제 첫 빈 음수 칸으로 수락하는 고정 저장소다.</summary>
    public PacketConnection Pending { get; } = new();
    /// <summary>listener의 실제 생존 상태다.</summary>
    public bool ListenerAlive { get; private set; }
    /// <summary>client 끝이 아직 반납되지 않았는지다.</summary>
    public bool ClientAlive { get; private set; }
    /// <summary>수락 끝이 아직 반납되지 않았는지다.</summary>
    public bool PendingAlive { get; private set; }
    /// <summary>이번 listener 수명에서 한 번 수락했는지다.</summary>
    private bool _accepted;
    /// <summary>전체/직접 수신이 함께 쓰는 폴링 대여다.</summary>
    private bool _polling;
    /// <summary>client가 보는 반대 socket 소멸 상태다.</summary>
    private bool _clientPeerLost;
    /// <summary>수락 끝이 보는 반대 socket 소멸 상태다.</summary>
    private bool _pendingPeerLost;
    /// <summary>실제 열기에 받은 현재 포트다.</summary>
    public uint Port { get; private set; }
    /// <summary>현재 client 세대의 실제 연결 token이다.</summary>
    private uint _clientToken;
    /// <summary>현재 수락 세대의 실제 연결 token이다.</summary>
    private uint _pendingToken;
    /// <summary>현재 client 수신 원문이다. 합성 종료도 이 헤더의 protocol을 보존한다.</summary>
    private byte[] _clientReceive = [];
    /// <summary>현재 수락 끝의 수신 원문이다.</summary>
    private byte[] _pendingReceive = [];
    /// <summary>client의 미확정 집합 출력이다.</summary>
    private readonly List<byte> _clientOutput = [];
    /// <summary>수락 끝의 미확정 집합 출력이다.</summary>
    private readonly List<byte> _pendingOutput = [];
    /// <summary>수락 끝에 전달할 완성 프레임만 보관한다.</summary>
    private readonly Queue<byte[]> _toPending = new();
    /// <summary>client에 전달할 완성 프레임만 보관한다.</summary>
    private readonly Queue<byte[]> _toClient = new();
    /// <summary>최종 Source 반납 뒤 관리 객체의 재사용을 거부한다.</summary>
    private bool _disposed;
    /// <summary>같은 장치의 외부 소유권과 실제 노드/배송/호출 대여를 함께 센다.</summary>
    private readonly ConnectionDeviceLifetime _lifetime;
    /// <summary>모든 실제 대여가 끝나 장치 최종 반납을 마쳤는지다.</summary>
    public bool Released => _disposed;
    /// <summary>BeginPoll부터 EndPoll까지 실제 coordinator 호출을 유지하는 대여다.</summary>
    private ConnectionDevicePin? _pollPin;
    /// <summary>미flush 출력과 구별되는 실제 완성 프레임 수다.</summary>
    public int QueuedFrames => _toPending.Count + _toClient.Count;

    /// <summary>같은 Player9/현재 권한/필수 장치와 Client 표를 빌린다. 생성은 연결·로그인·Player 초기화를 하지 않는다.</summary>
    public EditorLocalTransport(ReadOnlyMemory<byte> players, Func<bool> server, PacketDispatchHooks hooks,
        RawConnectionRegistry? registry = null, PacketRegistrationTable? registrations = null)
    {
        ArgumentNullException.ThrowIfNull(server); ValidateHooks(hooks);
        Players = players; _serverMode = server; _hooks = hooks.Copy(); Registry = registry ?? new();
        _dispatcher = new(players, server, WrappedHooks(), Registry, registrations);
        RawConnectionRegistry.RegisterConnectPacketReceiver(Dispatch, Registry);
        _lifetime = new(this, static owner => ((EditorLocalTransport)owner).ReleaseDevice());
    }

    /// <summary>감싼 대리자가 실제 필수 장치 부재를 숨기지 않게 한다.</summary>
    private static void ValidateHooks(PacketDispatchHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Now is null || hooks.Record is null || hooks.Terminate is null || hooks.Close is null || hooks.Release is null)
            throw new ArgumentException("Editor 로컬 전송의 실제 분배 장치 누락", nameof(hooks));
    }

    /// <summary>같은 물리 this의 token만 선택한다. listener는 등록된 양끝 token이 아니다.</summary>
    private uint Token(PacketConnection node) => ReferenceEquals(node, Client) ? _clientToken
        : ReferenceEquals(node, Pending) ? _pendingToken : throw new InvalidOperationException("Editor 다른 연결의 token 조회");
    /// <summary>현재 자기 두 끝의 실제 생존만 조회한다.</summary>
    private bool Alive(PacketConnection node) => ReferenceEquals(node, Client) ? ClientAlive
        : ReferenceEquals(node, Pending) ? PendingAlive : throw new InvalidOperationException("Editor 다른 연결의 생존 조회");
    /// <summary>PacketConnection 종료 비트와 다른 실제 반대 socket 상태다.</summary>
    private bool PeerLost(PacketConnection node) => ReferenceEquals(node, Client) ? _clientPeerLost
        : ReferenceEquals(node, Pending) ? _pendingPeerLost : throw new InvalidOperationException("Editor 다른 socket 조회");
    /// <summary>대기/반납 중에도 이 Source의 고정 물리만 인식한다.</summary>
    public bool OwnsConnection(PacketConnection node) => ReferenceEquals(node, Listener) || ReferenceEquals(node, Client) || ReferenceEquals(node, Pending);

    /// <summary>외부 효과 성공 뒤 내부 socket/큐를 반납하고 Registry가 현재 별칭을 정리하게 한다.</summary>
    private uint Track(PacketConnection node) => Registry.Track(node,
        () => { _hooks.Close!(node); SocketClosed(node); },
        () => { bool client = ReferenceEquals(node, Client); _hooks.Release!(node); if (client) { ClientAlive = false; _toClient.Clear(); } else { PendingAlive = false; _toPending.Clear(); } },
        packet => { _ = SendPacket(unchecked((int)node.Sender), packet, packet, node); },
        () => Alive(node) && !PeerLost(node) ? 1 : 0,
        () => { node.Flags |= Buffered; (ReferenceEquals(node, Client) ? _clientOutput : _pendingOutput).Clear(); },
        () => FlushNode(node), () => ReceiveNode(node));

    /// <summary>각 효과에서 현재 외부 hooks를 읽고 같은 Registry로 소멸/반납한다.</summary>
    private PacketDispatchHooks WrappedHooks() => new()
    {
        Now = () => _hooks.Now!(), Record = (node, bytes, length) => _hooks.Record!(node, bytes, length),
        Terminate = node => _hooks.Terminate!(node), Close = node => EndNode(node, false), Release = node => EndNode(node, true),
    };

    /// <summary>이미 반납한 동일 끝만 중복 호출을 생략하고 살아 있는 다른 세대는 거부한다.</summary>
    private void EndNode(PacketConnection node, bool release)
    {
        uint token = Token(node); bool alive = Alive(node);
        if (!Registry.Owns(token)) { if (alive) throw new InvalidOperationException("살아 있는 Editor 끝의 현재 token 누락"); return; }
        if (!alive || !ReferenceEquals(Registry.Node(token), node)) throw new InvalidOperationException("Editor 종료의 다른 세대/주소");
        if (release) Registry.Release(token); else Registry.Destroy(token);
    }

    /// <summary>모든 연결 필드를 비운 뒤 별도 두 시각·sender·unbuffered flags·같은 실제 주소를 쓴다.</summary>
    private void Initialize(PacketConnection node, uint sender)
    {
        node.Flags = node.Sender = node.Received = node.Heartbeat = node.Depth = 0; node.Delayed = false; node.DelayQueue = null; node.DelayPump = null; Array.Clear(node.Address);
        node.Received = _hooks.Now!(); node.Heartbeat = _hooks.Now!(); node.Sender = sender; node.Flags = InitialFlags;
        node.Address[0] = 20; node.Address[2] = (byte)(Port >> 8); node.Address[3] = (byte)Port; node.Address[16] = 0x0d; node.Address[17] = 1;
    }

    /// <summary>로그인/Player 성공 쓰기 없이 listener를 먼저 만들고 현재 표의 client9만 연다.</summary>
    public void Open(uint port)
    {
        using var owner = Pin();
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (port == 0 || port > 65535 || ListenerAlive || ClientAlive || PendingAlive || _polling || Dispatch.Registrations.ConnectionCallbackActive())
            throw new InvalidOperationException("Editor 로컬 포트/새 listener·client 수명 계약 오류");
        Port = port; _accepted = _clientPeerLost = _pendingPeerLost = false; _toPending.Clear(); _toClient.Clear();
        _clientReceive = [0xff, 0xff, 0xff, 0xff]; _pendingReceive = [0xff, 0xff, 0xff, 0xff];
        ListenerAlive = true; Initialize(Listener, 0);
        if (Registry.Cleanup().Transceivers[9] != 0) throw new InvalidOperationException("Editor 실제 client9 중복 생성");
        ClientAlive = true; Initialize(Client, 9); _clientToken = Track(Client); Registry.Register(9, _clientToken);
    }

    /// <summary>socket 소멸은 상대의 실패를 기록하고 양쪽 잔여 출력/수신 큐를 반납한다.</summary>
    private void SocketClosed(PacketConnection node)
    {
        if (ReferenceEquals(node, Client)) { if (_accepted && PendingAlive) _pendingPeerLost = true; }
        else if (ReferenceEquals(node, Pending)) { if (ClientAlive) _clientPeerLost = true; }
        else throw new InvalidOperationException("Editor 다른 socket 종료");
        _clientOutput.Clear(); _pendingOutput.Clear(); _toPending.Clear(); _toClient.Clear();
    }

    /// <summary>현재 자기 token/생존과 일치하는 끝만 빌리고 다른 Source는 반환하지 않는다.</summary>
    public PacketConnection? Connection(int id)
    {
        uint token = RawTransportPolling.CurrentTransportToken(Registry, id);
        return token != 0 && ClientAlive && token == _clientToken ? Client : token != 0 && PendingAlive && token == _pendingToken ? Pending : null;
    }
    /// <summary>실제 현재 ID의 끝만 원문 Registry 종료 부모에 맡긴다.</summary>
    public void Disconnect(int id) => Registry.Disconnect(id);
    /// <summary>listener만 외부 소멸/반납하며 두 끝의 별도 종료를 대신하지 않는다.</summary>
    public void CloseListener()
    {
        using var owner = Pin();
        if (!ListenerAlive) return; Listener.Flags |= Closed; _hooks.Close!(Listener); _hooks.Release!(Listener); ListenerAlive = false;
    }
    /// <summary>자기 정상/음수 별칭만 번호 순서로 닫고 마지막에 listener를 반납한다.</summary>
    public void CloseOwnedConnections()
    {
        using var owner = Pin();
        // 정상 끝은 실제 현재 표를 매 번호마다 다시 선택한다.
        for (int id = 0; id < 22; id++) if (Connection(id) is not null) Registry.Disconnect(id);
        // 수락 끝은 다른 Source가 쓰는 음수 칸을 건드리지 않는다.
        for (int id = -1; id > -32; id--) if (Connection(id) is not null) Registry.Disconnect(id);
        CloseListener();
    }
    /// <summary>같은 노드/큐/깊이/등록표를 유지하고 인계한 실제 hooks만 교체한다.</summary>
    public void RebindHooks(PacketDispatchHooks hooks) { ValidateHooks(hooks); _hooks = hooks.Copy(); }
    /// <summary>현재 이 Source의 실제 수락 끝만 owner1~8로 재배치하며 buffered 장치를 켠다.</summary>
    public void AssignConnection(int pending, int owner)
    {
        using var sourcePin = Pin();
        if (!_serverMode() || pending >= 0 || owner < 1 || owner > 8 || !ReferenceEquals(Connection(pending), Pending))
            throw new InvalidOperationException("Editor Source의 실제 pending 재배치 계약 오류");
        Registry.Assign(pending, owner, _serverMode() ? 1u : 0, token =>
        {
            if (token != _pendingToken) throw new InvalidOperationException("Editor 재배치의 다른 buffered 노드");
            Pending.Flags |= Buffered; _pendingOutput.Clear();
        });
    }
    /// <summary>마지막 실제 참조 뒤 자기 별칭/큐를 반납한다. Native close/free 성공을 대신 만들지 않는다.</summary>
    private void ReleaseDevice()
    {
        if (_disposed) return;
        if (_polling || (ClientAlive && Client.Depth != 0) || (PendingAlive && Pending.Depth != 0)) throw new InvalidOperationException("콜백 실행 중 Editor Source 최종 반납");
        Registry.Forget(_clientToken); Registry.Forget(_pendingToken); _dispatcher.Dispose(); _disposed = true;
    }
    /// <summary>같은 실제 장치를 노드/배송/호출 범위에 빌린다.</summary>
    internal ConnectionDevicePin Pin() => _lifetime.Pin();
    /// <summary>현재 Editor 자체와 동일한 실제 묶음을 배송한다.</summary>
    internal NativeBattleSource? Borrow() => _disposed ? null : new(this, new() { Editor = this }, Pin());
    /// <summary>외부 소유권 하나만 반납한다. 노드/배송/실행 대여가 있으면 마지막 복귀까지 장치를 유지한다.</summary>
    public void Dispose() => _lifetime.Dispose();
}
