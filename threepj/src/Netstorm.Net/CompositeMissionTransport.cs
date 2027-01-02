using Netstorm.Core.Original;

// 같은 실제 내부 양끝/Registry/등록표를 장기 소유하고 현재 전역ID마다 한 장치만 선택한다.
namespace Netstorm.Net;

/// <summary>원문 선택된 내부 전송과 기존 메타에서 인계한 LAN 전송 역할이다.</summary>
public enum CompositeTransportRole
{
    /// <summary>단독 미션의 실제 내부 listener와 두 끝이다.</summary>
    InternalMission,
    /// <summary>기존 Editor 전송이며 후속 실제 backend 이식이 필요하다.</summary>
    Editor,
    /// <summary>기존 메타 TCP/UDP와 실제 내부 자기 로그인을 함께 사용하는 LAN 호스트다.</summary>
    LanHost,
    /// <summary>기존 메타 TCP/UDP를 인계하고 내부 끝을 만들지 않는 LAN 클라이언트다.</summary>
    LanClient,
}

/// <summary>복합 전송의 내부/편집/LAN 미션 분기와 이전 Source 노드의 실제 가상 호출을 조정한다.</summary>
public sealed class CompositeMissionTransport : IDisposable
{
    /// <summary>같은 실제 Client 물리를 모든 등록/호출 대여 끝까지 유지한다.</summary>
    private object _globalsLifetime;
    /// <summary>현재 실제 서버 권한을 읽으며 새 권한을 만들지 않는다. 재결합에서 같은 Client 권한으로 바꾼다.</summary>
    private Func<bool> _server;
    /// <summary>내부 미션/LAN host의 실제 양끝과 완성 프레임/출력 큐다. LAN client/Editor는 null이다.</summary>
    private LocalMissionTransport? _internal;
    /// <summary>메타에서 인계한 실제 TCP·UDP 전체 소유자이며 새 소켓을 대신 만들지 않는다.</summary>
    private readonly MetaConnectionTransport? _native;
    /// <summary>메타 외부 소유권 반납 뒤에도 같은 두 실제 장치를 유지하는 대여다.</summary>
    private ConnectionDevicePin? _nativePin;
    /// <summary>메타 인계 없이 생성하거나 재결합으로 연 단독 LAN TCP backend다.</summary>
    private LocalTcpTransport? _tcp;
    /// <summary>State1/3의 로그인 없는 실제 Editor 양끝 장치다.</summary>
    private readonly EditorLocalTransport? _editor;
    /// <summary>기존 Editor 장치를 인계한 경우 외부 소유권 반납 뒤에도 수명을 유지하는 대여다.</summary>
    private ConnectionDevicePin? _editorPin;
    /// <summary>내부 끝이 없는 LAN client가 같은 등록표를 빌리는 현재 분배기다.</summary>
    private RawPacketDispatch? _nativeDispatch;
    /// <summary>같은 실제 Source에 대한 외부/노드/호출 수명 장부다.</summary>
    private readonly ConnectionDeviceLifetime _lifetime;
    /// <summary>이번 단일ID순회가 실행 중인지다.</summary>
    private bool _polling;
    /// <summary>Source의 실제 최종 반납을 마쳤는지다.</summary>
    private bool _released;
    /// <summary>현재 선택 가능한 실제 TCP backend(메타 인계 또는 단독 LAN)를 돌려준다.</summary>
    private LocalTcpTransport? CurrentTcp => _native?.Tcp ?? _tcp;
    /// <summary>현재 네트워크 묶음이 대표하는 실제 수명 소유자다.</summary>
    private object CurrentLifetime => _native ?? (object?)_tcp ?? (object?)_editor ?? _globalsLifetime;
    /// <summary>모든 전송과 State가 함께 빌리는 실제 현재 표다.</summary>
    public RawConnectionRegistry Registry { get; }
    /// <summary>모든 등록/송수신이 공유하는 같은 canonical 표다.</summary>
    public RawPacketDispatch Dispatch => _internal?.Dispatch ?? _editor?.Dispatch ?? _nativeDispatch ?? throw new InvalidOperationException("복합 전송의 실제 분배기 없음");
    /// <summary>현재 실제 내부/편집/LAN 역할이며 권한/플레이어 상태와 별개다.</summary>
    public CompositeTransportRole Role { get; private set; }
    /// <summary>실제 내부 backend를 특수 설치/진단에서 빌린다. 내부 끝이 없는 LAN client/Editor는 거부한다.</summary>
    public LocalMissionTransport InternalTransport => _internal ?? throw new InvalidOperationException("현재 복합 전송에는 내부 양끝이 없음");
    /// <summary>실제 Editor backend를 빌린다. Editor 역할이 아니면 거부한다.</summary>
    public EditorLocalTransport EditorTransport => _editor ?? throw new InvalidOperationException("현재 복합 전송에는 Editor 양끝이 없음");
    /// <summary>등록 대여를 포함한 Source 수명이 실제로 끝났는지 조회한다.</summary>
    public bool Released => _released;
    /// <summary>생성 자체는 listener/Client9 소켓을 열지 않으며 역할에 맞는 실제 backend(내부·편집·메타 LAN 또는 신규 LAN TCP)를 구성한다.</summary>
    /// <param name="network">메타 LAN 인계, 기존 Editor 인계 또는 null/빈 묶음이다.</param>
    public CompositeMissionTransport(CompositeTransportRole role, ReadOnlyMemory<byte> players, Func<bool> server, PacketDispatchHooks hooks, RawConnectionRegistry registry, object globalsLifetime, PacketRegistrationTable? registrations = null, MissionNetwork? network = null)
    {
        ArgumentNullException.ThrowIfNull(server); ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(registry); ArgumentNullException.ThrowIfNull(globalsLifetime);
        if (role is not (CompositeTransportRole.InternalMission or CompositeTransportRole.Editor or CompositeTransportRole.LanHost or CompositeTransportRole.LanClient))
            throw new ArgumentOutOfRangeException(nameof(role));
        if (players.Length != 1620) throw new ArgumentException("복합 전송의 실제 Player9 누락", nameof(players));
        if (hooks.Now is null || hooks.Record is null || hooks.Terminate is null || hooks.Close is null || hooks.Release is null)
            throw new ArgumentException("복합 전송의 실제 분배 장치 누락", nameof(hooks));
        EditorLocalTransport? borrowedEditor = null;
        if (role == CompositeTransportRole.Editor)
        {
            if (network is not null)
            {
                if (network.Tcp is not null || network.Udp is not null || network.Composite is not null
                    || (network.Lifetime is not null && !ReferenceEquals(network.Lifetime, network.Editor)))
                    throw new ArgumentException("Editor 전송에 외부 TCP/UDP/Composite 인계 불가", nameof(network));
                if (network.Editor is { } candidate)
                {
                    if (candidate.Released || !ReferenceEquals(candidate.Registry, registry) || candidate.Players.Length != 1620
                        || (registrations is not null && !ReferenceEquals(registrations, candidate.Dispatch.Registrations)))
                        throw new ArgumentException("기존 Editor 장치의 실제 표/Registry/Player9 불일치", nameof(network));
                    if (candidate.Dispatch.Registrations.ConnectionCallbackActive())
                        throw new InvalidOperationException("다른 Session 콜백 복귀 전 Editor 전송 인계 금지");
                    borrowedEditor = candidate;
                }
            }
        }
        else if (role is CompositeTransportRole.LanHost or CompositeTransportRole.LanClient)
        {
            bool hasNetworkFields = network is not null && (network.Tcp is not null || network.Udp is not null || network.Lifetime is not null || network.Editor is not null || network.Composite is not null);
            if (hasNetworkFields)
            {
                if (network!.Lifetime is not MetaConnectionTransport source || source.Released || network.Composite is not null || network.Editor is not null
                    || !ReferenceEquals(source.Registry, registry) || !ReferenceEquals(source.Tcp, network.Tcp) || !ReferenceEquals(source.Udp, network.Udp)
                    || !ReferenceEquals(source.Tcp.NativeRegistry, registry) || !ReferenceEquals(source.Udp.NativeRegistry, registry))
                    throw new ArgumentException("복합 전송의 같은 메타 TCP/UDP/전체 owner/Registry 필요", nameof(network));
                PacketRegistrationTable? tcpTable = source.Tcp.PacketRegistrations, udpTable = source.Udp.PacketRegistrations;
                if ((tcpTable is not null && udpTable is not null && !ReferenceEquals(tcpTable, udpTable))
                    || (registrations is not null && (tcpTable ?? udpTable) is { } current && !ReferenceEquals(registrations, current)))
                    throw new ArgumentException("복합 전송의 인계 등록표 불일치", nameof(network));
                registrations ??= tcpTable ?? udpTable;
                _native = source;
            }
        }
        else if (network is not null && (network.Tcp is not null || network.Udp is not null || network.Lifetime is not null || network.Editor is not null || network.Composite is not null))
            throw new ArgumentException("내부 전송에 메타 network 인계 불가", nameof(network));

        _server = server; _globalsLifetime = globalsLifetime; Role = role; Registry = registry;
        _lifetime = new(this, static owner => ((CompositeMissionTransport)owner).ReleaseDevice());
        if (role == CompositeTransportRole.Editor)
        {
            if (borrowedEditor is not null)
            {
                _editorPin = borrowedEditor.Pin();
                try { borrowedEditor.RebindHooks(hooks); _editor = borrowedEditor; }
                catch { _editorPin.Dispose(); _editorPin = null; throw; }
            }
            else
            {
                _editor = new(players, server, hooks, registry, registrations);
            }
            return;
        }
        // LAN client는 내부 끝을 생성하지 않고 같은 표의 실제 TCP/UDP 분배기만 빌린다.
        if (role != CompositeTransportRole.LanClient) _internal = new(players, server, hooks, registry, registrations);
        else _nativeDispatch = new(OriginalEdition.Patch1078, hooks, registrations);

        if (_native is not null)
        {
            _nativePin = _native.Pin();
            try { _native.Tcp.BindPacketReceiver(Dispatch); _native.Udp.BindPacketReceiver(Dispatch); }
            catch { _nativePin.Dispose(); _nativePin = null; _internal?.Dispose(); throw; }
        }
        else if (role is CompositeTransportRole.LanHost or CompositeTransportRole.LanClient)
        {
            var tcp = new LocalTcpTransport(hooks.Now);
            try
            {
                tcp.BindSourcePin(Pin);
                tcp.BindNativeRegistry(Registry);
                tcp.BindPacketReceiver(Dispatch);
                if (hooks.Delay is { } delay) tcp.BindPacketDelay(delay);
                _tcp = tcp;
            }
            catch { tcp.Dispose(); _internal?.Dispose(); throw; }
        }
    }
    /// <summary>실제 노드/배송 호출이 같은 Source 수명을 선택한 동안만 대여한다.</summary>
    internal ConnectionDevicePin Pin() => _lifetime.Pin();
    /// <summary>배송값은 살아 있는 같은 실제 Source에서만 복구한다.</summary>
    internal NativeBattleSource? Borrow() => _released ? null : new(this, SharedNetwork(), Pin());
    /// <summary>실제 같은 TCP/UDP/Editor/내부 coordinator를 배송 동안 인계한다. 0.967에서 추가됐다.</summary>
    /// <returns>현재 장치의 같은 실제 owner 묶음이다. 비어 있으면 새로 만든다.</returns>
    public MissionNetwork SharedNetwork() => new() { Composite = this, Tcp = CurrentTcp, Udp = _native?.Udp, Editor = _editor, Lifetime = CurrentLifetime };
    /// <summary>원문 전역 장치의 같은 물리인지 확인하며 이름/현재 phase로 동일성을 추정하지 않는다. 0.967에서 추가됐다.</summary>
    /// <param name="network">비교할 실제 같은 TCP/UDP/Editor/전체 owner 묶음이다. 비어 있으면 거짓이다.</param>
    /// <returns>같은 실제 내부 coordinator를 공유하면 참이다.</returns>
    public bool SharesNetwork(MissionNetwork? network)
    {
        if (network is null) return false;
        if (network.Composite is not null && !ReferenceEquals(network.Composite, this)) return false;
        if (network.Composite is null && network.Tcp is null && network.Udp is null && network.Editor is null && network.Lifetime is null) return false;
        // 현재 실제 TCP/UDP/Editor 장치와 전체 소유자를 모두 대조하며 같은 번호/등록표만으로 추정하지 않는다.
        if (!ReferenceEquals(network.Editor, _editor) || !ReferenceEquals(network.Tcp, CurrentTcp) || !ReferenceEquals(network.Udp, _native?.Udp)) return false;
        return ReferenceEquals(CurrentLifetime, network.Lifetime);
    }
    /// <summary>현재 LAN client가 실제 내부 수송을 만들어 host로 승격할 수 있는지 실행 없이 조회한다.</summary>
    public bool CanPromoteToLanHost => !_released && CurrentTcp is not null && Role == CompositeTransportRole.LanClient && _internal is null;

    /// <summary>같은 TCP/UDP를 유지한 채 내부 host 양끝을 만들어 Serve/Connect/서버 인수를 가능하게 한다.</summary>
    /// <param name="players">같은 실제 Player9 1620BYTE 기록이다.</param>
    /// <param name="server">승격 뒤 현재 서버 권한 조회다.</param>
    /// <param name="hooks">같은 실제 World의 현재 분배 장치다.</param>
    /// <param name="globalsLifetime">같은 실제 Client 물리를 유지하는 전체 owner다.</param>
    /// <remarks>
    /// 사용법은 State15 서버 인수 직전에 한 번 호출한다. 이미 host이거나 내부 양끝이 있으면 거부하며,
    /// 수신 callback 안에서는 재결선하지 않는다. 새 내부 분배기로 TCP/UDP 수신을 다시 묶고
    /// 실패하면 새 내부 수송만 반납해 기존 client 상태를 보존한다.
    /// 2026-12-06 1.806에서 b3e 역할 전환에 추가했다.
    /// </remarks>
    public void PromoteToLanHost(ReadOnlyMemory<byte> players, Func<bool> server, PacketDispatchHooks hooks, object globalsLifetime)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(globalsLifetime);
        if (!CanPromoteToLanHost) throw new NotSupportedException("현재 LAN client의 실제 host 승격 계약");
        if (players.Length != 1620) throw new ArgumentException("승격의 실제 Player9 누락", nameof(players));
        if (hooks.Now is null || hooks.Record is null || hooks.Terminate is null || hooks.Close is null || hooks.Release is null)
            throw new ArgumentException("승격의 실제 분배 장치 누락", nameof(hooks));
        if (ConnectionCallbackActive()) throw new InvalidOperationException("다른 Session callback 복귀 중 LAN host 승격 금지");
        LocalMissionTransport promoted = new(players, server, hooks, Registry, Dispatch.Registrations);
        try
        {
            CurrentTcp!.BindPacketReceiver(promoted.Dispatch);
            _native?.Udp.BindPacketReceiver(promoted.Dispatch);
        }
        catch
        {
            promoted.Dispose();
            throw;
        }
        _internal = promoted;
        _nativeDispatch = null;
        _server = server;
        Role = CompositeTransportRole.LanHost;
        _globalsLifetime = globalsLifetime;
    }

    /// <summary>이미 같은 실제 분배기/전체 owner를 쓰는 상태에서 Player9와 서버 권한만으로 host로 승격한다.</summary>
    /// <param name="players">같은 실제 Player9 1620BYTE 기록이다.</param>
    /// <param name="server">승격 뒤 현재 서버 권한 조회다.</param>
    /// <remarks>2026-12-06 1.806에서 State15 TakeServer가 현재 수송 장치를 그대로 승격하도록 추가했다.</remarks>
    public void PromoteToLanHost(ReadOnlyMemory<byte> players, Func<bool> server) =>
        PromoteToLanHost(players, server, Dispatch.Hooks, _globalsLifetime);

    /// <summary>등록 반납 뒤 같은 coordinator/기존 backend를 새 World 장치에 인계하며 내부↔LAN 역할 전환도 지원한다. Editor와 일반/LAN 간 교차 전환은 거부한다.</summary>
    public void RebindWorld(CompositeTransportRole role, ReadOnlyMemory<byte> players, Func<bool> server, PacketDispatchHooks hooks, object globalsLifetime)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(globalsLifetime);
        ObjectDisposedException.ThrowIf(_released, this);
        if (role is not (CompositeTransportRole.InternalMission or CompositeTransportRole.Editor or CompositeTransportRole.LanHost or CompositeTransportRole.LanClient))
            throw new ArgumentOutOfRangeException(nameof(role));
        if ((Role == CompositeTransportRole.Editor) != (role == CompositeTransportRole.Editor))
            throw new NotSupportedException("복합 전송의 Editor와 일반/LAN 역할 간 재결합 불가");
        if (players.Length != 1620) throw new ArgumentException("재결합의 실제 Player9 누락", nameof(players));
        if (hooks.Now is null || hooks.Record is null || hooks.Terminate is null || hooks.Close is null || hooks.Release is null) throw new ArgumentException("재결합의 실제 분배 장치 누락", nameof(hooks));
        if (ConnectionCallbackActive()) throw new InvalidOperationException("다른 Session 콜백 복귀 전 전송 재인계 금지");

        if (role == CompositeTransportRole.Editor)
        {
            _editor!.RebindHooks(hooks);
            _server = server;
            Role = role;
            _globalsLifetime = globalsLifetime;
            return;
        }

        LocalTcpTransport? createdTcp = null;
        LocalMissionTransport? createdInternal = null;
        try
        {
            if (role is (CompositeTransportRole.LanHost or CompositeTransportRole.InternalMission) && _internal is null)
                createdInternal = new(players, server, hooks, Registry, Dispatch.Registrations);
            if (role is (CompositeTransportRole.LanHost or CompositeTransportRole.LanClient) && CurrentTcp is null)
            {
                createdTcp = new LocalTcpTransport(hooks.Now);
                createdTcp.BindSourcePin(Pin);
                createdTcp.BindNativeRegistry(Registry);
                if (hooks.Delay is { } delay) createdTcp.BindPacketDelay(delay);
            }

            _internal?.RebindHooks(hooks);
            RawPacketDispatch? nextDispatch = (createdInternal ?? _internal)?.Dispatch;
            if (nextDispatch is null)
            {
                _nativeDispatch = new(OriginalEdition.Patch1078, hooks, Dispatch.Registrations);
                nextDispatch = _nativeDispatch;
            }
            (createdTcp ?? CurrentTcp)?.BindPacketReceiver(nextDispatch);
            _native?.Udp.BindPacketReceiver(nextDispatch);
        }
        catch
        {
            createdTcp?.Dispose();
            createdInternal?.Dispose();
            throw;
        }

        if (createdTcp is not null) _tcp = createdTcp;
        if (createdInternal is not null) { _internal = createdInternal; _nativeDispatch = null; }
        _server = server;
        Role = role;
        _globalsLifetime = globalsLifetime;
    }
    /// <summary>최종 수명 뒤 실제 내부/Editor/단독 TCP 큐와 메타 전체 대여를 반납한다. Native 방 종료와 구별한다.</summary>
    private void ReleaseDevice()
    {
        try
        {
            _internal?.Dispose();
            if (_editorPin is null) _editor?.Dispose();
            _tcp?.Dispose();
        }
        finally
        {
            _editorPin?.Dispose(); _editorPin = null;
            _nativePin?.Dispose(); _nativePin = null;
            _released = true;
            GC.KeepAlive(_globalsLifetime);
        }
    }
    /// <summary>retired 노드도 같은 실제 TCP/UDP/내부/Editor 물리 주소로 식별한다.</summary>
    public bool OwnsConnection(PacketConnection connection) => _internal?.OwnsConnection(connection) == true
        || _editor?.OwnsConnection(connection) == true || _native?.OwnsConnection(connection) == true || _tcp?.OwnsConnection(connection) == true;
    /// <summary>현재 token을 다시 읽고 0없음·1내부·2TCP·3UDP·4이전 Source·5Editor를 원문 우선순위로 선택한다.</summary>
    private int Select(int id) => RawTransportPolling.CurrentTransportToken(Registry, id) == 0 ? 0
        : CurrentTcp?.Connection(id) is not null ? 2 : _native?.Udp.Connection(id) is not null ? 3
        : _internal?.Connection(id) is not null ? 1 : _editor?.Connection(id) is not null ? 5 : 4;
    /// <summary>실제 서버 권한(또는 Editor 열기)으로 TCP listener를 먼저 유지/개방하고 내부 listener 또는 Editor 끝을 연다.</summary>
    public void Serve(uint port)
    {
        using var pin = Pin();
        if (Role == CompositeTransportRole.Editor) { _editor!.Open(port); return; }
        if (!_server()) throw new InvalidOperationException("서버 권한 없는 내부 listener 요청");
        if (CurrentTcp is not null) ListenLan(port);
        if (_internal is null)
        {
            var players = Dispatch.Hooks.Players?.Invoke() ?? throw new InvalidOperationException("LAN client host 승격의 Player9 누락");
            PromoteToLanHost(players, _server, Dispatch.Hooks, _globalsLifetime);
        }
        uint internalPort = port == 0 && CurrentTcp is { } tcp && tcp.ListeningPort() != 0 ? tcp.ListeningPort() : port;
        if (!_internal!.IsOpen()) _internal.Open("127.0.0.1", internalPort, false);
    }
    /// <summary>실제 LAN TCP의 기존 listener를 유지하고 없을 때만 동시 접속용 listener를 연다. 서버 권한은 쓰지 않는다.</summary>
    public void ListenLan(uint port, string bindAddress = "0.0.0.0")
    {
        using var pin = Pin(); LocalTcpTransport tcp = CurrentTcp ?? throw new InvalidOperationException("LAN listener의 실제 TCP 미연결");
        if (!tcp.IsListening()) tcp.Listen(port, bindAddress);
    }
    /// <summary>현재 실제20바이트 계약 뒤 LAN client는 같은 TCP9에 접속하고 host/내부는 실제 자기 Client9를 연결한다.</summary>
    public void Connect(ReadOnlyMemory<byte> address, uint port)
    {
        using var pin = Pin(); if (address.Length != 20) throw new ArgumentOutOfRangeException(nameof(address), "현재 State8 주소20바이트 누락");
        if (Role == CompositeTransportRole.LanClient) { _ = CurrentTcp!.Connect(address, port, 9); return; }
        if (Role == CompositeTransportRole.Editor) throw new InvalidOperationException("Editor 내부 끝은 Open에서 생성되며 Login Connect가 없습니다");
        InternalTransport.Connect();
    }
    /// <summary>문자열 재접속은 LAN client의 실제 TCP9 또는 host/내부의 같은 내부 끝을 선택한다.</summary>
    public void ConnectPeerText(string address, uint port)
    {
        using var pin = Pin();
        if (Role == CompositeTransportRole.LanClient) { _ = CurrentTcp!.ConnectPeerText(address, port, 9); return; }
        if (Role == CompositeTransportRole.Editor) throw new InvalidOperationException("Editor 전송에 재접속 Login 경로 없음");
        InternalTransport.Connect();
    }
    /// <summary>현재 수락된 자기 노드만 같은 실제 backend에서 소유자에게 재배치한다.</summary>
    public void Assign(int pending, int owner)
    {
        using var pin = Pin();
        switch (Select(pending))
        {
            case 1: InternalTransport.AssignConnection(pending, owner); break;
            case 2: CurrentTcp!.AssignConnection(pending, owner, _server()); break;
            case 5: _editor!.AssignConnection(pending, owner); break;
            default: throw new InvalidOperationException("현재 accepted 노드 없는 복합 전송 재배치");
        }
    }
    /// <summary>현재 선택한 등록값과 실제 호출자 버퍼 소유자를 전체 송신 동안 유지한다.</summary>
    public bool Send(int target, ReadOnlyMemory<byte> packet)
    {
        using var pin = Pin(); int selected = Select(target); if (selected == 0) return false;
        if (packet.Length < 4) throw new ArgumentOutOfRangeException(nameof(packet), "복합 송신의 원문 헤더 부족"); using IDisposable? sessionPin = Dispatch.Registration(packet.Span[1]).Pin();
        return selected switch { 1 => InternalTransport.Send(target, packet), 2 => CurrentTcp!.Send(target, packet.Span),
            3 => _native!.Udp.Send(packet.Span), 5 => _editor!.Send(target, packet),
            _ => throw new InvalidOperationException("복합 전송이 소유하지 않은 현재 송신 노드") };
    }
    /// <summary>같은 mutable 예약의 observer1은 실제 backend가 한 번만 실행한다.</summary>
    public bool SendMutable(int target, Memory<byte> packet)
    {
        using var pin = Pin(); int selected = Select(target); if (selected == 0) return false;
        if (packet.Length < 4) throw new ArgumentOutOfRangeException(nameof(packet), "복합 mutable 송신의 원문 헤더 부족"); using IDisposable? sessionPin = Dispatch.Registration(packet.Span[1]).Pin();
        return selected switch { 1 => InternalTransport.SendMutable(target, packet), 2 => CurrentTcp!.SendMutable(target, packet),
            3 => _native!.Udp.SendMutable(packet), 5 => _editor!.SendMutable(target, packet),
            _ => throw new InvalidOperationException("복합 전송이 소유하지 않은 현재 mutable 송신 노드") };
    }
    /// <summary>004e2920의 현재 정상0..21을 순회하며 이전 Source도 같은 실제 가상flush를 호출한다.</summary>
    public void Flush()
    {
        using var pin = Pin();
        // 각 callback 뒤 다음ID의 현재 token을 다시 조회한다.
        for (int id = 0; id < 22; id++)
        {
            int selected = Select(id);
            if (selected == 1) InternalTransport.FlushOne(id); else if (selected == 2) CurrentTcp!.FlushOne(id);
            else if (selected == 5) _editor!.FlushOne(id);
            else if (selected == 4) Registry.FlushDirect(RawTransportPolling.CurrentTransportToken(Registry, id));
        }
    }
    /// <summary>현재ID의 실제 backend 한 프레임만 소비하고 이전 Source도 등록 장치를 사용한다.</summary>
    private TransportPollResult ReceiveOne(int id)
    {
        int selected = Select(id); if (selected == 0) return default; if (selected == 1) return InternalTransport.ReceiveOne(id);
        if (selected is 2 or 3)
        {
            var result = selected == 2 ? CurrentTcp!.ReceiveOne(id) : _native!.Udp.ReceiveOne(id);
            return new(result.Consumed != 0, result.Again);
        }
        if (selected == 5) return _editor!.ReceiveOne(id);
        uint token = RawTransportPolling.CurrentTransportToken(Registry, id); if (Registry.Owns(token)) return Registry.ReceiveDirect(token);
        throw new InvalidOperationException($"복합 전송의 현재 노드 장치 누락: id={id} token={token}");
    }
    /// <summary>실제 listener 수락 뒤 pending각1회·정상ID별 반복을 단 한 번 조립한다.</summary>
    public int Poll()
    {
        using var pin = Pin(); if (_polling) throw new InvalidOperationException("복합 전송 Poll 중첩 호출"); _polling = true;
        bool localBegun = false, editorBegun = false, tcpBegun = false, udpBegun = false; int count = 0; Exception? failure = null;
        try
        {
            if (CurrentTcp is { } tcp) { tcp.BeginPoll(); tcpBegun = true; }
            if (_native is not null) { _native.Udp.BeginPoll(); udpBegun = true; }
            if (_internal is not null) { _internal.BeginPoll(); localBegun = true; _internal.AcceptPending(); }
            if (_editor is not null) { _editor.BeginPoll(); editorBegun = true; _editor.AcceptPending(); }
            CurrentTcp?.AcceptPending();
            // 콜백 중 client→host 승격으로 지연 생성된 내부 끝도 현재 ID 수신 전 외곽 Poll 대여를 시작한다.
            void BeginLateLocal() { if (_internal is not null && !localBegun) { _internal.BeginPoll(); localBegun = true; } }
            // 원문 pending-1..-31을 각각 한 번 소비한다.
            for (int id = -1; id > -32; id--) { BeginLateLocal(); if (ReceiveOne(id).Consumed) count++; }
            // 정상0..21은 callback의 재배치/반납 뒤 같은 현재ID를 다시 읽는다.
            for (int id = 0; id < 22; id++)
            {
                // 실제 하위가 again을 반환한 동안만 같은ID를 이어간다.
                for (;;) { BeginLateLocal(); TransportPollResult result = ReceiveOne(id); if (result.Consumed) count++; if (!result.Again) break; }
            }
        }
        catch (Exception exception) { failure = exception; }
        finally
        {
            // 수신 실패와 첫 정리 실패를 보존하면서 모든 실제 backend 대여를 반납한다.
            if (editorBegun) FinishPoll(_editor!.EndPoll, ref failure);
            if (localBegun) FinishPoll(InternalTransport.EndPoll, ref failure);
            if (tcpBegun) FinishPoll(CurrentTcp!.EndPoll, ref failure);
            if (udpBegun) FinishPoll(_native!.Udp.EndPoll, ref failure);
            _polling = false;
        }
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        return count;
    }
    /// <summary>모든 backend 반납을 시도할 수 있도록 현재 첫 실패를 보존한다.</summary>
    private static void FinishPoll(Action finish, ref Exception? failure)
    {
        try { finish(); } catch (Exception exception) { failure ??= exception; }
    }
    /// <summary>현재 Registry의 실제 close/free 부모를 사용한다.</summary>
    public void Close(int id) { using var pin = Pin(); Registry.Disconnect(id); }
    /// <summary>자기 실제 정상/pending 노드와 listener만 닫고 다른 Source 표는 보존한다.</summary>
    public void CloseRoom()
    {
        using var pin = Pin();
        // 현재 자기 정상 노드만 번호순으로 종료한다.
        for (int id = 0; id < 22; id++) if (Select(id) is 1 or 2 or 3 or 5) Registry.Disconnect(id);
        // 현재 자기 pending만 번호순으로 종료한다.
        for (int id = -1; id > -32; id--) if (Select(id) is 1 or 2 or 3 or 5) Registry.Disconnect(id);
        CurrentTcp?.CloseAll(); _internal?.CloseAll(); _editor?.CloseListener(); _native?.Udp.Close();
    }
    /// <summary>새 실제 TCP가 소켓을 열기 전에 MOD 입장 정책을 전한다.</summary>
    /// <param name="policy">새 연결이 따를 정책이다.</param>
    /// <remarks>근거: cpppj CompositeMissionTransport::SetModAdmission. 2026-12-25 DN 2.457(MOD-5b2)에서 추가했다.</remarks>
    public void SetModAdmission(ModLanAdmissionPolicy policy) => (CurrentTcp ?? throw new InvalidOperationException("MOD 입장에는 실제 TCP 전송이 필요하다")).SetModAdmission(policy);
    /// <summary>같은 현재 자기 노드만 반환하며 다른 Source를 자기 노드로 가장하지 않는다.</summary>
    public PacketConnection? Connection(int id) => Select(id) switch { 0 => null, 1 => InternalTransport.Connection(id),
        2 => CurrentTcp!.Connection(id), 3 => _native!.Udp.Connection(id), 5 => _editor!.Connection(id),
        _ => throw new InvalidOperationException("다른 Source의 연결 주소 조회") };
    /// <summary>객체 존재만 읽으며 Ready/Player 성공을 쓰지 않는다.</summary>
    public bool Exists(int id) => Connection(id) is not null;
    /// <summary>현재 내부/TCP/UDP/Editor 끝의 상대 종료/닫힘을 실제 backend에서 조회한다.</summary>
    public bool IsOpen(int id) => Select(id) switch { 0 => false, 1 => InternalTransport.ConnectionOpen(id),
        2 => CurrentTcp!.IsOpen(id), 3 => _native!.Udp.IsOpen(id),
        5 => _editor!.Connection(id) is { } node && (node.Flags & 0x40u) == 0,
        _ => throw new InvalidOperationException("다른 Source의 open 조회") };
    /// <summary>현재 내부/TCP/UDP/Editor 접속 완료/진행 값을 읽으며 buffered비트를 성공으로 쓰지 않는다.</summary>
    public int Status(int id) => Select(id) switch { 0 => 0, 1 => InternalTransport.ConnectionStatus(id),
        2 => CurrentTcp!.AdmissionStatus(id), 3 => _native!.Udp.Status(id), 5 => IsOpen(id) ? 1 : 0,
        _ => throw new InvalidOperationException("다른 Source의 status 조회") };
    /// <summary>같은 현재 노드의 전체20바이트 주소를 반환한다.</summary>
    public byte[] Address(int id) { _ = Connection(id); return Registry.Address(id); }
    /// <summary>같은 실제 Session/World owner를 등록표가 약하게 빌리게 한다.</summary>
    public PacketRegistrationLease BindSession(object owner) => Dispatch.Registrations.BindSession(owner);
    /// <summary>반납 중인 이전 Session의 실제 callback도 포함한다.</summary>
    public bool ConnectionCallbackActive() => Dispatch.Registrations.ConnectionCallbackActive();
    /// <summary>외부 Source 소유권만 반납한다. 등록 노드/호출 대여가 남으면 최종 반납을 미룬다.</summary>
    public void Dispose() => _lifetime.Dispose();
}
