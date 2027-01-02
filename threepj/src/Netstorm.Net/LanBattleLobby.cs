using Netstorm.Core.Original;

// 종료된 공식 매칭 서버 대신 로컬 TCP 대기실에서 실제 참가자 명단을 합의한다.
// 근거: cpppj src/client/LanBattleLobby.h·cpp다. 유선 형식(NRL1 포장·원문 Zone1a/71바이트 명단)이 같아
// cpppj 주최자에게 dotnetpj가 참가할 수 있다. 2026-12-23 DN 2.396에서 추가했다.
namespace Netstorm.Net;

/// <summary>합의한 명단의 한 참가자다.</summary>
/// <param name="Slot">원문 Zone의 0~7 번호다. 실제 Player는 전투 설치에서 slot+1로 만든다.</param>
/// <param name="Subscriber">현재 Fort에서 읽은 실제 구독자 ID다.</param>
/// <param name="Name">원문 표시 부호화의 1~31바이트 이름이다.</param>
/// <param name="Address">"IPv4:게임포트" 29바이트 이내 문자열이다. 주최자 자신은 빈 문자열이다.</param>
public sealed record LanLobbyParticipant(byte Slot, uint Subscriber, byte[] Name, string Address);

/// <summary>대기실 합의와 시작 확인이 끝난 뒤 전투 설치에 넘기는 요청이다.</summary>
public sealed class LanLobbyBattle
{
    /// <summary>이 대기실에서의 역할이며 Native 서버 권한 값을 대신하지 않는다.</summary>
    public required bool Host { get; init; }

    /// <summary>주최자만 가지는 실제 명단의 Zone 1a 이미지다. 참가자는 빈 배열이다.</summary>
    public byte[] Zone { get; init; } = [];

    /// <summary>참가자가 실제 접속한 주최자의 20바이트 주소다. 주최자는 빈 배열이다.</summary>
    public byte[] ServerAddress { get; init; } = [];

    /// <summary>주최자의 게임 접속 포트다.</summary>
    public required uint GamePort { get; init; }

    /// <summary>입장과 Zone 명단이 함께 가리키는 전투 식별자다.</summary>
    public required uint BattleId { get; init; }

    /// <summary>시작 명단 전체의 광고 listen 포트다.</summary>
    public required LanBattleRoutes Routes { get; init; }

    /// <summary>대기실을 열 때 고정한 모드 구성이다. 모드를 쓰지 않는 실행이면 null이다(2026-12-25 DN 2.457 MOD-5b2).</summary>
    public ModLanConfig? Mods { get; init; }
}

/// <summary>별도 로컬 대기실 포트에서 TCP 접속과 명단·시작 확인만 처리한다. 게임 World는 만들지 않는다.</summary>
/// <remarks>
/// 사용법: <see cref="Host"/> 또는 <see cref="Join"/>으로 연 뒤 매 프레임 <see cref="Poll"/>을 부르고,
/// 주최자는 <see cref="Start"/>로 명단을 고정한다. <see cref="TakeBattle"/>가 값을 주면 <see cref="Dispose"/>하고 전투를 설치한다.
/// 2026-12-23 DN 2.396에서 추가했고, 2026-12-25 DN 2.457(MOD-5b2)에서 양쪽의 모드 구성을 참가 요청 앞에서 비교하게 했다.
/// </remarks>
public sealed class LanBattleLobby : IDisposable
{
    /// <summary>대기실 포트에서만 쓰는 패킷 종류다. 게임 전송의 등록표는 바꾸지 않는다.</summary>
    private const byte LobbyType = 0x87;

    /// <summary>원문 4바이트 프레임 뒤의 서명 4·명령 1·게임 포트 2바이트를 합친 폭이다.</summary>
    private const int Envelope = 11;

    /// <summary>Zone 1a의 머리 폭과 참가자 한 명의 폭이다.</summary>
    private const int ZoneHead = 15, ZoneClient = 71;

    /// <summary>대기실 제어 명령이다. 원문 게임 명령과 섞이지 않는다.</summary>
    private enum Command : byte
    {
        /// <summary>참가 요청이다.</summary>
        Join = 1,

        /// <summary>현재 명단이다.</summary>
        Roster,

        /// <summary>고정한 시작 명단이다.</summary>
        Start,

        /// <summary>시작 확인이다.</summary>
        Acknowledge,

        /// <summary>거부 사유다.</summary>
        Reject,
    }

    /// <summary>게임과 다른 대기실 전용 연결표다.</summary>
    private readonly RawConnectionRegistry _registry = new();

    /// <summary>실제 벽 시각(초)이다. 게임 정지와 무관하다.</summary>
    private readonly Func<double> _now;

    /// <summary>읽기만 하는 Player 9칸 자료다.</summary>
    private readonly Func<ReadOnlyMemory<byte>> _players;

    /// <summary>원격 슬롯에서 현재 TCP 노드 토큰을 찾는다.</summary>
    private readonly SortedDictionary<byte, uint> _tokens = [];

    /// <summary>가입한 노드의 광고 포트다. 뒤 제어에서도 바뀌면 안 된다.</summary>
    private readonly Dictionary<uint, uint> _peerGamePorts = [];

    /// <summary>시작 확인을 보낸 원격 슬롯이다.</summary>
    private readonly HashSet<byte> _acknowledged = [];

    /// <summary>거부 사유를 다 보낸 뒤 닫을 대기 연결 토큰이다.</summary>
    private readonly HashSet<uint> _rejecting = [];

    /// <summary>아직 Join하지 않은 대기 연결을 처음 본 시각이다.</summary>
    private readonly Dictionary<uint, double> _pendingSince = [];

    /// <summary>현재 합의한 명단이다.</summary>
    private readonly List<LanLobbyParticipant> _participants = [];

    /// <summary>대기실 전용 TCP 전송이다.</summary>
    private LocalTcpTransport? _tcp;

    /// <summary>제어 단계 표시다. 게임의 Ready/loaded와는 별개다.</summary>
    private bool _host, _open, _starting, _joinSent, _ackSent, _ready, _taken;

    /// <summary>현재 Fort ID, 자기 listen 광고 포트, 주최자가 고른 Zone 식별자다.</summary>
    private uint _subscriber, _gamePort, _zoneId;

    /// <summary>참가자가 처음 제어에서 알게 된 주최자의 게임 포트다.</summary>
    private uint? _hostGamePort;

    /// <summary>참가자가 실제 접속했을 때 보존한 주최자 주소다. 주최자가 제어 연결을 닫아도 남는다.</summary>
    private byte[] _serverAddress = [];

    /// <summary>시작할 때 고정한 Zone 이미지다.</summary>
    private byte[] _frozenZone = [];

    /// <summary>시작할 때 고정한 광고 포트 목록이다.</summary>
    private LanBattleRoutes? _frozenRoutes;

    /// <summary>자기 이름 바이트다.</summary>
    private byte[] _name = [];

    /// <summary>접속·시작 합의의 마감 시각이며 0이면 없음이다.</summary>
    private double _deadline;

    /// <summary>대기실 전체의 실패 문장이다.</summary>
    private string _error = "";

    /// <summary>주최자가 한 참가자를 거부한 원인이다. 대기실은 계속 열려 있다.</summary>
    private string _warning = "";

    /// <summary>대기실을 열 때 고정한 모드 구성이다. null이면 모드 합의를 먼저 제안하지 않는다.</summary>
    private readonly ModLanConfig? _mods;

    /// <summary>입장에서 합의한 전투 식별자다. 참가자는 명단의 식별자와 대조한다.</summary>
    private uint? _admittedBattle;

    /// <summary>장치만 연결한다. <see cref="Host"/>·<see cref="Join"/> 전에는 소켓을 만들지 않는다.</summary>
    /// <param name="wallSeconds">실제 벽 시각(초)이다.</param>
    /// <param name="players">현재 Player 9칸 1,620바이트를 읽는 장치다.</param>
    /// <param name="mods">이 전투에 고정할 모드 구성이다. 모드가 없어도 빈 구성을 넘긴다. 모드를 아예 쓰지 않는 실행이면 null이다.</param>
    public LanBattleLobby(Func<double> wallSeconds, Func<ReadOnlyMemory<byte>> players, ModLanConfig? mods = null)
    {
        ArgumentNullException.ThrowIfNull(wallSeconds);
        ArgumentNullException.ThrowIfNull(players);
        _now = wallSeconds;
        _players = players;
        _mods = mods;
    }

    /// <summary>대기실 역할이 주최자인지 읽는다.</summary>
    public bool IsHost => _host;

    /// <summary>명단을 고정하고 시작 확인을 기다리는지 읽는다.</summary>
    public bool Starting => _starting;

    /// <summary>대기실 전체가 실패했는지 읽는다.</summary>
    public bool Failed => _error.Length != 0;

    /// <summary>접속·가입·시간 초과 같은 실제 실패 문장이다. 주최자는 한 참가자를 거부한 원인도 여기서 읽는다. 없으면 빈 문자열이다.</summary>
    public string Error => _error.Length != 0 ? _error : _warning;

    /// <summary>현재 합의한 명단이다.</summary>
    public IReadOnlyList<LanLobbyParticipant> Participants => _participants;

    /// <summary>자기 한 명으로 대기실을 열고 원격 참가를 기다린다.</summary>
    /// <param name="subscriber">자기 Fort ID다.</param>
    /// <param name="name">원문 표시 부호화 이름이다.</param>
    /// <param name="lobbyPort">대기실 listen 포트다.</param>
    /// <param name="gamePort">게임 listen 포트다. 대기실 포트와 달라야 한다.</param>
    /// <param name="zoneId">주최자가 고르는 전투 식별자다.</param>
    public void Host(uint subscriber, ReadOnlySpan<byte> name, uint lobbyPort, uint gamePort, uint zoneId)
    {
        CheckName(name);
        CheckPorts(lobbyPort, gamePort);
        if (subscriber == 0) throw new ArgumentException("LAN 주최자의 Fort ID는 0일 수 없다", nameof(subscriber));
        if (_tcp is not null || _open) throw new InvalidOperationException("LAN 대기실은 새 객체로 열어야 한다");
        _host = true;
        _subscriber = subscriber;
        _name = name.ToArray();
        _gamePort = gamePort;
        _zoneId = zoneId;
        Prepare();
        _participants.Add(new(0, subscriber, _name, ""));
        _tcp!.Listen(lobbyPort);
    }

    /// <summary>주최자의 대기실에 접속한다. TCP 접속이 끝난 뒤의 Poll에서 참가 요청을 보낸다.</summary>
    /// <param name="subscriber">자기 Fort ID다.</param>
    /// <param name="name">원문 표시 부호화 이름이다.</param>
    /// <param name="address">주최자의 사설·루프백·링크 로컬 IPv4 주소다.</param>
    /// <param name="lobbyPort">주최자의 대기실 포트다.</param>
    /// <param name="gamePort">자기 게임 listen 포트다.</param>
    public void Join(uint subscriber, ReadOnlySpan<byte> name, string address, uint lobbyPort, uint gamePort)
    {
        CheckName(name);
        CheckPorts(lobbyPort, gamePort);
        if (subscriber == 0) throw new ArgumentException("LAN 참가자의 Fort ID는 0일 수 없다", nameof(subscriber));
        if (_tcp is not null || _open) throw new InvalidOperationException("LAN 대기실은 새 객체로 열어야 한다");
        _subscriber = subscriber;
        _name = name.ToArray();
        _gamePort = gamePort;
        Prepare();
        _deadline = _now() + 30.0;
        // 즉시 실패는 다음 Poll의 연결 상태 판정이 문장으로 남긴다.
        _ = _tcp!.Connect(address, lobbyPort, 9);
    }

    /// <summary>주최자가 현재 명단을 고정하고 모든 참가자의 시작 확인을 기다린다.</summary>
    public void Start()
    {
        if (!_open || !_host || _starting || Failed) throw new InvalidOperationException("LAN 시작은 정상인 주최 대기실에서만 한다");
        _frozenZone = Zone();
        _frozenRoutes = FreezeRoutes();
        _starting = true;
        _deadline = _now() + 20.0;
        // 현재 실제 가입한 원격 연결에만 고정 명단을 보낸다.
        foreach (uint token in _tokens.Values) Send(token, Command.Start, _frozenZone);
    }

    /// <summary>TCP 송수신·명단·시간 초과만 처리한다. World 전환은 하지 않는다.</summary>
    public void Poll()
    {
        if (!_open || Failed || _taken) return;
        LocalTcpTransport tcp = _tcp!;
        tcp.Flush();
        _ = tcp.Poll();
        if (_host)
        {
            RetireDisconnected();
            uint[] pending = _registry.Cleanup().Pending;
            double now = _now();
            // 접속만 하고 참가하지 않는 대기 연결은 30초 뒤 닫는다.
            for (int index = 1; index < pending.Length; ++index)
            {
                uint token = pending[index];
                if (token == 0) continue;
                if (!_pendingSince.TryGetValue(token, out double since)) _pendingSince[token] = since = now;
                if (since + 30.0 <= now) tcp.Close(-index);
            }
            // 반납한 연결의 시각 기록을 지운다.
            foreach (uint token in _pendingSince.Keys.Where(token => !_registry.Owns(token)).ToArray()) _pendingSince.Remove(token);
        }
        else if (tcp.Status(9) < 0 || !tcp.IsOpen(9))
        {
            if (!_ackSent && !Failed) _error = "LAN 대기실 서버 연결이 끊겼습니다.";
        }
        else if (!_joinSent && tcp.AdmissionStatus(9) == 1 && tcp.Connection(9) is { } connection)
        {
            _serverAddress = tcp.Address(9);
            var payload = new byte[36];
            Put(payload, 0, _subscriber, 4);
            _name.CopyTo(payload, 4);
            Send(_registry.TokenFor(connection), Command.Join, payload);
            _joinSent = true;
        }

        tcp.Flush();
        if (tcp.QueuedBytes() == 0)
        {
            // 사유가 OS 송신 큐로 넘어간 뒤에만 거부한 연결을 닫는다.
            foreach (uint token in _rejecting)
                if (_registry.Owns(token)) tcp.Close(unchecked((int)_registry.Node(token).Sender));
            _rejecting.Clear();
            if (_starting && !Failed && (_host ? _acknowledged.Count == _tokens.Count : _ackSent)) _ready = true;
        }

        if (!_ready && _deadline != 0.0 && _deadline <= _now()) _error = "LAN 대기실 연결 또는 시작 확인 시간이 초과됐습니다.";
    }

    /// <summary>확인과 송신 배출이 끝난 전투 요청을 한 번만 준다. 아직이면 null이다.</summary>
    public LanLobbyBattle? TakeBattle()
    {
        if (!_ready || _taken || Failed) return null;
        if ((!_host && _hostGamePort is null) || _frozenRoutes is null) throw new InvalidOperationException("LAN 시작의 주최 포트·경로 없음");
        _taken = true;
        return new()
        {
            Host = _host,
            GamePort = _host ? _gamePort : _hostGamePort!.Value,
            BattleId = _zoneId,
            Routes = _frozenRoutes,
            Zone = _host ? _frozenZone : [],
            ServerAddress = _host ? [] : _serverAddress,
            Mods = _mods,
        };
    }

    /// <summary>자기 대기실 소켓과 연결표만 닫는다. 게임 상태는 바꾸지 않는다.</summary>
    public void Dispose()
    {
        _open = false;
        LocalTcpTransport? tcp = _tcp;
        _tcp = null;
        if (tcp is null) return;
        try { tcp.CloseAll(); }
        finally { tcp.Dispose(); }
    }

    /// <summary>전송·분배기를 대기실 전용 연결표에 묶고 제어 패킷만 등록한다.</summary>
    private void Prepare()
    {
        var tcp = new LocalTcpTransport(() => unchecked((uint)_now()));
        try
        {
            tcp.BindNativeRegistry(_registry);
            var hooks = new PacketDispatchHooks
            {
                Now = () => unchecked((uint)_now()),
                Players = _players,
                Record = static (_, _, _) => { },
                // 종료·닫기·반납은 BindPacketReceiver가 같은 TCP 노드의 장치로 바꾼다.
                Terminate = static _ => { },
                Close = static _ => { },
                Release = static _ => { },
            };
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, hooks);
            dispatch.Observe(LobbyType, null);
            dispatch.Version(LobbyType, 1, 0);
            dispatch.RequireLength(LobbyType, 0xffff);
            dispatch.Register(LobbyType, (_, connection, bytes) =>
            {
                // 잘못된 외부 제어 입력만 그 연결에서 거부한다. 메모리·장치 실패는 숨기지 않는다.
                try { Receive(connection, bytes.Span); }
                catch (ArgumentException)
                {
                    if (!_host) _error = "LAN 대기실 서버의 명단/제어 형식이 잘못됐습니다.";
                    _tcp?.Close(unchecked((int)connection.Sender));
                }
            });
            tcp.BindPacketReceiver(dispatch);
            // 참가 요청 앞에서 모드 목록 차이를 거부한다. 모드가 없는 실행도 cpppj 참가자의 빈 선언에는 답한다.
            ModLanConfig config = _mods ?? ModLanConfig.Make([]);
            tcp.SetModAdmission(new()
            {
                Offer = _ => new(config, _zoneId, 0),
                Rules = _ => new(VerifyBattle: false, VerifySeed: false, SendEmptyProfile: _mods is not null),
                Accepted = (_, offer) => { _admittedBattle = offer.BattleId; _warning = ""; },
                Rejected = (_, cause) => { if (_host) _warning = cause.ToString(); else _error = cause.ToString(); },
            });
        }
        catch
        {
            tcp.Dispose();
            throw;
        }

        _tcp = tcp;
        _open = true;
    }

    /// <summary>역할과 단계에 맞는 제어 프레임만 소비한다. 그 밖은 그 연결을 닫는다.</summary>
    private void Receive(PacketConnection connection, ReadOnlySpan<byte> bytes)
    {
        LocalTcpTransport tcp = _tcp!;
        uint token = _registry.TokenFor(connection);
        int id = unchecked((int)connection.Sender);
        // 이미 거부한 대기 연결의 추가 입력은 버리고 사유 송신 완료만 기다린다.
        if (_rejecting.Contains(token)) return;
        if (bytes.Length < Envelope || bytes[4] != 'N' || bytes[5] != 'R' || bytes[6] != 'L' || bytes[7] != '1' || Read(bytes, 9, 2) == 0)
        {
            tcp.Close(id);
            return;
        }

        var command = (Command)bytes[8];
        ReadOnlySpan<byte> payload = bytes[Envelope..];
        uint advertised = Read(bytes, 9, 2);
        if (_host && command == Command.Join)
        {
            if (_starting || id >= 0 || payload.Length != 36)
            {
                tcp.Close(id);
                return;
            }

            uint incoming = Read(payload, 0);
            byte[] incomingName = Text(payload, 4, 32);
            CheckName(incomingName);
            bool duplicate = _participants.Any(participant => participant.Subscriber == incoming);
            if (incoming == 0 || duplicate || _participants.Count >= 8)
            {
                string reason = duplicate ? "동일한 Fort ID가 이미 참가했습니다." : "대기실이 가득 찼거나 Fort ID가 잘못됐습니다.";
                Send(token, Command.Reject, [.. System.Text.Encoding.UTF8.GetBytes(reason), 0]);
                _rejecting.Add(token);
                return;
            }

            byte slot = 1;
            // 0~7 중 실제 빈 슬롯만 고른다.
            while (_participants.Any(participant => participant.Slot == slot)) ++slot;
            tcp.AssignConnection(id, slot + 1);
            _participants.Add(new(slot, incoming, incomingName, Peer(connection.Address, advertised)));
            _tokens.Add(slot, token);
            _peerGamePorts.Add(token, advertised);
            _pendingSince.Remove(token);
            Publish();
            return;
        }

        if (_host && (!_peerGamePorts.TryGetValue(token, out uint joined) || joined != advertised))
        {
            // 가입 뒤 다른 광고 포트를 말하는 제어는 같은 명단의 확인으로 받지 않는다.
            tcp.Close(id);
            return;
        }

        if (_host && command == Command.Acknowledge && _starting && payload.Length == 4 && Read(payload, 0) == _zoneId)
        {
            // 그 연결의 고정 슬롯만 확인 처리한다.
            foreach ((byte slot, uint current) in _tokens)
                if (current == token) _acknowledged.Add(slot);
            return;
        }

        if (!_host && id == 9)
        {
            if (_hostGamePort is { } known && known != advertised) throw new ArgumentException("LAN 주최 게임 포트가 명단 뒤에 바뀌었다");
            _hostGamePort = advertised;
            if (command == Command.Reject)
            {
                _error = System.Text.Encoding.UTF8.GetString(Text(payload, 0, payload.Length));
                return;
            }

            if (command == Command.Roster && !_starting)
            {
                ReadZone(payload);
                _deadline = 0;
                return;
            }

            if (command == Command.Start && !_starting)
            {
                ReadZone(payload);
                _frozenRoutes = FreezeRoutes();
                _starting = true;
                _frozenZone = payload.ToArray();
                var ack = new byte[4];
                Put(ack, 0, _zoneId, 4);
                Send(token, Command.Acknowledge, ack);
                _ackSent = true;
                _deadline = _now() + 20.0;
                return;
            }
        }

        // 다른 역할·시점의 제어 프레임은 게임 분배기로 넘기지 않고 닫는다.
        tcp.Close(id);
    }

    /// <summary>끊긴 참가자를 대기 중에는 명단에서 빼고, 시작 중에는 실패로 남긴다.</summary>
    private void RetireDisconnected()
    {
        bool changed = false;
        // 현재 토큰의 OS 닫힘 상태를 다시 읽는다.
        foreach ((byte slot, uint token) in _tokens.ToArray())
        {
            if (_registry.Owns(token) && _tcp!.IsOpen(slot + 1)) continue;
            if (_starting)
            {
                if (!_acknowledged.Contains(slot)) _error = "시작 확인 전에 참가자 연결이 끊겼습니다.";
                continue;
            }

            _peerGamePorts.Remove(token);
            _participants.RemoveAll(participant => participant.Slot == slot);
            _tokens.Remove(slot);
            changed = true;
        }

        if (changed) Publish();
    }

    /// <summary>가입·이탈 뒤의 명단을 연결된 모든 참가자에게 보낸다.</summary>
    private void Publish()
    {
        byte[] zone = Zone();
        // 현재 원격 슬롯만 순회한다.
        foreach (uint token in _tokens.Values) Send(token, Command.Roster, zone);
    }

    /// <summary>고른 노드의 송신 장치로 제어 포장을 보낸다. 게임 Player 관문은 적용하지 않는다.</summary>
    private void Send(uint token, Command command, ReadOnlySpan<byte> payload)
    {
        var bytes = new byte[Envelope + payload.Length];
        bytes[0] = 1;
        bytes[1] = LobbyType;
        Put(bytes, 2, (uint)bytes.Length, 2);
        "NRL1"u8.CopyTo(bytes.AsSpan(4));
        bytes[8] = (byte)command;
        Put(bytes, 9, _gamePort, 2);
        payload.CopyTo(bytes.AsSpan(Envelope));
        _registry.SendDirect(token, bytes);
    }

    /// <summary>현재 명단을 원문 Zone 1a의 실제 가변 길이로 쓴다.</summary>
    private byte[] Zone()
    {
        if (_participants.Count is < 1 or > 8) throw new InvalidOperationException("LAN Zone 참가자는 1~8명이다");
        var bytes = new byte[ZoneHead + _participants.Count * ZoneClient];
        bytes.AsSpan().Fill(0xff);
        bytes[0] = 1;
        bytes[1] = 0x1a;
        Put(bytes, 2, (uint)bytes.Length, 2);
        // 004b4ed0의 일반 예제 Zone 정책 비트를 로컬 기본값으로 쓴다.
        Put(bytes, 4, 0xb8000112u, 4);
        Put(bytes, 8, 0, 2);
        Put(bytes, 10, _zoneId, 4);
        bytes[14] = (byte)_participants.Count;
        // 가입 순서의 슬롯·ID·이름·주소만 원문 71바이트에 쓴다.
        for (int index = 0; index < _participants.Count; ++index)
        {
            LanLobbyParticipant participant = _participants[index];
            int at = ZoneHead + index * ZoneClient;
            bytes[at] = participant.Slot;
            Put(bytes, at + 1, participant.Subscriber, 4);
            Put(bytes, at + 5, 0, 4);
            Copy(bytes, at + 9, 32, participant.Name);
            Copy(bytes, at + 41, 30, System.Text.Encoding.ASCII.GetBytes(participant.Address));
        }

        return bytes;
    }

    /// <summary>원격 명단의 폭·개수·고유성·자기 등록을 확인하고 명단을 바꾼다.</summary>
    private void ReadZone(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < ZoneHead || bytes[0] != 1 || bytes[1] != 0x1a || Read(bytes, 2, 2) != bytes.Length || bytes[14] is 0 or > 8
            || bytes.Length != ZoneHead + bytes[14] * ZoneClient)
            throw new ArgumentException("LAN 대기실 Zone 형식 오류");
        var result = new List<LanLobbyParticipant>();
        var ids = new HashSet<uint>();
        var slots = new HashSet<byte>();
        bool own = false;
        // 슬롯 번호와 구독자의 중복을 거부한다.
        for (int index = 0; index < bytes[14]; ++index)
        {
            int at = ZoneHead + index * ZoneClient;
            var participant = new LanLobbyParticipant(bytes[at], Read(bytes, at + 1), Text(bytes, at + 9, 32),
                System.Text.Encoding.ASCII.GetString(Text(bytes, at + 41, 30)));
            CheckName(participant.Name);
            if (participant.Slot >= 8 || participant.Subscriber == 0 || !ids.Add(participant.Subscriber) || !slots.Add(participant.Slot))
                throw new ArgumentException("LAN 대기실 참가자 중복·번호 오류");
            own |= participant.Subscriber == _subscriber;
            result.Add(participant);
        }

        if (!own) throw new ArgumentException("LAN 대기실 명단에 자기 구독자가 없다");
        // 모드를 합의한 전투와 다른 전투의 명단은 받지 않는다(2026-12-25 DN 2.457 MOD-5b2).
        if (_mods is not null && _admittedBattle != Read(bytes, 10)) throw new ArgumentException("LAN 대기실 합의 전투와 명단이 다르다");
        _participants.Clear();
        _participants.AddRange(result);
        _zoneId = Read(bytes, 10);
    }

    /// <summary>시작 명단 전체의 광고 listen 포트를 값 사본으로 고정한다.</summary>
    private LanBattleRoutes FreezeRoutes()
    {
        var routes = new List<(uint Subscriber, uint Port)>(_participants.Count);
        // 뒤에서 덮기 전의 광고 값만 복사한다.
        foreach (LanLobbyParticipant participant in _participants)
        {
            uint port = _gamePort;
            if (participant.Subscriber != _subscriber)
                port = participant.Slot == 0
                    ? _hostGamePort ?? throw new ArgumentException("LAN 주최 광고 포트 없음")
                    : AdvertisedPort(participant.Address);
            routes.Add((participant.Subscriber, port));
        }

        return new(routes);
    }

    /// <summary>실제 상대 IPv4와 상대가 말한 게임 포트를 원문 주소 문자열로 쓴다.</summary>
    private static string Peer(byte[] address, uint port) => $"{address[4]}.{address[5]}.{address[6]}.{address[7]}:{port}";

    /// <summary>명단 주소 문자열의 마지막 십진 포트만 읽는다.</summary>
    private static uint AdvertisedPort(string address)
    {
        int colon = address.LastIndexOf(':');
        if (colon < 0 || colon + 1 == address.Length) throw new ArgumentException("LAN 광고 포트 없음");
        uint port = 0;
        // 숫자마다 상한을 확인해 긴 문자열의 정수 감김을 막는다.
        foreach (char digit in address.AsSpan(colon + 1))
        {
            if (digit is < '0' or > '9') throw new ArgumentException("LAN 광고 포트 형식 오류");
            port = port * 10 + (uint)(digit - '0');
            if (port > 65535) throw new ArgumentException("LAN 광고 포트 범위 오류");
        }

        return port != 0 ? port : throw new ArgumentException("LAN 광고 포트가 0이다");
    }

    /// <summary>원문 이름 필드에 그대로 들어가는 1~31바이트만 받는다. 잘라 다른 사람이 되게 하지 않는다.</summary>
    private static void CheckName(ReadOnlySpan<byte> name)
    {
        bool control = false;
        // 제어 문자를 거부한다.
        foreach (byte value in name) control |= value < 32 || value == 127;
        if (name.IsEmpty || name.Length > 31 || control)
            throw new ArgumentException("LAN 이름은 제어 문자 없는 표시 부호화 기준 1~31바이트여야 합니다.", nameof(name));
    }

    /// <summary>대기실 포트와 게임 포트는 서로 다른 1~65535여야 한다.</summary>
    private static void CheckPorts(uint lobby, uint game)
    {
        if (lobby == 0 || lobby > 65535 || game == 0 || game > 65535 || lobby == game)
            throw new ArgumentException("LAN 대기실과 게임 포트는 서로 다른 1~65535 값이어야 합니다.");
    }

    /// <summary>지정 폭의 리틀 엔디언 값을 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> bytes, int at, int width = 4)
    {
        if (at < 0 || at > bytes.Length || width > bytes.Length - at) throw new ArgumentException("LAN 대기실 입력 폭 초과");
        uint value = 0;
        // 낮은 바이트부터 모은다.
        for (int index = 0; index < width; ++index) value |= (uint)bytes[at + index] << (8 * index);
        return value;
    }

    /// <summary>지정 폭의 리틀 엔디언 값을 쓴다.</summary>
    private static void Put(Span<byte> bytes, int at, uint value, int width)
    {
        // 인접 필드는 보존한다.
        for (int index = 0; index < width; ++index) bytes[at + index] = unchecked((byte)(value >> (8 * index)));
    }

    /// <summary>고정 필드의 첫 NUL까지 읽는다. NUL이 없으면 거부한다.</summary>
    private static byte[] Text(ReadOnlySpan<byte> bytes, int at, int width)
    {
        if (at < 0 || at > bytes.Length || width > bytes.Length - at) throw new ArgumentException("LAN 대기실 문자열 범위 초과");
        ReadOnlySpan<byte> field = bytes.Slice(at, width);
        int end = field.IndexOf((byte)0);
        return end >= 0 ? field[..end].ToArray() : throw new ArgumentException("LAN 대기실 문자열 NUL 누락");
    }

    /// <summary>문자열과 NUL만 고정 필드에 복사한다. 남는 바이트는 그대로 둔다.</summary>
    private static void Copy(Span<byte> bytes, int at, int width, ReadOnlySpan<byte> text)
    {
        if (text.Length >= width || at < 0 || width > bytes.Length - at) throw new ArgumentException("LAN 대기실 문자열 출력 범위");
        text.CopyTo(bytes[at..]);
        bytes[at + text.Length] = 0;
    }
}
