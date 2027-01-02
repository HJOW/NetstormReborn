// 실제 메타 TCP·UDP와 공유 Registry를 같은 소유자 수명으로 묶는다.
namespace Netstorm.Net;

/// <summary>메타 접속의 실제 TCP·UDP 묶음과 배송 대여다.</summary>
public sealed class MetaConnectionTransport : IDisposable
{
    /// <summary>같은 전송 소유자에 대한 실제 외부·배송 대여다.</summary>
    private readonly ConnectionDeviceLifetime _lifetime;
    /// <summary>현재 프레임의 메타 송수신이 실행 중인지 나타낸다.</summary>
    private bool _pumping;
    /// <summary>외부 소유권 반납을 이미 시작했는지다.</summary>
    private bool _disposeRequested;
    /// <summary>현재 실제 TCP 장치다.</summary>
    public LocalTcpTransport Tcp { get; }
    /// <summary>현재 실제 UDP 장치다.</summary>
    public LocalUdpTransport Udp { get; }
    /// <summary>같은 Client가 소유한 실제 연결표다.</summary>
    public RawConnectionRegistry Registry { get; }
    /// <summary>모든 대여가 끝나 실제 소유자를 반납했는지다.</summary>
    public bool Released { get; private set; }

    /// <summary>기존 실제 장치와 Registry 소유권을 빌리며 생성 시 소켓을 열지 않는다.</summary>
    public MetaConnectionTransport(LocalTcpTransport tcp, LocalUdpTransport udp, RawConnectionRegistry registry)
    {
        Tcp = tcp ?? throw new ArgumentNullException(nameof(tcp)); Udp = udp ?? throw new ArgumentNullException(nameof(udp));
        Registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _lifetime = new(this, static owner => ((MetaConnectionTransport)owner).ReleaseDevice());
        Tcp.BindSourcePin(Pin);
        Udp.BindSourcePin(Pin);
    }
    /// <summary>현재 TCP 또는 UDP 소켓의 같은 실제 연결 객체인지 검사한다.</summary>
    public bool OwnsConnection(PacketConnection connection) => Tcp.OwnsConnection(connection) || Udp.OwnsConnection(connection);
    /// <summary>같은 실제 메타 소유자의 동기 호출 수명을 빌린다.</summary>
    internal ConnectionDevicePin Pin() => _lifetime.Pin();
    /// <summary>현재 TCP·UDP와 같은 전체 소유자를 배송 기간에 보유한다.</summary>
    internal NativeBattleSource? Borrow() => Released ? null : new(this, SharedNetwork(), Pin());
    /// <summary>현재 소유한 같은 실제 장치와 소유자만 묶는다.</summary>
    public MissionNetwork SharedNetwork()
    {
        ObjectDisposedException.ThrowIf(Released, this);
        return new() { Tcp = Tcp, Udp = Udp, Lifetime = this };
    }
    /// <summary>현재 소유자를 호출 종료까지 보유하고 TCP 송신·TCP 수신·UDP 수신을 원문 순서로 진행한다.</summary>
    public void Pump()
    {
        using var pin = Pin();
        if (_pumping) throw new InvalidOperationException("메타 TCP/UDP 중첩 Poll 금지");
        _pumping = true;
        try { Tcp.Flush(); _ = Tcp.Poll(); _ = Udp.Poll(); }
        finally { _pumping = false; }
    }
    /// <summary>현재 실제 TCP 리스너만 닫는다.</summary>
    public void CloseListener() => Tcp.StopListening();
    /// <summary>공개되지 않은 UDP 노드를 정리하고 외부 소유권을 반납한다.</summary>
    public void Dispose()
    {
        if (_disposeRequested) return; _disposeRequested = true;
        using var pin = Pin();
        try { Udp.CloseUnpublished(); } finally { _lifetime.Dispose(); }
    }
    /// <summary>마지막 실제 대여 뒤 UDP와 TCP 소유권을 차례로 반납한다.</summary>
    private void ReleaseDevice()
    {
        if (Released) return; Released = true;
        try { Udp.Dispose(); } finally { Tcp.Dispose(); }
    }
}
