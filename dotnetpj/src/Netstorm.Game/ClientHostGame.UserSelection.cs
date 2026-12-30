// Game이 실제 선택 객체를 만들고 소유해 운반물 요청의 선택 수명 경계를 잇는다.
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// 실제 선택 객체의 Game 소유를 담는 네임스페이스다. 2026-12-02 H-1f1b21c1에서 추가됐다.

// 실제 선택 객체를 소유하는 제품 Game 부모다. 2026-12-02 H-1f1b21c1에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>Game이 소유하는 살아 있는 실제 선택 객체다. Session의 약한 연결보다 오래 살아 수명을 유지한다.</summary>
    /// <remarks>사용법은 `EnsureNativeUserSelection`으로 만들고 미션 반납·호스트 종료 때 비운다. 원문 `RawCampaignSession::MakeUserSelection`이 같은 실제 Pool·선택 owner에 만드는 것과 같은 수명이다. 1.401의 네 방향 TYPE 표는 `HostSession` 회피가 세션 수명으로 이미 들고 있어 선택기 본체 이식 때 공유하며 여기에서 복사하지 않는다. 2026-12-02 H-1f1b21c1에서 추가됐다.</remarks>
    private RawUserSelection? _nativeUserSelection;

    /// <summary>선택과 건설 커서가 같은 현재 강조 상태를 변경하는 실제 몸체다.</summary>
    private RawUserHighlight? _nativeUserHighlight;

    /// <summary>Game이 소유하는 살아 있는 실제 선택 객체를 읽는다. 없으면 명시 실패한다.</summary>
    /// <remarks>사용법은 선택이 필요한 제품 경로에서 조회만 하며 새로 만들거나 초기화하지 않는다. 2026-12-02 H-1f1b21c1에서 추가됐다.</remarks>
    public RawUserSelection NativeUserSelection => _nativeUserSelection ?? throw new InvalidOperationException("Game 소유의 실제 선택 객체 미설치");

    /// <summary>같은 실제 Session·TYPE·물리에 Game 소유의 실제 선택 객체를 만들고 소유한다.</summary>
    /// <param name="session">같은 실제 Game에 공개된 현재 Session이다.</param>
    /// <param name="types">같은 실제 Session의 현재 188TYPE 표다. 사본이나 다른 판본으로 바꾸지 않는다.</param>
    /// <param name="storage">같은 실제 전송·게임·풀의 Native 저장소다. 표시 갱신에 쓴다.</param>
    /// <returns>Game이 소유하는 살아 있는 실제 선택 객체다. Session의 약한 연결을 교체한다.</returns>
    /// <remarks>사용법은 checkpoint 뒤 `PrepareNativeCarrierDropWorld` 앞에서 호출해 `SelectViaActiveSelection`의 선택 수명 거부를 없앤다. 원문 `RawCampaignSession::MakeUserSelection`의 실제 후크(`CampaignUserInputServices`·`ClientMetaPointerInput`·`RawCampaignSession.cpp` 6336행)를 같은 DN 장치에 연결한다. 마나·사정거리 표시는 같은 세션의 실제 몸체에 잇고, 이동 강조는 같은 세션의 실제 운반체 입력에 잇는다. 제단 조회는 실제 몸체가 없어 R6 명시 실패로 남긴다. 부분 실패는 앞선 선택을 유지한 채 호출자에게 전달한다. 2026-12-02 H-1f1b21c1에서 추가됐고 1.421에서 마나 표시·1.422에서 사정거리 표시·1.853에서 이동 강조를 실제 결선했다.
    public RawUserSelection EnsureNativeUserSelection(HostSession session, IReadOnlyList<OriginalTypeRecord> types, RawSurfaceStorage storage)
    {
        // 인자의 null을 먼저 거부해 이후 관문에서 실제 owner를 읽는다.
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(storage);
        // 같은 10.78 판본의 188TYPE만 허용하며 다른 판본·사본을 섞지 않는다.
        if (types.Count != 188)
            throw new ArgumentException("선택의 실제 188TYPE 필요", nameof(types));
        // 같은 실제 풀에서만 선택·표시를 실행하며 다른 물리의 혼합을 거부한다.
        if (!ReferenceEquals(session.Pool, storage.Pool))
            throw new ArgumentException("선택의 실제 Session/물리 Pool 불일치", nameof(storage));
        // 같은 현재 Runtime에 공개된 Session에서만 만들며 탐침의 명시 호출을 대신하지 않는다.
        if (!ReferenceEquals(session.Gameplay.RequireSession(), session))
            throw new InvalidOperationException("선택 생성의 실제 현재 Runtime 미공개");
        // Player 뷰가 반납된 Session에는 대여를 만들지 않는다.
        if (session.PlayerRecordViewsReleased)
            throw new ObjectDisposedException(nameof(session), "선택 생성의 Player 뷰가 반납됨");
        // 같은 장기 선택 owner의 상태를 빌리며 다른 선택 owner는 거부한다.
        UserSelectionState state = session.Gameplay.Selection.SelectionState();
        // 같은 실제 강조 모드·선택·마우스를 빌리는 현재 강조 본체다.
        var highlight = new RawUserHighlight(session.Gameplay.Selection.HighlightState(), new UserHighlightHooks
        {
            // 실제 하드웨어 커서를 고르며 모드 변경 때만 호출된다.
            SelectCursor = SelectNativeCursor,
            // 현재 카메라 snapshot의 역투영이며 float 두 개의 원문 비트를 돌려준다.
            Project = (x, y) =>
            {
                // 매 호출의 현재 snapshot을 읽으며 사본을 고정하지 않는다.
                (float worldX, float worldY) = RawCameraView.ScreenToWorld(session.Gameplay.Camera.Snapshot, x, y);
                return (BitConverter.SingleToUInt32Bits(worldX), BitConverter.SingleToUInt32Bits(worldY));
            },
            // 같은 실제 운반체 입력 본체에 이동 강조를 잇는다. 입력 본체가 설치된 뒤에만 호출한다.
            Move = (sid, x, y, force) => { EnsureNativeCarrierInput(session); session.WorldCarrierInput.Highlight(sid, new RawPathPoint(BitConverter.UInt32BitsToSingle(x), BitConverter.UInt32BitsToSingle(y)), force); },
        });
        // 실제 표시 갱신을 같은 장기 저장소에 연결한다.
        void Refresh(int sid) => storage.DisplayExecutor().Update(session.Pool.Slot(sid));
        // 같은 실제 풀의 선택 비트·표시 순서를 처리하는 통지 본체다.
        var marks = new RawSquidSelection(session.Pool, Refresh);
        // 호출자가 묶은 실제 장치를 같은 Session 수명에 연결한다.
        var hooks = new UserSelectionHooks
        {
            // 원문 460de0의 같은 현재 게임 시계 정지 관문이다.
            Paused = () => _clientClock.Clock.IsPaused() ? 1u : 0u,
            // 같은 장기 선택 owner의 현재 활성 DWORD다.
            Enabled = () => session.Gameplay.Selection.Enabled.Value,
            // 원문 463b50의 현재 Guide 데모 관문이며 콘솔·생성 시점 값과 합치지 않는다.
            Blocked = () => ((CurrentMissionGuide?.Gate.Demo ?? 0u) != 0u) ? 1u : 0u,
            // 현재 실제 로컬 소유자다.
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            // 같은 장기 월드의 현재 편집 모드다.
            Editor = () => session.Gameplay.World.Editor,
            // 같은 장기 게임 전역의 현재 받침 TYPE다.
            Dais = () => session.GameAux.DaisTypeBox.Value,
            // 원문 00541138의 현재 마나 프로세스 번호다.
            ManaProcess = static () => 50u,
            // 원문 0054113c의 현재 사정거리 프로세스 번호다.
            RangeProcess = static () => 51u,
            // 객체 가상+7c의 실제 선택 통지다.
            SelectNotice = marks.Mark,
            // 앞선 통지가 바꾼 현재 가상+88의 실제 표시 갱신이다.
            Refresh = Refresh,
            // 종속 프로세스의 가상+1c 사건 통지다.
            ProcessNotice = (form, ev, info, value) =>
            {
                // 같은 실제 Host의 현재 프로세스에서 찾으며 없으면 명시 실패한다.
                SquidProcess? process = session.PlayerProcesses.FromForm(form) ?? throw new InvalidOperationException("선택의 실제 ProcessForm/Kernel 미일치");
                process.Notify(ev, info, value);
            },
            // 원문 44dab0의 실제 재귀 진단이며 원본 순서를 생략하지 않는다.
            Dump = sid => WriteNativeDiagnosticLog(29, $"선택 추적 SID {sid}"),
            // 원문 4741d0의 실제 마나 표시는 같은 세션의 실제 마나 몸체에 잇는다.
            ShowMana = (sid, form) => session.ShowCursorMana(sid, form),
            // 원문 474900의 실제 사정거리 표시는 같은 세션의 실제 사정거리 몸체에 잇는다.
            ShowRange = (sid, form) => session.ShowCursorRange(sid, form),
            // 같은 TYPE 표의 사정거리 종류이며 이동 가능 판정과 구분한다.
            RangeType = type => RawSquidSelection.UsesRange(types[(int)type]) ? 1u : 0u,
            // 4ac9f0의 현재 내용물 SID다.
            Content = sid => session.PriestWorld.Carrier.FindContained(sid, 1, 0, 0),
            // 447930의 같은 위치 제단 조회다. 객체 메뉴 열기와 같은 받침→제단 찾기를 쓴다(cpp RawCampaignSession의 altar 훅).
            // (2026-12-24 DN 2.429: 받침 좌클릭이 미연결 예외로 종료하던 것을 이었다.)
            Altar = dais => FindNativeAltarOnDais(session, dais),
            // 425ed0의 현재 운반·이동 상태다.
            Moving = sid => session.PlayerProcesses.FindEvent(sid, 0x493) is not null ? 1u : 0u,
            // 426080의 실제 491 Regular 생성 경계다.
            MovementPreview = sid => RawSquidSelection.StartContentPreview(
                session.Pool,
                sid,
                0,
                (target, ev, payload) => { _ = session.PlayerProcesses.AddRegular(target, ev, payload); },
                static () => throw new InvalidOperationException("원문 Carrier.cpp !s.isForm 진단")),
            // 같은 장기 강조의 실제 모드 변경이다.
            Highlight = highlight.Highlight,
            // 두 float 비트·이름·flags의 실제 위치 음향이다.
            Sound = (x, y, name, flags) =>
            {
                // 같은 미션의 실제 장기 음향을 요구하며 조회로 만들지 않는다.
                HostMissionAudio audio = _missionAudio ?? throw new InvalidOperationException("선택 실제 위치 소리 미연결");
                audio.PlayEffectAt(BitConverter.UInt32BitsToSingle(x), BitConverter.UInt32BitsToSingle(y), name, flags);
            },
            // selectedSid 진단 뒤 현재 선택을 다시 읽는다.
            Assertion = static () => throw new InvalidOperationException("원문 Userinput.cpp selectedSid 진단"),
            // 내용물 미리보기의 Form 진단이다.
            PreviewAssertion = static () => throw new InvalidOperationException("원문 Carrier.cpp !s.isForm 진단"),
            // 같은 장기 다중 목록에 고정 용량·중복 제외로 추가한다.
            AppendMultiple = sid => session.Gameplay.Selection.AppendMultiple(sid),
            // 같은 장기 다중 목록의 전체 일치를 안정 압축한다.
            RemoveMultiple = sid => session.Gameplay.Selection.RemoveMultiple(sid),
            // 같은 장기 활성의 선행0·정상복귀1을 쓴다.
            WriteEnabled = value => session.Gameplay.Selection.Enabled.Value = value,
        };
        // 같은 세션 Pool·TYPE·선택 owner로 실제 선택 객체를 만들고 살아 있는 연결에 등록한다.
        RawUserSelection selection = session.MakeUserSelection(types, state, hooks);
        // Game이 강한 참조를 소유해 약한 Session 연결이 만료되지 않는다.
        _nativeUserSelection = selection;
        _nativeUserHighlight = highlight;
        return selection;
    }

    /// <summary>Game 소유의 실제 선택 객체를 비운다. 미션 반납·호스트 종료 때만 호출한다.</summary>
    /// <remarks>사용법은 Runtime 반납 뒤 약한 Session 연결이 만료되도록 강한 참조를 놓는다. 조회로 새로 만들지 않는다. 2026-12-02 H-1f1b21c1에서 추가됐다.</remarks>
    private void ClearNativeUserSelectionOwner()
    {
        // 강한 참조를 놓으면 다음 GC 뒤 Session의 약한 연결이 만료된다.
        _nativeUserSelection = null;
        _nativeUserHighlight = null;
    }

    /// <summary>건설 조각을 들지 않은 동안 현재 마우스 점으로 이동·채취·포획 커서를 다시 판정한다.</summary>
    /// <param name="session">현재 월드의 실제 Session이다. 미션·LAN·편집·메타가 같은 길을 쓴다.</param>
    /// <param name="pointer">이번 프레임의 폴링 사건이다.</param>
    /// <remarks>사용법은 포인터 overlay 뒤 매 프레임 한 번이다. 강조 모드 2·5가 아니거나 화면 밖이면 아무것도 바꾸지 않는다.
    /// 근거: cpppj GameWorldInput.inc의 GameWorld::UpdateMovementCursor. 이 호출이 없어 운반체를 고른 뒤 결정·사제·신전 위로
    /// 옮겨도 커서가 고른 순간의 모양에 머물렀다. 2026-12-27 DN 2.482(DN-EXP-I-01)에서 추가했다.</remarks>
    private void PollNativeMovementCursor(HostSession session, InputEvent pointer)
    {
        var selection = session.Gameplay.Selection;
        ClientMetaPointerInput.PollMetaPointer(pointer, session.Gameplay.Cursor.LockDepth, unchecked((int)selection.Mode.Value),
            selection.Selected.Value, pointer.X, pointer.Y,
            static (_, _) => throw new InvalidOperationException("이동 커서 폴링이 활성 건설 커서로 들어옴"),
            (x, y) => RawCameraView.ScreenToWorld(session.Gameplay.Camera.Snapshot, x, y),
            (sid, point, force) => { EnsureNativeCarrierInput(session); session.WorldCarrierInput.Highlight(sid, point, force); });
    }

    /// <summary>검사 기록이 켜져 있을 때 현재 강조 모드·선택·커서 잠금의 변화를 남긴다.</summary>
    /// <param name="session">현재 월드의 실제 Session이다.</param>
    private static void TraceNativeSelection(HostSession session) => Netstorm.Client.Automation.ExperienceTrace.Selection(
        unchecked((uint)session.Gameplay.Selection.Mode.Value), session.Gameplay.Selection.Selected.Value, session.Gameplay.Cursor.LockDepth);

    /// <summary>현재 선택이 처음 이동 강조를 요구할 때 같은 미션의 실제 Carrier 입력과 음향 장치를 설치한다.</summary>
    private void EnsureNativeCarrierInput(HostSession session)
    {
        if (session.HasCarrierInputWorld) return;
        if (!ReferenceEquals(_missionSession, session)) throw new InvalidOperationException("운반체 입력의 현재 미션 Session 불일치");
        var storage = _surfaceGlobals.Storage;
        var assets = storage.Source() as IRawSurfaceSpellAssetSource ?? throw new InvalidOperationException("운반체 입력의 실제 TYPE 정의 없음");
        var audio = _missionAudio ?? throw new InvalidOperationException("운반체 입력의 실제 미션 음향 없음");
        audio.BindCarrierInputWorld(session, assets.Definitions, new CarrierInputHooks
        {
            SelectCursor = SelectNativeCursor,
            Highlight = mode => (_nativeUserHighlight ?? throw new InvalidOperationException("운반체 입력의 실제 강조 없음")).Highlight(mode),
            Multiple = () => session.Gameplay.Selection.MultipleCount.Value > 0 ? 1u : 0u,
            Assertion = line => storage.AssertDisplay("Carrier input", @"\Ns\O\Carrier.cpp", line),
            EarlyLocal = () => (_menuInput ?? throw new InvalidOperationException("운반체 입력의 실제 안내 메뉴 없음")).ShowTell("EarlySacrifice"),
            EarlySacrifice = () => session.SacrificeTooEarly(_surfaceGlobals.WallSeconds),
            EarlyRemote = SendNativeEarlySacrifice,
            Marker = (_, _) => throw new InvalidOperationException("운반체 입력의 이동 진단 표시 미연결"),
            RefreshCursor = () => throw new InvalidOperationException("운반체 입력의 진단 커서 표시 미연결"),
            ShowSacrifice = dais => ShowNativeSacrificeMenu(session, dais)
        }, _surfaceGlobals.Construction);
    }
}
