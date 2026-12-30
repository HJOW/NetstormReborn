using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 LanModAdmissionTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>
/// cpppj 참가자가 대기실 접속 앞에 보내는 MOD 입장 합의(NSML)를 주최자 쪽에서 검사한다.
/// 구성 바이트 형식은 cpppj ModLanConfig.cpp 를 따른다. 2026-12-23 DN 2.399에서 추가했고, 2.457에서 양방향 합의로 바꿨다.
/// </summary>
public sealed class LanModAdmissionTests
{
    /// <summary>제어 프레임 표식이다.</summary>
    private static readonly byte[] Magic = [0xff, 0xfe, (byte)'N', (byte)'S', (byte)'M', (byte)'L', 1, 0];

    /// <summary>시험에서 쓰는 전투 식별자다.</summary>
    private const uint BattleId = 0x1234;

    /// <summary>작은 끝 32비트 정수를 바이트로 만든다.</summary>
    private static byte[] U32(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }

    /// <summary>길이 접두 ASCII 문자열을 만든다.</summary>
    private static byte[] Text(string value) => [.. U32((uint)value.Length), .. Encoding.ASCII.GetBytes(value)];

    /// <summary>MOD 구성 바이트를 만든다. <paramref name="modId"/> 가 있으면 MOD 하나를 선언한다.</summary>
    private static byte[] Config(string? modId = null)
    {
        var body = new List<byte>("NSML"u8.ToArray());
        body.AddRange(U32(1));
        body.AddRange(Text("0.1.0"));
        body.AddRange(Text("stdlib-fdlibm-js-v0"));
        body.AddRange(Text("peer-local-input-v1"));
        body.AddRange(new byte[32]);
        body.AddRange(U32(modId is null ? 0u : 1u));
        if (modId is not null)
        {
            body.AddRange(Text(modId));
            body.AddRange(Text("1.0.0"));
            body.AddRange(new byte[32]);
        }

        return [.. body, .. SHA256.HashData(body.ToArray())];
    }

    /// <summary>제어 프레임 하나를 만든다.</summary>
    private static byte[] Frame(uint kind, byte[] payload) => [.. Magic, .. U32(kind), .. U32((uint)payload.Length), .. payload];

    /// <summary>로비의 새 입장과 같은 제안(전투 0·seed 0·flags 0)을 만든다.</summary>
    private static byte[] HelloFrame(byte[] config) => Frame(1, [.. U32(0), .. U32(0), .. U32(0), .. config]);

    /// <summary>수락된 구성의 확인 프레임을 만든다.</summary>
    private static byte[] ConfirmFrame(byte[] config, uint battle) => Frame(3, [.. config[^32..], .. U32(battle), .. U32(0)]);

    /// <summary>형식 오류에 돌려주는 거부 프레임이다.</summary>
    private static readonly byte[] Refusal = Frame(4, [.. Text("modInvalidAdmission"), .. Text("")]);

    /// <summary>모드가 없는 주최자의 합의를 만든다.</summary>
    /// <param name="started">연결 시작 시각(ms)이다.</param>
    private static ModLanAdmission Host(long started = 0) => new(true, new(ModLanConfig.Make([]), BattleId, 0), default, started);

    /// <summary>장치가 원하는 만큼씩, 최대 <paramref name="step"/> 바이트로 나눠 넣는다.</summary>
    private static void Feed(ModLanAdmission host, byte[] bytes, int step = int.MaxValue)
    {
        int at = 0;
        // 장치가 더 원하지 않거나 입력이 끝날 때까지 넘긴다.
        while (at < bytes.Length && host.Wanted > 0)
        {
            int count = Math.Min(Math.Min(host.Wanted, step), bytes.Length - at);
            host.Received(bytes.AsSpan(at, count));
            at += count;
        }

        Assert.Equal(bytes.Length, at);
    }

    /// <summary>송신 대기를 모두 보낸 것으로 처리하고 그 바이트를 돌려준다.</summary>
    private static byte[] Drain(ModLanAdmission host)
    {
        byte[] bytes = host.Outgoing.ToArray();
        if (bytes.Length != 0) host.Sent(bytes.Length);
        return bytes;
    }

    /// <summary>NSML 을 모르는 DN 참가자는 먼저 읽은 두 바이트를 돌려받고 바로 통과한다.</summary>
    [Fact]
    public void NativeParticipantPassesThroughWithItsFirstBytes()
    {
        var host = Host();
        Assert.Equal(2, host.Wanted);
        Feed(host, [0x12, 0x34]);
        Assert.True(host.Ready);
        Assert.Empty(host.Outgoing.ToArray());
        Assert.Equal(new byte[] { 0x12, 0x34 }, host.TakeNativePrefix());
        Assert.Empty(host.TakeNativePrefix());
    }

    /// <summary>빈 MOD 목록은 조각난 수신에서도 Welcome·Confirm 을 거쳐 수락된다.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(int.MaxValue)]
    public void EmptyProfileIsWelcomedAndConfirmed(int step)
    {
        byte[] config = Config();
        var host = Host();
        Feed(host, HelloFrame(config), step);
        Assert.False(host.Ready);
        Assert.Equal(0, host.Wanted);
        Assert.Equal(Frame(2, [.. U32(BattleId), .. U32(0), .. U32(0), .. config]), Drain(host));
        Feed(host, ConfirmFrame(config, BattleId), step);
        Assert.True(host.Ready);
        Assert.Empty(host.TakeNativePrefix());
    }

    /// <summary>MOD 를 선언하면 그 id 를 실은 목록 차이 거부를 보낸 뒤 실패한다.</summary>
    [Fact]
    public void DeclaredModIsRejectedByName()
    {
        var host = Host();
        Feed(host, HelloFrame(Config("sample-mod")));
        Assert.False(host.Failed);
        Assert.Equal(Frame(4, [.. Text("modListMismatch"), .. Text("sample-mod")]), Drain(host));
        Assert.True(host.Failed);
        Assert.Equal("modListMismatch:sample-mod", host.Failure.ToString());
    }

    /// <summary>본문 해시가 다른 구성과 다른 전투의 확인은 cpppj처럼 원인을 알린 뒤 닫는다.</summary>
    [Fact]
    public void CorruptConfigAndWrongConfirmationFail()
    {
        byte[] broken = Config();
        broken[^1] ^= 1;
        var first = Host();
        Feed(first, HelloFrame(broken));
        Assert.Equal(Refusal, Drain(first));
        Assert.True(first.Failed);

        byte[] config = Config();
        var second = Host();
        Feed(second, HelloFrame(config));
        Drain(second);
        Feed(second, ConfirmFrame(config, BattleId + 1));
        Assert.False(second.Failed);
        Assert.Equal(Refusal, Drain(second));
        Assert.True(second.Failed);
        Assert.Equal("modInvalidAdmission", second.Failure.Code);
    }

    /// <summary>cpppj 와 같은 15초를 넘기면 실패한다.</summary>
    [Fact]
    public void SilentParticipantTimesOut()
    {
        var host = Host(100);
        host.Tick(100 + ModLanAdmission.TimeoutMilliseconds - 1);
        Assert.False(host.Failed);
        host.Tick(100 + ModLanAdmission.TimeoutMilliseconds);
        Assert.True(host.Failed);
        Assert.Equal("modAdmissionTimeout", host.Failure.Code);
    }

    /// <summary>실제 DN 주최 대기실의 포트에 Hello 를 보내면 Welcome 이 돌아온다(전송 계층 결선).</summary>
    [Fact]
    public void HostLobbyAnswersAdmissionOnItsPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        using var lobby = new LanBattleLobby(() => 0, () => new byte[9 * 180]);
        lobby.Host(11, "Alpha"u8, port, 6799, BattleId);

        using var client = new TcpClient();
        client.Connect(IPAddress.Loopback, (int)port);
        byte[] config = Config();
        client.GetStream().Write(HelloFrame(config));
        byte[] expected = Frame(2, [.. U32(BattleId), .. U32(0), .. U32(0), .. config]);
        var received = new byte[expected.Length];
        int count = 0;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        // 주최자를 돌리며 Welcome 전체가 도착할 때까지 읽는다.
        while (count < received.Length)
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), "Welcome 수신 시간 초과: " + lobby.Error);
            lobby.Poll();
            if (client.Available > 0) count += client.GetStream().Read(received, count, received.Length - count);
            else Thread.Sleep(5);
        }

        Assert.Equal(expected, received);
    }
}
