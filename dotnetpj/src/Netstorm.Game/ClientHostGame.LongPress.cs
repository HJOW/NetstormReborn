// PumpMouse 층의 왼쪽 버튼 길게 누르기 변환 결선이다(11.01 추가).
// 왼쪽 누름·뗌을 펌프로 보내 보류·변환하고, 폴링·가장자리 스크롤이 같은 변환 상태와 일치하게 한다.
// 근거: cpppj ClientMain.cpp 의 창 메시지 분배·UpdateLongPress·폴링 일치(CP1452, 계약 2.6절).
// 대상 조회(QueryFacts)는 2c·3·R6에서 잇는다. 기본 조회는 대상 없음이라 기존 사건열을 바꾸지 않는다.
// 2026-12-07 DN-LPRC-2b용으로 추가했다.
using Microsoft.Xna.Framework.Input;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

namespace Netstorm.Client.Host;

/// <summary>길게 누르기 변환기의 호스트 결선이다.</summary>
public sealed partial class ClientHostGame
{
    // 왼쪽 버튼의 보류·변환을 맡는 펌프 장치다. 설정은 시작 설정에서 매 누름 읽는다.
    private readonly HostLongPressPump _longPressPump;

    // 직전 프레임의 논리 포인터다. 매 프레임 보류 이동 확인에 쓴다.
    private ScreenPoint _lastPumpLogical;

    // 길게 누르기 UI 조회 장치를 둔다. 실제 트리 결선은 BindLongPressUi에서 잇는다.
    private readonly HostLongPressUiQuery _longPressUi = new();

    // 현재 눌린 수정 키 비트다. 변환 사건에만 싣고 기존 큐 코드는 바꾸지 않는다.
    private uint CurrentMouseModifiers()
    {
        KeyboardState keyboard = Keyboard.GetState();
        uint modifiers = 0;
        if (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift)) modifiers |= InputCode.Shift;
        if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl)) modifiers |= InputCode.Control;
        if (keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt)) modifiers |= InputCode.Alt;
        return modifiers;
    }

    // 매 프레임 보류 이동과 시간 경과를 확인한다. 꺼짐·통과 상태에서는 아무 사건도 내지 않는다.
    private void PumpLongPressFrame()
    {
        _longPressPump.Move(_lastPumpLogical.X, _lastPumpLogical.Y, _driver.Input);
        _longPressPump.Tick(_clock.NowSeconds, _driver.Input);
    }

    // 왼쪽 누름 좌표의 UI·월드 사실을 만든다. 설정·물리 표식은 펌프가 덧쓴다. 메타는 R11에서 잇는다.
    // 근거: cpppj src/client/UberGump.cpp 1995~2008행의 UI→월드→메타 순서다. 2026-12-14 R6-G5c3a에서 월드를 이었다.
    private LongPressFacts QueryLongPressFacts(int x, int y)
    {
        LongPressFacts ui = _longPressUi.Query(x, y);
        if (ui.Surface == LongPressSurface.Ui || ui.Captured || ui.PieceHeld) return ui;
        return QueryWorldLongPressFacts(x, y);
    }

    // 미션·편집 월드의 지도 영역에서 원문 Pick 관문만 읽는다. 선택·메뉴·통신은 실행하지 않는다.
    private LongPressFacts QueryWorldLongPressFacts(int x, int y)
    {
        var none = new LongPressFacts { Surface = LongPressSurface.None };
        HostSession? session = _missionSession;
        if (session is null || session.PlayerRecordViewsReleased) return none;
        var storage = _surfaceGlobals.Storage;
        if (!ReferenceEquals(session.Pool, storage.Pool) || !storage.UsesNativeTransmissionDevices()) return none;
        ScreenRect view;
        try { view = NativeMapView(); }
        catch (InvalidOperationException) { return none; }
        uint modifiers = CurrentMouseModifiers();
        var evt = new InputEvent(InputCode.LeftButton | modifiers, x, y);
        bool paused = _clientClock.Clock.IsPaused();
        bool modal = (_mainMenu?.Tree.LifeState.CurrentDialog ?? 0) != 0
            || (_htmlMenus?.State.Instances ?? 0) != 0
            || NativeArrowHelpOpen()
            || (_nativeChatGeometry?.InputVisible() ?? 0) != 0;
        bool pieceHeld = _gameplay.Cursor.Preview != 0;
        uint inputMode = session.Gameplay.Selection.Mode.Value;
        uint special = session.Gameplay.Player.Special;
        uint editor = session.Gameplay.World.Editor;
        try
        {
            return RawWorldLongPress.QueryWorldLongPressFacts(evt, view, inputMode, paused, modal, pieceHeld, special, editor,
                (pressed, force) => unchecked((uint)PickNativeMissionWorldObject(pressed.X, pressed.Y, force)));
        }
        catch (InvalidOperationException)
        {
            return none;
        }
    }

    // 실제 공통 트리에서 UI 적중을 조회한다. 대상 조회는 입력 부작용을 실행하지 않는다.
    private LongPressUiHit HitLongPressUi(int x, int y)
    {
        HostMainMenu? menu = _mainMenu;
        if (menu is null) return default;
        GumpButtonTree tree = menu.Tree;
        ScreenPoint point = new(x, y);
        if (_htmlText is { } text)
            return HostLongPressUiHit.Hit(tree, point, (token, at) => text.Widgets.HasRightTagAt(token, at));
        return HostLongPressUiHit.Hit(tree, point, null);
    }

    // 길게 누르기 UI 조회를 실제 트리·캡처·커서에 잇는다. 2c(UI) 범위이며 월드는 3·R6에서 잇는다.
    private void BindLongPressUi()
    {
        _longPressPump.QueryFacts = QueryLongPressFacts;
        _longPressUi.IsCaptured = () => (_mainMenu?.Tree.LifeState.Focus ?? 0) != 0;
        _longPressUi.HoldsPiece = () => _gameplay.Cursor.Preview != 0;
        _longPressUi.Hit = HitLongPressUi;
    }
}
