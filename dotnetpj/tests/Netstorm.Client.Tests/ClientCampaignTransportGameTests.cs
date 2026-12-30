using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 실제 Game의 전역과 같은 복합 수송 분배기를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>제품 수송 공장의 현재 Game 소유권 검사다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientCampaignTransportGameTests
{
    /// <summary>수송과 재결합 수신기가 같은 Game의 실제 0x20 생성 장치를 사용한다.</summary>
    [Fact]
    public void ProductTransportInstallsAndRebindsCurrentParticipantReceiver()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]), startup);
        // 비공개 인스턴스 필드를 찾는 리플렉션 조건이다.
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var gameplay = (ClientGameplayGlobals)typeof(ClientHostGame).GetField("_gameplay", fields)!.GetValue(game)!;
        var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", fields)!.GetValue(game)!;
        var challenge = (ClientChallengeGlobals)typeof(ClientHostGame).GetField("_challenge", fields)!.GetValue(game)!;
        gameplay.PlayerRecords.Initialize((_, _) => { }); Assert.True(challenge.Prepare()); surface.Storage.OwnerMode.Challenge = true;
        using var transport = game.CreateNativeCampaignTransport(); Assert.Same(transport.Dispatch, game.PacketDispatch);
        var receiver = transport.Dispatch.SnapshotReceiver(0x20)!; byte[] packet = new byte[0x3b]; packet[1] = 0x20; packet[4] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5), 0x12345678); Encoding.ASCII.GetBytes("Pilot\0").CopyTo(packet, 0x35);
        Assert.Contains("Runtime", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(challenge.Participant(2).Span[4..]));
        var rebound = game.CreateNativeCampaignTransport(transport.SharedNetwork()); Assert.Same(transport, rebound); Assert.Same(transport.Dispatch, game.PacketDispatch);
        packet[4] = 3; Assert.Contains("Runtime", Assert.Throws<InvalidOperationException>(() => receiver.Invoke(0, null, packet)).Message);
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(challenge.Participant(3).Span[4..]));
    }
}
