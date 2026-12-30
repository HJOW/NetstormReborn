using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 Game 생성 진입점의 부분 실행과 미연결 세션 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>참가자 생성의 현재 Game 설정과 세션 선택 검사다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientMetaParticipantConstructGameTests
{
    /// <summary>실제 설정으로 이름과 필드를 기록한 뒤 현재 Runtime이 없으면 빈 그림으로 성공하지 않는다.</summary>
    [Fact]
    public void ProductConstructPreservesPacketPrefixAndRequiresCurrentSession()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var driver = new HostFrameDriver(new Screen(4, 2), new InputQueue());
        using var game = new ClientHostGame(driver, HostOptions.Parse([]), startup);
        byte[] record = new byte[RawChallengeState.ParticipantBytes]; byte[] packet = new byte[0x3b]; packet[1] = 0x20; packet[4] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5), 0x12345678); Encoding.ASCII.GetBytes("Pilot\0").CopyTo(packet, 0x35);
        var error = Assert.Throws<InvalidOperationException>(() => game.ConstructNativeMetaParticipant(record, packet));
        Assert.Contains("Runtime", error.Message); Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(record));
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(4))); Assert.Equal("Pilot", Encoding.ASCII.GetString(record, 0x26, 5));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0xc0)));
        // 비공개 인스턴스 필드를 찾는 리플렉션 조건이다.
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", fields)!.GetValue(game)!;
        var challenge = (ClientChallengeGlobals)typeof(ClientHostGame).GetField("_challenge", fields)!.GetValue(game)!;
        Assert.True(challenge.Prepare()); surface.Storage.OwnerMode.Challenge = true;
        typeof(ClientHostGame).GetMethod("InstallClientPacketDispatch", fields)!.Invoke(game, null);
        var receiver = game.PacketDispatch.SnapshotReceiver(0x20)!;
        var dispatched = Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet));
        Assert.Contains("Runtime", dispatched.Message);
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(challenge.Participant(2).Span[4..]));
        Assert.Equal("Pilot", Encoding.ASCII.GetString(challenge.Participant(2).Span.Slice(0x26, 5)));
    }
}
