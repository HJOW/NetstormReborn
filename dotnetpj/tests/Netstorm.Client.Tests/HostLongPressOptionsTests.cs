using System.IO;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 길게 누르기 설정·메인 Options 연결 검사다.
// CP1451(설정·메인 Options)과 같은 키 해석·현재값 체크·저장·재실행을 DN 실제 팝업·Tell 경로로 확인한다.
// 2026-12-07 DN-LPRC-1용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>두 키의 정규화·저장·메인 Options 행·6개 언어 라벨을 검증한다.</summary>
public sealed class HostLongPressOptionsTests
{
    // 실제 메뉴 트리·HTML 장치로 팝업을 조립한다.
    private sealed class Scene : IDisposable
    {
        /// <summary>시험 장면이 사용하는 게임 데이터와 설정 적재 객체다.</summary>
        public readonly HostStartupScene Startup;
        /// <summary>메뉴를 그리는 1024x768 화면이다.</summary>
        public readonly Screen Screen;
        /// <summary>메뉴에 마우스와 키 입력을 전달하는 큐다.</summary>
        public readonly InputQueue Queue = new();
        /// <summary>Options 메뉴를 여는 메인 메뉴다.</summary>
        public readonly HostMainMenu Menu;
        /// <summary>메뉴가 띄우는 HTML 창의 생성과 닫기를 관리한다.</summary>
        public readonly HostHtmlWindows Windows;
        /// <summary>메뉴 항목의 글 조각을 보관하는 글 처리기다.</summary>
        public readonly HostHtmlText Text;
        /// <summary>하위 메뉴를 열고 관리하는 메뉴 관리자다.</summary>
        public readonly HostHtmlMenus Menus;
        /// <summary>메뉴 명령 문자열을 보관하는 링 버퍼다.</summary>
        public readonly ScriptStringRing Strings;
        /// <summary>입력 이벤트를 메뉴와 창에 나눠 주는 라우터다.</summary>
        public readonly HostMenuInput Router;
        /// <summary>마우스 위치에 여는 팝업 메뉴 장치다.</summary>
        public readonly HostPopupMenu Popup;
        /// <summary>입력 처리를 프레임 단위로 구동한다.</summary>
        public readonly HostFrameDriver Driver;
        /// <summary>게임 데이터를 읽어 화면, 메뉴, 입력 경로를 갖춘 시험 장면을 만든다.</summary>
        public Scene()
        {
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
            Startup = new HostStartupScene(data);
            Screen = new Screen(1024, 768);
            Assert.True(Screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            Startup.Draw(Screen);
            Menu = new HostMainMenu(Startup, Screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, _ => { });
            Strings = new ScriptStringRing();
            Windows = new HostHtmlWindows(Menu, Queue, () => 1, _ => { });
            Windows.BindParser(Startup, raw => ScriptCommand.QueueScriptCommand(raw, Queue, Strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            Text = new HostHtmlText(Menu, Windows, Screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            Text.Bind(Windows);
            Menus = new HostHtmlMenus(Menu, Windows, Text, Startup, Screen, (_, _) => { });
            Menus.BindInput(Queue, _ => { }, (_, _) => { });
            Popup = new HostPopupMenu(Menu, Windows, Menus, Screen, Startup, () => { }, () => { }, Strings);
            Router = new HostMenuInput(Menu, Windows, new HostHtmlFactory(Menu, Windows, Menus, Startup, Screen, Queue, Strings, () => 1, _ => 0, _ => { }), Queue, Strings, () => { }, _ => { });
            Router.BindPopup(Popup);
            Driver = new HostFrameDriver(Screen, Queue);
            Driver.BindInputHandler(Router.Dispatch);
        }
        /// <summary>열려 있는 창을 모두 닫아 장면을 정리한다.</summary>
        public void Dispose() { Windows.CloseAll(); }
        // Options 부모 열을 열고 같은 트리에서 찾는다.
        public MenuGumpNode OpenColumn()
        {
            Windows.CloseAll();
            Router.Post(new("Menu", "options"));
            Router.Tick();
            return Assert.Single(Menu.Tree.Create.Entries.Select(token => Menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 23);
        }
        // 부모 열을 열고 지정 부모 행을 펼쳐 보이는 자식을 돌려준다.
        public MenuGumpNode OpenParent(int parentIndex)
        {
            var column = OpenColumn();
            var position = Menu.Tree.Collection.Position(Menu.Tree.Create.Entries[column.Id]);
            int x = position.X + 8, y = position.Y + (int)column.Offsets[parentIndex] + 3;
            Router.NotifyPointer(new(0, x, y));
            Queue.Push(InputCode.LeftButton, x, y);
            Assert.False(Driver.ProcessInput());
            Router.FinishFrame();
            var child = Assert.Single(Menu.Tree.Create.Entries.Select(token => Menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node is MenuGumpNode candidate && ((GumpCreateNode)candidate).Flags == 0 ? false : (((GumpCreateNode)node).Flags & 1U) != 0 && node.ItemCount != 23);
            Assert.NotEqual(0U, ((GumpCreateNode)child).Flags & 1U);
            return child;
        }
        // 보이는 자식의 지정 행을 골라 실제 명령을 분배한다.
        public void SelectChild(MenuGumpNode child, int childIndex)
        {
            var position = Menu.Tree.Collection.Position(Menu.Tree.Create.Entries[child.Id]);
            int x = position.X + 8, y = position.Y + (int)child.Offsets[childIndex] + 3;
            Router.FinishFrame();
            Router.NotifyPointer(new(0, x, y));
            Queue.Push(InputCode.LeftButton, x, y);
            Assert.False(Driver.ProcessInput());
            Router.Tick();
            Router.FinishFrame();
        }
        // 부모 열의 지정 행을 직접 눌러 Tell 계열 명령을 실행한다.
        public void ClickParent(int parentIndex)
        {
            var column = OpenColumn();
            var position = Menu.Tree.Collection.Position(Menu.Tree.Create.Entries[column.Id]);
            int x = position.X + 8, y = position.Y + (int)column.Offsets[parentIndex] + 3;
            Router.NotifyPointer(new(0, x, y));
            Queue.Push(InputCode.LeftButton, x, y);
            Assert.False(Driver.ProcessInput());
            Router.Tick();
            Router.FinishFrame();
        }
    }

    /// <summary>메인 Options의 서버 진단 행은 현재 passedDiags 값을 체크로 보인다. 근거: cpppj RawGameMenus.cpp 167행. (2026-12-26 2.477)</summary>
    [Theory]
    [InlineData("0", false)]
    [InlineData("1", true)]
    public void ServerDiagnosticRowShowsCurrentCheck(string value, bool expected)
    {
        using var scene = new Scene();
        scene.Startup.Configuration.SetInt("passedDiags", int.Parse(value));
        var column = scene.OpenColumn();
        // 길게 누르기 시간(18)과 구분선(19) 다음이 서버 진단(20)이다. 라벨은 언어에 따라 달라 행 번호로 찾는다.
        var row = column.Items[20];
        Assert.Equal(expected, (row.Flags & 4u) != 0);
    }

    /// <summary>누락·잘못된 값은 기본값으로 읽는다.</summary>
    [Fact]
    public void MissingAndInvalidFallBackToDefaults()
    {
        using var scene = new Scene();
        // 누락이면 켜짐·1.5초다.
        string raw = "";
        Assert.True(LongPress.NormalizeEnabled(LongPress.ParseConfigInt(raw)));
        Assert.Equal(1500, LongPress.NormalizeMs(LongPress.ParseConfigInt(raw)));
        // CP가 무효로 표시한 값도 기본값이다.
        foreach (string bad in new[] { "abc", "", "1.5", "-1", " 0", "1500 " })
        {
            Assert.Null(LongPress.ParseConfigInt(bad));
            Assert.True(LongPress.NormalizeEnabled(LongPress.ParseConfigInt(bad)));
            Assert.Equal(1500, LongPress.NormalizeMs(LongPress.ParseConfigInt(bad)));
        }
        // CP와 같은 무효 ms(범위 밖)도 기본값이다.
        Assert.Equal(1500, LongPress.NormalizeMs(LongPress.ParseConfigInt("1234")));
        Assert.Equal(1500, LongPress.NormalizeMs(LongPress.ParseConfigInt("999")));
        // CP와 같이 7은 켜짐으로 읽는다.
        Assert.True(LongPress.NormalizeEnabled(LongPress.ParseConfigInt("7")));
    }

    /// <summary>유효한 값은 그대로 정규화된다.</summary>
    [Fact]
    public void ValidValuesNormalize()
    {
        Assert.False(LongPress.NormalizeEnabled(LongPress.ParseConfigInt("0")));
        Assert.True(LongPress.NormalizeEnabled(LongPress.ParseConfigInt("1")));
        Assert.Equal(2500, LongPress.NormalizeMs(LongPress.ParseConfigInt("2500")));
    }

    /// <summary>Tell 대상 해석·저장이 정확한 형식만 받아들인다.</summary>
    [Fact]
    public void TrySetTargetsRoundTrip()
    {
        using var scene = new Scene();
        Assert.True(scene.Popup.TrySetLongPress("Patch1101.SetLongPress(0)"));
        Assert.Equal(0, scene.Startup.Configuration.GetInt("longPressRightClick"));
        Assert.True(scene.Popup.TrySetLongPress("patch1101.setlongpress(1)"));
        Assert.Equal(1, scene.Startup.Configuration.GetInt("longPressRightClick"));
        Assert.True(scene.Popup.TrySetLongPressMs("Patch1101.SetLongPressMs(2500)"));
        Assert.Equal(2500, scene.Startup.Configuration.GetInt("longPressRightClickMs"));
        // 접두 일치는 소비하되 잘못된 값은 쓰지 않는다.
        Assert.True(scene.Popup.TrySetLongPress("Patch1101.SetLongPress(2)"));
        Assert.Equal(1, scene.Startup.Configuration.GetInt("longPressRightClick"));
        Assert.True(scene.Popup.TrySetLongPressMs("Patch1101.SetLongPressMs(1250)"));
        Assert.Equal(2500, scene.Startup.Configuration.GetInt("longPressRightClickMs"));
        Assert.True(scene.Popup.TrySetLongPressMs("Patch1101.SetLongPressMs(99999999999)"));
        Assert.Equal(2500, scene.Startup.Configuration.GetInt("longPressRightClickMs"));
        Assert.False(scene.Popup.TrySetLongPress("Patch1101.SetLongPressMs(1000)"));
        Assert.False(scene.Popup.TrySetLongPressMs("Patch1101.SetLongPress(1)"));
        Assert.False(scene.Popup.TrySetLongPress("Patch1101.SetDifficulty(1)"));
    }

    /// <summary>미션 문맥에서는 Tell을 소비만 하고 설정은 바꾸지 않는다.</summary>
    [Fact]
    public void GatedInMissionContext()
    {
        using var scene = new Scene();
        scene.Popup.TrySetLongPress("Patch1101.SetLongPress(1)");
        scene.Popup.TrySetLongPressMs("Patch1101.SetLongPressMs(1500)");
        scene.Popup.CanEditDifficulty = () => false;
        Assert.True(scene.Popup.TrySetLongPress("Patch1101.SetLongPress(0)"));
        Assert.True(scene.Popup.TrySetLongPressMs("Patch1101.SetLongPressMs(1000)"));
        Assert.Equal(1, scene.Startup.Configuration.GetInt("longPressRightClick"));
        Assert.Equal(1500, scene.Startup.Configuration.GetInt("longPressRightClickMs"));
    }

    /// <summary>메뉴 Tell 경로가 설정을 바꾼다.</summary>
    [Fact]
    public void ShowTellIntegrationSetsConfig()
    {
        using var scene = new Scene();
        scene.Router.Post(new("Tell", "Patch1101.SetLongPress(0)"));
        scene.Router.Tick();
        Assert.Equal(0, scene.Startup.Configuration.GetInt("longPressRightClick"));
        scene.Router.Post(new("Tell", "Patch1101.SetLongPressMs(2000)"));
        scene.Router.Tick();
        Assert.Equal(2000, scene.Startup.Configuration.GetInt("longPressRightClickMs"));
    }

    /// <summary>저장한 원문을 다시 읽으면 같은 정규화 값이 유지된다.</summary>
    [Fact]
    public void SaveRelaunchRoundTrip()
    {
        var first = new Netstorm.Core.Original.ConfigInterface(null);
        first.SetInt("longPressRightClick", 0);
        first.SetInt("longPressRightClickMs", 2500);
        Assert.Equal("0", first.Configuration.Get("longPressRightClick"));
        Assert.Equal("2500", first.Configuration.Get("longPressRightClickMs"));
        // 재실행은 저장된 원문을 그대로 읽는다.
        var second = new Netstorm.Core.Original.ConfigInterface(null);
        second.Configuration.Assign(first.Configuration.Text);
        Assert.False(LongPress.NormalizeEnabled(LongPress.ParseConfigInt(ReadRaw(second, "longPressRightClick"))));
        Assert.Equal(2500, LongPress.NormalizeMs(LongPress.ParseConfigInt(ReadRaw(second, "longPressRightClickMs"))));
        // 저장 원문을 다시 읽는 지역 함수다.
        static string ReadRaw(Netstorm.Core.Original.ConfigInterface config, string key)
        { string raw = ""; config.ReadString(key, ref raw); return raw; }
    }

    /// <summary>메인 Options 난이도 하위 메뉴가 해금된 양끝을 표시 순서대로 노출하고 잠근 선택을 막는다.</summary>
    [Fact]
    public void OptionsMenuShowsUnlockedDifficultyRowsInOrder()
    {
        using var scene = new Scene();
        var locked = scene.OpenParent(4);
        Assert.Equal(3u, locked.ItemCount);
        Assert.Equal(new[] { 1, 2, 3 }, locked.Items.Take(3).Select(item => int.Parse(scene.Strings.Resolve(item.Parameter)["Patch1101.SetDifficulty(".Length..^1])).ToArray());
        // 잠긴 양끝 Tell은 소비되지만 저장하지 않는다.
        Assert.True(scene.Popup.TrySetDifficulty("Patch1101.SetDifficulty(4)"));
        Assert.Equal(0, scene.Startup.Configuration.GetInt("difficulty"));
        Assert.True(scene.Popup.TrySetDifficulty("Patch1101.SetDifficulty(5)"));
        Assert.Equal(0, scene.Startup.Configuration.GetInt("difficulty"));
        Assert.True(scene.Popup.TrySetDifficulty("Patch1101.SetDifficulty(10)"));
        Assert.Equal(0, scene.Startup.Configuration.GetInt("difficulty"));

        scene.Startup.Configuration.SetInt(AiDifficulty.VeryEasyUnlockedKey, 1);
        scene.Startup.Configuration.SetInt(AiDifficulty.VeryHardUnlockedKey, 1);
        var unlocked = scene.OpenParent(4);
        Assert.Equal(5u, unlocked.ItemCount);
        Assert.Equal(new[] { 4, 1, 2, 3, 5 }, unlocked.Items.Take(5).Select(item => int.Parse(scene.Strings.Resolve(item.Parameter)["Patch1101.SetDifficulty(".Length..^1])).ToArray());
        Assert.True(scene.Popup.TrySetDifficulty("Patch1101.SetDifficulty(4)"));
        Assert.Equal(4, scene.Startup.Configuration.GetInt("difficulty"));
        Assert.True(scene.Popup.TrySetDifficulty("Patch1101.SetDifficulty(5)"));
        Assert.Equal(5, scene.Startup.Configuration.GetInt("difficulty"));
        // 잠긴 값이 저장된 상태에서 해금이 없으면 보통 행을 체크한다.
        scene.Startup.Configuration.SetInt(AiDifficulty.VeryEasyUnlockedKey, 0);
        scene.Startup.Configuration.SetInt(AiDifficulty.VeryHardUnlockedKey, 0);
        scene.Startup.Configuration.SetInt("difficulty", 4);
        var reLocked = scene.OpenParent(4);
        Assert.Equal(3u, reLocked.ItemCount);
        Assert.NotEqual(0U, reLocked.Items[1].Flags & 4U);
    }

    /// <summary>Options에 토글·시간 하위 메뉴가 현재값 체크와 함께 있다.</summary>
    [Fact]
    public void OptionsMenuShowsToggleAndTimeSubmenu()
    {
        using var scene = new Scene();
        scene.Popup.TrySetLongPress("Patch1101.SetLongPress(1)");
        scene.Popup.TrySetLongPressMs("Patch1101.SetLongPressMs(2000)");
        var column = scene.OpenColumn();
        // 토글 행(17)은 켜짐 체크, 시간 하위(18)는 다섯 행이다. 체크 비트는 AddChecked의 4다.
        Assert.NotEqual(0U, column.Items[17].Flags & 4U);
        var times = scene.OpenParent(18);
        Assert.Equal(5u, times.ItemCount);
        Assert.All(times.Items.Take(5), item => Assert.Equal(0x02000095U, item.Command));
        // 현재값(2000)에만 체크가 있다.
        Assert.Equal(0U, times.Items[0].Flags & 4U);
        Assert.Equal(0U, times.Items[1].Flags & 4U);
        Assert.NotEqual(0U, times.Items[2].Flags & 4U);
        Assert.Equal(0U, times.Items[3].Flags & 4U);
        Assert.Equal(0U, times.Items[4].Flags & 4U);
    }

    /// <summary>토글·시간 행 클릭이 실제 설정을 바꾼다.</summary>
    [Fact]
    public void OptionsMenuClicksChangeSettings()
    {
        using var scene = new Scene();
        scene.Popup.TrySetLongPress("Patch1101.SetLongPress(1)");
        scene.Popup.TrySetLongPressMs("Patch1101.SetLongPressMs(1500)");
        // 토글 행(17)을 누르면 꺼진다.
        scene.ClickParent(17);
        Assert.Equal(0, scene.Startup.Configuration.GetInt("longPressRightClick"));
        // 시간 자식(1000)을 고르면 1000이 저장된다.
        scene.SelectChild(scene.OpenParent(18), 0);
        Assert.Equal(1000, scene.Startup.Configuration.GetInt("longPressRightClickMs"));
    }

    /// <summary>여섯 언어의 번역 표에 일곱 키가 모두 있다.</summary>
    [Fact]
    public void SixLanguagesContainSevenKeys()
    {
        string root = RepositoryRoot();
        string[] keys = ["Long Press Right Click", "Long Press Time", "1.0 sec", "1.5 sec", "2.0 sec", "2.5 sec", "3.0 sec"];
        // 영어는 원문 그대로 쓴다.
        // 다섯 번역 표를 순서대로 확인한다.
        foreach (string language in new[] { "korean", "japanese", "french", "german", "spanish" })
        {
            byte[] data = File.ReadAllBytes(Path.Combine(root, "assets", "lang", language, $"xlat.{language}"));
            XlatTable table = XlatTable.FromFileBytes(data);
            // 일곱 키를 순서대로 확인한다.
            foreach (string key in keys)
                Assert.True(table.TryTranslate(key, out string? translated) && !string.IsNullOrEmpty(translated));
        }
        // 한국어·일본어 대표 문구를 고정한다.
        XlatTable korean = XlatTable.FromFileBytes(File.ReadAllBytes(Path.Combine(root, "assets", "lang", "korean", "xlat.korean")));
        Assert.Equal("길게 눌러 오른쪽 클릭", korean.Translate("Long Press Right Click"));
        Assert.Equal("1.5초", korean.Translate("1.5 sec"));
        XlatTable japanese = XlatTable.FromFileBytes(File.ReadAllBytes(Path.Combine(root, "assets", "lang", "japanese", "xlat.japanese")));
        Assert.Equal("長押しで右クリック", japanese.Translate("Long Press Right Click"));
        // 번역 표가 있으면 라벨이 번역되고 없으면 영어 원문이다.
        Assert.Equal("Long Press Right Click", XlatTable.Empty.Translate("Long Press Right Click"));
        // 저장소 루트를 거슬러 올라가 assets/lang을 찾는다.
        static string RepositoryRoot()
        {
            DirectoryInfo? dir = new(AppContext.BaseDirectory);
            // 실행 폴더에서 위로 최대 8단계 올라가며 assets/lang이 있는 저장소 루트를 찾는다.
            for (int level = 0; level < 8 && dir != null; level++, dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "assets", "lang");
                if (Directory.Exists(candidate)) return dir.FullName;
            }
            throw new InvalidOperationException("저장소 assets/lang 폴더 없음");
        }
    }

    /// <summary>「향상된 에셋 사용」 행은 기본 꺼짐이고 누르면 저장 값과 체크가 바뀐다. 묶음을 쓸 수 없으면 눌러도 바뀌지 않는다. 2026-12-25 DN-ENH-4에서 추가했다.</summary>
    [Fact]
    public void EnhancedAssetsRowTogglesOnlyWhenAvailable()
    {
        using var scene = new Scene();
        bool available = true; scene.Popup.EnhancedAssetsAvailable = () => available;
        // 이 행이 생기면 부모 열은 24칸이고 Anti-Aliasing(16) 다음이 이 행이다.
        MenuGumpNode Open()
        {
            scene.Windows.CloseAll(); scene.Router.Post(new("Menu", "options")); scene.Router.Tick();
            return Assert.Single(scene.Menu.Tree.Create.Entries.Select(token => scene.Menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 24);
        }
        // 행을 실제 포인터 입력으로 누른다.
        void Click()
        {
            MenuGumpNode column = Open(); var position = scene.Menu.Tree.Collection.Position(scene.Menu.Tree.Create.Entries[column.Id]);
            int x = position.X + 8, y = position.Y + (int)column.Offsets[17] + 3;
            scene.Router.NotifyPointer(new(0, x, y)); scene.Queue.Push(InputCode.LeftButton, x, y);
            Assert.False(scene.Driver.ProcessInput()); scene.Router.Tick(); scene.Router.FinishFrame();
        }
        // Options 메뉴의 18번째 항목에 체크 표시가 있는지 돌려준다.
        bool Checked() => (Open().Items[17].Flags & 4u) != 0;
        // 저장된 향상 에셋 설정 값을 읽어 돌려준다.
        string? Saved() => scene.Startup.Configuration.Configuration.Get(EnhancedAssets.ConfigKey);
        Assert.False(Checked());
        Click(); Assert.Equal("1", Saved()); Assert.True(Checked());
        available = false; Click(); Assert.Equal("1", Saved());
        available = true; Click(); Assert.Equal("0", Saved()); Assert.False(Checked());
    }

    /// <summary>「향상된 에셋 사용」 문구가 영어 외 다섯 언어 표에 모두 있다. 2026-12-25 DN-ENH-4에서 추가했다.</summary>
    [Theory]
    [InlineData("korean", "향상된 에셋 사용")]
    [InlineData("japanese", "高画質アセットを使用")]
    [InlineData("german", "Verbesserte Grafiken verwenden")]
    [InlineData("french", "Utiliser les graphismes améliorés")]
    [InlineData("spanish", "Usar gráficos mejorados")]
    public void EnhancedAssetsLabelIsTranslated(string language, string expected)
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        string table = File.ReadAllText(Path.Combine(data, "d", "xlat." + language)).ReplaceLineEndings("\n");
        Assert.Contains($"***\n{EnhancedAssets.OptionLabel}\n---\n{expected}\n===", table);
    }
}
