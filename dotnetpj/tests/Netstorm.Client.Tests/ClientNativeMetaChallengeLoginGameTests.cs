using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;

// Challenge 로그인 장치가 실제 Game의 현재 전역을 읽는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Challenge 로그인 요청의 실제 Game 장치다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaChallengeLoginGameTests
{
    /// <summary>Chat 재생성과 현재 Core·상태·언어·구독자·이름을 같은 Game에서 읽는다.</summary>
    [Fact]
    public void CurrentGameSuppliesChatCoreLanguageAndIdentity()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        var game = new ClientHostGame(new HostFrameDriver(screen, new InputQueue()), HostOptions.Parse([]), startup);
        // 실제 제품 수명 전역을 준비한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        try
        {
            var gameplay = Field<ClientGameplayGlobals>("_gameplay"); var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var local = Field<ClientLocalStateGlobals>("_localState"); var info = Field<ClientNsInfoGlobals>("_nsInfoGlobals");
            var subscriber = Field<ClientSubscriberGlobals>("_subscriberGlobals");
            ClientPlayerRuntime.Initialize(gameplay); surface.Storage.OwnerMode.Challenge = true;
            gameplay.CoreData.Select(gameplay.Player, 1, 1, 1); gameplay.CoreData.Current.Span[..10].Clear(); gameplay.CoreData.Current.Span[5] = 9;
            subscriber.MySubscriber.Value = 4321; "HJOW\0"u8.CopyTo(subscriber.Handle); game.LanguageGlobals.Current.Value = 4; info.PassedDiags.Value = 1;
            int target = 0; var hooks = game.BindNativeMetaChallengeLoginHooks((value, _) => { target = value; return true; });
            hooks.InitializeChat!(); Assert.NotEqual(0u, game.ChatManagerGlobals.Current.Value);
            Assert.Equal(4321u, hooks.Subscriber!()); Assert.True(hooks.CurrentState!().Equals(local.State.Current));
            Assert.True(hooks.Core!().Equals(gameplay.CoreData.Current)); Assert.Equal(9, hooks.Weight!(hooks.Core!()));
            Assert.Equal(4, hooks.Language!()); Assert.True(hooks.PassedDiagnostics!()); Assert.NotNull(hooks.CdPresent);
            Assert.Equal("HJOW\0"u8.ToArray(), hooks.Handle!().Span[..5].ToArray());
            Assert.True(hooks.Send!(11, new byte[300])); Assert.Equal(11, target);
        }
        finally { game.Dispose(); }
    }
}
