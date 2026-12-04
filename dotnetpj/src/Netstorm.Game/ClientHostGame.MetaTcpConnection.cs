using Netstorm.Net;

// 메타 접속 상태를 같은 실제 TCP 소켓과 관찰기 표에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 TCP와 Game의 현재 접속 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 실제 TCP와 같은 패킷 관찰기 표를 접속 상태의 하위 장치에 연결한다.</summary>
    public ClientMetaConnectionHooks BindNativeMetaTcpConnectionHooks(LocalTcpTransport tcp, RawPacketDispatch dispatch)
    {
        ArgumentNullException.ThrowIfNull(tcp); ArgumentNullException.ThrowIfNull(dispatch);
        tcp.RegisterPacketObservers(dispatch);
        return BindNativeMetaConnectionHooks(
            (address, port, challenge) => ClientMetaTcpConnect.Connect(tcp, address, port, challenge,
                () => (_startup ?? throw new InvalidOperationException("메타 TCP의 실제 설정 없음")).Configuration.GetInt("rootServerBasePort"),
                message => WriteNativeDiagnosticLog(9, message)),
            tcp.Status, tcp.IsOpen, tcp.Close, tcp.SendMutable);
    }
}
