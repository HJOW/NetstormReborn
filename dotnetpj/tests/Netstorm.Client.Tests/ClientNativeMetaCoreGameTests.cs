using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// State19의 실제 Game Core·Template·중첩 깊이 공유를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/UberMeta.inc의 메타 Fort Core 읽기 결선이다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaCoreGameTests
{
    /// <summary>메타 Core를 현재 캐시에 읽고 같은 실제 로딩 깊이를 반환한다.</summary>
    [Fact]
    public void ReadsIntoCurrentMetaCoreAndRestoresDepth()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        using var game = new ClientHostGame(new HostFrameDriver(screen, new InputQueue()), HostOptions.Parse([]), startup);
        // 현재 Game이 소유한 실제 Player·Core·Template·표면만 빌린다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var gameplay = Field<ClientGameplayGlobals>("_gameplay"); var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var templates = Field<ClientStateResources>("_stateResources").Templates;
        gameplay.World.MissionPost = false; gameplay.World.Editor = 0;
        surface.Storage.OwnerMode.Challenge = true; gameplay.CoreData.Select(gameplay.Player, 1, 1, 1);
        templates.Install(1, new FortTemplate(), "core.fort"); var stream = templates.CreateSection(1, "CoreData");
        byte[] input = [0xe8, 3, 33, 0, 7, 5, 0x21, 0x43, 0x65, 0x87]; templates.WriteSection(stream, input);
        surface.Storage.LoadingDepthBox.Value = 7; game.ReadNativeMetaFortCore(1, 0);
        Assert.Equal(input, gameplay.CoreData.Cached()); Assert.True(gameplay.CoreData.Current.Equals(gameplay.CoreData.Cached().AsMemory()));
        Assert.Equal(1u, gameplay.CoreData.Active); Assert.Equal(7u, surface.Storage.LoadingDepthBox.Value);
    }
}
