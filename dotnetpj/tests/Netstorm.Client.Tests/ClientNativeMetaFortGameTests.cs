using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// State19의 실제 Fort 파일 준비와 장기 Template 읽기를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/UberMeta.inc의 현재 Fort 파일 경계를 실제 Game에서 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaFortGameTests
{
    /// <summary>읽기 전용 에셋을 임시 작업 공간에 준비하고 같은 장기 Template 슬롯에 읽는다.</summary>
    [Fact]
    public void LoadsCurrentFortThroughActualWorkspace()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        byte[] source = startup.Files.TryReadAllBytes("d/BC1Menu.fort")!; Assert.NotEmpty(source);
        temp.Seed("d/BC1Menu.fort", source); startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        // 현재 Game의 같은 장기 전역만 검사에 빌린다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var resources = Field<ClientStateResources>("_stateResources");
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, Field<ScriptStringRing>("_scriptStrings"), _ => { }, workspace: workspace,
            sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        typeof(ClientHostGame).GetField("_editor", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, editor);
        Encoding.ASCII.GetBytes("BC1Menu\0").CopyTo(resources.FortNames.CurrentBytes());
        typeof(ClientHostGame).GetMethod("PrepareNativeAssetTables", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        string path = game.PrepareNativeMetaFortPath();
        Assert.StartsWith(Path.GetFullPath(temp.Work) + Path.DirectorySeparatorChar, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(source, File.ReadAllBytes(path)); game.LoadNativeMetaFort(1, path);
        Assert.Equal(1, EditorFortFileDevices.ExistingEditorTemplateValid(resources.Templates, 1));
        Assert.Equal(source, File.ReadAllBytes(Path.Combine(temp.Source, "d", "BC1Menu.fort")));
    }
}
