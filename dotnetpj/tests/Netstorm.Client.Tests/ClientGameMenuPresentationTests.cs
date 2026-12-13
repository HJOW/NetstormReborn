using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 게임의 실제 자산·설정과 메뉴 장치 경계를 검사한다.

/// <summary>게임 메뉴 표시 장치가 같은 현재 자산·설정·번역을 읽는지 확인한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientGameMenuPresentationTests
{
    /// <summary>실제 자산의 랭크 아이콘과 설정 변경, 한국어 표시 바이트를 같은 Game에서 읽는다.</summary>
    [Fact]
    public void MenuPresentationUsesActualAssetsAndCurrentConfiguration()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        using var game = new ClientHostGame(new HostFrameDriver(screen, new InputQueue()), HostOptions.Parse([]), startup);
        typeof(ClientHostGame).GetMethod("PrepareNativeAssetTables", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        var hooks = new GameMenuGameHooks(); game.BindNativeGameMenuOuter(hooks);
        Assert.True(game.AssetTables.IconFrameCount((byte)'B') > 1);
        Assert.Contains("~[Iicon.B", hooks.RankPicture!(1));
        startup.Configuration.SetInt("edgeScroll", 1); Assert.Equal(1, hooks.Config!("edgeScroll"));
        startup.Configuration.SetInt("edgeScroll", 0); Assert.Equal(0, hooks.Config("edgeScroll"));
        int value = 23; hooks.ReadInt!("없는_설정", ref value); Assert.Equal(23, value);
        string encoded = Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText("메뉴 검사"));
        Assert.Equal("메뉴 검사", ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(hooks.Translate!(encoded))));
        Assert.Equal(1024u, hooks.Global!(0x531860)); Assert.Equal(768u, hooks.Global(0x531864));
        Assert.Equal(1u, hooks.Global(0x5c7910)); Assert.Equal(0u, hooks.Global(0x5c7b14));
        Assert.Equal(5u, hooks.Global(0x531900));
        startup.Configuration.SetInt("soundVolume", 3); Assert.Equal(3u, hooks.Global(0x531900));
        Assert.Equal(GameMenuCommands.GameMenuCommandValue(0x542928), hooks.Global(0x542928));
        Assert.Equal(0u, hooks.EditingMission!()); Assert.Equal(0u, hooks.Demo!());
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Global(0xffffffff));
    }
}
