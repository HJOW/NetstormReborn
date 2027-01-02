using Netstorm.Client.Input;

namespace Netstorm.Client.Host; // 일반 미션의 선택 키를 같은 현재 Session과 입력 큐에 연결한다.

/// <summary>원본 UserInput의 고향·사제·다음 유닛 선택 키를 실제 Game 장치로 분배한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>관련 키만 UI와 월드 관문 뒤의 원본 선택 본체에 보낸다.</summary>
    /// <param name="input">Guide와 공통 Gump가 소비하지 않은 현재 입력이다.</param>
    /// <returns>미션 선택 키를 소비했으면 참이다.</returns>
    public bool DispatchNativeMissionSelectionKey(InputEvent input)
    {
        uint code = input.Code & 0x03ffffffu;
        if ((input.Code & InputCode.Release) != 0 || code is not ((uint)'H' or (uint)'h' or (uint)'N' or (uint)'n'
            or (uint)'P' or (uint)'p' or (uint)'R' or (uint)'r' or 0x730000u or 0x740000u or 0x750000u)) return false;
        HostSession? session = _missionSession;
        if (_nativeLoadingActive || session is null || session.PlayerRecordViewsReleased || session.OwnerMode.Challenge) return false; // 원문은 편집에서도 같은 키를 받는다. 2026-12-27 2.484 DN-EXP-I-08
        if (!session.NativeLoaded && (_missionRuntime is null || _missionRuntime.Released || !ReferenceEquals(_missionRuntime.Session, session))) return false;
        var tree = (_mainMenu ?? throw new InvalidOperationException("미션 선택 키의 실제 Gump 트리 없음")).Tree;
        // 선택 키는 상단 게임 메뉴·객체 메뉴·기술 카드가 떠 있어도 cpppj처럼 받는다(방향키만 메뉴가 가로챈다).
        // 2026-12-23 DN 2.389: 배포 ZIP에서 ESC 메뉴가 뜬 동안 R·N·H가 듣지 않아 열린 메뉴 조건을 뺐다.
        if (tree.LifeState.CurrentDialog != 0 || tree.LifeState.Focus != 0
            || NativeArrowHelpOpen() || (_nativeChatGeometry?.InputVisible() ?? 0) != 0) return false;
        return SelectionKeyInput.DispatchSelectionKeyInput(input, new SelectionKeyInputHooks
        {
            Paused = () => _clientClock.Clock.IsPaused(),
            Command = address => GameMenuCommands.GameMenuCommandValue(address) ?? throw new InvalidOperationException("미션 선택 키의 실제 명령 미등록"),
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            Queue = (command, first, second) => _driver.Input.PushCommand(command, unchecked((int)first), unchecked((int)second)),
            Next = add => SelectNativeNextMissionUnit(session, add),
            Priest = () => SelectNativeMissionPriest(session)
        });
    }

    /// <summary>현재 같은 실제 선택 객체를 준비하고 다음 이동 유닛을 원본 순서로 선택한다.</summary>
    private void SelectNativeNextMissionUnit(HostSession session, uint add)
    {
        if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, _surfaceGlobals.Storage.Types, _surfaceGlobals.Storage);
        uint selected = session.Gameplay.Selection.Selected.Value;
        NextUnitSelection.SelectNextMovingUnit(session.Pool, _surfaceGlobals.Storage.Types, ref selected, add, new NextUnitSelectionHooks
        {
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            Paused = () => _clientClock.Clock.IsPaused() ? 1u : 0u,
            Select = (sid, force, activate) => session.SelectViaActiveSelection(sid, force, activate),
            Center = CenterNativeGameMenuObject,
            Multiple = (sid, value) => NativeUserSelection.ToggleMultiple(sid, value)
        });
    }

    /// <summary>현재 사제 참여와 선택 횟수·잡은 커서를 같은 Session에서 처리한다.</summary>
    private void SelectNativeMissionPriest(HostSession session)
    {
        if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, _surfaceGlobals.Storage.Types, _surfaceGlobals.Storage);
        uint selected = session.Gameplay.Selection.Selected.Value, repeated = session.Gameplay.Selection.PriestSelections.Value;
        PriestSelectionShortcut.SelectPriestByKey(ref selected, ref repeated, new PriestSelectionShortcutHooks
        {
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            ViewCommand = () => GameMenuCommands.GameMenuCommandValue(0x005429d4u) ?? throw new InvalidOperationException("미션 사제 보기의 실제 명령 미등록"),
            Find = owner => session.FindPriestParticipation(owner),
            Select = (sid, force, activate) => session.SelectViaActiveSelection(sid, force, activate),
            Queue = (command, first, second) => _driver.Input.PushCommand(command, unchecked((int)first), unchecked((int)second)),
            PieceHeld = () => session.Gameplay.Cursor is { LockDepth: 0, Preview: not 0 },
            CancelPiece = () => session.CancelCursor()
        });
        session.Gameplay.Selection.PriestSelections.Value = repeated;
    }
}
