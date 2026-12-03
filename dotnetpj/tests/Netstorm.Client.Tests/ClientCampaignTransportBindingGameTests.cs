using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 Game·Session·Runtime·Registry가 같은 수송 대여를 공유하는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>제품 수송 생성과 Session 연결의 실제 소유권 검사다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientCampaignTransportBindingGameTests
{
    /// <summary>실제 Game이 만든 수송을 같은 현재 Session에 묶고 Session 반납까지 유지한다.</summary>
    [Fact]
    public void ProductBindsCurrentSessionAndRetainsTransportUntilRelease()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        using var game = new ClientHostGame(new HostFrameDriver(new Screen(4, 2), new InputQueue()), HostOptions.Parse([]), startup);
        // 실제 Game의 장기 필드를 그대로 빌려 별도 전역 복사본을 만들지 않는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals"); var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var local = Field<ClientLocalStateGlobals>("_localState"); var connections = Field<ClientConnectionGlobals>("_connections");
        var templates = Field<ClientStateResources>("_stateResources").Templates;
        var session = new HostSession(surface.Kernel, Field<GameRandom>("_gameRandom"), Field<CrtRandom>("_crtRandom"),
            sharedGameplay: gameplay, sharedLocal: local, sharedConnections: connections, sharedTemplates: templates, sharedSurface: surface);
        using var runtime = HostMissionRuntime.Create(session, surface.Storage, []);
        var transport = game.BindNativeCampaignTransport(session, runtime);
        Assert.Same(transport, session.CampaignTransport.Transport); Assert.Same(transport.Dispatch, game.PacketDispatch);
        Assert.Same(connections.Registry, transport.Registry); Assert.True(transport.Dispatch.Registration(2).Leased);
        transport.Dispose(); Assert.False(transport.Released); session.ReleasePlayerRecordViews();
        Assert.True(transport.Released); Assert.Throws<InvalidOperationException>(() => session.CampaignTransport);
    }
}
