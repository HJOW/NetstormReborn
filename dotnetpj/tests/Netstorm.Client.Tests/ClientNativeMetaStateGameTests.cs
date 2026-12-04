using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 같은 실제 Game의 State19 전역과 HTML 배경을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/UberMeta.inc의 현재 Game 전역 결선을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaStateGameTests
{
    /// <summary>같은 장기 저장소를 빌리고 생성만으로 값이나 CS를 변경하지 않는다.</summary>
    [Fact]
    public void GlobalsBorrowActualGameOwnersWithoutEffects()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var windows = new HostHtmlWindows(menu, input, () => 1, _ => { }); windows.BindParser(startup, _ => { });
        typeof(ClientHostGame).GetField("_htmlWindows", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, windows);
        // 검사 대상과 같은 Game의 실제 소유자만 조회한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState"); var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var gameplay = Field<ClientGameplayGlobals>("_gameplay"); var challenge = Field<ClientChallengeGlobals>("_challenge");
        uint pending = local.MetaPending.Value; byte first = windows.Parser!.Globals.Background[0];
        var globals = game.BindNativeMetaStateGlobals();
        Assert.Same(local.State, globals.State); Assert.True(globals.Background.Equals(windows.Parser!.Globals.Background.AsMemory()));
        Assert.Same(local.MetaCdPresent, globals.CdPresent); Assert.Same(surface.Storage.OwnerMode, globals.OwnerMode);
        Assert.Same(gameplay.Authority, globals.Authority); Assert.Same(local.MetaPending, globals.Pending);
        Assert.Same(gameplay.Player, globals.Player); Assert.Same(local.HudModeCommand, globals.HudCommand);
        Assert.Same(local.AmbientSound, globals.Ambient); Assert.Same(challenge, globals.Challenge);
        Assert.Equal(pending, local.MetaPending.Value); Assert.Equal(first, windows.Parser!.Globals.Background[0]); Assert.Equal(0u, challenge.Current);
        var hooks = game.BindNativeMetaStateHooks();
        Assert.Equal(pending, local.MetaPending.Value); Assert.Equal(first, windows.Parser!.Globals.Background[0]);
        Assert.NotNull(hooks.LoadCore); Assert.NotNull(hooks.Hud); Assert.NotNull(hooks.BattleChannel);
        // 현재 창이 없을 때 Chat 공장을 요구하지 않고 실제 현재 분배기에 요청한다.
        hooks.InputVisible!(1); hooks.Request!(34);
        Assert.Equal(34u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Immediate.Span));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        // 연결 상태도 같은 Game의 현재 캐시와 포트를 그대로 빌린다.
        var connected = game.BindNativeMetaConnectedGlobals();
        Assert.Same(local.State, connected.State); Assert.Same(local.MetadataMode, connected.MetadataMode);
        Assert.Same(local.MetaConnected, connected.Connected); Assert.Same(local.ConnectionNotified, connected.Notified);
        Assert.Same(local.CachedPeerIndex, connected.PeerIndex); Assert.Same(local.CachedPeerValue, connected.PeerValue);
        Assert.Same(local.CachedPeerFieldA4, connected.Battle); Assert.Same(local.CachedPeerFieldA8, connected.Seat);
        Assert.Same(gameplay.GameServerPort, connected.GamePort); Assert.Equal(34u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Immediate.Span));
        // 로그인 상태도 현재 같은 CS와 NSInfo 영역을 직접 빌린다.
        var login = game.BindNativeMetaLoginGlobals(); var info = Field<ClientNsInfoGlobals>("_nsInfoGlobals");
        Assert.Same(local.State, login.State); Assert.Same(challenge, login.Challenge); Assert.Same(info.Zone, login.Zone);
        Assert.Equal(0u, challenge.Current); Assert.Equal(34u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Immediate.Span));
    }
}
