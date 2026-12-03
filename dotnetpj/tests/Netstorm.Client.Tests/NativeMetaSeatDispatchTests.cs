using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using Netstorm.Net;

// 제품 메타 패킷 부모에서 실제 좌석과 옵션 송신의 연결을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 참가자 이동 패킷의 좌석·옵션·11번 송신 결합이다.</summary>
public sealed class NativeMetaSeatDispatchTests
{
    /// <summary>기존 전투의 현재 좌석과 포구를 읽고 옵션을 초기화해 같은 연결로 보낸다.</summary>
    [Fact]
    public void MoveUsesCurrentSeatAndSendsBattleOptionsBeforeInfo()
    {
        var subscribers = new ClientSubscriberGlobals();
        var game = new ClientGameplayGlobals(subscribers); var local = new ClientLocalStateGlobals(game, new());
        var connections = new ClientConnectionGlobals(local); var surface = new ClientSurfaceGlobals(game, new(local), new Kernel(), () => 1000);
        surface.BindDisplayDiagnostics((_, _, _) => { }); surface.Storage.OwnerMode.Challenge = true;
        var shape = new SquidDisplayShape { Loaded = true, FrameCount = 8 };
        // 전투 C 방향의 여덟 실제 프레임을 준비한다.
        for (int index = 0; index < 8; index++) shape.Frames.Add(new SquidDisplayFrame());
        var frames = new RiftTypeFrames(Enumerable.Range(0, 8).Select(index => new RiftFrameCode((byte)'C', 0, (byte)index, 0)));
        surface.Storage.InitializeAssetTables([new OriginalTypeRecord()], [frames], [shape]);
        RawCameraView.Initialize(game.Camera.RendererView);
        var challenge = new ClientChallengeGlobals { BattleType = 0 }; challenge.Prepare();
        game.Player.BattleOwner = 1; game.Player.PlayerKnown = 0;
        Memory<byte> participant = challenge.Participant(1);
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span.Slice(0xa4), 1);
        Memory<byte> options = challenge.Battle(1).Slice(0x59, 87); options.Span.Fill(0xcc);
        byte[]? sent = null; int moves = 0; var registry = connections.Registry; registry.BindDevicePin(null);
        uint token = registry.Track(new PacketConnection(), () => { }, () => { }, packet => sent = packet.ToArray());
        registry.Cleanup().Transceivers[11] = token;
        var dispatch = ClientPacketDispatch.Build(new PacketDispatchHooks { Now = () => 100, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } },
            game, connections, surface, new ClientChatWindowGlobals(), _ => { }, (_, _, _) => { },
            new ConnectionActivityHooks { WallSeconds = () => 100, FrameNumber = () => 100, Server = () => true, EraseStatus = (_, _) => { } },
            challenge, refreshMetaInfo: () => throw new InvalidOperationException("옵션 송신 뒤 정보 갱신"),
            moveMetaParticipant: current => { moves++; Assert.Equal(1f, BinaryPrimitives.ReadSingleLittleEndian(current.Span.Slice(0xa0, 4))); });
        byte[] packet = new byte[17]; packet[1] = 0x22; packet[4] = 1; packet[5] = 4; packet[0xf] = 1;
        var stop = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x22, 9, null, packet));
        Assert.Equal("옵션 송신 뒤 정보 갱신", stop.Message);
        Assert.Equal(1, moves);
        Assert.NotNull(sent); Assert.Equal(94, sent.Length);
        Assert.Equal(new byte[] { 1, 0x67, 4, 0, 1, 87, 0, 0, 2, 2, 0, 3 }, sent[..12]);
        Assert.All(options.Span.Slice(23, 40).ToArray(), value => Assert.Equal(0xcc, value));
        Assert.Equal(options.ToArray(), sent[7..]);
    }
}
