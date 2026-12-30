using System.Net;
using System.Net.Sockets;

// 멀티플레이 연결과 패킷의 네임스페이스다. 이 파일에는 LocalNetworkPolicy 형식이 있다.
namespace Netstorm.Net;

/// <summary>
/// 로컬 미션 전송의 포트·주소 정책이다
/// (cpppj <c>src/zacket/LocalMissionTransport.h</c>의 로컬 경계와 외부 접속 문서의 로컬 예외를 따른다).
/// </summary>
/// <remarks>2026-11-03 멀티플레이 사전 구현에서 추가했다. 테스트 없이 cpppj와 원본 디컴파일만 참고해 골격만 만든다.</remarks>
public static class LocalNetworkPolicy
{
    /// <summary>원본 게임 서버 포트다. 로컬 루프백에만 바인딩한다.</summary>
    public const int GameServerPort = 6799;

    /// <summary>원본 루트 서버 포트다. 로컬 루프백에만 바인딩한다.</summary>
    public const int RootServerPort = 6800;

    /// <summary>원본 탐색 UDP 포트다. 검색은 로컬망 제한 브로드캐스트를 사용한다.</summary>
    public const int DiscoveryPort = 8998;

    /// <summary>원본 내장 HTTP 포트다. 기본값은 꺼짐이며 켜도 로컬에만 바인딩한다.</summary>
    public const int HttpPort = 80;

    /// <summary>리슨 주소다. 원격 목적지가 아니라 로컬 바인딩용이다.</summary>
    public const string ListenAddress = "0.0.0.0";

    /// <summary>허용하는 원격·접속 주소다. 루프백만 허용한다.</summary>
    public const string LoopbackAddress = "127.0.0.1";

    /// <summary>원문 LAN 전송이 허용하는 IPv4 루프백·사설·링크 로컬 범위인지 검사한다.</summary>
    /// <param name="address">실제 IPv4 주소다.</param>
    /// <returns>LAN 범위이면 참이다. 와일드카드와 IPv6는 목적지가 아니다.</returns>
    public static bool IsLanAddress(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.AddressFamily != AddressFamily.InterNetwork) return false;
        byte[] bytes = address.GetAddressBytes();
        return bytes[0] == 127 || bytes[0] == 10 || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            || (bytes[0] == 192 && bytes[1] == 168) || (bytes[0] == 169 && bytes[1] == 254);
    }

    /// <summary>
    /// 사용자가 직접 입력한 멀티플레이어 서버 접속에서만 쓰는 유니캐스트 IPv4 판정이다. 와일드카드(0.x)·멀티캐스트·제한 브로드캐스트(224 이상)와 IPv6는 거부한다.
    /// </summary>
    /// <param name="address">실제 IPv4 주소다.</param>
    /// <returns>첫 옥텟이 1..223이면 참이다.</returns>
    /// <remarks>근거: cpppj client/LocalTcpTransport.cpp UnicastAddress(CP1561). 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    public static bool IsUnicastAddress(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.AddressFamily != AddressFamily.InterNetwork) return false;
        byte first = address.GetAddressBytes()[0];
        return first > 0 && first < 224;
    }

    /// <summary>실제 TCP 목적지나 명시 리스너가 허용된 LAN IPv4인지 요구한다.</summary>
    public static void RequireLanAddress(IPAddress address)
    {
        if (!IsLanAddress(address)) throw new ArgumentException("로컬 전송의 LAN IPv4 범위 밖 주소", nameof(address));
    }

    /// <summary>
    /// 외부 도메인·IP 접속을 거부하고 루프백만 허용한다.
    /// </summary>
    /// <param name="host">접속·바인딩할 호스트 문자열이다.</param>
    /// <exception cref="ArgumentException">루프백·리슨 주소가 아니다.</exception>
    public static void RequireLoopback(string host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!string.Equals(host, LoopbackAddress, StringComparison.Ordinal) &&
            !string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(host, ListenAddress, StringComparison.Ordinal))
        {
            throw new ArgumentException("로컬 전송은 루프백 주소만 허용한다", nameof(host));
        }
    }
}
