// 복합 수송의 실제 소유자와 세션 등록을 같은 서비스에 대여한다.
namespace Netstorm.Net;
/// <summary>원본 로컬 로그인·상태가 같은 복합 수송을 사용하는 서비스다.</summary>
public sealed class CampaignTransportServices : IDisposable
{
    /// <summary>같은 Registry와 분배기를 소유하는 실제 수송이다.</summary>
    public CompositeMissionTransport Transport { get; }
    /// <summary>서비스 수명 동안 같은 수송의 명시 반납을 지연한다.</summary>
    private ConnectionDevicePin? _transportPin;
    /// <summary>같은 실제 Session owner의 등록 세대다.</summary>
    private PacketRegistrationLease? _lease;
    /// <summary>현재 실제 Registry다.</summary>
    public RawConnectionRegistry Registry => Transport.Registry;
    /// <summary>현재 실제 분배기다.</summary>
    public RawPacketDispatch Dispatch => Transport.Dispatch;

    /// <summary>실제 수송과 전체 Session owner를 빌리고 원문 02h·69h 수신을 같은 세대로 등록한다.</summary>
    public CampaignTransportServices(CompositeMissionTransport transport, IPacketSessionOwner owner)
    {
        Transport = transport ?? throw new ArgumentNullException(nameof(transport)); ArgumentNullException.ThrowIfNull(owner);
        _transportPin = transport.Pin();
        try
        {
            _lease = transport.BindSession(owner);
            RetainReceiver(2); RetainReceiver(0x69);
        }
        catch { _lease?.Dispose(); _lease = null; _transportPin.Dispose(); _transportPin = null; throw; }
    }

    /// <summary>같은 현재 고정 F를 선택해 재등록하고 비어 있으면 원문처럼 생략한다.</summary>
    private void RetainReceiver(uint type)
    {
        PacketRegistration row = Dispatch.Registration(type); CanonicalPacketReceiver? canonical = row.CanonicalReceive;
        Action<uint, PacketConnection?, ReadOnlyMemory<byte>>? direct = row.DirectReceive;
        Action<uint, PacketConnection, ReadOnlyMemory<byte>>? receive = row.Receive;
        if (canonical is not null) Dispatch.RegisterCanonical(type, canonical);
        else if (type == 0x69 && direct is not null) Dispatch.RegisterDirect(type, direct);
        else if (type == 2 && receive is not null) Dispatch.Register(type, receive);
    }

    /// <summary>반납한 서비스가 실제 수송을 다시 호출하지 않도록 확인한다.</summary>
    private CompositeMissionTransport Current() => _transportPin is not null ? Transport : throw new ObjectDisposedException(nameof(CampaignTransportServices));
    /// <summary>실제 내부 listener를 연다.</summary>
    public void Serve(uint port) => Current().Serve(port);
    /// <summary>현재 주소와 포트로 실제 내부 연결을 연다.</summary>
    public void Connect(ReadOnlyMemory<byte> address, uint port) => Current().Connect(address, port);
    /// <summary>현재 문자열 주소와 포트로 실제 내부 연결을 연다.</summary>
    public void ConnectPeerText(string address, uint port) => Current().ConnectPeerText(address, port);
    /// <summary>현재 대기 노드를 실제 Player 번호에 배치한다.</summary>
    public void Assign(int pending, int owner) => Current().Assign(pending, owner);
    /// <summary>현재 연결에 고정 패킷을 송신한다.</summary>
    public bool Send(int id, ReadOnlyMemory<byte> packet) => Current().Send(id, packet);
    /// <summary>현재 연결에 원래 가변 패킷을 송신한다.</summary>
    public bool SendMutable(int id, Memory<byte> packet) => Current().SendMutable(id, packet);
    /// <summary>같은 수송의 현재 연결을 원문 순서로 flush한다.</summary>
    public void Flush() => Current().Flush();
    /// <summary>같은 수송의 현재 연결에서 수신을 진행한다.</summary>
    public int Poll() => Current().Poll();
    /// <summary>지정한 Player에 같은 수송으로 보내는 송신자를 제공한다.</summary>
    public Action<ReadOnlyMemory<byte>> Peer(uint owner) => packet => { _ = Send(unchecked((int)owner), packet); };
    /// <summary>현재 ID의 실제 노드를 조회한다.</summary>
    public PacketConnection? Connection(int id) => Current().Connection(id);
    /// <summary>현재 ID의 노드 존재를 조회한다.</summary>
    public bool Exists(int id) => Current().Exists(id);
    /// <summary>현재 ID의 실제 열린 상태를 조회한다.</summary>
    public bool IsOpen(int id) => Current().IsOpen(id);
    /// <summary>현재 ID의 실제 연결 상태를 조회한다.</summary>
    public int Status(int id) => Current().Status(id);
    /// <summary>현재 ID의 실제 주소20바이트를 조회한다.</summary>
    public byte[] Address(int id) => Current().Address(id);
    /// <summary>실제 20바이트 주소를 DNS 조회 없이 원본 IP와 포트 문자열로 표시한다.</summary>
    public static string FormatPeerAddress(ReadOnlySpan<byte> address)
    {
        if (address.Length < 20) throw new ArgumentOutOfRangeException(nameof(address), "전송 주소의 실제 20바이트 부족");
        uint family = (uint)(address[0] | address[1] << 8);
        if (family == 6) throw new NotSupportedException("SPX 주소는 복합 수송 범위 밖이다");
        string host = (address[4] | address[5] | address[6] | address[7]) == 0 ? "*" : $"{address[4]}.{address[5]}.{address[6]}.{address[7]}";
        return $"{host}:{(address[2] << 8) | address[3]}";
    }
    /// <summary>현재 연결의 실제 주소를 원본 IP와 포트 문자열로 표시한다.</summary>
    public string PeerAddress(int id) => FormatPeerAddress(Address(id));
    /// <summary>같은 Registry에서 현재 ID의 연결을 반납한다.</summary>
    public void Close(int id) { _ = Current(); Registry.Disconnect(id); }
    /// <summary>현재 callback과 반납 중 callback이 남았는지 검사한다.</summary>
    public bool CallbacksActive() => Transport.ConnectionCallbackActive();
    /// <summary>현재 동일 세대의 등록만 복구한다. 수송 자체의 대여는 유지한다.</summary>
    public void DetachSession() { _lease?.Dispose(); _lease = null; }
    /// <summary>현재 세대를 분리하고 실제 수송 대여를 반납한다.</summary>
    public void Dispose() { DetachSession(); _transportPin?.Dispose(); _transportPin = null; }
}
