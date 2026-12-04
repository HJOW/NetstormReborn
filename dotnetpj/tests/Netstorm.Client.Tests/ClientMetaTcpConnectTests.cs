using Netstorm.Net;

// 메타 접속의 endpoint 해석과 실제 로컬 TCP 연결을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Root와 Challenge의 현재 실제 TCP 접속 선택이다.</summary>
public sealed class ClientMetaTcpConnectTests
{
    /// <summary>기본 포트를 필요한 때만 읽고 Root10과 Challenge11에 실제 연결한다.</summary>
    [Fact]
    public void OpensActualLoopbackConnectionsInSelectedSlots()
    {
        using var server = new LocalTcpTransport(); using var client = new LocalTcpTransport();
        server.Listen(0, "127.0.0.1"); uint port = server.ListeningPort(); int reads = 0;
        Assert.True(ClientMetaTcpConnect.Connect(client, "127.0.0.1", 0, 0, () => { reads++; return (int)port; }, _ => throw new InvalidOperationException()));
        Assert.Equal(1, reads); Assert.True(client.HasConnection(10));
        Assert.True(ClientMetaTcpConnect.Connect(client, "127.0.0.1:1;Local;7", port, 1, () => throw new InvalidOperationException(), _ => throw new InvalidOperationException()));
        Assert.True(client.HasConnection(11));
    }

    /// <summary>원본 TCP 접두와 쉼표 뒤 정보를 제거해 실제 루프백에 연결한다.</summary>
    [Fact]
    public void TcpPrefixAndSuffixSelectActualLanHost()
    {
        using var server = new LocalTcpTransport(); using var client = new LocalTcpTransport();
        server.Listen(0, "127.0.0.1"); uint port = server.ListeningPort();
        Assert.True(ClientMetaTcpConnect.Connect(client, "tcp,127.0.0.1,unused", port, 1, () => (int)port, _ => throw new InvalidOperationException()));
        Assert.True(client.HasConnection(11));
    }

    /// <summary>공개 주소는 진단 뒤 거짓이며 주소 파서의 물리 범위 오류는 그대로 전파한다.</summary>
    [Fact]
    public void RejectedAddressReportsWithoutHidingParserFailure()
    {
        using var client = new LocalTcpTransport(); var diagnostics = new List<string>();
        Assert.False(ClientMetaTcpConnect.Connect(client, "8.8.8.8:6800", 0, 0, () => 1, diagnostics.Add));
        Assert.Single(diagnostics); Assert.False(client.HasConnection(10));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaTcpConnect.Connect(client, new string('a', 80), 0, 1, () => 1, diagnostics.Add));
        Assert.Single(diagnostics);
    }
}
