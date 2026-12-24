using Netstorm.Net;

// 같은 Game의 현재 메타 TCP·UDP Source를 생성하고 보유한다.
namespace Netstorm.Client.Host;

/// <summary>메타 전송의 실제 Game 수명 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Game의 동일 메타 전송 소유자다.</summary>
    private MetaConnectionTransport? _nativeMetaTransport;

    /// <summary>현재 Client 전역과 공유 Registry를 쓰는 메타 전송을 한 번 만들고 Source 장부에 공개한다.</summary>
    public MetaConnectionTransport EnsureNativeMetaTransport()
    {
        _ = EnsureNativeStateDispatcher();
        if (!_gameplay.PlayerRecords.Initialized) throw new InvalidOperationException("메타 전송의 실제 Player9 미초기화");
        if (_nativeMetaTransport is not null)
        {
            ObjectDisposedException.ThrowIf(_nativeMetaTransport.Released, _nativeMetaTransport);
            return _nativeMetaTransport;
        }
        var tcp = new LocalTcpTransport(() => unchecked((uint)_surfaceGlobals.WallSeconds()));
        PacketDelayGlobals delay = BindNativePacketDelays();
        var udp = new LocalUdpTransport(() => unchecked((uint)_surfaceGlobals.WallSeconds()));
        tcp.BindPacketDelay(delay); udp.BindPacketDelay(delay);
        // 메타에서 먼저 도착한 배정 상대 27h를 State7 설치까지 같은 TCP 입력에 최대 5초 보관한다. 장기 Client 값만 읽으므로 전투로 인계한 뒤에도 유효하다(cpppj CP1563, 2026-12-24 DN 2.443 DN-CP1563-1).
        tcp.SetReceiveBarrier((connection, frame) => NativeLoginPacketReceivers.PauseMetaLoginFrame(_gameplay.Authority.Server, _gameplay.Player.PlayerKnown,
            _surfaceGlobals.Storage.OwnerMode.Challenge, _surfaceGlobals.Storage.OwnerMode.Battle, _challenge, _gameplay.Player.BattleOwner, connection.Sender, frame.Span));
        var source = new MetaConnectionTransport(tcp, udp, _connections.Registry);
        try { tcp.BindNativeRegistry(_connections.Registry); udp.BindNativeRegistry(_connections.Registry); _connections.PacketSources.Publish(source); _nativeMetaTransport = source; return source; }
        catch { source.Dispose(); throw; }
    }

    /// <summary>지연 분포에 현재 Client의 벽시각과 CRT를 묶어 돌려준다.</summary>
    /// <remarks>메타 전송을 거치지 않는 LAN 대기실 전투도 같은 장치가 필요하다. 2026-12-23 DN 2.397에서 분리했다.</remarks>
    private PacketDelayGlobals BindNativePacketDelays()
    {
        PacketDelayGlobals delay = _connections.PacketDelays();
        delay.Wall = _surfaceGlobals.WallSeconds; delay.Random = _crtRandom.Next;
        return delay;
    }

    /// <summary>현재 Game의 메타 UDP·TCP 노드에 같은 실제 패킷 분배기와 수명 장치를 함께 연결한다.</summary>
    public LocalUdpTransport BindOwnedNativeMetaUdp()
    {
        MetaConnectionTransport meta = EnsureNativeMetaTransport();
        meta.Tcp.BindPacketReceiver(PacketDispatch);
        meta.Udp.BindPacketReceiver(PacketDispatch);
        return meta.Udp;
    }
}
