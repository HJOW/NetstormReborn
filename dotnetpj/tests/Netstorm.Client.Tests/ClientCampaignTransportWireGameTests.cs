using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 Game 수송의 내부 큐와 현재 Session에 메타 패킷이 도달하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>제품 복합 수송의 실제 내부 송수신과 세션 관문 검사다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientCampaignTransportWireGameTests
{
    /// <summary>실제 내부 양끝을 거친 참가자 기록은 현재 Session의 미설치 지형에서 명시적으로 멈춘다.</summary>
    [Fact]
    public void ProductTransportDeliversParticipantPacketToCurrentSession()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]), startup);
        // 실제 Game의 장기 소유자를 그대로 빌려 같은 Session과 분배기를 구성한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        typeof(ClientHostGame).GetMethod("PrepareNativeAssetTables", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals"); var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var local = Field<ClientLocalStateGlobals>("_localState"); var connections = Field<ClientConnectionGlobals>("_connections");
        var templates = Field<ClientStateResources>("_stateResources").Templates; var challenge = Field<ClientChallengeGlobals>("_challenge");
        var session = new HostSession(surface.Kernel, Field<GameRandom>("_gameRandom"), Field<CrtRandom>("_crtRandom"),
            sharedGameplay: gameplay, sharedLocal: local, sharedConnections: connections, sharedTemplates: templates,
            sharedWorldFrames: game.AssetTables.Frames, sharedSurface: surface);
        using var runtime = HostMissionRuntime.Create(session, surface.Storage, []); var transport = game.BindNativeCampaignTransport(session, runtime);
        gameplay.Authority.Server = true; surface.Storage.OwnerMode.Challenge = true; Assert.True(challenge.Prepare());
        transport.InternalTransport.RegisterLogin((_, _, _) => { }); transport.Serve(6799); transport.Connect(new byte[20], 6799);
        Assert.Equal(0, transport.Poll()); transport.Assign(-1, 1);
        byte[] packet = new byte[0x3b]; packet[0] = 1; packet[1] = 0x20; packet[2] = (byte)packet.Length; packet[4] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5), 0x12345678); Encoding.ASCII.GetBytes("Pilot\0").CopyTo(packet, 0x35);
        try
        {
            Assert.True(transport.Send(9, packet)); transport.Flush();
            var error = Assert.Throws<InvalidOperationException>(() => transport.Poll());
            Assert.Contains("지형 바인딩", error.Message);
            Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(challenge.Participant(2).Span[4..]));
            Assert.False(gameplay.RuntimeCallActive(session));
        }
        finally
        {
            transport.CloseRoom(); session.ReleasePlayerRecordViews(); transport.Dispose();
        }
    }
}
