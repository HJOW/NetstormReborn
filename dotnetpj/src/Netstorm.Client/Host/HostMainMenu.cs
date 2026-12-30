using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Automation;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 MainMenuAction, HostMainMenu 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>메인 메뉴에서 상위 명령 소비자로 전달할 원본 명령과 인자다.</summary>
/// <param name="Command">원본 명령 이름.</param><param name="Argument">원본 명령 인자.</param>
public readonly record struct MainMenuAction(string Command, string Argument);

/// <summary>실제 자산과 공통 Gump 트리로 기본 여덟 돌 버튼과 최초 감지된 Intro 버튼을 표시한다.
/// 근거: cpppj/src/client/UberGump.cpp의 메인 메뉴 배치와 RawButtonControls.cpp.</summary>
public sealed class HostMainMenu : IUiControlLocator
{
    /// <summary>원본 메인 메뉴의 두 행 순서.</summary>
    private static readonly string[] Labels = ["Campaign", "Multiplayer", "Demo", "Help", "Edit", "Credits", "Options", "Quit"];
    /// <summary>같은 버튼 순서로 원본 상위 메뉴에 전달하는 명령과 인자.</summary>
    private static readonly MainMenuAction[] Actions = [new("Tell", "UCampaign"), new("Multiplayer", ""),
        new("Tell", "Demoville"), new("Menu", "help"), new("AskEditFort", "0"), new("Tell", "Credits"),
        new("Menu", "options"), new("RequestQuitApp", "0")];
    /// <summary>선택된 명령을 현재 상위 메뉴에 전달하는 실제 소비자.</summary>
    private readonly Action<MainMenuAction>? _activate;
    /// <summary>실제 화면과 공통 입력·노드 트리.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>버튼·장식·스크롤이 공유하는 실제 fortGump 타입 번호.</summary>
    public uint BackgroundType { get; }

    /// <summary>섬 추가 창의 지도 뒤에 까는 하늘 무늬 타입이다. 자료에 없으면 0이다. 2026-12-25 DN 2.464에서 추가했다.</summary>
    public uint SkyBackgroundType { get; }
    /// <summary>fortGump 체크 표시의 J 첫 프레임.</summary>
    internal int MarkerFrame { get; }
    /// <summary>HTML 등 파생 창이 메인 메뉴와 공유하는 실제 Gump 트리.</summary>
    public GumpButtonTree Tree => _tree;
    /// <summary>RawButtonControls.MapViewRect처럼 공통 정렬/HUD가 작성하는 같은 현재 지도 영역을 읽는다.</summary>
    public ScreenRect CurrentMapView => _tree.TreeState.MapView;
    /// <summary>같은 트리와 파일 자산의 HTML 장식 생성·출력 장치.</summary>
    public HostGumpDecoration Decoration { get; }
    /// <summary>메뉴 표시 순서에 대응하는 실제 버튼 토큰.</summary>
    private readonly uint[] _buttons;
    /// <summary>최초 영상 감지 결과로 한 번 선택한 같은 표시 순서다. 복원 시 파일을 재탐색하지 않는다.</summary>
    private readonly string[] _labels;
    /// <summary>단추에 보이는 글자의 현재 언어 번역이다. 없으면 영어 그대로다. 조회 라벨은 언제나 영어를 쓴다.</summary>
    private readonly Func<string, string>? _translate;
    /// <summary>실제 표시 순서와 같은 상위 명령이며 Intro는 원문 PlayIntro다.</summary>
    private readonly MainMenuAction[] _actions;

    /// <summary>파일 팔레트를 적용한 논리 화면과 실제 자산으로 버튼 트리를 생성한다.</summary>
    /// <param name="startup">같은 파일 시스템과 Config를 보유한 시작 화면.</param>
    /// <param name="screen">이미 팔레트를 적용한 논리 화면.</param>
    /// <param name="hooks">실제 입력·시계·음향·부모 사건 장치.</param>
    /// <param name="activate">버튼에서 선택한 현재 상위 메뉴 명령 소비자.</param>
    /// <param name="introAvailable">원문 최초 감지 DWORD의 비영이다. true이면 Edit 뒤 Intro를 넣는다.</param>
    /// <param name="invalidateDecoration">장식의 현재 변경 영역을 받는 Renderer다. 없으면 공통 갱신을 요청한다.</param>
    /// <param name="translate">단추 라벨을 현재 언어로 바꾸는 번역기다. 없으면 영어 원문을 쓴다.</param>
    /// <param name="generate">캐시가 없을 때 플랫폼 GDI로 글꼴을 생성하는 경계다. 없으면 원본 캐시 누락을 명시 오류로 거부한다.
    /// 2026-12-22 DN-FONT-1에서 한국어·일본어의 별도 일반 굵기 캐시 생성을 연결하려고 추가했다.</param>
    /// <param name="outline">일본어의 외부 윤곽선 글꼴을 그리는 플랫폼 장치다. 없으면 비트맵 글꼴만 쓴다. 2026-12-26 DN 2.475에서 추가했다.</param>
    /// <param name="subtitle">인트로 자막 전용 글꼴 생성기다. 없으면 <paramref name="generate"/>를 쓴다. 2026-12-29 DN 2.494에서 추가했다.</param>
    public HostMainMenu(HostStartupScene startup, Screen screen, GumpButtonTreeHooks hooks, Action<MainMenuAction>? activate = null, bool introAvailable = false, Action<ScreenRect>? invalidateDecoration = null, Func<string, string>? translate = null, Func<string, int, int, FontStyle, Netstorm.Client.Display.BitmapFont>? generate = null, Netstorm.Client.Display.OutlineGlyphSource? outline = null, Func<string, int, int, FontStyle, Netstorm.Client.Display.BitmapFont>? subtitle = null)
    {
        _translate = translate;
        _labels = introAvailable ? [.. Labels[..5], "Intro", .. Labels[5..]] : Labels;
        _actions = introAvailable ? [.. Actions[..5], new("PlayIntro", "0"), .. Actions[5..]] : Actions;
        _buttons = new uint[_labels.Length];
        ArgumentNullException.ThrowIfNull(startup); ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(hooks);
        _activate = activate;
        if (screen.PaletteLoaded == 0) throw new InvalidOperationException("메인 메뉴에는 실제 파일 팔레트가 필요하다");
        var types = new TypeCatalog(startup.Files);
        TypeInfo type = types.Find("fortGump") ?? throw new InvalidDataException("fortGump 타입이 없다");
        int frame = type.Definition.Frames.Find('A', TypeFrameTable.DefaultVariant, 1);
        int corners = type.Definition.Frames.Find('I', TypeFrameTable.DefaultVariant, 0);
        MarkerFrame = type.Definition.Frames.Find('J', TypeFrameTable.DefaultVariant, 0);
        if (frame < 0 || corners < 0) throw new InvalidDataException("fortGump A01 또는 I 모서리 프레임이 없다");
        var shapes = new Netstorm.Client.Display.ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp"));
        uint typeNumber = (uint)type.RuntimeIndex; BackgroundType = typeNumber;
        var backgrounds = new List<GumpBackgroundAssetBinding> { new(typeNumber, type.LoadIndex, type.Definition.Frames.Codes.Count, type.Flags1, type.Definition.Frames.Find('A', TypeFrameTable.DefaultVariant, 2)) }; // A02는 왼쪽 막대다. 세로가 긴 화면에서 머리 행을 빼고 반복한다(2026-12-28 DN 2.492).
        // 섬 추가 창의 지도 뒤 하늘 무늬(타입 127 mcloud)도 같은 배경 저장소에서 그린다. 2026-12-25 DN 2.464
        if (types.Find("mcloud") is { } sky)
        {
            SkyBackgroundType = (uint)sky.RuntimeIndex;
            backgrounds.Add(new(SkyBackgroundType, sky.LoadIndex, sky.Definition.Frames.Codes.Count, sky.Flags1));
        }
        var assets = new GumpBackgroundAssets(shapes, backgrounds);
        string face = startup.Configuration.PathSpec("fontFaceName");
        var fonts = new FontStore(startup.Files.TryReadAllBytes, face,
            generate ?? ((_, _, _, _) => throw new InvalidOperationException("원본 비트맵 글꼴 캐시가 없어 GDI 생성 경계가 필요하다")), outline, subtitle);
        var connected = new GumpButtonTreeHooks { Now = hooks.Now, Poll = hooks.Poll, Sound = hooks.Sound, Redraw = hooks.Redraw,
            HandleBase = (token, code, first, second) => HandleBase(hooks, token, code, first, second) };
        _tree = new GumpButtonTree(screen.Width, screen.Height, assets, typeNumber, (uint)frame, GumpVisual.ButtonColors(screen.Colors()), fonts, connected);
        var cornerAssets = new GumpDecorationAssets(shapes, [new(typeNumber, type.LoadIndex, (uint)corners)]);
        Decoration = new HostGumpDecoration(_tree, assets, cornerAssets, typeNumber, () => hooks.Redraw(_tree.Create.Entries[0], false), invalidateDecoration);
        Decoration.BindRedraw();
        RestoreReleasedControls();
    }

    /// <summary>State 정리로 해제된 현재 여덟/아홉 메뉴 버튼만 같은 트리·화면·스타일로 다시 만든다. 살아 있는 버튼/모달은 유지한다.</summary>
    public void RestoreReleasedControls()
    {
        ForgetReleasedControls();
        bool created = false;
        // 사라진 단추만 임시 자리에 만든다. 자리와 폭은 아래에서 전체를 함께 정한다.
        for (int index = 0; index < _labels.Length; index++)
        {
            if (_buttons[index] != 0) continue;
            // 근거: cpppj UberGump.cpp의 메인 메뉴 번역(UsesBundledLanguage)이다. 2026-12-19 2.316에서 추가했다.
            byte[] label = [.. Netstorm.Core.Original.ExtendedText.EncodeDisplayText(_translate?.Invoke(_labels[index]) ?? _labels[index]), 0];
            _buttons[index] = _tree.AddStone(75, 20, label, 0, 0);
            // 원문 메인 가족은 container -80/돌 버튼 -83/배경 자식 -82다.
            // 현재 루트가 State 정리로 바뀌어도 RawButtonControls::SetControls의 가족 깊이를 유지한다.
            _tree.Tree.AddDepth(_buttons[index], unchecked((uint)-83 - _tree.Node(_buttons[index])!.Depth));
            created = true;
        }
        if (created) Layout();
        // 모달이 열리면 숨길 부품(버튼과 각 배경 자식)을 미리 모아 둔다. 배경은 별도 수집 항목이다.
        // 각 버튼의 실제 배경 자식을 순회해 같은 집합에 넣는다.
        foreach (uint button in _buttons)
        {
            _modalHidden.Add(button);
            if (_tree.Node(button) is StoneButtonGumpNode stone && stone.Background != 0) _modalHidden.Add(stone.Background);
        }
    }

    /// <summary>모든 단추를 가장 긴 글자에 맞춘 같은 폭으로 두고 줄마다 가운데 정렬한다.</summary>
    /// <remarks>
    /// 사용법: 단추를 새로 만든 직후 부른다. 첫 줄은 4개, 둘째 줄은 나머지(최대 5개)다.
    /// 근거: cpppj RawButtonControls.cpp의 LayoutMainMenuControls(10.78)다. 2026-12-19 2.316에서 75px 고정 배치를 바꿨다.
    /// 긴 번역이 단추를 넘었고 Intro가 있으면 Quit가 셋째 줄로 밀렸다.
    /// </remarks>
    private void Layout()
    {
        float maximum = 0;
        // 모든 단추를 먼저 재고 공통 폭을 정한다.
        foreach (uint button in _buttons)
        {
            _tree.Stones.FitToText(button);
            maximum = Math.Max(maximum, _tree.Node(button)!.BaseWidth);
        }
        // 높이는 각자의 맞춤 결과를 두고 폭만 같게 만든다.
        foreach (uint button in _buttons)
        {
            var node = _tree.Node(button)!;
            node.BaseWidth = maximum; node.Width = (float)((double)maximum * node.Scale);
        }
        int height = _tree.Create.ScreenHeight;
        int baseline = height > 800 ? (height - 480) / 2 + 112 : height / 3; // 800보다 높으면 로고 그림 기준 자리다.
        // 첫 줄과 둘째 줄을 각각 가운데에 놓는다.
        for (int start = 0; start < _buttons.Length; start += 4)
        {
            int end = start == 0 ? 4 : _buttons.Length;
            float total = 0;
            // 이 줄의 폭과 4px 간격을 더한다.
            for (int index = start; index < end; index++) total += _tree.Node(_buttons[index])!.BaseWidth + 4;
            float x = (_tree.Create.ScreenWidth - (total - 4)) * 0.5f, y = baseline + (start == 0 ? 55 : 78);
            // 같은 단추를 다시 붙여 배경 크기와 클릭 영역을 함께 갱신한다.
            for (int index = start; index < end; index++)
            {
                uint button = _buttons[index];
                short depth = unchecked((short)_tree.Node(button)!.Depth);
                _tree.Tree.Push(button);
                _tree.Stones.Attach(button, x, y, _tree.Create.Entries[0], 0);
                _tree.Tree.AddDepth(button, unchecked((uint)(depth - _tree.Node(button)!.Depth)));
                x += _tree.Node(button)!.BaseWidth + 4;
            }
            if (start != 0) break;
        }
    }

    /// <summary>언어를 바꾼 뒤 현재 단추를 지우고 같은 자리·명령으로 다시 만든다.</summary>
    /// <remarks>사용법: 언어 설정을 저장한 직후 부른다. 2026-12-19 2.316에서 추가했다.</remarks>
    public void Relabel()
    {
        // 미션 중처럼 단추가 해제된 때에는 지금 만들지 않는다. 다음 메뉴 복원이 새 글자로 만든다.
        bool alive = _buttons.Any(token => _tree.Node(token) is not null);
        // 살아 있는 단추를 지우고 칸을 비워 다음 생성이 새 글자로 만들게 한다.
        for (int index = 0; index < _buttons.Length; index++)
        {
            if (_tree.Node(_buttons[index]) is { } node && (node.Flags & 0x10000) == 0) _tree.Lifetime.Kill(_buttons[index]);
            _buttons[index] = 0;
        }
        _modalHidden.Clear();
        if (alive) RestoreReleasedControls();
    }

    /// <summary>실제 버튼 serial의 클릭만 상위 메뉴 명령으로 분배하고 나머지 부모 사건은 기존 장치로 넘긴다.</summary>
    private uint HandleBase(GumpButtonTreeHooks hooks, uint token, uint code, uint first, uint second)
    {
        if (code == 0x0200002c)
        {
            // 현재 버튼 노드의 serial을 확인하며 배열 인덱스를 원본 명령 번호로 사용하지 않는다.
            for (int index = 0; index < _buttons.Length; index++)
            {
                if (_tree.Node(_buttons[index])?.Serial != first) continue;
                (_activate ?? throw new InvalidOperationException("메인 메뉴 상위 명령 소비자 미연결"))(_actions[index]);
                return 1;
            }
        }
        return hooks.HandleBase(token, code, first, second);
    }

    /// <summary>실제 큐에서 꺼낸 마우스 사건을 같은 트리의 캡처·재귀 전달로 처리한다. 미션 중 메인 메뉴 부품은 소비하지 않는다.</summary>
    /// <param name="input">코드와 논리 화면 좌표를 담은 입력.</param>
    /// <returns>소비된 Gump 토큰. 0이면 소비하지 않았다.</returns>
    /// <remarks>2026-11-26 1.078에서 R5-4c1 메뉴 배경 숨김용으로 미션 중 메뉴 버튼 무시를 추가했다. 근거: cpppj UberGump.cpp의 MainMenu 단계 조건이다. 같은 트리의 임무 UI는 그대로 전달한다.</remarks>
    public uint Route(InputEvent input)
    {
        uint token = _tree.Input.Route(input.Code, unchecked((uint)input.X), unchecked((uint)input.Y));
        if (token != 0 && HidesMainMenuForMission(token))
        {
            return 0;
        }

        return token;
    }

    /// <summary>현재 메뉴에서 일치하는 첫 버튼의 실제 Gump 경계 중심을 찾는다. 이름은 원본처럼 대소문자를 구분한다.</summary>
    /// <param name="label">찾을 버튼 라벨.</param>
    /// <remarks>2026-12-13 2.050에서 cpppj `RawMenuControls.cpp` 1186~1188행의 최상위 모달 HTML 부모 조회를 반영했다.
    /// 원문은 최상위 모달 HTML 부모의 `controlCount` 안에서 돌 버튼 라벨을 먼저 찾고, 없으면 메인 메뉴 여덟 버튼으로 떨어진다(`UberGump.cpp` 2397~2400행 순서와 같음). DN도 같은 트리의 최상위 대화창이 HTML 창이면 그 자식 돌 버튼부터 조회한다.</remarks>
    public ScreenPoint? ControlPoint(string label)
    {
        // 최상위 모달 HTML 부모의 돌 버튼을 현재 공통 경계로 먼저 읽는다.
        if (_tree.LifeState.DialogCount != 0)
        {
            uint dialog = _tree.LifeState.Dialogs[_tree.LifeState.DialogCount - 1];
            if (_tree.Node(dialog) is HtmlWindowGumpNode html)
            {
                // HTML 창의 컨트롤 중 라벨이 같은 돌 단추를 찾는다.
                for (uint i = 0; i < html.ControlCount; i++)
                {
                    uint child = html.Controls[i].Child;
                    if (_tree.Node(child) is not StoneButtonGumpNode stone) continue;
                    if (!LabelEquals(stone.Label, label)) continue;
                    ScreenRect bounds = _tree.Collection.Bounds(child);
                    return new(unchecked(bounds.Left + bounds.Right) / 2, unchecked(bounds.Top + bounds.Bottom) / 2);
                }
            }
        }
        // 원본 제어 영역 순서로 첫 일치 항목을 선택한다.
        for (int index = 0; index < _labels.Length; index++)
        {
            if (!string.Equals(_labels[index], label, StringComparison.Ordinal)) continue;
            if (_tree.Node(_buttons[index]) is null) return null;
            ScreenRect bounds = _tree.Collection.Bounds(_buttons[index]);
            return new(unchecked(bounds.Left + bounds.Right) / 2, unchecked(bounds.Top + bounds.Bottom) / 2);
        }
        // 자동 입력(--ui-follow) 전용: 화면에 보이는 객체 메뉴(MenuGump)의 행도 라벨 또는 "#row:N"(펼친 사슬 끝 메뉴의 N번째 행)으로 찾는다.
        // 원본 입력 경로가 아니라 시험 입력의 좌표 추정을 없애려는 조회이며 게임 상태를 바꾸지 않는다. (2026-12-23 2.404, elecpj 교차 E2983)
        return MenuRowPoint(label);
    }

    /// <summary>보이는 객체 메뉴의 행 중심(왼쪽 +8, 행 높이 가운데)을 찾는다. 라벨은 일반 항목(40바이트 라벨)만 스타일 코드(~x)와 끝 공백을 뺀 뒤 대소문자 구분으로 비교하고(스타일 항목은 라벨 바이트가 비어 행 번호로 찾는다), "#row:N"이면 열린 하위 메뉴가 없는 보이는 메뉴(펼친 사슬의 끝)의 N번째 행이다.</summary>
    /// <param name="label">찾을 행 라벨 또는 "#row:N".</param>
    /// <returns>행 중심 화면점, 없으면 null.</returns>
    /// <remarks>2026-12-23 2.404에서 elecpj ↔ DN 교차 시험(DN 참가자 워크샾 생산)을 위해 추가했다. 원문 MenuGump 항목 라벨은 40바이트다.</remarks>
    private ScreenPoint? MenuRowPoint(string label)
    {
        int wantedRow = -1;
        if (label.StartsWith("#row:", StringComparison.Ordinal) && !int.TryParse(label[5..], out wantedRow)) return null;
        uint bestToken = 0; int bestRow = -1;
        // 등록된 모든 Gump 중 보이는 메뉴만 본다. 같은 라벨이 여럿이면 토큰이 큰(나중에 연) 메뉴를 고른다.
        foreach (uint token in _tree.Create.Entries)
        {
            if (token == 0 || _tree.Node(token) is not MenuGumpNode menu || (((GumpCreateNode)menu).Flags & 1U) == 0) continue;
            if (wantedRow >= 0)
            {
                if (wantedRow < menu.ItemCount && !HasVisibleChildMenu(menu) && token > bestToken) { bestToken = token; bestRow = wantedRow; }
                continue;
            }
            // 메뉴의 실제 항목 수만큼 라벨을 비교하고, 한 메뉴 안에서는 첫 일치 행을 쓴다.
            for (int row = 0; row < menu.ItemCount && row < menu.Items.Count; row++)
                if (string.Equals(PlainMenuLabel(menu.Items[row].Label), label, StringComparison.Ordinal) && token > bestToken) { bestToken = token; bestRow = row; break; }
        }
        if (bestToken == 0 || _tree.Node(bestToken) is not MenuGumpNode found) return null;
        ScreenRect bounds = _tree.Collection.Bounds(bestToken);
        return new(unchecked(bounds.Left + 8), unchecked(bounds.Top + (int)(found.Offsets[bestRow] + found.Heights[bestRow] / 2)));
    }

    /// <summary>메뉴의 어느 항목이 가리키는 자식 등록 ID가 지금 보이는 다른 메뉴의 ID인지 확인한다. 참이면 펼친 사슬의 끝이 아니다.</summary>
    /// <param name="menu">검사할 메뉴.</param>
    /// <returns>보이는 하위 메뉴가 열려 있으면 참.</returns>
    /// <remarks>2026-12-23 2.404에서 <see cref="MenuRowPoint"/>의 "#row:N" 대상 선택용으로 추가했다.</remarks>
    private bool HasVisibleChildMenu(MenuGumpNode menu)
    {
        // 이 메뉴 항목들의 자식 ID를 보이는 메뉴들의 ID와 맞춘다.
        for (int row = 0; row < menu.ItemCount && row < menu.Items.Count; row++)
        {
            uint child = menu.Items[row].ChildId;
            if (child == 0) continue;
            // 등록된 Gump 중 같은 ID의 보이는 메뉴가 있는지 본다.
            foreach (uint token in _tree.Create.Entries)
                if (token != 0 && _tree.Node(token) is MenuGumpNode other && !ReferenceEquals(other, menu) && ((GumpCreateNode)other).Id == child && (((GumpCreateNode)other).Flags & 1U) != 0) return true;
        }
        return false;
    }

    /// <summary>메뉴 항목 라벨 바이트를 첫 NUL 앞에서 자르고 스타일 코드(~ 뒤 한 글자)와 끝 공백·'>'를 뺀 문자열로 만든다.</summary>
    /// <param name="raw">원본 40바이트 라벨.</param>
    /// <returns>비교용 평문 라벨.</returns>
    /// <remarks>2026-12-23 2.404에서 <see cref="MenuRowPoint"/>용으로 추가했다.</remarks>
    internal static string PlainMenuLabel(byte[] raw)
    {
        int end = Array.IndexOf(raw, (byte)0); if (end < 0) end = raw.Length;
        var text = new StringBuilder();
        // 스타일 코드는 '~'와 다음 한 글자이며 보이는 글자가 아니다.
        for (int i = 0; i < end; i++) { if (raw[i] == (byte)'~') { i++; continue; } text.Append((char)raw[i]); }
        return text.ToString().TrimEnd(' ', '>', '\n');
    }

    /// <summary>돌 버튼의 원본 64바이트 라벨이 찾는 이름과 같은지 확인한다. 첫 NUL 앞에서 자른다.</summary>
    /// <param name="raw">저장된 원본 라벨 바이트.</param><param name="label">찾을 버튼 라벨.</param>
    /// <returns>같으면 참이다.</returns>
    /// <remarks>2026-12-13 2.050에서 cpppj `RawMenuControls.cpp` 1187행의 `node->label` 비교를 반영하려고 추가했다. 원문은 NUL 종료된 바이트 비교이며 DN도 같은 경계로 읽는다.</remarks>
    private static bool LabelEquals(byte[] raw, string label)
    {
        ArgumentNullException.ThrowIfNull(raw); ArgumentNullException.ThrowIfNull(label);
        int end = Array.IndexOf(raw, (byte)0);
        int length = end < 0 ? raw.Length : end;
        string text = Encoding.Latin1.GetString(raw, 0, length);
        if (string.Equals(text, label, StringComparison.Ordinal)) return true;
        // 번역된 버튼은 표시 코덱 바이트이므로, 스크립트가 적은 한글 이름은 코덱을 풀어 비교한다. 2026-12-20 2.332
        return string.Equals(Netstorm.Core.Original.ExtendedText.DecodeDisplayText(raw.AsSpan(0, length)), label, StringComparison.Ordinal);
    }

    /// <summary>현재 메뉴에서 일치하는 첫 버튼의 실제 Gump 경계를 찾는다. 팝업 앵커 계산용이다.</summary>
    /// <param name="label">찾을 버튼 라벨.</param>
    /// <remarks>2026-11-12 0.383에서 cpppj `UberGump.cpp` 1212~1215행의 앵커 버튼 조회를 반영하려고 추가했다.
    /// 원문은 앵커 노드의 `baseWidth*0.5+x`·`y`에 팝업을 붙인다(`RawMenuControls.cpp` 1047~1048행).</remarks>
    public ScreenRect? ControlBounds(string label)
    {
        // 원본 제어 영역 순서로 첫 일치 항목을 선택한다.
        for (int index = 0; index < _labels.Length; index++)
        {
            if (!string.Equals(_labels[index], label, StringComparison.Ordinal)) continue;
            return _tree.Node(_buttons[index]) is null ? null : _tree.Collection.Bounds(_buttons[index]);
        }
        return null;
    }

    /// <summary>화면에 있는 메인 메뉴 단추의 영어 이름과 경계를 순서대로 읽는다.</summary>
    /// <returns>메뉴가 보이지 않으면 빈 목록이다.</returns>
    /// <remarks>2026-12-29 DN 2.502에서 MCP 플레이 조회의 메뉴 목록용으로 추가했다. 상태를 바꾸지 않는다.</remarks>
    public IReadOnlyList<(string Name, ScreenRect Bounds)> DescribeButtons() => IsShowing ? [.. _labels.Select((name, index) => (name, _tree.Collection.Bounds(_buttons[index])))] : [];

    /// <summary>모달 대화창이 열리면 함께 그리지 않는 실제 메뉴 부품 토큰이다. 돌 버튼 여덟 개와 각 배경 자식이다.</summary>
    private readonly HashSet<uint> _modalHidden = [];

    /// <summary>미션 중이면 참을 돌려주는 실제 호스트 판별이다. 같은 트리의 임무 UI와 메뉴 버튼 입력을 구별한다.</summary>
    /// <remarks>2026-11-26 1.078에서 R5-4c1 메뉴 배경 숨김용으로 추가했다. 근거: cpppj UberGump.cpp 2111~2112행의 MainMenu 단계 조건이다. 미션에서는 메인 메뉴 돌 버튼을 그리지 않고 입력도 소비하지 않는다. 미션 임무 UI(채팅·HUD)는 같은 트리의 다른 토큰이라 그대로 둔다.</remarks>
    public Func<bool>? IsMissionActive { get; set; }

    /// <summary>메인 메뉴 단추가 모두 살아 있어 메인 화면을 보여 주는 상태인지 돌려준다. 자동 데모 판정에 쓴다. 2026-12-23 R7-01에서 추가했다.</summary>
    public bool IsShowing => _buttons.All(button => button != 0 && _tree.Node(button) is { } node && (node.Flags & 0x10000u) == 0);

    /// <summary>모달 대화창이 열리면 도와 달리 메인 메뉴 돌 버튼과 그 배경은 그리지 않는다.</summary>
    /// <param name="token">확인할 실제 Gump 토큰.</param>
    /// <returns>여덟 버튼이나 그 배경 자식 중 하나이면 참이다.</returns>
    /// <remarks>2026-11-12 0.382에서 L4a menu-credits 비교로 추가했다. cpppj는 Tell이 열리면 Dialog 단계로 바뀌어
    /// 메인 메뉴 버튼을 그리지 않고 Tell 창만 그린다(<c>UberGump.cpp</c> 2029행의 MainMenu 단계 조건과 2065행의 Dialog 단계 분기).
    /// 배경 자식은 별도 수집 항목이라 함께 건너뛰어야 한다. 팝업 메뉴(Help·Options)는 모달이 아니라 버튼을 계속 그린다.
    /// 미션 중 숨김은 <see cref="IsMissionActive"/>와 함께 <see cref="HostGumpDrawing"/>·<see cref="Route"/>에서 판별한다.
    /// <see cref="HostGumpDrawing"/>이 이 판별로 건너뛴다.</remarks>
    public bool HideWithModal(uint token) => _modalHidden.Contains(token);

    /// <summary>미션 중 메인 메뉴 부품이면 참이다. 그리기·입력에서 메뉴 배경 숨김에 쓴다.</summary>
    /// <param name="token">확인할 실제 Gump 토큰.</param>
    /// <returns>미션이 활성화되고 여덟 버튼·배경 중 하나이면 참이다.</returns>
    /// <remarks>2026-11-26 1.078에서 R5-4c1 메뉴 배경 숨김용으로 추가했다. 근거: cpppj UberGump.cpp의 MainMenu 단계 조건이다.</remarks>
    public bool HidesMainMenuForMission(uint token) => (IsMissionActive?.Invoke() == true) && _modalHidden.Contains(token);

    /// <summary>실제 지연 삭제가 해제한 메뉴 버튼과 숨김 별칭만 반납한다.</summary>
    public void ForgetReleasedControls()
    {
        // 살아 있는 현재 버튼은 유지하고 해제된 토큰만 비운다.
        for (int index = 0; index < _buttons.Length; index++)
            if (_tree.Node(_buttons[index]) is null) _buttons[index] = 0;
        _modalHidden.RemoveWhere(token => _tree.Node(token) is null);
    }

    /// <summary>현재 화면에 배경과 글리프를 같은 실제 팔레트·8비트 표면으로 그린다.</summary>
    /// <param name="screen">시작 타이틀을 그린 논리 화면.</param>
    public void Draw(Screen screen)
    {
        byte[] pixels = screen.Lock();
        try
        {
            var clip = new GumpDrawState(); GumpDraw.SetGumpDrawClip(clip, new(0, 0, screen.Width, screen.Height));
            var target = new GumpPixelTarget(pixels, screen.Pitch, screen.Height, clip);
            // 각 메뉴 버튼의 배경과 부모를 같은 클립·표면에 출력한다.
            foreach (uint token in _buttons)
                if (_tree.Node(token) is not null) _tree.DrawStone(token, target, clip, screen.ShadeMaps(), screen.Colors());
        }
        finally { screen.Unlock(); }
        screen.Update(new(0, 0, screen.Width, screen.Height));
    }
}
