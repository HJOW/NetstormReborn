using System.Buffers.Binary;
using System.Net;
using System.Text;
using Netstorm.Core.Original;
using Netstorm.Net;
using Xunit;

// 멀티플레이어 서버 IPv4[:포트] 입력 해석(DN-MPIP-1) 시험이다. (2026-12-24 DN 2.439에서 추가)
namespace Netstorm.Client.Tests;

/// <summary>cpppj ParseMultiplayerServerAddress와 같은 허용·거부·정규화 규칙을 고정한다.</summary>
/// <remarks>근거: cpppj client/RootServerEndpoint.cpp(CP1561). 2026-12-24 DN 2.439에서 추가했다.</remarks>
public sealed class MultiplayerServerAddressTests
{
    /// <summary>정상 입력은 앞자리 0을 지운 host와 포트(생략 시 기본 포트)로 정규화한다.</summary>
    [Theory]
    [InlineData("127.0.0.1:24780", "127.0.0.1", 24780u)]
    [InlineData("  010.000.001.002\t", "10.0.1.2", 6800u)]
    [InlineData("203.0.113.7:1", "203.0.113.7", 1u)]
    [InlineData("223.255.255.255:65535", "223.255.255.255", 65535u)]
    public void AcceptsUnicastIpv4WithOptionalPort(string text, string host, uint port)
    {
        RootServerEndpoint result = RootServerRecords.ParseMultiplayerServerAddress(text, 6800);
        Assert.Equal(host, result.Host);
        Assert.Equal(port, result.Port);
    }

    /// <summary>이름·잘못된 옥텟·비유니캐스트·포트 범위 밖·빈 값은 거부한다(DNS 조회·저장 없음).</summary>
    [Theory]
    [InlineData("")]
    [InlineData("example.com")]
    [InlineData("1.2.3")]
    [InlineData("1.2.3.4.5")]
    [InlineData("256.1.1.1")]
    [InlineData("0.1.2.3")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("1.2.3.4:0")]
    [InlineData("1.2.3.4:70000")]
    [InlineData("1.2.3.4:")]
    [InlineData("1.2.3.4:+80")]
    [InlineData("1. 2.3.4")]
    public void RejectsInvalidAddresses(string text) =>
        Assert.Throws<ArgumentException>(() => RootServerRecords.ParseMultiplayerServerAddress(text, 6800));

    /// <summary>포트를 생략했는데 기본 포트가 범위 밖이면 거부한다.</summary>
    [Fact]
    public void RejectsInvalidDefaultPort() =>
        Assert.Throws<ArgumentException>(() => RootServerRecords.ParseMultiplayerServerAddress("10.0.0.1", 0));

    /// <summary>시험용 144바이트 상태 저장소다. 다음 블록은 0xa5로 채운다.</summary>
    private static LocalMissionStateStorage State(uint selected)
    {
        var state = new LocalMissionStateStorage { Current = new byte[144], Next = new byte[144], Immediate = new byte[144] };
        state.Next.Span.Fill(0xa5); BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, selected);
        return state;
    }

    /// <summary>직접 접속의 26 실패는 38(자동 로컬 서버) 대신 20으로 가고, 원문 경로는 38을 유지한다.</summary>
    [Theory]
    [InlineData(true, 20u)]
    [InlineData(false, 38u)]
    public void ChallengeFailureReturnsToFailureOnlyForDirect(bool direct, uint expected)
    {
        var state = State(26);
        var hooks = new ClientMetaConnectionHooks { Status = _ => -1, IsOpen = _ => true, Disconnect = _ => { }, Direct = () => direct };
        _ = ClientMetaConnectionState.Run(26, state, hooks);
        Assert.Equal(expected, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
    }

    /// <summary>실패 20의 문구는 직접 접속에서만 주소·포트 확인 안내로 바뀌고 다음 State는 둘 다 3이다.</summary>
    [Theory]
    [InlineData(true, "Multiplayer server connection failed. Check the address and port.")]
    [InlineData(false, "Failed to connect.")]
    public void FailureMessageDependsOnDirect(bool direct, string message)
    {
        var state = State(20); var calls = new List<string>();
        _ = ClientMetaConnectionState.Run(20, state, new ClientMetaConnectionHooks { Progress = calls.Add, Direct = () => direct });
        Assert.Equal([message], calls);
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
    }

    /// <summary>직접 접속의 36은 검색 발견 문구 대신 서버 접촉 문구를 쓰고 같은 주소·포트로 접속한다.</summary>
    [Fact]
    public void FoundStateUsesDirectProgressAndWrittenEndpoint()
    {
        var state = State(36); var calls = new List<string>();
        var direct = new ClientDirectMetaServer();
        direct.Select(RootServerRecords.ParseMultiplayerServerAddress("203.0.113.9:24780", 6800));
        direct.WriteFound(state.Current.Span, 6800);
        var hooks = new ClientMetaSearchHooks
        {
            Progress = (text, protocol) => calls.Add(text + "/" + protocol), CloseDiscovery = () => calls.Add("close"), Disconnect = id => calls.Add("disconnect" + id),
            Connect = (address, port, zone) => { calls.Add($"{address}:{port}/{zone}"); return true; }, Direct = () => direct.Active,
        };
        _ = ClientMetaSearchState.Run(36, state, hooks);
        Assert.Equal(["Contacting multiplayer server./False", "close", "disconnect13", "203.0.113.9:24780/1"], calls);
        Assert.Equal(26u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
    }

    /// <summary>선택·기한·응답·실패 안내는 cpppj와 같은 순서로 동작하고 직접 접속이 아니면 아무것도 걸지 않는다.</summary>
    [Fact]
    public void DirectStateTracksDeadlineAndFailureOnce()
    {
        var direct = new ClientDirectMetaServer();
        direct.Arm(100); direct.MarkFailed();
        Assert.False(direct.Active); Assert.Equal(0, direct.Deadline); Assert.False(direct.TakeFailure());
        direct.Select(new RootServerEndpoint("10.0.0.2", 6800));
        Assert.Equal("10.0.0.2:6800", direct.Endpoint);
        direct.Arm(100);
        Assert.False(direct.TakeExpired(27, 114.9));
        Assert.False(direct.TakeExpired(33, 200));
        Assert.True(direct.TakeExpired(26, 115));
        Assert.False(direct.TakeExpired(26, 999));
        direct.Arm(200); direct.Answered();
        Assert.False(direct.TakeExpired(27, 999));
        direct.MarkFailed();
        Assert.True(direct.TakeFailure()); Assert.False(direct.TakeFailure());
        direct.Clear();
        Assert.False(direct.Active);
        Assert.Throws<InvalidOperationException>(() => direct.WriteFound(new byte[144], 6800));
    }

    /// <summary>36 블록에는 주소(+8, NUL 종료)와 포트(+0x30)만 쓴다.</summary>
    [Fact]
    public void WriteFoundFillsHostAndPortOnly()
    {
        var direct = new ClientDirectMetaServer();
        direct.Select(new RootServerEndpoint("192.168.0.4", 25780));
        byte[] block = new byte[144]; block.AsSpan().Fill(0xcc);
        direct.WriteFound(block, 6800);
        Assert.Equal("192.168.0.4\0", Encoding.ASCII.GetString(block, 8, 12));
        Assert.Equal(25780u, BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(0x30)));
        Assert.All(block[..8], value => Assert.Equal(0xcc, value));
        Assert.All(block[0x34..], value => Assert.Equal(0xcc, value));
    }

    /// <summary>유니캐스트 판정은 0.x·멀티캐스트·브로드캐스트·IPv6를 거부한다.</summary>
    [Theory]
    [InlineData("1.2.3.4", true)]
    [InlineData("223.1.1.1", true)]
    [InlineData("0.0.0.0", false)]
    [InlineData("224.0.0.1", false)]
    [InlineData("255.255.255.255", false)]
    [InlineData("::1", false)]
    public void UnicastPolicy(string address, bool expected) =>
        Assert.Equal(expected, LocalNetworkPolicy.IsUnicastAddress(IPAddress.Parse(address)));

    /// <summary>원격 허용을 켜지 않은 기본 LAN 전송은 공인 주소 접속을 소켓 전에 거부한다(기본 정책 불변).</summary>
    [Fact]
    public void DefaultTransportStillRejectsPublicAddress()
    {
        using var tcp = new LocalTcpTransport();
        Assert.Throws<ArgumentException>(() => tcp.ConnectPeerText("203.0.113.9", 24780, 3));
    }

    /// <summary>입력창 제목 변환은 한글만 글꼴 바이트로 바꾸고, 영어·라틴1·이미 인코딩한 문자열은 그대로 둔다.</summary>
    [Fact]
    public void DialogTitleEncodesOnlyWideCharacters()
    {
        string korean = "멀티플레이어 서버 IPv4[:포트]?";
        string encoded = Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1(korean);
        Assert.Equal(Netstorm.Core.Original.ExtendedText.EncodeDisplayText(korean), Encoding.Latin1.GetBytes(encoded));
        Assert.Equal(encoded, Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1(encoded));
        Assert.Equal("¿Nombre?", Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1("¿Nombre?"));
        Assert.Equal("Player Name?", Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1("Player Name?"));
    }
}
