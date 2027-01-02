using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

// 멀티플레이 연결과 패킷의 네임스페이스다. 이 파일에는 LocalTcpTransport, Node 형식이 있다.
namespace Netstorm.Net;

// 로컬 LAN의 TCP 리스너·수락 노드·클라이언트 22칸을 같은 실제 연결 표 없이 .NET 소켓으로 둔다.
// 근거: cpppj/src/client/LocalTcpTransport.h·LocalTcpTransport.cpp. (2026-11-10 멀티플레이 사전 구현에서 추가했다)
/// <summary>로컬 LAN TCP 전송이다. 실제 분배·등록 연결은 세션 쪽에서 맡는다.
/// 첫 IPv4가 LAN 범위 밖인 이름과 외부 IP 접속을 거부한다.</summary>
public sealed class LocalTcpTransport : IDisposable
{
    /// <summary>유선 헤더 바이트 수(version·type·길이 WORD)다.</summary>
    public const int HeaderSize = 4;

    /// <summary>유선 한 프레임의 바이트 상한이다.</summary>
    public const int WireLimit = 65535;

    /// <summary>실제 송신 트랜시버 칸 수다(0~21).</summary>
    public const int TransceiverSlots = 22;

    /// <summary>수락 대기 pending 칸 수다(-1~-31).</summary>
    public const int PendingSlots = 31;

    /// <summary>폐기 패킷 종류 2종이다.</summary>
    public const byte RetiredType1 = 0x7f;

    /// <summary>폐기 패킷 종류 2종이다.</summary>
    public const byte RetiredType2 = 0x80;

    /// <summary>집합 프레임 종류다.</summary>
    public const byte AggregateType = 4;

    /// <summary>연결 알림 종류다.</summary>
    public const byte NotifyConnectType = 1;

    /// <summary>종료 알림 종류다.</summary>
    public const byte NotifyTerminateType = 2;

    /// <summary>미전송 backlog 바이트 상한이다.</summary>
    public const int WriteBacklog = 100000;

    /// <summary>리스너 대기열 길이(would-block 때 무한 적재하지 않는다)다.</summary>
    public const int ListenBacklog = 31;

    /// <summary>20바이트 주소 +16의 TCP 프로토콜 비트다.</summary>
    public const byte TcpProtocolBit = 0x10;

    /// <summary>수락 노드의 pending 번호·소유자·버퍼·소켓·송수신 바이트를 하나로 묶는 구현 객체다.</summary>
    private sealed class Node
    {
        /// <summary>소켓 수명 동안 유지하는 같은 실제 패킷 연결 필드다.</summary>
        public PacketConnection Connection { get; } = new() { Flags = 0x24 };
        /// <summary>같은 실제 Registry가 발급한 노드 token이다.</summary>
        public uint RegistryToken;
        /// <summary>현재 sender 번호이며 수락 직후에는 음수 pending이다.</summary>
        public int Id { get => unchecked((int)Connection.Sender); set => Connection.Sender = unchecked((uint)value); }

        /// <summary>수락·접속이 든 OS 소켓이다. 없으면 null이다.</summary>
        public Socket? Socket;

        /// <summary>20바이트 상대 주소다.</summary>
        public byte[] Address { get => Connection.Address; set => value.CopyTo(Connection.Address, 0); }

        /// <summary>수신 미완성 바이트다.</summary>
        public readonly List<byte> Input = [];

        /// <summary>미전송 유선 바이트다.</summary>
        public readonly List<byte> Wire = [];

        /// <summary>버퍼 모드의 미확정 집합 payload다.</summary>
        public readonly List<byte> Aggregate = [];

        /// <summary>유선에서 이미 보낸 앞부분 길이다. would-block 때만 0이 아니다.</summary>
        public int Sent;

        /// <summary>수신한 첫 바이트 version이다.</summary>
        public byte Version = 0xff;

        /// <summary>수신 장벽이 이 노드의 완성 선두 프레임에 처음 걸린 때 정한 기한(Stopwatch 틱)이다. 0이면 기한이 없다. Poll마다 연장하지 않는다(2026-12-24 DN 2.443 DN-CP1563-1).</summary>
        public long ReceiveBarrierEnd;

        /// <summary>마지막 OS 실패 코드다.</summary>
        public int Error;

        /// <summary>접속 진행 중인지다.</summary>
        public bool Connecting;

        /// <summary>접속이 끝났는지다.</summary>
        public bool Connected;

        /// <summary>연결 알림을 보냈는지다.</summary>
        public bool Notified;

        /// <summary>버퍼 모드인지다. 배치 뒤에만 참이다.</summary>
        public bool Buffered { get => (Connection.Flags & 2) != 0; set { if (value) Connection.Flags |= 2; else Connection.Flags &= ~2u; } }

        /// <summary>닫힘 표시가 됐는지다.</summary>
        public bool Closed { get => (Connection.Flags & 0x40) != 0; set { if (value) Connection.Flags |= 0x40; else Connection.Flags &= ~0x40u; } }

        /// <summary>물리 제거가 끝났는지다.</summary>
        public bool Retired;

        /// <summary>노드를 만들 때 고정한 MOD 입장 정책이다. 없으면 바로 원문 처리다(2026-12-25 DN 2.457 MOD-5b2).</summary>
        public ModLanAdmissionPolicy? Policy;

        /// <summary>진행 중인 MOD 입장 합의다. 자기 선언이 준비되기 전에는 null이다.</summary>
        public ModLanAdmission? Admission;

        /// <summary>수락한 연결인지다. 번호가 재배치돼도 바뀌지 않는다.</summary>
        public bool Incoming;

        /// <summary>입장 합의가 끝났는지와 거부를 이미 알렸는지다.</summary>
        public bool AdmissionDone = true, AdmissionRejected;

        /// <summary>입장 대기를 시작한 시각(ms)이다. OS 접속 대기도 포함한다.</summary>
        public long AdmissionStarted;

        /// <summary>접속 뒤 처음 보낼 패킷의 보관 토큰이다. 합의 전에 닫히면 이 토큰만 버린다.</summary>
        public uint InitialPacket;
    }

    /// <summary>동기 콜백이 끝날 때까지 같은 TCP 장치를 보유한다.</summary>
    private readonly ConnectionDeviceLifetime _lifetime;
    /// <summary>현재 Poll의 실제 장치 대여다.</summary>
    private ConnectionDevicePin? _pollPin;
    /// <summary>같은 전체 메타 소유자의 현재 대여 생성기다.</summary>
    private Func<IDisposable>? _sourcePin;
    /// <summary>현재 Poll이 보유하는 전체 메타 소유자 대여다.</summary>
    private IDisposable? _pollSourcePin;
    /// <summary>현재 실제 Client의 벽 시각을 읽는 장치다.</summary>
    private readonly Func<uint> _now;

    /// <summary>현재 벽 시각 getter를 빌리며 생성 자체는 소켓을 열지 않는다.</summary>
    public LocalTcpTransport(Func<uint>? now = null)
    {
        _now = now ?? (() => unchecked((uint)(Environment.TickCount64 / 1000)));
        _lifetime = new(this, static owner => ((LocalTcpTransport)owner).ReleaseDevice());
    }

    /// <summary>설치한 경우 현재 Client의 같은 실제 연결표다.</summary>
    private RawConnectionRegistry? _nativeRegistry;

    /// <summary>
    /// 완성 프레임을 관찰기·분배 전에 원래 입력 버퍼에 유한 보관할지 고르는 장치다. null이면 비활성(기본)이다.
    /// 참을 돌려주면 그 노드의 선두 프레임을 기한까지 그대로 두고 다른 연결은 계속 진행한다. 성공·응답을 합성하지 않는다.
    /// </summary>
    /// <remarks>근거: cpppj LocalTcpTransport::SetReceiveBarrier(CP1563). 2026-12-24 DN 2.443 DN-CP1563-1에서 추가했다.</remarks>
    private Func<PacketConnection, ReadOnlyMemory<byte>, bool>? _receiveBarrier;

    /// <summary>같은 선두 프레임을 기다리는 단조 시계 최대 기한(Stopwatch 틱)이다.</summary>
    private long _receiveBarrierLimit;

    /// <summary>
    /// 수신 장벽을 설치한다. 사용: 메타에서 먼저 도착한 배정 상대 27h를 State7 설치까지 기다릴 때 장기 Client가 한 번 부른다.
    /// </summary>
    /// <param name="barrier">연결과 완성 프레임을 받아 보관할지 판정한다.</param>
    /// <param name="limitMilliseconds">최대 대기(1..5000ms)다.</param>
    /// <remarks>근거: cpppj LocalTcpTransport::SetReceiveBarrier(CP1563). 2026-12-24 DN 2.443 DN-CP1563-1에서 추가했다.</remarks>
    public void SetReceiveBarrier(Func<PacketConnection, ReadOnlyMemory<byte>, bool> barrier, int limitMilliseconds = 5000)
    {
        ArgumentNullException.ThrowIfNull(barrier);
        if (limitMilliseconds is <= 0 or > 5000) throw new ArgumentOutOfRangeException(nameof(limitMilliseconds), "TCP 수신 장벽은 1..5000ms 범위여야 합니다");
        _receiveBarrier = barrier;
        _receiveBarrierLimit = limitMilliseconds * System.Diagnostics.Stopwatch.Frequency / 1000;
    }

    /// <summary>
    /// 사용자 직접 서버 접속에서만 켜는 원격 허용 여부다. 켜면 이 전송의 숫자 목적지와 수락 상대에 공인 유니캐스트 IPv4도 허용한다(이름 조회 결과는 계속 LAN만).
    /// 해당 전송과 전투 인계 수명 동안 유지되며 기본 LAN 전송에는 켜지 않는다.
    /// </summary>
    /// <remarks>근거: cpppj LocalTcpTransport remotePeers_(CP1561). 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    private bool _remotePeers;

    /// <summary>
    /// 명시한 멀티플레이어 서버 접속을 고른 상위만 호출한다. 이후 이 전송의 숫자 주소 접속과 수락에 공인 유니캐스트 IPv4·원격 P2P를 허용한다. DNS 조회나 새 소켓은 열지 않는다.
    /// </summary>
    /// <remarks>근거: cpppj LocalTcpTransport::AllowRemotePeers(CP1561). 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    public void AllowRemotePeers() => _remotePeers = true;

    /// <summary>현재 전송 정책에서 상대 주소를 허용하는지 판정한다(LAN 또는 직접 접속의 유니캐스트).</summary>
    private bool PeerAllowed(IPAddress address) =>
        LocalNetworkPolicy.IsLanAddress(address) || (_remotePeers && LocalNetworkPolicy.IsUnicastAddress(address));

    /// <summary>소켓 생성 전에 실제 Client 연결표를 한 번 연결한다.</summary>
    public void BindNativeRegistry(RawConnectionRegistry registry)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); ArgumentNullException.ThrowIfNull(registry);
        if (_nativeRegistry is not null || _ownedNodes.Count != 0 || _polling)
            throw new InvalidOperationException("TCP 실제 Registry는 새 소켓 전에 한 번만 연결한다");
        _nativeRegistry = registry;
    }

    /// <summary>같은 소켓 노드를 실제 표에 등록하고 성공한 현재 칸을 공개한다.</summary>
    private int PublishNode(Node node, int id)
    {
        _ownedNodes.Add(node);
        try
        {
            if (_nativeRegistry is { } registry)
            {
                node.RegistryToken = registry.Track(node.Connection,
                    () => CloseNativeConnection(node.Connection), () => ReleaseNativeConnection(node.Connection),
                    send: packet => SendSelectedMutable(node, packet),
                    readiness: () => StatusNode(node), buffered: () => SetBufferedNode(node), flush: () => FlushNode(node),
                    receive: () => ReceiveSelected(node));
                if (id < 0) id = registry.Accept(node.RegistryToken); else registry.PublishConnect(id, node.RegistryToken);
            }
            _nodes[id] = node;
            return id;
        }
        catch
        {
            if (_nativeRegistry is { } registry && node.RegistryToken != 0 && registry.Owns(node.RegistryToken)) registry.Forget(node.RegistryToken);
            _ownedNodes.Remove(node); node.Socket?.Dispose(); node.Socket = null;
            throw;
        }
    }

    /// <summary>현재 칸과 무관하게 소켓 소유자가 보관하는 실제 노드다.</summary>
    private readonly HashSet<Node> _ownedNodes = [];

    /// <summary>TCP 콜백 전체에서 같은 실제 상위 Source를 빌리도록 한 번 연결한다.</summary>
    internal void BindSourcePin(Func<IDisposable> pin)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); ArgumentNullException.ThrowIfNull(pin);
        if (_sourcePin is not null || _polling) throw new InvalidOperationException("TCP의 실제 Source 수명 중복 연결");
        _sourcePin = pin;
    }

    /// <summary>번호로 실제 노드를 찾는 현재 연결 목록이다.</summary>
    private readonly Dictionary<int, Node> _nodes = new();

    /// <summary>공유 표가 있으면 현재 슬롯의 토큰으로 같은 TCP 소유 노드만 찾는다.</summary>
    private Node? CurrentNode(int id)
    {
        if (_nativeRegistry is not { } registry)
            return _nodes.TryGetValue(id, out Node? standalone) && !standalone.Retired ? standalone : null;
        if (id <= -32 || id >= TransceiverSlots) return null;
        uint token = RawTransportPolling.CurrentTransportToken(registry, id);
        if (token == 0) return null;
        // 현재 표에 선택된 토큰과 같은 TCP 물리 노드만 반환한다.
        foreach (Node node in _ownedNodes)
            if (!node.Retired && node.RegistryToken == token) return node;
        return null;
    }

    /// <summary>현재 연결의 실제 준비값이 비영이면 새 주소 해석 전에 재사용한다.</summary>
    private bool ReuseConnection(int id)
    {
        if (_nativeRegistry is not { } registry)
            return CurrentNode(id) is { Socket: not null };
        uint token = RawTransportPolling.CurrentTransportToken(registry, id);
        return token != 0 && registry.SocketReadiness(token) != 0;
    }

    /// <summary>다음 수락 pending 번호다. -1부터 -31까지 돈다.</summary>
    private int _nextPending = -1;

    /// <summary>실제 TCP 리스너 소켓이다. 없으면 null이다.</summary>
    private Socket? _listener;

    /// <summary>리스너가 묶은 실제 포트다.</summary>
    private uint _port;

    /// <summary>수신 프레임을 같은 등록표에 분배하는 경계다. 세션 연결 때 둔다.</summary>
    private LocalMissionTransport.FrameDispatch? _dispatch;

    /// <summary>같은 실제 소켓 노드의 패킷을 받는 현재 공통 분배기다.</summary>
    private RawPacketDispatch? _packetReceiver;
    /// <summary>현재 송신 관찰기가 사용하는 실제 패킷 등록표다.</summary>
    private RawPacketDispatch? _packetObservers;
    /// <summary>TCP 수신에서 실제 FIFO를 준비할 현재 Client 지연 분포다.</summary>
    private PacketDelayGlobals? _packetDelay;

    /// <summary>마지막 OS 접속·수신·송신 실패 코드다.</summary>
    private int _lastError;

    /// <summary>Poll 진행 중인지다. 재진입을 거부한다.</summary>
    private bool _polling;

    /// <summary>이미 닫혔는지다.</summary>
    private bool _disposed;

    /// <summary>리틀 엔디언 값을 지정 폭으로 읽는다.</summary>
    /// <param name="bytes">읽을 바이트다.</param>
    /// <param name="at">읽을 위치다.</param>
    /// <param name="width">읽을 바이트 수다.</param>
    private static uint Read(ReadOnlySpan<byte> bytes, int at, int width = 4)
    {
        if (at < 0 || width < 0 || at > bytes.Length || width > bytes.Length - at)
            throw new ArgumentOutOfRangeException(nameof(at), "TCP 유선 필드 읽기 범위 오류");
        uint value = 0;
        // 낮은 바이트부터 모은다.
        for (int index = 0; index < width; ++index)
            value |= (uint)bytes[at + index] << (8 * index);
        return value;
    }

    /// <summary>리틀 엔디언 값을 지정 폭으로 쓴다.</summary>
    /// <param name="bytes">쓸 바이트다.</param>
    /// <param name="at">쓸 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    /// <param name="width">쓰는 바이트 수다.</param>
    private static void Put(Span<byte> bytes, int at, uint value, int width = 4)
    {
        if (at < 0 || width < 0 || at > bytes.Length || width > bytes.Length - at)
            throw new ArgumentOutOfRangeException(nameof(at), "TCP 유선 필드 쓰기 범위 오류");
        // 낮은 바이트부터 둔다.
        for (int index = 0; index < width; ++index)
            bytes[at + index] = unchecked((byte)(value >> (8 * index)));
    }

    /// <summary>폐기 종류인지 확인한다.</summary>
    /// <param name="type">패킷 종류 바이트다.</param>
    private static bool Retired(byte type) => type == RetiredType1 || type == RetiredType2;

    /// <summary>IPv4 숫자 주소를 4바이트로 푼다. 형식이 아니면 거부한다.</summary>
    /// <param name="text">점 표기 주소다.</param>
    private static byte[] ParseAddress(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] parts = text.Split('.');
        if (parts.Length != 4)
            throw new ArgumentException("LAN TCP IPv4 숫자 주소가 필요합니다", nameof(text));
        var result = new byte[4];
        // 각 칸의 0~255 숫자 필드만 허용한다.
        for (int index = 0; index < 4; ++index)
        {
            if (parts[index].Length == 0 || parts[index].Any(ch => ch is < '0' or > '9') || !byte.TryParse(parts[index], out byte value))
                throw new ArgumentException("LAN TCP IPv4 필드 범위 오류", nameof(text));
            result[index] = value;
        }
        return result;
    }

    /// <summary>소켓 끝점의 IP·포트를 원문 20바이트 주소로 기록한다.</summary>
    /// <param name="address">기록할 IP다.</param>
    /// <param name="port">기록할 포트다.</param>
    private static byte[] AddressBytes(IPAddress address, int port)
    {
        var result = new byte[20];
        Put(result, 0, 2u, 2);
        result[2] = unchecked((byte)(port >> 8));
        result[3] = unchecked((byte)port);
        byte[] raw = address.MapToIPv4().GetAddressBytes();
        Array.Copy(raw, 0, result, 4, 4);
        result[16] = TcpProtocolBit;
        return result;
    }

    /// <summary>수신 프레임을 같은 등록표에 분배하는 경계를 둔다. 세션 연결 때 부른다.</summary>
    /// <param name="dispatch">수신 프레임을 분배하는 경계다.</param>
    public void RegisterDispatch(LocalMissionTransport.FrameDispatch dispatch)
    {
        _dispatch = dispatch ?? throw new ArgumentNullException(nameof(dispatch));
    }

    /// <summary>실제 TCP 수신에 같은 Client의 지연 분포와 시계·난수를 연결한다.</summary>
    public void BindPacketDelay(PacketDelayGlobals globals)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _packetDelay = globals ?? throw new ArgumentNullException(nameof(globals));
    }

    /// <summary>가변 송신이 원문 방향1 관찰기를 선택할 현재 공유 표를 연결한다.</summary>
    public void RegisterPacketObservers(RawPacketDispatch dispatch)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _packetObservers = dispatch ?? throw new ArgumentNullException(nameof(dispatch));
    }

    /// <summary>현재 TCP 노드의 동일 연결로 수신할 실제 공통 분배기를 연결한다.</summary>
    /// <remarks>호출자는 이 분배기의 close·release가 같은 TCP 소유자의 노드를 다루도록 연결해야 한다.</remarks>
    public void RegisterPacketReceiver(RawPacketDispatch dispatch)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _packetReceiver = dispatch ?? throw new ArgumentNullException(nameof(dispatch));
    }

    /// <summary>현재 공유 등록표에 같은 TCP 노드의 종료·닫기·반납 장치를 묶는다.</summary>
    public void BindPacketReceiver(RawPacketDispatch dispatch)
    {
        ArgumentNullException.ThrowIfNull(dispatch);
        if (_nativeRegistry is { } registry) RawConnectionRegistry.RegisterConnectPacketReceiver(dispatch, registry);
        RegisterPacketObservers(dispatch);
        RegisterPacketReceiver(dispatch.WithConnectionHooks(
            connection => Fail(RequireConnection(connection), 0),
            connection => CompletePacketConnection(connection, false),
            connection => CompletePacketConnection(connection, true)));
    }

    /// <summary>현재 실제 수신/송신이 공유하는 등록표다. 아직 분배기를 연결하지 않았으면 null이다.</summary>
    public PacketRegistrationTable? PacketRegistrations => _packetObservers?.Registrations;

    /// <summary>인계할 같은 실제 Native Registry이며 미결합이면 null이다.</summary>
    public RawConnectionRegistry? NativeRegistry => _nativeRegistry;

    /// <summary>분배 중 이미 반납한 노드를 구별하고 같은 실제 Registry 노드만 닫거나 반납한다.</summary>
    private void CompletePacketConnection(PacketConnection connection, bool release)
    {
        Node? node = null;
        // 현재 소유 중인 물리 주소는 반납 직후에도 외곽 수거 전까지 찾는다.
        foreach (Node candidate in _ownedNodes)
            if (ReferenceEquals(candidate.Connection, connection)) { node = candidate; break; }
        if (node is null) throw new InvalidOperationException("TCP 분배의 실제 연결 노드 없음");
        if (node.Retired)
        {
            if (_nativeRegistry is { } retiredRegistry && retiredRegistry.Owns(node.RegistryToken))
                throw new InvalidOperationException("반납된 TCP 노드가 Registry에 남음");
            return;
        }
        if (_nativeRegistry is { } registry)
        {
            if (!registry.Owns(node.RegistryToken) || !ReferenceEquals(registry.Node(node.RegistryToken), connection))
                throw new InvalidOperationException("TCP 분배의 Registry 연결 불일치");
            if (release) registry.Release(node.RegistryToken); else registry.Destroy(node.RegistryToken);
        }
        else if (release) ReleaseNativeConnection(connection);
        else CloseNativeConnection(connection);
    }

    /// <summary>같은 실제 노드와 가변 프레임을 공통 분배기로 넘기며 기존 단독 콜백도 지원한다.</summary>
    private bool DispatchFrame(Node node, byte[] frame) => _packetReceiver is { } receiver
        ? receiver.DispatchFrame(node.Connection, frame) : _dispatch?.Invoke(frame) == true;

    /// <summary>실제 수신 프레임을 검증하고 단일 패킷 관찰기 뒤 같은 분배기로 전달한다.</summary>
    private bool DispatchReceivedFrame(Node node, byte[] frame)
    {
        if (_packetReceiver is not { } receiver) return DispatchFrame(node, frame);
        if (!receiver.Validate(frame)) return false;
        PacketRegistration registration = receiver.Registration(frame[1]).Snapshot();
        using IDisposable? pin = registration.Pin();
        if (frame[1] != AggregateType) registration.NotifyObserver(frame, 0);
        if (node.Retired || node.Closed) { CloseReady(node); return false; }
        return receiver.DispatchFrame(node.Connection, frame);
    }

    /// <summary>TCP 리스너만 연다. 바인드 주소는 와일드카드 또는 LAN IPv4 숫자 주소다.</summary>
    /// <param name="port">묶을 포트다. 0이면 OS가 고른다.</param>
    /// <param name="bindAddress">바인드 주소다. 기본 와일드카드다.</param>
    public void Listen(uint port, string bindAddress = "0.0.0.0")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_listener is not null)
            return;
        if (port > 65535u)
            throw new ArgumentOutOfRangeException(nameof(port), "LAN TCP 포트 범위 오류");
        ArgumentNullException.ThrowIfNull(bindAddress);
        IPAddress bind;
        if (bindAddress == "0.0.0.0")
        {
            bind = IPAddress.Any;
        }
        else
        {
            byte[] raw = ParseAddress(bindAddress);
            LocalNetworkPolicy.RequireLanAddress(new IPAddress(raw));
            bind = new IPAddress(raw);
        }
        var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            listener.Bind(new IPEndPoint(bind, (int)port));
            listener.Listen(ListenBacklog);
            listener.Blocking = false;
        }
        catch (SocketException exception)
        {
            _lastError = exception.ErrorCode;
            listener.Dispose();
            throw new InvalidOperationException("LAN listen 실패 (소켓 " + _lastError + ")", exception);
        }
        _listener = listener;
        _port = (uint)((IPEndPoint)listener.LocalEndPoint!).Port;
    }

    /// <summary>수락·기존 연결은 보존하고 리스너 소켓만 중단한다.</summary>
    public void StopListening()
    {
        Socket? listener = _listener;
        if (listener is null)
            return;
        try
        {
            listener.Close();
        }
        catch (SocketException exception)
        {
            _lastError = exception.ErrorCode;
            throw new InvalidOperationException("listener close 실패 (소켓 " + _lastError + ")", exception);
        }
        finally
        {
            _listener = null;
            _port = 0;
        }
    }

    /// <summary>기존 소켓 준비값이 1이어서 비어 있으면 1을 반환한다. 새 접속은 실패하면 거짓을 돌려주고 빈 범위는 null을 둔다.</summary>
    /// <param name="address">접속할 LAN IPv4 숫자 주소 또는 호스트 이름이다.</param>
    /// <param name="port">접속할 포트다.</param>
    /// <param name="id">맡길 트랜시버 번호다. 기본 9다.</param>
    /// <param name="initialPacket">접속 뒤 처음에 보낼 패킷이다. 없으면 빈 범위다.</param>
    public bool Connect(string address, uint port, int id = 9, ReadOnlySpan<byte> initialPacket = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        if (id < 0 || id >= TransceiverSlots)
            throw new ArgumentOutOfRangeException(nameof(id), "LAN TCP 접속 ID는 실제 22칸 범위다");
        if (ReuseConnection(id)) return true;
        return ConnectNew(address, port, id, initialPacket);
    }

    /// <summary>원문 AF_INET/TCP20BYTE 주소를 현재 노드 재사용 관문 뒤에만 읽고 실제 LAN 소켓에 접속한다.</summary>
    /// <param name="address">앞16BYTE sockaddr와 뒤4BYTE 프로토콜 표식이다. 기존 준비 노드가 있으면 주소를 읽지 않는다.</param>
    /// <param name="port">명시 포트다. 0이면 주소의 network endian 포트를 사용한다.</param>
    /// <param name="id">현재 실제 전송 번호이며 기본은 서버9다.</param>
    /// <param name="initialPacket">기존 접속 장치가 보관할 실제 초기 패킷이다.</param>
    public bool Connect(ReadOnlyMemory<byte> address, uint port, int id = 9, ReadOnlySpan<byte> initialPacket = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        if (id < 0 || id >= TransceiverSlots) throw new ArgumentOutOfRangeException(nameof(id), "LAN TCP 접속 ID 범위 오류");
        if (ReuseConnection(id)) return true;
        if (address.Length != 20 || Read(address.Span, 0, 2) != 2
            || (Read(address.Span, 16) & TcpProtocolBit) == 0 || (Read(address.Span, 16) & 0x628u) != 0)
            throw new ArgumentException("LAN TCP의 AF_INET/TCP20BYTE 주소 필요", nameof(address));
        if (port == 0) port = ((uint)address.Span[2] << 8) | address.Span[3];
        string target = new IPAddress(address.Span.Slice(4, 4)).ToString();
        return ConnectNew(target, port, id, initialPacket);
    }

    /// <summary>재사용 관문을 통과하지 않은 경우에만 새 TCP 연결을 생성한다.</summary>
    private bool ConnectNew(string address, uint port, int id, ReadOnlySpan<byte> initialPacket)
    {
        if (port == 0 || port > 65535u)
            throw new ArgumentOutOfRangeException(nameof(port), "LAN TCP 포트 범위 오류");
        ArgumentNullException.ThrowIfNull(address);
        IPAddress target = ResolveLan(address, _remotePeers);
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            socket.Blocking = false;
            socket.Connect(target, (int)port);
        }
        catch (SocketException exception) when (exception.SocketErrorCode is SocketError.WouldBlock or SocketError.InProgress or SocketError.AlreadyInProgress)
        {
            // 비동기 접속 진행 중이다. Poll에서 완성한다.
        }
        catch (SocketException exception)
        {
            _lastError = exception.ErrorCode;
            socket.Dispose();
            return false;
        }
        var node = new Node
        {
            Id = id,
            Socket = socket,
            Address = AddressBytes(target, (int)port),
            Connecting = true,
            Buffered = true,
        };
        try { node.Connection.Received = _now(); node.Connection.Heartbeat = _now(); }
        catch { socket.Dispose(); throw; }
        AttachAdmission(node, incoming: false);
        _ = PublishNode(node, id);
        if (_nativeRegistry is { } registry)
        {
            if (!initialPacket.IsEmpty || registry.Cleanup().Buffers[id] != 0)
            {
                RawPacketDispatch dispatch = _packetObservers ?? throw new InvalidOperationException("TCP 접속 초기 패킷의 실제 분배기 미연결");
                registry.StoreConnectPacket(id, initialPacket.IsEmpty ? (Memory<byte>?)null : initialPacket.ToArray().AsMemory(), dispatch);
                if (node.Policy is not null) node.InitialPacket = registry.Cleanup().Buffers[id];
            }
        }
        else if (!initialPacket.IsEmpty)
        {
            byte[] copy = initialPacket.ToArray();
            node.Wire.AddRange(copy);
        }
        return true;
    }

    /// <summary>원문 TCP 접두와 쉼표·콜론 뒤 정보를 제거한 실제 서버 이름으로 접속한다.</summary>
    /// <param name="address">현재 원본 BYTE 주소 표현이다.</param>
    /// <param name="port">현재 선택한 실제 포트다.</param>
    /// <param name="id">현재 선택한 전송 번호다.</param>
    public bool ConnectPeerText(string address, uint port, int id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        if (id < 0 || id >= TransceiverSlots) throw new ArgumentOutOfRangeException(nameof(id), "LAN TCP 접속 ID 범위 오류");
        if (ReuseConnection(id)) return true;
        ArgumentNullException.ThrowIfNull(address);
        int end = address.IndexOf('\0'); if (end >= 0) address = address[..end];
        if (address.StartsWith("tcp,", StringComparison.Ordinal)) address = address[4..];
        end = address.IndexOf(','); if (end >= 0) address = address[..end];
        end = address.IndexOf(':'); if (end >= 0) address = address[..end];
        return ConnectNew(address, port, id, default);
    }

    /// <summary>호스트 이름을 첫 IPv4로 풀고 LAN 범위만 허용한다. 숫자 주소는 점 파서로만 읽는다.</summary>
    /// <param name="address">풀 주소 문자열이다.</param>
    /// <param name="remotePeers">직접 서버 접속 전송이면 숫자 주소에 한해 공인 유니캐스트 IPv4도 허용한다(2026-12-24 DN 2.439 DN-MPIP-1).</param>
    private static IPAddress ResolveLan(string address, bool remotePeers = false)
    {
        if (address.Length == 0 || address.Length > 79 || address.Contains('\0'))
            throw new ArgumentException("LAN TCP 호스트 이름 범위 오류", nameof(address));
        bool numeric = true;
        // 축약·8진 해석을 막으려 숫자 주소는 DNS 조회로 풀지 않는다.
        foreach (char value in address)
        {
            if ((value < '0' || value > '9') && value != '.')
                numeric = false;
        }
        if (numeric)
        {
            byte[] raw = ParseAddress(address);
            var literal = new IPAddress(raw);
            if (!(remotePeers && LocalNetworkPolicy.IsUnicastAddress(literal))) LocalNetworkPolicy.RequireLanAddress(literal);
            return literal;
        }
        IPAddress[] resolved;
        try
        {
            resolved = Dns.GetHostAddresses(address);
        }
        catch (SocketException exception)
        {
            throw new ArgumentException("LAN TCP 호스트 조회 실패: " + address, nameof(address), exception);
        }
        // 첫 IPv4만 쓰며 LAN 범위를 적용한다.
        foreach (IPAddress candidate in resolved)
        {
            if (candidate.AddressFamily != AddressFamily.InterNetwork)
                continue;
            LocalNetworkPolicy.RequireLanAddress(candidate);
            return candidate;
        }
        throw new ArgumentException("LAN TCP IPv4 호스트가 아니다: " + address, nameof(address));
    }

    /// <summary>같은 수락 노드를 서버 1~8 또는 클라이언트 9번으로 옮기고 버퍼 모드로 바꾼다.</summary>
    /// <param name="pending">옮길 pending 번호다. 음수만 받는다.</param>
    /// <param name="owner">옮겨갈 소유자다.</param>
    /// <param name="server">서버 역할이면 참이고 클라이언트 역할이면 거짓이다.</param>
    public void AssignConnection(int pending, int owner, bool server = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Node? node = pending < 0 ? CurrentNode(pending) : null;
        if (node is null)
            throw new InvalidOperationException("LAN TCP 재배치의 현재 수락 노드 누락");
        if (_nativeRegistry is { } registry)
        {
            registry.Assign(pending, owner, server ? 1u : 0u, token =>
            {
                if (token != node.RegistryToken || !ReferenceEquals(CurrentNode(owner), node))
                    throw new InvalidOperationException("LAN TCP 재배치의 실제 노드 불일치");
                registry.SetBufferedNative(token);
            });
            return;
        }
        _nodes.Remove(pending);
        node.Id = owner;
        node.Buffered = true;
        node.Aggregate.Clear();
        _nodes[owner] = node;
    }

    /// <summary>고른 닫힘 연결만 closed로 표시한다. 수신 깊이가 0이면 OS·목록도 바로 반납한다.</summary>
    /// <param name="id">닫을 번호다.</param>
    public void Close(int id)
    {
        if (CurrentNode(id) is { } node)
        {
            node.Closed = true;
            CloseReady(node);
        }
    }

    /// <summary>닫힌 리스너와 모든 닫힘 노드를 닫는다. 다른 끝·등록 공유는 건드리지 않는다.</summary>
    public void CloseAll()
    {
        // 소유한 연결 노드 중 정리되지 않은 것에 닫기 표시를 한다.
        foreach (Node node in _ownedNodes)
            if (!node.Retired) node.Closed = true;
        // 같은 실제 소유 노드의 닫기만 요청한다.
        foreach (Node node in _ownedNodes)
            CloseReady(node);
        StopListening();
    }

    /// <summary>수신 콜백이 끝난 뒤에만 실제 노드를 물리 제거한다.</summary>
    /// <param name="node">정리할 노드다.</param>
    private void CloseReady(Node node)
    {
        if (node.Retired || !node.Closed || node.Connection.Depth != 0)
            return;
        DiscardInitialPacket(node);
        if (_nativeRegistry is { } registry && node.RegistryToken != 0 && registry.Owns(node.RegistryToken))
        {
            registry.Destroy(node.RegistryToken); registry.Release(node.RegistryToken);
        }
        else { CloseSocket(node); node.Retired = true; }
    }

    /// <summary>OS 소켓만 닫고 닫힘 노드 표시는 호출자가 지킨다.</summary>
    /// <param name="node">닫을 노드다.</param>
    private void CloseSocket(Node node)
    {
        Socket? socket = node.Socket;
        node.Socket = null;
        node.Connected = false;
        node.Connecting = false;
        if (socket is null)
            return;
        try
        {
            socket.Close();
        }
        catch (SocketException exception)
        {
            node.Error = _lastError = exception.ErrorCode;
            throw new InvalidOperationException("TCP close 실패 (소켓 " + node.Error + ")", exception);
        }
    }

    /// <summary>선언 길이를 확정한 writer의 앞부분 WORD 바이트만 현재 닫힘 연결로 보낸다.</summary>
    /// <param name="destination">받을 번호다.</param>
    /// <param name="packet">선언 길이만큼 보낼 패킷이다.</param>
    public bool Send(int destination, ReadOnlySpan<byte> packet)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (packet.Length < HeaderSize)
            throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 송신 헤더 부족");
        if (Retired(packet[1]))
            return false;
        Node? node = CurrentNode(destination);
        if (node is null || node.Closed || node.Socket is null || !Admitted(node))
            return false;
        uint length = Read(packet, 2, 2);
        if (length < (uint)HeaderSize || length > (uint)packet.Length)
            throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 송신 선언 길이 범위 오류");
        if (RetiredFrame(packet))
            return false;
        if (packet[1] == AggregateType && node.Buffered)
            throw new InvalidOperationException("LAN TCP buffered 연결의 직접 집합 송신 미지원");
        SendNode(node, packet[..(int)length]);
        return !node.Retired && !node.Closed;
    }

    /// <summary>현재 연결 선택 뒤 같은 가변 패킷에 송신 관찰기를 적용하고 실제 선언 길이만 전송한다.</summary>
    public bool SendMutable(int destination, Memory<byte> packet)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        if (packet.Length >= HeaderSize && Retired(packet.Span[1])) return false;
        Node? node = CurrentNode(destination);
        if (node is null || node.Closed || node.Socket is null || !Admitted(node)) return false;
        if (packet.Length < HeaderSize) throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 송신 헤더 부족");
        if (packet.Span[1] == AggregateType && RetiredFrame(packet.Span)) return false;
        PacketRegistration registration = (_packetObservers ?? throw new InvalidOperationException("LAN TCP 송신 관찰기 표 미연결"))
            .Registration(packet.Span[1]).Snapshot();
        using IDisposable? pin = registration.Pin(); registration.NotifyObserver(packet, 1);
        if (!ReferenceEquals(CurrentNode(destination), node)
            || node.Retired || node.Closed || node.Socket is null) return false;
        return Send(destination, packet.Span);
    }

    /// <summary>Registry가 이미 고른 실제 노드에 관찰기를 적용하고 같은 노드로 송신한다.</summary>
    private void SendSelectedMutable(Node node, Memory<byte> packet)
    {
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        if (packet.Length >= HeaderSize && Retired(packet.Span[1])) return;
        if (node.Retired || node.Closed || node.Socket is null || !Admitted(node)) return;
        if (packet.Length < HeaderSize) throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 송신 헤더 부족");
        if (packet.Span[1] == AggregateType && RetiredFrame(packet.Span)) return;
        PacketRegistration registration = (_packetObservers ?? throw new InvalidOperationException("LAN TCP 송신 관찰기 표 미연결"))
            .Registration(packet.Span[1]).Snapshot();
        using IDisposable? pin = registration.Pin(); registration.NotifyObserver(packet, 1);
        if (node.Retired || node.Closed || node.Socket is null) return;
        uint length = Read(packet.Span, 2, 2);
        if (length < HeaderSize || length > packet.Length)
            throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 송신 선언 길이 범위 오류");
        if (RetiredFrame(packet.Span)) return;
        if (packet.Span[1] == AggregateType && node.Buffered)
            throw new InvalidOperationException("LAN TCP buffered 연결의 직접 집합 송신 미지원");
        SendNode(node, packet.Span[..(int)length]);
    }

    /// <summary>집합 프레임을 검사해 폐기 종류가 섞였으면 거부한다.</summary>
    /// <param name="packet">검사할 패킷이다.</param>
    private static bool RetiredFrame(ReadOnlySpan<byte> packet)
    {
        if (Retired(packet[1]))
            return true;
        if (packet[1] != AggregateType)
            return false;
        uint total = Read(packet, 2, 2);
        if (total < (uint)HeaderSize || total > (uint)packet.Length)
            throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 집합 송신 선언 길이 범위 오류");
        int at = HeaderSize;
        // 현재 집합 안의 개별 패킷 경계만 센다.
        while (at < (int)total)
        {
            if (total - (uint)at < (uint)HeaderSize)
                throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 집합 송신 개별 헤더 부족");
            uint length = Read(packet, at + 2, 2);
            if (length < (uint)HeaderSize || length > total - (uint)at)
                throw new ArgumentOutOfRangeException(nameof(packet), "LAN TCP 집합 송신 개별 길이 오류");
            if (Retired(packet[at + 1]))
                return true;
            if (packet[at + 1] == AggregateType)
                throw new InvalidOperationException("LAN TCP 중첩 집합 송신 미지원");
            at += (int)length;
        }
        return false;
    }

    /// <summary>버퍼 payload는 집합 확정까지 보관하고 비버퍼는 부분 송신 꼬리를 남긴다.</summary>
    /// <param name="node">보낼 노드다.</param>
    /// <param name="packet">선언 길이만큼의 패킷이다.</param>
    private void SendNode(Node node, ReadOnlySpan<byte> packet)
    {
        if (node.Buffered)
        {
            if (node.Aggregate.Count + packet.Length + HeaderSize > WireLimit)
            {
                Finalize(node);
                Drain(node);
                if (node.Retired || node.Closed)
                    return;
            }
            if (packet.Length + HeaderSize > WireLimit)
            {
                Fail(node, 0);
                return;
            }
            node.Aggregate.AddRange(packet.ToArray());
        }
        else
        {
            Compact(node);
            if (node.Wire.Count + packet.Length > WriteBacklog)
            {
                Fail(node, 0);
                return;
            }
            node.Wire.AddRange(packet.ToArray());
            Drain(node);
        }
    }

    /// <summary>0xff version·종류4·전체WORD를 payload 앞에 붙여 유선 순서에 보관한다.</summary>
    /// <param name="node">확정할 노드다.</param>
    private void Finalize(Node node)
    {
        if (node.Aggregate.Count == 0)
            return;
        Compact(node);
        if (node.Aggregate.Count + HeaderSize > WireLimit || node.Wire.Count + node.Aggregate.Count + HeaderSize > WriteBacklog)
        {
            Fail(node, 0);
            return;
        }
        int start = node.Wire.Count;
        node.Wire.AddRange([(byte)0xff, AggregateType, 0, 0]);
        Put(CollectionsMarshal.AsSpan(node.Wire), start + 2, (uint)(node.Aggregate.Count + HeaderSize), 2);
        node.Wire.AddRange(node.Aggregate);
        node.Aggregate.Clear();
    }

    /// <summary>부분 송신이 이미 보낸 앞부분만 지워 같은 미전송 데이터의 순서를 보존한다.</summary>
    /// <param name="node">정리할 노드다.</param>
    private static void Compact(Node node)
    {
        if (node.Sent != 0)
        {
            node.Wire.RemoveRange(0, node.Sent);
            node.Sent = 0;
        }
    }

    /// <summary>실제 접속 send만큼만 앞부분을 띄우고 would-block에서 현재 바이트 순서를 지킨다.</summary>
    /// <param name="node">비울 노드다.</param>
    private void Drain(Node node)
    {
        if (node.Retired || !node.Connected || node.Closed || node.Socket is null || !node.AdmissionDone)
            return;
        // 매 연결의 현재 확정 프레임을 OS가 받는 만큼만 전진시킨다.
        while (node.Sent < node.Wire.Count)
        {
            int amount;
            try
            {
                amount = node.Socket.Send(node.Wire.ToArray(), node.Sent, node.Wire.Count - node.Sent, SocketFlags.None);
            }
            catch (SocketException exception) when (exception.SocketErrorCode == SocketError.WouldBlock)
            {
                return;
            }
            catch (SocketException exception)
            {
                Fail(node, exception.ErrorCode);
                return;
            }
            if (amount == 0)
            {
                Fail(node, 0);
                return;
            }
            node.Sent += amount;
        }
        node.Wire.Clear();
        node.Sent = 0;
    }

    /// <summary>같은 노드 종료 알림 없이 명시 종료한다.</summary>
    /// <param name="node">끝낼 노드다.</param>
    /// <param name="error">기록할 OS 실패 코드다. 0이면 실패를 새로 기록하지 않는다.</param>
    private void Fail(Node node, int error)
    {
        if (node.Retired)
            return;
        if (!Admitted(node)) { RefuseAdmission(node, new("modAdmissionIoError", ""), error); return; }
        if (error != 0) node.Error = _lastError = error;
        bool delayed = node.Connection.DelayQueue is not null;
        bool hasReceiver = _packetReceiver is null || _packetReceiver.Registration(NotifyTerminateType).Data.Receive is not null;
        if ((node.Connection.Flags & 0x10) == 0 && (!delayed || hasReceiver))
        {
            node.Connection.Flags |= 0x10;
            Notify(node, NotifyTerminateType);
        }
        if (node.Retired || node.Connection.DelayQueue is not null) return;
        node.Closed = true;
        CloseReady(node);
    }

    /// <summary>현재 부분 수신뿐인 직접 분배만 하고 무효·sentinel이면 같은 Poll에 추가 분배를 멈춘다.</summary>
    /// <param name="node">알릴 노드다.</param>
    /// <param name="type">알림 종류다.</param>
    private void Notify(Node node, byte type)
    {
        byte[] frame = [node.Version, type, 4, 0];
        _ = DispatchFrame(node, frame);
    }

    /// <summary>실제 Poll에서만 접속·종료 깊이를 올린 뒤 상위 상태 조회에서 닫힌 소켓을 지운다.</summary>
    public void BeginPoll()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_polling)
            throw new InvalidOperationException("LAN TCP Poll 중복 진입 금지");
        _pollSourcePin = _sourcePin?.Invoke();
        try { _pollPin = _lifetime.Pin(); }
        catch { IDisposable? source = _pollSourcePin; _pollSourcePin = null; source?.Dispose(); throw; }
        _polling = true;
        try
        {
            // 수신 시작 전에 닫을 수 있게 된 노드를 정리한다.
            foreach (Node node in _ownedNodes)
                CloseReady(node);
        }
        catch
        {
            _polling = false; ConnectionDevicePin? pin = _pollPin; _pollPin = null;
            IDisposable? source = _pollSourcePin; _pollSourcePin = null;
            try { pin?.Dispose(); } finally { source?.Dispose(); }
            throw;
        }
    }

    /// <summary>실제 TCP 리스너의 accept만 수행한다. 생성 뒤 pending을 만들지 않는다.</summary>
    public void AcceptPending()
    {
        if (!_polling)
            throw new InvalidOperationException("TCP accept는 Poll 대기 필요");
        Accept();
    }

    /// <summary>리스너에 쌓인 접속을 pending 31칸이 허락하는 만큼만 수락한다.</summary>
    private void Accept()
    {
        if (_listener is null)
            return;
        // 현재 시점에 쌓인 만큼만 비동기로 받는다.
        while (_nativeRegistry is { } registry ? registry.CanAccept() : CountPending() < PendingSlots)
        {
            Socket accepted;
            try
            {
                accepted = _listener.Accept();
            }
            catch (SocketException exception) when (exception.SocketErrorCode == SocketError.WouldBlock)
            {
                return;
            }
            catch (SocketException exception)
            {
                _lastError = exception.ErrorCode;
                return;
            }
            var remote = (IPEndPoint)accepted.RemoteEndPoint!;
            if (!PeerAllowed(remote.Address))
            {
                accepted.Dispose();
                continue;
            }
            accepted.Blocking = false;
            var node = new Node
            {
                Id = _nextPending,
                Socket = accepted,
                Address = AddressBytes(remote.Address, remote.Port),
                Connected = true,
            };
            AttachAdmission(node, incoming: true);
            try { node.Connection.Received = _now(); node.Connection.Heartbeat = _now(); }
            catch { accepted.Dispose(); throw; }
            int published = PublishNode(node, _nextPending);
            _nextPending = published <= -PendingSlots ? -1 : published - 1;
        }
    }

    /// <summary>현재 pending 노드 수를 센다.</summary>
    private int CountPending()
    {
        int count = 0;
        // 음수 번호의 살아 있는 노드만 센다.
        foreach (int id in _nodes.Keys)
        {
            if (id < 0 && !_nodes[id].Retired)
                ++count;
        }
        return count;
    }

    /// <summary>같은 닫힘 ID의 현재 부분 수신과 미전송 송신만 전진시킨다.</summary>
    /// <param name="id">받을 번호다.</param>
    /// <returns>소비한 프레임 수와 계속 여부다.</returns>
    public (int Consumed, bool Again) ReceiveOne(int id)
    {
        if (!_polling)
            throw new InvalidOperationException("TCP per-ID 수신은 Poll 대기 필요");
        Node? node = CurrentNode(id);
        if (node is null)
            return (0, false);
        bool consumed = false;
        bool again = ReceiveOne(node, ref consumed);
        Drain(node);
        return (consumed ? 1 : 0, again);
    }

    /// <summary>Registry가 고른 같은 실제 노드에서 한 프레임과 남은 송신을 진행한다.</summary>
    private TransportPollResult ReceiveSelected(Node node)
    {
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        bool consumed = false;
        bool again = ReceiveOne(node, ref consumed);
        Drain(node);
        return new(consumed, again);
    }

    /// <summary>4바이트 헤더와 선언 길이를 TCP 스트림에서 정확히 프레임만 모은다.</summary>
    /// <param name="node">받을 노드다.</param>
    /// <param name="consumed">완성 프레임을 소비했는지다.</param>
    private bool ReceiveOne(Node node, ref bool consumed)
    {
        if (node.Retired) return false;
        RawPacketDelay.Prepare(node.Connection, _packetDelay);
        if (node.Connection.DelayPump is { } pump)
        {
            _ = pump(node.Connection);
            if (node.Retired || node.Closed) { CloseReady(node); return false; }
        }
        if (!CompleteConnection(node))
            return false;
        Drain(node);
        if (node.Retired || node.Closed)
            return false;
        // 헤더·본문이 모자라면 현재 부분 버퍼를 다음 Poll에 그대로 둔다.
        for (; ; )
        {
            int required = HeaderSize;
            if (node.Input.Count >= HeaderSize)
            {
                required = (int)Read(CollectionsMarshal.AsSpan(node.Input), 2, 2);
                if (required < HeaderSize || required > WireLimit)
                {
                    Fail(node, 0);
                    return false;
                }
            }
            if (node.Input.Count < required)
            {
                int before = node.Input.Count;
                // 필요한 길이까지 입력 버퍼를 0으로 늘린다.
                for (int index = before; index < required; ++index)
                    node.Input.Add(0);
                int count;
                try
                {
                    count = node.Socket!.Receive(CollectionsMarshal.AsSpan(node.Input).Slice(before, required - before), SocketFlags.None);
                }
                catch (SocketException exception) when (exception.SocketErrorCode == SocketError.WouldBlock)
                {
                    node.Input.RemoveRange(before, required - before);
                    return false;
                }
                catch (SocketException exception)
                {
                    node.Input.RemoveRange(before, required - before);
                    Fail(node, exception.ErrorCode);
                    return false;
                }
                if (count == 0)
                {
                    node.Input.RemoveRange(before, required - before);
                    Fail(node, 0);
                    return false;
                }
                node.Input.RemoveRange(before + count, required - before - count);
                if (node.Input.Count < required)
                    return false;
                if (required == HeaderSize)
                    continue;
            }
            byte[] frame = node.Input.GetRange(0, required).ToArray();
            // 수신 장벽이 고른 선두 프레임은 바이트·관찰기·기록·consumed를 그대로 두고 기한까지 기다린다(cpppj CP1563, 2026-12-24 DN 2.443).
            if (_receiveBarrier is { } barrier && barrier(node.Connection, frame))
            {
                long now = System.Diagnostics.Stopwatch.GetTimestamp();
                if (node.ReceiveBarrierEnd == 0) node.ReceiveBarrierEnd = now + _receiveBarrierLimit;
                if (now < node.ReceiveBarrierEnd) return false;
            }
            node.ReceiveBarrierEnd = 0;
            node.Input.RemoveRange(0, required);
            consumed = true;
            node.Version = frame[0];
            if (Retired(frame[1]))
                return true;
            if (!DispatchReceivedFrame(node, frame))
                return false;
            if (node.Retired || node.Closed)
            {
                CloseReady(node);
                return false;
            }
            return true;
        }
    }

    /// <summary>접속 진행을 끝내고 첫 연결 알림을 한 번만 보낸다.</summary>
    /// <param name="node">완성할 노드다.</param>
    private bool CompleteConnection(Node node)
    {
        if (node.Retired || node.Closed)
            return false;
        // OS 접속 대기도 같은 입장 기한에 넣는다.
        if (!node.AdmissionDone && Environment.TickCount64 - node.AdmissionStarted >= ModLanAdmission.TimeoutMilliseconds)
        {
            RefuseAdmission(node, new("modAdmissionTimeout", ""));
            return false;
        }
        if (node.Socket is null)
        {
            Fail(node, node.Error);
            return false;
        }
        if (node.Connecting)
        {
            bool writable;
            try
            {
                writable = node.Socket.Poll(0, SelectMode.SelectWrite);
            }
            catch (SocketException exception)
            {
                Fail(node, exception.ErrorCode);
                return false;
            }
            if (!writable)
                return false;
            // 접속 실패는 소켓 오류로만 확인한다.
            try
            {
                _ = node.Socket.RemoteEndPoint;
            }
            catch (SocketException exception)
            {
                Fail(node, exception.ErrorCode);
                return false;
            }
            node.Connecting = false;
            node.Connected = true;
        }
        if (!node.AdmissionDone && !CompleteAdmission(node))
            return false;
        if (!node.Notified)
        {
            node.Notified = true;
            Notify(node, NotifyConnectType);
        }
        return !node.Retired && !node.Closed;
    }

    /// <summary>새 연결마다 원문 프레임 앞에서 따를 MOD 입장 정책이다. 없으면 기존처럼 바로 원문 처리다.</summary>
    private ModLanAdmissionPolicy? _admissionPolicy;

    /// <summary>MOD 입장 정책을 지정한다. 소켓을 열기 전에만 부를 수 있다.</summary>
    /// <param name="policy">새 연결이 따를 정책이다.</param>
    /// <remarks>2026-12-23 DN 2.399에서 수락 전용 장치로 시작했고, 2026-12-25 DN 2.457(MOD-5b2)에서 cpppj SetModAdmission과 같은 양방향 정책으로 바꿨다.</remarks>
    public void SetModAdmission(ModLanAdmissionPolicy policy)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); ArgumentNullException.ThrowIfNull(policy);
        if (_listener is not null || _ownedNodes.Any(node => !node.Retired)) throw new InvalidOperationException("MOD 입장 정책은 소켓을 열기 전에 지정한다");
        _admissionPolicy = policy;
        LastModAdmissionError = "";
    }

    /// <summary>마지막 입장 거부의 "코드:id"다. 연결을 반납한 뒤에도 남는다.</summary>
    public string LastModAdmissionError { get; private set; } = "";

    /// <summary>현재 정책을 새 노드에 고정한다.</summary>
    private void AttachAdmission(Node node, bool incoming)
    {
        node.Incoming = incoming;
        node.Policy = _admissionPolicy;
        node.AdmissionDone = node.Policy is null;
        node.AdmissionStarted = Environment.TickCount64;
    }

    /// <summary>원문 접속 통지까지 끝나 게임 패킷을 주고받아도 되는지다. 정책이 없으면 늘 참이다.</summary>
    private static bool Admitted(Node node) => node.Policy is null || node.Notified;

    /// <summary>합의 전에 닫는 연결이 보관하던 첫 패킷만 버린다. 새 연결의 패킷은 건드리지 않는다.</summary>
    private void DiscardInitialPacket(Node node)
    {
        if (node.InitialPacket == 0 || Admitted(node)) return;
        uint token = node.InitialPacket;
        node.InitialPacket = 0;
        _nativeRegistry?.DiscardConnectPacket(node.Id, token);
    }

    /// <summary>입장 전 거부를 기록하고 연결을 닫는다. 원문 종료 통지는 만들지 않는다.</summary>
    /// <param name="node">닫을 노드다.</param>
    /// <param name="fallback">합의 장치에 원인이 없을 때 쓸 원인이다.</param>
    /// <param name="error">OS 실패 코드다. 없으면 0이다.</param>
    private void RefuseAdmission(Node node, ModLanMismatch fallback, int error = 0)
    {
        if (node.Retired) return;
        ModLanMismatch cause = node.Admission is { Failure.Code.Length: > 0 } admission ? admission.Failure : fallback;
        node.Error = _lastError = error != 0 ? error : (int)SocketError.AccessDenied;
        LastModAdmissionError = cause.ToString();
        System.Diagnostics.Trace.WriteLine("MOD 입장 거부: " + LastModAdmissionError);
        node.Closed = true;
        if (!node.AdmissionRejected)
        {
            node.AdmissionRejected = true;
            node.Policy?.Rejected?.Invoke(node.Incoming, cause);
        }

        CloseReady(node);
    }

    /// <summary>입장까지 끝난 연결인지다.</summary>
    /// <param name="id">확인할 번호다.</param>
    public bool ModAdmissionReady(int id) => CurrentNode(id) is { Closed: false, AdmissionDone: true, Notified: true };

    /// <summary>게임이 보는 접속 상태다. 소켓이 열렸어도 입장 전이면 아직 0이다.</summary>
    /// <param name="id">조회할 번호다.</param>
    public int AdmissionStatus(int id)
    {
        int status = Status(id);
        return status == 1 && CurrentNode(id) is { } node && !Admitted(node) ? 0 : status;
    }

    /// <summary>합의의 부분 송수신을 진행한다. 거부·오류는 연결 종료 통지 없이 닫는다.</summary>
    /// <param name="node">합의 중인 노드다.</param>
    /// <returns>합의가 끝나 원문 처리를 이어 가면 참이다.</returns>
    private bool CompleteAdmission(Node node)
    {
        ModLanAdmissionPolicy policy = node.Policy!;
        if (node.Admission is null)
        {
            // 주최자가 난수 초깃값을 고정하기 전이면 다음 Poll에 다시 묻는다.
            if (policy.Offer(node.Incoming) is not { } offer) return false;
            node.Admission = new(node.Incoming, offer, policy.Rules(node.Incoming), node.AdmissionStarted);
        }

        ModLanAdmission admission = node.Admission;
        int error = 0;
        // 한 Poll의 제어 입출력 횟수를 제한해 느린 상대가 다른 연결을 막지 않게 한다.
        for (int step = 0; step <= 8; step++)
        {
            admission.Tick(Environment.TickCount64);
            if (admission.Failed)
            {
                RefuseAdmission(node, admission.Failure);
                return false;
            }

            if (admission.Ready)
            {
                node.Input.AddRange(admission.TakeNativePrefix());
                node.AdmissionDone = true;
                policy.Accepted?.Invoke(node.Incoming, admission.Accepted);
                return !node.Retired && !node.Closed;
            }

            if (step == 8) return false;
            try
            {
                if (admission.Outgoing.Length != 0)
                {
                    int sent = node.Socket!.Send(admission.Outgoing, SocketFlags.None, out SocketError sendError);
                    if (sendError == SocketError.WouldBlock) return false;
                    if (sendError != SocketError.Success || sent <= 0) { error = (int)sendError; break; }
                    admission.Sent(sent);
                }
                else
                {
                    Span<byte> buffer = stackalloc byte[512];
                    int wanted = Math.Min(admission.Wanted, buffer.Length);
                    if (wanted <= 0) return false;
                    int count = node.Socket!.Receive(buffer[..wanted], SocketFlags.None, out SocketError receiveError);
                    if (receiveError == SocketError.WouldBlock) return false;
                    if (receiveError != SocketError.Success || count <= 0) { error = (int)receiveError; break; }
                    admission.Received(buffer[..count]);
                }
            }
            catch (ObjectDisposedException) { break; }
        }

        // 합의 전에 상대가 끊겼다.
        RefuseAdmission(node, new(error == 0 ? "modAdmissionClosed" : "modAdmissionIoError", ""), error);
        return false;
    }

    /// <summary>실제 정상 22칸의 현재 순서대로 먼저 직접 수신한 pending과 버퍼 flush가 아닌지 확인한다.</summary>
    public void FlushOne(int id)
    {
        if (id < 0 || id >= TransceiverSlots)
            throw new ArgumentOutOfRangeException(nameof(id), "TCP flush 실제 ID 범위 오류");
        if (CurrentNode(id) is { } node)
        {
            FlushNode(node);
        }
    }

    /// <summary>선택된 실제 노드의 집합 프레임을 확정하고 소켓으로 밀어낸다.</summary>
    private void FlushNode(Node node) { Finalize(node); Drain(node); }

    /// <summary>선택된 실제 노드의 기존 집합을 비우고 버퍼 송신을 켠다.</summary>
    private static void SetBufferedNode(Node node) { node.Buffered = true; node.Aggregate.Clear(); }

    /// <summary>단독 TCP 사용을 같은 실제 0~21 조회로 callback 없이 현재 ID를 다시 쓴다.</summary>
    public void Flush()
    {
        // 모든 실제 노드를 고르지 않는다.
        for (int id = 0; id < TransceiverSlots; ++id)
            FlushOne(id);
    }

    /// <summary>callback·송신 이후의 최외곽에서만 실제 노드를 물리 제거한다.</summary>
    public void EndPoll()
    {
        if (!_polling)
            throw new InvalidOperationException("TCP Poll 대기가 아니다");
        _polling = false; ConnectionDevicePin? pin = _pollPin; _pollPin = null;
        IDisposable? source = _pollSourcePin; _pollSourcePin = null;
        try
        {
            var retired = new List<int>();
            // 물리 제거는 Poll 끝에서만 수행한다.
            foreach (var pair in _nodes)
            {
                if (pair.Value.Retired)
                    retired.Add(pair.Key);
            }
            // 현재 Poll이 선택한 반납된 번호만 제거한다.
            foreach (int id in retired) _nodes.Remove(id);
            _ownedNodes.RemoveWhere(node => node.Retired);
        }
        finally { try { pin?.Dispose(); } finally { source?.Dispose(); } }
    }

    /// <summary>기존 단독 진입을 per-ID 경계만 조립해 실제 리스너·대기·일반 순서로 돈다.</summary>
    public int Poll()
    {
        BeginPoll();
        int count = 0;
        try
        {
            AcceptPending();
            // 각 현재 pending은 한 번만 받는다.
            for (int id = -1; id > -PendingSlots - 1; --id)
            {
                (int consumed, _) = ReceiveOne(id);
                count += consumed;
            }
            // 재배치 반복 뒤 현재 노드를 다시 고른다.
            for (int id = 0; id < TransceiverSlots; ++id)
            {
                // 한 연결에서 더 처리할 것이 없을 때까지 반복해 수신한다.
                for (; ; )
                {
                    (int consumed, bool again) = ReceiveOne(id);
                    count += consumed;
                    if (!again)
                        break;
                }
            }
        }
        catch
        {
            _polling = false; ConnectionDevicePin? pin = _pollPin; _pollPin = null;
            IDisposable? source = _pollSourcePin; _pollSourcePin = null;
            try { pin?.Dispose(); } finally { source?.Dispose(); }
            throw;
        }
        EndPoll();
        return count;
    }

    /// <summary>현재 소켓 소유자의 같은 물리 연결인지 비교한다. 반납 대기 노드도 구분한다.</summary>
    public bool OwnsConnection(PacketConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        // 현재 소유 목록의 객체 주소를 비교하며 번호로 추정하지 않는다.
        foreach (Node node in _ownedNodes) if (ReferenceEquals(node.Connection, connection)) return true;
        return false;
    }

    /// <summary>동일 패킷 연결 객체가 소유하는 현재 실제 TCP 노드를 찾는다.</summary>
    private Node RequireConnection(PacketConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        // 번호가 재배치되더라도 원래 실제 객체 주소로만 선택한다.
        foreach (Node node in _ownedNodes) if (!node.Retired && ReferenceEquals(node.Connection, connection)) return node;
        throw new InvalidOperationException("TCP의 실제 연결 노드 없음");
    }

    /// <summary>선택된 동일 연결의 실제 소켓만 닫고 노드 반납은 별도 효과에 남긴다.</summary>
    public void CloseNativeConnection(PacketConnection connection) => CloseSocket(RequireConnection(connection));

    /// <summary>실제 소켓을 닫은 동일 노드를 수신 깊이0에서 반납한다.</summary>
    public void ReleaseNativeConnection(PacketConnection connection)
    {
        Node node = RequireConnection(connection);
        if (node.Socket is not null || connection.Depth != 0)
            throw new InvalidOperationException("TCP 실제 소켓 닫기와 수신 복귀 전에 노드 반납 금지");
        node.Input.Clear(); node.Wire.Clear(); node.Aggregate.Clear(); node.Retired = true;
    }

    /// <summary>현재 번호가 가리키는 같은 실제 소켓 노드의 패킷 연결을 빌린다.</summary>
    public PacketConnection? Connection(int id) => CurrentNode(id)?.Connection;

    /// <summary>버퍼·접속 완료는 보존하고 객체 존재만 확인한다.</summary>
    /// <param name="id">확인할 번호다.</param>
    public bool HasConnection(int id) => CurrentNode(id) is not null;

    /// <summary>실제 소켓 존재·상위 closed 미설정인지 확인한다. 접속 진행 상태는 구분한다.</summary>
    /// <param name="id">확인할 번호다.</param>
    public bool IsOpen(int id) => CurrentNode(id) is { } node && node.Socket is not null && !node.Closed;

    /// <summary>같은 실제 소켓 준비 조회 0/1/-1을 그대로 반환한다. 이전 오류·연결 값을 캐시하지 않는다.</summary>
    /// <param name="id">조회할 번호다.</param>
    public int Status(int id)
    {
        return CurrentNode(id) is { } node ? StatusNode(node) : 0;
    }

    /// <summary>번호 재조회 없이 선택한 실제 소켓의 준비 상태를 읽는다.</summary>
    private int StatusNode(Node node)
    {
        if (node.Retired || node.Socket is null) return 0;
        bool error;
        bool writable;
        try
        {
            writable = node.Socket.Poll(0, SelectMode.SelectWrite);
            error = node.Socket.Poll(0, SelectMode.SelectError);
        }
        catch (SocketException exception)
        {
            node.Error = _lastError = exception.ErrorCode;
            CloseSocket(node);
            return -1;
        }
        if (error)
        {
            try { node.Error = _lastError = (int)node.Socket.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Error)!; }
            catch (SocketException exception) { node.Error = _lastError = exception.ErrorCode; }
            CloseSocket(node);
            return -1;
        }
        return writable ? 1 : 0;
    }

    /// <summary>20바이트 상대 주소 또는 0.0.0.0:0의 AF_INET/TCP 서명을 돌려준다.</summary>
    /// <param name="id">조회할 번호다.</param>
    public byte[] Address(int id)
    {
        if (CurrentNode(id) is { } node)
            return (byte[])node.Address.Clone();
        var result = new byte[20];
        Put(result, 0, 2u, 2);
        result[16] = TcpProtocolBit;
        return result;
    }

    /// <summary>실제 리스너 소켓 존재를 반환한다.</summary>
    public bool IsListening() => _listener is not null;

    /// <summary>묶은 현재 리스너 포트만 공개한다. 리스너가 없으면 0이다.</summary>
    public uint ListeningPort() => _port;

    /// <summary>마지막 OS 접속·수신·송신 실패 코드를 UI 진단으로 반환한다.</summary>
    public int LastError() => _lastError;

    /// <summary>직접 OS에 도달하지 않은 닫힘 송신 바이트만 센다.</summary>
    public long QueuedBytes()
    {
        long total = 0;
        // 반납 완료 노드는 과거 바이트를 세지 않는다.
        foreach (Node node in _ownedNodes)
        {
            if (!node.Retired)
                total += node.Wire.Count - node.Sent + node.Aggregate.Count + (node.Admission?.Outgoing.Length ?? 0);
        }
        return total;
    }

    /// <summary>외부 소유권을 반납하며 진행 중인 실제 콜백은 복귀까지 유지한다.</summary>
    public void Dispose() => _lifetime.Dispose();

    /// <summary>마지막 실제 대여가 끝난 뒤 자기 노드·소켓을 한 번 반납한다.</summary>
    private void ReleaseDevice()
    {
        if (_disposed)
            return;
        _disposed = true;
        // 같은 TCP 소유 노드의 잔여 Registry 별칭만 반납한다.
        foreach (Node node in _ownedNodes)
            if (_nativeRegistry is { } registry && node.RegistryToken != 0 && registry.Owns(node.RegistryToken)) registry.Forget(node.RegistryToken);
        // 마지막 실제 소유 노드의 OS 소켓을 닫는다.
        foreach (Node node in _ownedNodes)
        {
            try
            {
                node.Socket?.Close();
            }
            catch (SocketException)
            {
            }
            node.Socket = null;
        }
        _nodes.Clear(); _ownedNodes.Clear();
        try
        {
            _listener?.Close();
        }
        catch (SocketException)
        {
        }
        _listener = null;
        _polling = false;
    }
}
