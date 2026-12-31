using System.Text.Json;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 MapListTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>커스텀 맵 목록 창의 계산과 실제 부품으로 만든 창을 검사한다. 기준은 세 판본이 함께 쓰는 shared/editor-map-list 표본이다.</summary>
/// <remarks>2027-01-01 2.522(DN-MAPLIST-1)에서 추가했다.</remarks>
public sealed class MapListTests
{
    /// <summary>공통 표본 파일을 읽는다.</summary>
    /// <param name="name">파일 이름이다.</param>
    private static JsonElement Sample(string name)
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        // 실행 폴더에서 저장소 루트까지 올라간다.
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "shared", "editor-map-list", name))) folder = folder.Parent;
        Assert.NotNull(folder);
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(folder.FullName, "shared", "editor-map-list", name))).RootElement;
    }

    /// <summary>화면 높이별 줄 수와 모든 검색·페이지 표본이 기준 계산과 같다.</summary>
    [Fact]
    public void ModelMatchesSharedCases()
    {
        JsonElement data = Sample("cases.json"); int checks = 0;
        // 높이와 줄 수의 쌍이다.
        foreach (JsonElement pair in data.GetProperty("heights").EnumerateArray()) Assert.Equal(pair[1].GetInt32(), MapListModel.PageRows(pair[0].GetInt32()));
        // 표본마다 한 페이지를 견준다.
        foreach (JsonElement item in data.GetProperty("cases").EnumerateArray())
        {
            string[] names = [.. data.GetProperty("lists").GetProperty(item.GetProperty("list").GetString()!).EnumerateArray().Select(name => name.GetString()!)];
            MapListView view = MapListModel.View(names, item.GetProperty("query").GetString()!, item.GetProperty("page").GetInt32(), item.GetProperty("rows").GetInt32()); JsonElement want = item.GetProperty("expect");
            Assert.Equal((want.GetProperty("page").GetInt32(), want.GetProperty("pages").GetInt32(), want.GetProperty("found").GetInt32()), (view.Page, view.Pages, view.Found));
            Assert.Equal(want.GetProperty("rows").EnumerateArray().Select(row => row.GetInt32()), view.Rows); checks++;
        }

        Assert.True(checks >= 130);
    }

    /// <summary>여섯 언어의 문구가 공통 표와 같고 모르는 언어는 영어다.</summary>
    [Fact]
    public void PhrasesMatchSharedTexts()
    {
        // 언어마다 다섯 문구를 견준다.
        foreach (JsonProperty language in Sample("texts.json").EnumerateObject())
            foreach (MapListText text in Enum.GetValues<MapListText>())
                Assert.Equal(language.Value.GetProperty(text.ToString().ToLowerInvariant()).GetString(), MapListModel.Phrase(text, language.Name));
        Assert.Equal("Cancel", MapListModel.Phrase(MapListText.Cancel, "portuguese"));
    }

    /// <summary>실제 창에서 페이지 이동, 떼는 키, 새 맵, 안내 닫기, Esc가 계약대로 움직인다.</summary>
    [Fact]
    public void WindowPagesKeepsPlacesAndSurvivesNotice()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(640, 480);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var strings = new ScriptStringRing(); var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        using var entry = new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { });
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        var list = new HostMapListWindow(menu, windows, text, entry, menus, screen, () => { }); int created = 0; GumpButtonTree tree = menu.Tree;
        uint token = list.Show(new MapListWindowContext
        {
            Maps = [.. Enumerable.Range(0, 40).Select(index => new SoloMapRow($"Map_{index}", $"Map_{index}", index == 2, index != 3))], Language = "korean", Store = strings.Store, CreateMap = () => created++,
        });
        var root = Assert.IsType<MapListWindowNode>(tree.Node(token)); Assert.Equal(16, root.Rows); Assert.Equal(token, tree.LifeState.CurrentDialog);
        uint Send(uint code, uint first = 0) { uint result = tree.EventHooks.Handle!(token, code, first, 0); tree.Lifetime.Cleanup(); return result; } // 창에 사건 하나를 보내고 닫힌 자식을 정리한다.
        void Press(uint button) => Send(0x0200002c, tree.Node(button)!.Serial); // 버튼을 누른다.
        ScreenRect[] Places() => [.. new[] { root.PreviousPage, root.NextPage, root.Create, root.Cancel }.Select(tree.Collection.Bounds)]; // 네 버튼의 자리다.
        ScreenRect[] places = Places(); Assert.All(places, place => Assert.True(place.Left >= 0 && place.Top >= 0 && place.Right <= 640 && place.Bottom <= 480));
        Assert.Equal(Enumerable.Range(0, 16), root.View.Rows); Assert.Equal(1u, ((ScrollGumpArrowNode)tree.Node(root.PreviousPage)!).ButtonFlags & 1);
        Press(root.NextPage); Assert.Equal(1, root.View.Page); Assert.Equal(places, Places());
        // 키를 뗀 사건까지 보내도 한 번에 한 페이지만 움직인다.
        Send(0x220000); Send(0x220000 | InputCode.Release); Assert.Equal(2, root.View.Page); Assert.Equal(8, root.View.Rows.Count); Assert.Equal(1u, ((ScrollGumpArrowNode)tree.Node(root.NextPage)!).ButtonFlags & 1);
        Send(0x210000); Send(0x210000 | InputCode.Release); Assert.Equal(1, root.View.Page);
        entry.Entry.SetText(root.Entry, "map 1\0"u8); Send(0x020000bf); Assert.Equal(0, root.View.Page); Assert.Equal(11, root.View.Found); Assert.Equal(places, Places());
        entry.Entry.SetText(root.Entry, "none\0"u8); Send(0x020000bf); Assert.Equal(0u, root.List); Assert.NotEqual(0u, root.Empty); new HostGumpDrawing(menu, text, menus, screen, entry).Draw();
        Send(0x02000038); Press(root.Create); Assert.Equal(1, created); Assert.True(list.IsOpen); Assert.True(queue.Empty);
        // 안내를 닫는 Blank는 목록을 남기고, 화면을 바꾸는 닫기는 모두 닫는다.
        windows.KeepOnBlank = node => node is MapListWindowNode; windows.RequestCloseAll(blank: true); tree.Lifetime.Cleanup(); Assert.True(list.IsOpen); Assert.NotNull(tree.Node(root.Cancel));
        Send(InputCode.Release | 27); Assert.True(list.IsOpen); Send(27); Assert.False(list.IsOpen); Assert.Null(tree.Node(token)); Assert.Equal(0u, tree.LifeState.CurrentDialog); windows.CloseAll();
    }
}
