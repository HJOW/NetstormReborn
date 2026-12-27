using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 미션·전투의 생산·회전·건설 이력·게임 시간·잃은 위치·정지 키를 실제 Game 장치에 연결한다.

/// <summary>원본 UserInput/UberGump의 단축키 분배를 제품 입력 큐와 카메라·설정에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>미션·전투 생산 단축키가 공유하는 현재 명령 조회와 FIFO 예약 장치다.</summary>
    private ProductionShortcutHooks? _nativeProductionShortcutHooks;

    /// <summary>같은 현재 입력 큐에 생산 명령을 예약하는 훅을 한 번 만들어 재사용한다.</summary>
    /// <returns>현재 드라이버 입력 큐에 명령을 넣는 생산 단축키 훅이다.</returns>
    /// <remarks>사용법은 미션·전투 생산 단축키와 메타 입력에서 공유한다. 2026-12-22 DN-BRKEY-1-01에서 추가했다.</remarks>
    private ProductionShortcutHooks NativeProductionShortcutHooks() => _nativeProductionShortcutHooks ??= new()
    {
        Command = () => ProductionShortcuts.BridgeCommand,
        RepeatCommand = () => ProductionShortcuts.RepeatCommand,
        Queue = (command, slot, zero) => _driver.Input.PushCommand(command, slot, zero),
    };

    /// <summary>현재 미션·전투 입력에서 생산 단축키를 현재 FIFO에 예약한다.</summary>
    /// <param name="input">공통 GUI와 저장 카메라 뒤의 현재 입력이다.</param>
    /// <returns>여덟 생산 키 중 하나를 예약했으면 참이다.</returns>
    /// <remarks>사용법은 HostMenuInput의 ProductionShortcut에서 호출한다. 정지 중에는 큐에 넣지 않는다. 2026-12-22 DN-BRKEY-1-01에서 추가했다.</remarks>
    private bool QueueNativeProductionShortcut(InputEvent input) =>
        ProductionShortcuts.Queue(input, _clientClock.Clock.IsPaused(), NativeProductionShortcutHooks());

    /// <summary>현재 모달 창이 열려 단축키를 실행하지 않아야 하는지 조회한다.</summary>
    /// <returns>열린 HTML/안내 창이 있으면 참이다.</returns>
    /// <remarks>사용법은 원본 UberGump의 CurrentDialog 관문을 단축키 메서드들이 공유할 때 쓴다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private bool NativeGameKeyDialogOpen() => (_mainMenu ?? throw new InvalidOperationException("단축키의 실제 Gump 트리 없음")).Tree.LifeState.CurrentDialog != 0;

    /// <summary>열린 창이나 누른 자리의 UI 때문에 이 사건이 세계에 닿지 않아야 하는지 조회한다.</summary>
    /// <param name="input">공통 GUI가 소비하지 않은 현재 입력이다.</param>
    /// <returns>대화·도움말 창이 열려 있거나, 마우스 사건이 화면 UI 위에서 일어났으면 참이다.</returns>
    /// <remarks>
    /// 사용법은 HostMenuInput의 WorldInputBlocked에서 호출한다. 근거는 cpppj UberGump.cpp의 CurrentDialog·HelpOpen·PickGump 관문이다.
    /// 2026-12-27 DN 2.486(DN-EXP-H-08)에서 정보 창 여백을 누르면 뒤의 지도가 눌리던 결함으로 추가했다.
    /// </remarks>
    private bool NativeWorldInputBlocked(InputEvent input)
    {
        if (_mainMenu is not { } menu) return false;
        var tree = menu.Tree;
        if (tree.LifeState.CurrentDialog != 0 || NativeArrowHelpOpen()) return true;
        uint code = input.Code & 0x03ffffffu;
        return code is InputCode.LeftButton or InputCode.RightButton
            && (tree.LifeState.Focus != 0 || tree.Events.PickTopLevel(new ScreenPoint(input.X, input.Y)) != 0);
    }

    /// <summary>Pause 키로 현재 일시정지 명령을 입력 큐에 예약한다.</summary>
    /// <param name="input">현재 입력이다.</param>
    /// <returns>Pause 키이면 참이다.</returns>
    /// <remarks>사용법은 HostMenuInput.PauseKey에서 호출한다. 모달이 열려 있으면 키만 소비한다. 근거: cpppj UberGump.cpp 1890~1895행. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private bool DispatchNativePauseKey(InputEvent input)
    {
        if ((input.Code & InputCode.Release) != 0 || (input.Code & 0x03ffffffu) != 0x130000u) return false;
        if (NativeGameKeyDialogOpen()) return true;
        uint command = GameMenuCommands.GameMenuCommandValue(0x00542a30u) ?? throw new InvalidOperationException("Pause 키 명령 전역 미등록");
        _driver.Input.PushCommand(command, 0, 0);
        return true;
    }

    /// <summary>C 키로 조각 회전 방향을 뒤집고 설정에 저장한다.</summary>
    /// <param name="input">현재 입력이다.</param>
    /// <returns>C/c 키이면 참이다.</returns>
    /// <remarks>사용법은 HostMenuInput.RotationKey에서 호출한다. 일시정지 중이나 모달에서는 값만 소비한다. 근거: cpppj RotationKeyInput.cpp와 UberGump.cpp 1916~1919행. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private bool DispatchNativeRotationKey(InputEvent input)
    {
        uint key = input.Code & 0x03ffffffu;
        if ((input.Code & InputCode.Release) != 0 || (key != 'C' && key != 'c')) return false;
        if (NativeGameKeyDialogOpen() || _clientClock.Clock.IsPaused()) return true;
        uint selected = _gameplay.CursorGlobals.RotationMode.Value == 0 ? 1u : 0u;
        _gameplay.CursorGlobals.RotationMode.Value = selected;
        var startup = _startup ?? throw new InvalidOperationException("회전 방향 키의 실제 설정 장치 없음");
        startup.Configuration.SetInt("rotmode", unchecked((int)selected));
        _menuDirty = true;
        return true;
    }

    /// <summary>Tab 키로 최근 건설 위치 이력을 다음 위치로 순환하고 카메라를 옮긴다.</summary>
    /// <param name="input">현재 입력이다.</param>
    /// <returns>Tab 키이면 참이다.</returns>
    /// <remarks>사용법은 HostMenuInput.ConstructionHistoryKey에서 호출한다. 근거: cpppj ConstructionHistoryKey.cpp와 UberGump.cpp 1921~1924행. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private bool DispatchNativeConstructionHistoryKey(InputEvent input)
    {
        if ((input.Code & InputCode.Release) != 0 || !IsTabKey(input.Code)) return false;
        if (NativeGameKeyDialogOpen() || _clientClock.Clock.IsPaused()) return true;
        ConstructionHistoryState history = _gameplay.Camera.ConstructionHistory;
        if (history.Index >= history.Points.Length) throw new InvalidOperationException("최근 건설 위치 이력5칸 인덱스 초과");
        float maximum = _gameplay.WorldCells.Value;
        ConstructionNoticePoint point = history.Points[history.Index];
        if (!IsConstructionHistoryPointValid(point, maximum)) { history.Index = 0; point = history.Points[0]; }
        if (IsConstructionHistoryPointValid(point, maximum))
        {
            CenterNativeViewPoint(point.X, point.Y);
            history.Index = unchecked(history.Index + 1u) % 5u;
        }
        return true;
    }

    /// <summary>원문 글자 Tab(9) 또는 물리 가상키 VK_TAB(0x090000)인지 판정한다.</summary>
    /// <param name="code">현재 입력 코드다.</param>
    /// <returns>어느 쪽이든 Tab이면 참이다.</returns>
    /// <remarks>2026-12-22 물리 키보드 창 입력의 가상키 코드와 cpp 원문 글자 코드를 함께 받도록 추가했다.</remarks>
    private static bool IsTabKey(uint code)
    {
        uint masked = code & 0x03ffffffu;
        return masked is 9u or 0x090000u;
    }

    /// <summary>최근 건설 위치 좌표가 현재 월드 경계 안인지 판정한다.</summary>
    /// <param name="point">검사할 월드 좌표다.</param>
    /// <param name="maximum">현재 월드 칸 수다.</param>
    /// <returns>0보다 크고 최대값보다 작으면 참이다.</returns>
    /// <remarks>근거: cpppj ConstructionHistoryKey.cpp의 IsConstructionHistoryPointValid다. NaN은 두 비교가 모두 거짓이어서 거부된다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private static bool IsConstructionHistoryPointValid(ConstructionNoticePoint point, float maximum) =>
        0f < point.X && point.X < maximum && 0f < point.Y && point.Y < maximum;

    /// <summary>T/t 키로 전투 게임 시간 표시를 켜거나 끈다.</summary>
    /// <param name="input">현재 입력이다.</param>
    /// <returns>T/t 키이면 참이다.</returns>
    /// <remarks>사용법은 HostMenuInput.GameTimeKey에서 호출한다. 근거: cpppj GameTimeDisplay.cpp와 UberGump.cpp 1925~1928행. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private bool DispatchNativeGameTimeKey(InputEvent input)
    {
        uint key = input.Code & 0x03ffffffu;
        if ((input.Code & InputCode.Release) != 0 || (key != 'T' && key != 't')) return false;
        if (NativeGameKeyDialogOpen() || _clientClock.Clock.IsPaused()) return true;
        _gameplay.ShowGameTime.Value = _gameplay.ShowGameTime.Value == 0 ? 1u : 0u;
        _menuDirty = true;
        return true;
    }

    /// <summary>U/u 키로 잃은 위치에 유효하면 카메라를 이동한다.</summary>
    /// <param name="input">현재 입력이다.</param>
    /// <returns>U/u 키이면 참이다.</returns>
    /// <remarks>사용법은 HostMenuInput.LostPositionKey에서 호출한다. 근거: cpppj LostPositionKey.cpp와 UberGump.cpp 1929~1933행. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private bool DispatchNativeLostPositionKey(InputEvent input)
    {
        uint key = input.Code & 0x03ffffffu;
        if ((input.Code & InputCode.Release) != 0 || (key != 'U' && key != 'u')) return false;
        if (NativeGameKeyDialogOpen() || _clientClock.Clock.IsPaused()) return true;
        float lostX = _gameplay.GameAux.LostX, lostY = _gameplay.GameAux.LostY, maximum = _gameplay.WorldCells.Value;
        if (IsConstructionHistoryPointValid(new(lostX, lostY), maximum)) CenterNativeViewPoint(lostX, lostY);
        return true;
    }

    /// <summary>현재 미션·편집 월드의 카메라를 지정 월드 좌표 중심으로 즉시 이동하고 다시 그린다.</summary>
    /// <param name="x">월드 X 좌표다.</param>
    /// <param name="y">월드 Y 좌표다.</param>
    /// <remarks>사용법은 Tab·U 단축키가 원본 CenterViewPoint와 같은 이동을 수행할 때 호출한다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    private void CenterNativeViewPoint(float x, float y)
    {
        HostSession? session = _missionSession;
        if (session is null) return;
        ClientCameraGlobals camera = session.Gameplay.Camera;
        int beforeX = camera.RendererView.Pixels[0], beforeY = camera.RendererView.Pixels[1];
        uint beforeZoom = camera.RendererView.Zoom;
        ConfigureMissionCameraViewport(session);
        camera.CenterImmediately(x, y, _driver.Screen.Width, _driver.Screen.Height,
            _surfaceGlobals.WorldRedraw, session.LocalState.MetaRebuild, session.CommitCameraNow);
        if (beforeX != camera.RendererView.Pixels[0] || beforeY != camera.RendererView.Pixels[1] || beforeZoom != camera.RendererView.Zoom)
        {
            PublishNativeCameraWorldView(session);
            _menuDirty = true;
        }
    }
}
