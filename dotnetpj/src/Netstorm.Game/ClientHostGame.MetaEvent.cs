// 메타 클릭 사건의 순수 분배를 실제 Game 장치에 연결한다.
using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// 실제 메타 Session·입력·음향·선택·카메라를 빌리는 Game 소유 바인딩이다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 메타 Session의 장치로 클릭 분배 갈고리 묶음을 만든다.</summary>
    /// <returns>같은 현재 장치에 연결된 분배 갈고리다. 메뉴·조각 취득·다음/사제 선택은 R6에서 잇는다.</returns>
    /// <remarks>사용법은 메타 입력 경로에서 사건마다 호출한다. 원문 `ClientMetaPointerInput::Impl` 생성자의 장치 결선을 같은 DN 장치에 연결한다. 객체·항해 메뉴 열기·조각 취득·다음/사제 선택 갈고리는 실제 몸체가 없어 R6 명시 실패로 남긴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public MetaEventHooks BuildMetaEventHooks()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("메타 사건의 실제 Session 없음");
        if (!session.OwnerMode.Challenge) throw new InvalidOperationException("메타 사건의 실제 챌린지 모드 필요");
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("메타 사건의 실제 시작 장치 없음");
        HostMenuInput menuInput = _menuInput ?? throw new InvalidOperationException("메타 사건의 실제 메뉴 입력 없음");
        HostMissionAudio audio = _missionAudio ?? throw new InvalidOperationException("메타 사건의 실제 장기 음향 없음");
        RawSurfaceStorage storage = _surfaceGlobals.Storage;
        if (!ReferenceEquals(session.Pool, storage.Pool)) throw new ArgumentException("메타 사건의 실제 Session/물리 Pool 불일치");
        IReadOnlyList<OriginalTypeRecord> types = storage.Types;
        RawUserSelection selection = NativeUserSelection;
        return new MetaEventHooks
        {
            Paused = _clientClock.Clock.IsPaused(),
            Mode = unchecked((int)session.Gameplay.Selection.Mode.Value),
            Special = session.Gameplay.Player.Special,
            Editor = session.Gameplay.World.Editor,
            Challenge = true,
            PlayerKnown = session.Gameplay.Player.PlayerKnown != 0,
            OwnBattleFlag = _challenge.Participant(session.MissionPlayer.BattleOwner).Span[0xa4],
            Selected = session.Gameplay.Selection.Selected.Value,
            LockDepth = session.Gameplay.Cursor.LockDepth,
            RotateMode = session.Gameplay.CursorGlobals.RotationMode.Value,
            View = NativeMapView(),
            MouseX = session.Gameplay.Selection.MouseX.Value,
            MouseY = session.Gameplay.Selection.MouseY.Value,
            BattleType = _challenge.BattleType,
            ZoneType = _challenge.ZoneGlyphType,
            ReadConfig = key => { int value = 0; startup.Configuration.ReadInt(key, ref value); return value; },
            WriteSnap = value => session.Gameplay.CursorGlobals.SnapToGrid.Value = value,
            WriteFlags = value => session.Gameplay.CursorGlobals.Placement.PlacementFlags = value,
            Drop = () => throw new InvalidOperationException("메타 커서 내려놓기 미연결(R6)"),
            RotateCursor = _ => throw new InvalidOperationException("메타 커서 회전 미연결(R6)"),
            Cancel = () => throw new InvalidOperationException("메타 커서 취소 미연결(R6)"),
            ClosePopups = () => (_htmlMenus ?? throw new InvalidOperationException("메타 팝업 닫기의 실제 메뉴 미연결")).RequestClosePopups(() => _menuDirty = true),
            Production = new() { Command = () => ProductionShortcuts.BridgeCommand, Queue = (command, slot, zero) => _driver.Input.PushCommand(command, slot, zero), RepeatCommand = () => ProductionShortcuts.RepeatCommand },
            SelectionKeys = new() { Paused = () => _clientClock.Clock.IsPaused(), Command = address => GameMenuCommands.GameMenuCommandValue(address) ?? throw new InvalidOperationException("메타 선택 키의 실제 명령 미등록"), LocalOwner = () => session.MissionPlayer.BattleOwner, Queue = (command, first, second) => _driver.Input.PushCommand(command, unchecked((int)first), unchecked((int)second)), Next = _ => throw new InvalidOperationException("메타 다음 유닛 선택 미연결(R6)"), Priest = () => throw new InvalidOperationException("메타 사제 선택 미연결(R6)") },
            Pick = (evt, force) => unchecked((uint)PickNativeMetaWorldObject(evt.X, evt.Y, force)),
            Valid = sid => sid > 0 && sid < (uint)session.Pool.Capacity,
            Select = (sid, force, activate) => session.SelectViaActiveSelection(sid, force, activate),
            Highlight = mode => { if (_nativeUserHighlight is null) throw new InvalidOperationException("메타 강조의 실제 선택 미설치"); _nativeUserHighlight.Highlight(mode); },
            Follow = _ => throw new InvalidOperationException("메타 편집 owner 따라가기 미연결(R6)"),
            Open = (_, _) => throw new InvalidOperationException("메타 객체 메뉴 미연결(R6)"),
            Project = (x, y) => { (float worldX, float worldY) = RawCameraView.ScreenToWorld(session.Gameplay.Camera.Snapshot, x, y); return (worldX, worldY); },
            OpenSail = (_, _) => throw new InvalidOperationException("메타 항해 메뉴 미연결(R6)"),
            ReadType = sid =>
            {
                if (sid == 0 || sid >= (uint)session.Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "메타 객체의 실제 SID 물리 범위");
                return session.Pool.Slot(unchecked((int)sid))[10];
            },
            ReadWord = sid =>
            {
                if (sid == 0 || sid >= (uint)session.Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "메타 객체의 실제 SID 물리 범위");
                return BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(unchecked((int)sid)).Slice(0xc, 2));
            },
            ReadZoneRecord = at => BinaryPrimitives.ReadUInt32LittleEndian(_localState.MetaZoneRecords.Span.Slice(checked((int)at))),
            PushCommand = (code, x, y) => _driver.Input.PushCommand(code, x, y),
            Extend = (sid, force) => selection.ExtendSelection(sid, force),
            MoveMultiple = (x, y, move) => selection.MoveMultiple(x, y, move),
            Commit = (sid, point) => session.WorldCarrierInput.Commit(sid, point),
            Take = (_, _) => throw new InvalidOperationException("메타 조각 취득 미연결(R6)"),
            Play = (name, loop, volume, pan, priority, limit) => audio.PlayAmbient(name, loop, volume, pan, priority, limit),
            Trace = new() { Project = (x, y) => { (float worldX, float worldY) = RawCameraView.ScreenToWorld(session.Gameplay.Camera.Snapshot, x, y); return new RawPathPoint(worldX, worldY); } },
            Edit = new()
            {
                Editor = () => session.Gameplay.World.Editor,
                Selected = () => session.Gameplay.Selection.Selected.Value,
                LocalOwner = () => session.MissionPlayer.BattleOwner,
                ReadOwner = sid => session.Pool.Slot(unchecked((int)sid))[34],
                Flags2 = sid => types[session.Pool.Slot(unchecked((int)sid))[10]].Flags2,
                AssignOwner = (_, _) => throw new InvalidOperationException("메타 소유자 지정 미연결(R6)"),
                CycleBridge = _ => throw new InvalidOperationException("메타 다리 순환 미연결(R6)"),
                Follow = _ => throw new InvalidOperationException("메타 편집 owner 따라가기 미연결(R6)"),
            },
            Tell = menuInput.ShowTell,
        };
    }
}
