using System.Net;
using Netstorm.Net;

// TCP의 로컬 IPv4 허용 범위와 실제 루프백 연결을 검사한다.
namespace Netstorm.Tests;

/// <summary>LAN 주소 관문이 사설 주소만 수용하는지 검사한다.</summary>
public sealed class LocalTcpLanPolicyTests
{
    /// <summary>원본 LAN 정책의 경계와 외부 주소를 구분한다.</summary>
    [Theory]
    [InlineData("127.1.2.3", true)] [InlineData("10.4.5.6", true)]
    [InlineData("172.16.0.1", true)] [InlineData("172.31.255.254", true)]
    [InlineData("172.15.1.1", false)] [InlineData("172.32.1.1", false)]
    [InlineData("192.168.0.94", true)] [InlineData("169.254.1.2", true)]
    [InlineData("8.8.8.8", false)] [InlineData("0.0.0.0", false)] [InlineData("::1", false)]
    public void LocalIpv4RangesMatchNativePolicy(string text, bool expected) =>
        Assert.Equal(expected, LocalNetworkPolicy.IsLanAddress(IPAddress.Parse(text)));

    /// <summary>루프백은 실제 소켓으로 열리고 공개 숫자 주소는 소켓 생성 전에 거부된다.</summary>
    [Fact]
    public void TcpConnectRejectsPublicAndAcceptsLoopback()
    {
        using var server = new LocalTcpTransport(); using var client = new LocalTcpTransport();
        server.Listen(0, "127.0.0.1"); uint port = server.ListeningPort(); Assert.NotEqual(0u, port);
        Assert.Throws<ArgumentException>(() => client.Connect("8.8.8.8", port, 10));
        Assert.Throws<ArgumentException>(() => client.Connect("127.1", port, 10));
        Assert.True(client.Connect("127.0.0.1", port, 10));
    }
}
