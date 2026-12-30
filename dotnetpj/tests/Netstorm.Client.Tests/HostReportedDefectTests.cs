using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 배포판 사용자 제보(옵션 번역·다리 단축키·메뉴 ESC·사제 메뉴 위치)의 회귀를 검증한다.

/// <summary>제보된 메뉴·입력·설정 결함이 제품 경로에서 다시 나타나지 않는지 검사한다.</summary>
/// <remarks>DN-OPTTR-1·DN-BRKEY-1·DN-OBJPOS-1·DN-ESC-1을 실제 메뉴·입력·설정 장치에서 확인한다. 2026-12-22에 추가했다.</remarks>
[Collection("ErrorLogSerial")]
public sealed class HostReportedDefectTests
{
    /// <summary>실제 옵션·Help 팝업을 만들고 현재 번역표를 전달하는 시험 장면이다.</summary>
    private sealed class PopupScene : IDisposable
    {
        /// <summary>로딩된 게임 자료와 번역표다.</summary>
        public readonly HostStartupScene Startup;
        /// <summary>논리 화면이다.</summary>
        public readonly Screen Screen;
        /// <summary>실제 입력 큐다.</summary>
        public readonly InputQueue Queue = new();
        /// <summary>메인 메뉴 버튼 트리다.</summary>
        public readonly HostMainMenu Menu;
        /// <summary>HTML Tell 창 소유자다.</summary>
        public readonly HostHtmlWindows Windows;
        /// <summary>스타일 텍스트 장치다.</summary>
        public readonly HostHtmlText Text;
        /// <summary>controlled 메뉴 트리다.</summary>
        public readonly HostHtmlMenus Menus;
        /// <summary>메뉴 입력 분배기다.</summary>
        public readonly HostFrameDriver Driver;
        /// <summary>실제 옵션·Help 팝업이다.</summary>
        public readonly HostPopupMenu Popup;
        /// <summary>시험용 메뉴 입력 분배기다.</summary>
        public readonly HostMenuInput Router;

        /// <summary>지정 번역 함수로 실제 메뉴 장면을 조립한다.</summary>
        /// <param name="translate">영어 원문을 현재 언어 표시 문자열로 바꾸는 함수다.</param>
        public PopupScene(Func<string, string>? translate)
        {
            string? data = GameDataLocator.FindDataDirectory(); if (data is null) throw new InvalidOperationException("게임 자료 디렉터리 없음");
            Startup = new HostStartupScene(data); Screen = new Screen(1024, 768);
            if (!Screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)) throw new InvalidOperationException("시험 화면 초기화 실패");
            Startup.Draw(Screen);
            var strings = new ScriptStringRing();
            Menu = new HostMainMenu(Startup, Screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
                action => Router.Post(action));
            Windows = new HostHtmlWindows(Menu, Queue, () => 1, _ => { });
            Windows.BindParser(Startup, raw => ScriptCommand.QueueScriptCommand(raw, Queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            Text = new HostHtmlText(Menu, Windows, Screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            Text.Bind(Windows);
            Menus = new HostHtmlMenus(Menu, Windows, Text, Startup, Screen, (_, _) => { });
            Menus.BindInput(Queue, _ => { }, (_, _) => { });
            var factory = new HostHtmlFactory(Menu, Windows, Menus, Startup, Screen, Queue, strings, () => 1, _ => 0, _ => { });
            Popup = new HostPopupMenu(Menu, Windows, Menus, Screen, Startup, () => { }, () => { }, strings) { TranslateLabel = translate };
            Router = new HostMenuInput(Menu, Windows, factory, Queue, strings, () => { }, _ => { });
            Router.BindPopup(Popup);
            Driver = new HostFrameDriver(Screen, Queue);
            Driver.BindInputHandler(Router.Dispatch);
        }

        /// <summary>Options 부모 열을 열고 23행 메뉴 노드를 반환한다.</summary>
        /// <returns>부모 옵션 열 노드다.</returns>
        public MenuGumpNode OpenColumn()
        {
            Windows.CloseAll();
            Router.Post(new("Menu", "options")); Router.Tick();
            return Menu.Tree.Create.Entries.Select(Menu.Tree.Node).OfType<MenuGumpNode>().Single(node => node.ItemCount == 23);
        }

        /// <summary>Options의 지정 부모 행을 실제 클릭해 펼친 자식 열을 반환한다.</summary>
        /// <param name="parentIndex">부모 열의 0 기준 행 번호다.</param>
        /// <returns>펼쳐진 자식 메뉴 노드다.</returns>
        public MenuGumpNode OpenParent(int parentIndex)
        {
            MenuGumpNode column = OpenColumn();
            ScreenPoint position = Menu.Tree.Collection.Position(Menu.Tree.Create.Entries[column.Id]);
            int x = position.X + 8, y = position.Y + (int)column.Offsets[parentIndex] + 3;
            Router.NotifyPointer(new(0, x, y));
            Queue.Push(InputCode.LeftButton, x, y);
            Assert.False(Driver.ProcessInput());
            Router.FinishFrame();
            return Menu.Tree.Create.Entries.Select(Menu.Tree.Node).OfType<MenuGumpNode>()
                .Single(node => node.ItemCount != 23 && (node.Flags & 1U) != 0);
        }

        /// <summary>시험 HTML 창과 메뉴 트리 소유를 반납한다.</summary>
        public void Dispose() => Windows.CloseAll();
    }

    /// <summary>메뉴 항목의 스타일 문자열을 실제 파싱 조각에서 복원한다.</summary>
    /// <param name="text">같은 메뉴 트리를 쓰는 스타일 텍스트 장치다.</param>
    /// <param name="item">표시 문자열을 읽을 메뉴 항목이다.</param>
    /// <returns>원문 표시 BYTE를 해독한 문자열이다.</returns>
    private static string ItemText(HostHtmlText text, MenuGumpItem item)
    {
        if ((item.Flags & 0x400) == 0)
        {
            int length = Array.IndexOf(item.Label, (byte)0);
            return ExtendedText.DecodeDisplayText(item.Label.AsSpan(0, length < 0 ? item.Label.Length : length));
        }
        var bytes = new List<byte>(); uint token = item.Styled; int visited = 0;
        // 메뉴 항목의 스타일 조각 연결 목록을 따라가며 글 바이트를 모은다.
        while (token != 0)
        {
            if (++visited > 256 || !text.Fragments.Fragments.TryGetValue(token, out StyleTextFragment? fragment)) throw new InvalidOperationException("메뉴 스타일 조각 체인 오류");
            if (fragment.Kind == StyleTextFragmentKind.Text) { int length = Array.IndexOf(fragment.Text, (byte)0); bytes.AddRange(fragment.Text.AsSpan(0, length < 0 ? fragment.Text.Length : length).ToArray()); }
            token = fragment.Next;
        }
        return ExtendedText.DecodeDisplayText(bytes.ToArray());
    }

    /// <summary>메인 메뉴·게임 중 옵션과 Help의 모든 행이 현재 언어 번역표를 거치는지 확인한다.</summary>
    /// <remarks>DN-OPTTR-1-01. 2026-12-22.</remarks>
    [Fact]
    public void PopupOptionsAndHelpRowsUseCurrentLanguage()
    {
        string[] languages = ["korean", "japanese", "french", "german", "spanish"];
        int[] submenus = [1, 2, 3, 4, 10, 11, 18];
        using var plain = new PopupScene(null);
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        // 지원 언어마다 번역 표를 읽어 팝업 메뉴 표기를 검사한다.
        foreach (string language in languages)
        {
            byte[]? raw = plain.Startup.Files.TryReadAllBytes("d/xlat." + language);
            if (raw is null) throw new InvalidOperationException("번역 파일 없음: " + language);
            XlatTable table = XlatTable.FromFileBytes(raw);
            using var translated = new PopupScene(table.Translate);
            MenuGumpNode plainColumn = plain.OpenColumn(), translatedColumn = translated.OpenColumn();
            Assert.Equal(23u, plainColumn.ItemCount);
            // Options 열의 모든 항목이 번역 표대로 표시되는지 확인한다.
            for (int index = 0; index < (int)plainColumn.ItemCount; index++)
            {
                string source = ItemText(plain.Text, plainColumn.Items[index]);
                string actual = ItemText(translated.Text, translatedColumn.Items[index]);
                Assert.Equal(ExtendedText.DecodeDisplayText(ExtendedText.EncodeDisplayText(table.Translate(source))), actual);
            }
            // 하위 메뉴를 가진 부모 항목마다 열어 번역을 검사한다.
            foreach (int parent in submenus)
            {
                MenuGumpNode plainChild = plain.OpenParent(parent), translatedChild = translated.OpenParent(parent);
                // 하위 메뉴의 모든 항목을 영어판과 번역판으로 비교한다.
                for (int index = 0; index < (int)plainChild.ItemCount; index++)
                {
                    string source = ItemText(plain.Text, plainChild.Items[index]);
                    string actual = ItemText(translated.Text, translatedChild.Items[index]);
                    // Language 하위 메뉴는 각 언어 자신의 표기를 그대로 쓰고 번역하지 않는다.
                    string expected = parent == 2 ? source : table.Translate(source);
                    Assert.Equal(ExtendedText.DecodeDisplayText(ExtendedText.EncodeDisplayText(expected)), actual);
                }
            }
            // Help 팝업 네 행도 같은 번역표를 거친다.
            translated.Windows.CloseAll(); translated.Popup.Open("help");
            MenuGumpNode help = translated.Menu.Tree.Create.Entries.Select(translated.Menu.Tree.Node).OfType<MenuGumpNode>().Single(node => node.ItemCount == 4);
            string[] helpKeys = ["General Help - ~iF1~.", "Knowledge", "Technical Help", "Version"];
            for (int index = 0; index < helpKeys.Length; index++)
            {
                // 색·기울임 표시(~i·~.)는 StyleText 파서가 소비하므로 표시 문구만 비교한다.
                string expected = ExtendedText.DecodeDisplayText(ExtendedText.EncodeDisplayText(table.Translate(helpKeys[index])));
                var plainText = new StringBuilder();
                // 기대 문자열에서 ~로 시작하는 서식 코드 두 글자를 빼고 본문만 남긴다.
                for (int at = 0; at < expected.Length; at++)
                {
                    if (expected[at] == '~' && at + 1 < expected.Length) { at++; continue; }
                    plainText.Append(expected[at]);
                }
                Assert.Equal(plainText.ToString(), ItemText(translated.Text, help.Items[index]));
            }
        }
    }

    /// <summary>ESC가 메인 메뉴 Credits 창은 닫고 Options 팝업은 cpppj처럼 남기는지 확인한다.</summary>
    /// <remarks>DN-ESC-1. 2026-12-22. 2.370에서 cpppj 배포판 비교에 맞춰 팝업 기대를 바꿨다.</remarks>
    [Fact]
    public void MainMenuEscapeClosesCreditsButKeepsOptionsPopup()
    {
        using var scene = new PopupScene(null);
        scene.Router.MainMenuEscape = input =>
        {
            if (!GameMenuCommands.IsEscapeKeyPress(input)) return false;
            scene.Router.CloseMainMenuWindows(); return true;
        };
        scene.Router.Post(new("Tell", "Credits")); scene.Router.Tick();
        Assert.NotEqual(0U, scene.Menu.Tree.LifeState.CurrentDialog);
        Assert.False(scene.Router.Dispatch(new(0x1bu, 0, 0)));
        scene.Menu.Tree.Lifetime.Cleanup();
        Assert.Equal(0U, scene.Menu.Tree.LifeState.CurrentDialog);
        // 실제 키보드가 함께 보내는 키 코드 사건은 ESC로 세지 않아야 한 번 누름이 한 번만 처리된다.
        Assert.False(GameMenuCommands.IsEscapeKeyPress(new(0x1b0000u, 0, 0)));
        Assert.False(GameMenuCommands.IsEscapeKeyPress(new(0x1bu | InputCode.Release, 0, 0)));
        // 메인 Options 팝업은 ESC를 눌러도 남는다.
        MenuGumpNode column = scene.OpenColumn();
        Assert.False(scene.Router.Dispatch(new(0x1bu, 0, 0)));
        scene.Menu.Tree.Lifetime.Cleanup();
        MenuGumpNode kept = Assert.Single(scene.Menu.Tree.Create.Entries.Select(scene.Menu.Tree.Node).OfType<MenuGumpNode>(), node => node.ItemCount == column.ItemCount);
        Assert.Equal(column.Id, kept.Id);
        Assert.Equal(0U, ((GumpCreateNode)kept).Flags & 0x10000u);
    }

    /// <summary>미션·전투 단축키가 실제 설정·이력·FIFO를 바꾸는지 확인한다.</summary>
    /// <remarks>DN-BRKEY-1-01·02. 2026-12-22.</remarks>
    [Fact]
    public void MissionKeysQueueProductionAndMutateOptions()
    {
        using var temp = new EditorTempRoot();
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var queue = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, queue), HostOptions.Parse([]), startup);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        // 게임의 비공개 인스턴스 멤버에 접근할 때 쓰는 리플렉션 조건이다.
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(ClientHostGame).GetField("_mainMenu", flags)!.SetValue(game, menu);
        // 게임의 비공개 메서드를 이름으로 호출해 결과를 돌려준다.
        T Invoke<T>(string name, params object[] arguments) => (T)typeof(ClientHostGame).GetMethod(name, flags)!.Invoke(game, arguments)!;
        var gameplay = (ClientGameplayGlobals)typeof(ClientHostGame).GetField("_gameplay", flags)!.GetValue(game)!;
        // 생산 단축키는 현재 명령을 FIFO에 예약한다.
        Assert.True(Invoke<bool>("QueueNativeProductionShortcut", new InputEvent('Q', 0, 0)));
        InputEvent queued = queue.Pop(false);
        Assert.Equal((ProductionShortcuts.BridgeCommand & 0x0100ffffu) | InputCode.Command, queued.Code);
        // C는 회전 방향과 설정을 뒤집는다.
        Assert.True(Invoke<bool>("DispatchNativeRotationKey", new InputEvent('C', 0, 0)));
        Assert.Equal(1u, gameplay.CursorGlobals.RotationMode.Value);
        Assert.Equal(1, startup.Configuration.GetInt("rotmode"));
        Assert.True(Invoke<bool>("DispatchNativeRotationKey", new InputEvent('c', 0, 0)));
        Assert.Equal(0u, gameplay.CursorGlobals.RotationMode.Value);
        // T는 전투 시간 표시를 켜고 끈다.
        Assert.True(Invoke<bool>("DispatchNativeGameTimeKey", new InputEvent('T', 0, 0)));
        Assert.Equal(1u, gameplay.ShowGameTime.Value);
        Assert.True(Invoke<bool>("DispatchNativeGameTimeKey", new InputEvent('t', 0, 0)));
        Assert.Equal(0u, gameplay.ShowGameTime.Value);
        // Tab은 유효한 최근 건설 위치를 소비하고 다음 칸으로 순환한다.
        gameplay.Camera.ConstructionHistory.Points[0] = new(10f, 20f);
        Assert.True(Invoke<bool>("DispatchNativeConstructionHistoryKey", new InputEvent(9, 0, 0)));
        Assert.Equal(1u, gameplay.Camera.ConstructionHistory.Index);
        // U는 잃은 위치 키를 소비한다.
        gameplay.GameAux.LostX = 12f; gameplay.GameAux.LostY = 34f;
        Assert.True(Invoke<bool>("DispatchNativeLostPositionKey", new InputEvent('U', 0, 0)));
        // Pause 가상키는 실제 정지 명령을 FIFO에 넣는다.
        Assert.True(Invoke<bool>("DispatchNativePauseKey", new InputEvent(0x130000u, 0, 0)));
        InputEvent pause = queue.Pop(false);
        Assert.Equal(0x020000cfu, pause.Code);
        // 뗌 입력과 관계없는 키는 소비하지 않는다.
        Assert.False(Invoke<bool>("DispatchNativePauseKey", new InputEvent(0x130000u | InputCode.Release, 0, 0)));
        Assert.False(Invoke<bool>("DispatchNativeRotationKey", new InputEvent('X', 0, 0)));
    }
}
