using System.Text;
using Netstorm.Net;

// 메타 접속의 원문 endpoint와 현재 실제 TCP를 연결한다.
namespace Netstorm.Client;

/// <summary>MetaConnectionRuntime의 Root·Challenge TCP 접속 선택이다.</summary>
public static class ClientMetaTcpConnect
{
    /// <summary>현재 서버 행을 해석하고 같은 TCP의 10 또는 11 연결을 연다.</summary>
    /// <param name="tcp">현재 메타 소유자의 실제 TCP 장치다.</param>
    /// <param name="endpoint">원본 BYTE로 표현한 현재 주소다.</param>
    /// <param name="port">비영이면 주소보다 우선하는 명시 포트다.</param>
    /// <param name="challenge">비영이면 11, 아니면 10 연결이다.</param>
    /// <param name="configuredPort">필요한 경우 현재 기본 포트를 읽는다.</param>
    /// <param name="diagnostic">실제 LAN endpoint 거부 진단을 기록한다.</param>
    public static bool Connect(LocalTcpTransport tcp, string endpoint, uint port, uint challenge,
        Func<int> configuredPort, Action<string> diagnostic)
    {
        ArgumentNullException.ThrowIfNull(tcp); ArgumentNullException.ThrowIfNull(endpoint);
        // 원문은 BYTE 문자열이며 첫 NUL까지 단일 바이트로 전달한다.
        foreach (char value in endpoint)
        {
            if (value == '\0') break;
            if (value > 255) throw new ArgumentException("메타 주소의 실제 BYTE 범위 초과", nameof(endpoint));
        }
        RootServerEndpoint selected = RootServerRecords.Resolve(Encoding.Latin1.GetBytes(endpoint), port, configuredPort);
        try { return tcp.ConnectPeerText(selected.Host, selected.Port, challenge != 0 ? 11 : 10); }
        catch (ArgumentException error)
        {
            (diagnostic ?? throw new InvalidOperationException("메타 endpoint의 실제 진단 장치 없음"))("메타 로컬 endpoint 접속 거부: " + error.Message + "\n");
            return false;
        }
    }
}
