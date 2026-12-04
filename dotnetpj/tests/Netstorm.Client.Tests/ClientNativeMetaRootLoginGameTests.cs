using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;

// Root 로그인 요청이 같은 실제 Game 전역을 읽는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 Game 전역의 Root 로그인 연결이다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaRootLoginGameTests
{
    /// <summary>현재 서버 행·구독자·Core 가중치가 실제 송신 바이트에 반영된다.</summary>
    [Fact]
    public void CurrentGameOwnersSupplyActualRootLoginFields()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        var game = new ClientHostGame(new HostFrameDriver(screen, new InputQueue()), HostOptions.Parse([]), startup);
        // 제품이 보유한 장기 전역을 검사에서 직접 준비한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        try
        {
            var gameplay = Field<ClientGameplayGlobals>("_gameplay"); var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var local = Field<ClientLocalStateGlobals>("_localState"); var info = Field<ClientNsInfoGlobals>("_nsInfoGlobals");
            var subscriber = Field<ClientSubscriberGlobals>("_subscriberGlobals");
            ClientPlayerRuntime.Initialize(gameplay); surface.Storage.OwnerMode.Challenge = true;
            gameplay.CoreData.Select(gameplay.Player, 1, 1, 1); gameplay.CoreData.Current.Span[..10].Clear();
            gameplay.CoreData.Current.Span[5] = 7; subscriber.MySubscriber.Value = 1234;
            info.Servers.Add("127.0.0.1;Local;37"); BinaryPrimitives.WriteUInt32LittleEndian(local.State.Phase.Span[0x44..], 0);
            byte[]? observed = null; var hooks = game.BindNativeMetaRootLoginHooks((target, bytes) =>
            { Assert.Equal(10, target); observed = bytes.ToArray(); return true; });
            ClientMetaRootLogin.Send(10, hooks); Assert.NotNull(observed);
            Assert.Equal(37, BinaryPrimitives.ReadInt32LittleEndian(observed.AsSpan(6)));
            Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(observed.AsSpan(10)));
            Assert.Equal(1234u, BinaryPrimitives.ReadUInt32LittleEndian(observed.AsSpan(14)));
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Phase.Span[0x44..], 99);
            ClientMetaRootLogin.Send(10, hooks); Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(observed.AsSpan(6)));
        }
        finally { game.Dispose(); }
    }
}
