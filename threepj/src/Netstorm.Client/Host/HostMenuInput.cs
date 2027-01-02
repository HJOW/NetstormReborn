using Netstorm.Client;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 메인 메뉴의 실제 Gump와 일반 명령 큐를 분배한다.

/// <summary>방향키를 현재 세계에서 받거나 일반 UI에만 전달할지 나타낸다.</summary>
public enum CameraArrowRouting
{
    /// <summary>현재 세계 방향키가 아니므로 기존 입력을 진행한다.</summary>
    Unrelated,
    /// <summary>세계 입력에서 처리해 일반 UI에 보내지 않는다.</summary>
    WorldHandled,
    /// <summary>열린 입력 UI에는 전달하되 세계로는 보내지 않는다.</summary>
    UiOnly
}

/// <summary>메인 버튼의 다음 Tick 명령과 HTML 창의 일반 입력을 같은 트리·큐에 연결한다.
/// 근거: cpppj/src/client/UberGump.cpp의 ActivatePageAction·Event·Tick.</summary>
public sealed class HostMenuInput
{
    /// <summary>PlayIntro가 예약하는 같은 실제 장기720BYTE다. 미선택 입력은 이 장치를 요구하지 않는다.</summary>
    private LocalMissionStateStorage? _introState;
    /// <summary>상태를 실행하거나 쓰지 않고 현재 장기 인트로 예약 저장소만 빌린다.</summary>
    public void BindNativeIntro(LocalMissionStateStorage state) => _introState = state ?? throw new ArgumentNullException(nameof(state));
    /// <summary>공통 Gump 입력과 삭제 수명.</summary>
    private readonly HostMainMenu _menu;
    /// <summary>현재 전체 HTML 창 소유자.</summary>
    private readonly HostHtmlWindows _windows;
    /// <summary>현재 설정에서 Tell을 만드는 공장.</summary>
    private readonly HostHtmlFactory _factory;
    /// <summary>공유 원시 큐와 문자열 고리.</summary>
    private readonly InputQueue _queue;
    /// <summary>큐가 가리키는 현재 원본 문자열 고리.</summary>
    private readonly ScriptStringRing _strings;
    /// <summary>변경을 실제 화면 재합성에 알린다.</summary>
    private readonly Action _changed;
    /// <summary>여기서 처리하지 않는 상위 메뉴 명령의 명시 경계.</summary>
    private readonly Action<MainMenuAction> _unhandled;
    /// <summary>원본 State::Post처럼 비었을 때만 채우는 단일 다음 Tick 행동.</summary>
    private MainMenuAction? _pending;
    /// <summary>같은 공통 트리에 설치한 상위 팝업 메뉴다.</summary>
    private HostPopupMenu? _popup;
    private HostEditorSelection? _editor;
    /// <summary>실제 포인터 이동을 현재 커서 위치에 반영한다. 미연결이면 무시한다. 1.046에서 DI-3 커서 호출자용으로 추가했다.</summary>
    public Action<int, int>? CursorPosition { get; set; }
    /// <summary>현재 overlay 결과에 따른 기본 커서 선택을 원문 위치에서 수행한다.</summary>
    public Action<uint>? OverlayHandled { get; set; }
    /// <summary>현재 월드 선택 모드를 포인터 overlay 관문에서 조회한다. 미연결이면 일반 메뉴 모드다.</summary>
    public Func<uint>? PointerSelectionMode { get; set; }
    /// <summary>현재 월드의 활성 커서 여부를 포인터 overlay 관문에서 조회한다.</summary>
    public Func<bool>? PointerCursorActive { get; set; }
    /// <summary>호스트 자체 팝업이 일반 overlay를 차단하는지 조회한다. 미연결이면 허용한다.</summary>
    public Func<bool>? PointerHostOverlayAllowed { get; set; }
    /// <summary>스크립트 경고의 현재 문자열 또는 원문 NULL을 실제 메시지 게시판에 전달한다.</summary>
    public Action<string?>? ScriptWarning { get; set; }
    /// <summary>Tell 명령의 장기 정적 토큰을 현재 문자열로 해석한다. 다른 토큰은 null이다.</summary>
    public Func<uint, string?>? StaticTellText { get; set; }
    /// <summary>일반 Tell이 현재 미션의 섹션을 조회한다. 미션이 없으면 null을 돌려준다.</summary>
    public Func<string, string?>? MissionSection { get; set; }
    /// <summary>현재 포인터 프레임의 Pan이 일반 입력 큐를 소비해야 하는지다.</summary>
    public bool CameraPanConsumed { get; private set; }
    /// <summary>스크립트·게임 메뉴의 설정 명령이 Config를 바꾼 직후 실제 장치에 다시 적용한다.</summary>
    /// <remarks>근거: cpppj UberGump.cpp의 hooks.config가 부르는 ApplyAudioOptions다. 2026-12-27 DN 2.482(DN-EXP-S-03)에서 추가했다.</remarks>
    public Action? ConfigApplied { get; set; }
    /// <summary>공통 포인터 처리 뒤 현재 실제 커서를 갱신한다.</summary>
    public Action<InputEvent>? CursorAfterOverlay { get; set; }
    /// <summary>잡은 커서가 있으면 놓고 참을 돌려준다. 미연결이면 무시하고 거짓으로 둔다. 1.046에서 DI-3 커서 호출자용으로 추가했다.</summary>
    public Func<bool>? CursorCancel { get; set; }
    /// <summary>활성 커서의 오른쪽 버튼·좌우 키를 먼저 회전으로 소비한다.</summary>
    public Func<InputEvent, bool>? CursorRotate { get; set; }
    /// <summary>현재 월드 입력을 정지해야 하는지 조회한다.</summary>
    public Func<bool>? CursorInputPaused { get; set; }
    /// <summary>열린 대화·도움말 창이나 누른 자리의 UI가 이 사건을 세계로 보내지 않아야 하는지 조회한다. 참이면 세계 처리에 넘기지 않는다.</summary>
    /// <remarks>
    /// 사용법: Game이 실제 Gump 트리로 연결한다. 비어 있으면 막지 않는다. 근거: cpppj UberGump.cpp의 CurrentDialog·HelpOpen·PickGump 관문이다.
    /// 2026-12-27 DN 2.486에서 정보 창의 테두리·여백을 누르면 뒤의 지도가 눌려 선택이 풀리던 결함(DN-EXP-H-08)으로 추가했다.
    /// </remarks>
    public Func<InputEvent, bool>? WorldInputBlocked { get; set; }
    /// <summary>활성 커서의 좌클릭 누름을 내려놓기로 소비한다.</summary>
    public Func<InputEvent, bool>? CursorDrop { get; set; }
    /// <summary>
    /// 원문 Guide 제어 사건(전이·Abort·First)을 현재 Game 소유 Guide에 전달한다.
    /// </summary>
    /// <remarks>
    /// 2026-12-07 1.864에서 H-1f3b1 Guide Begin 분배용으로 추가했다. 호출 위치는 일반 Gump 라우팅보다 앞이며
    /// F3 채팅 전환(DN 추가) 다음이다. 근거: cpppj UberGump.cpp 1585~1604행의 DispatchGuideMissionCommand·
    /// DispatchMissionAbort·DispatchMissionFirst가 RouteInput(1616행)보다 앞선다. 소비하면 참을 돌려준다.
    /// </remarks>
    public Func<InputEvent, bool>? GuideCommand { get; set; }
    /// <summary>
    /// 원문 UberGump의 AI/간헐천 일반 명령 세 개를 현재 세션에 전달한다.
    /// </summary>
    /// <remarks>
    /// 2026-12-05 1.790에서 R4-5d의 자연 입력 꼬리를 연결하려고 추가했다. 호출 위치는 Guide/Gump/편집 처리 뒤이며
    /// Console/공통 정지 앞이다. 소비하면 참을 돌려주며 이후 월드 입력은 처리하지 않는다.
    /// </remarks>
    public Func<InputEvent, bool>? AiUtilityCommand { get; set; }
    /// <summary>Editor SaveGoMain(0x020000cb)을 현재 지도 저장·next3 예약에 연결한다.</summary>
    /// <remarks>
    /// 2026-12-05 1.798에서 H-1f4c 메뉴 복귀 선행으로 추가했다. 호출 위치는 AI/간헐천 일반 명령과 같은
    /// Guide/Gump/편집 처리 뒤이며, 소비하면 참을 돌려주고 이후 월드 입력은 처리하지 않는다.
    /// </remarks>
    public Func<InputEvent, bool>? EditorSaveGoMain { get; set; }
    /// <summary>편집 Test Battle(0x020000c2)의 시작과 편집 복귀를 연결한다.</summary>
    /// <remarks>2026-12-19 2.296에서 추가했다. 근거: cpppj src/client/UberGump.cpp의 kEditorTestBattleCommand 분기다.</remarks>
    public Func<InputEvent, bool>? EditorTestBattle { get; set; }
    /// <summary>편집 Add Island(0x02000022) 명령으로 섬 추가 창을 연다.</summary>
    /// <remarks>2026-12-19 2.326에서 추가했다. 근거: cpppj src/client/EditorIslandDialog.cpp다.</remarks>
    public Func<InputEvent, bool>? EditorAddIsland { get; set; }
    /// <summary>대본 &lt;$ViewSpot,(XxY)&gt;(0x020000d9) 명령으로 카메라를 옮긴다.</summary>
    /// <remarks>2026-12-20 2.328에서 추가했다. 근거: cpppj src/client/UberGump.cpp의 kViewSpotCommand 분기다.</remarks>
    public Func<InputEvent, bool>? ViewSpot { get; set; }

    /// <summary>원문 GoMultiplayer/Connect 명령(0x020000c4)의 실제 Game 소비자다. 처리하면 참이다.</summary>
    /// <remarks>사용법: Game이 연결한다. 전투 결과 창의 Continue가 이 명령을 보낸다. 2026-12-23 DN 2.393에서 추가했다.</remarks>
    public Func<InputEvent, bool>? GoMultiplayer { get; set; }
    /// <summary>활성 커서 뒤 선택 모드의 실제 월드 객체 취득을 처리한다.</summary>
    public Func<InputEvent, bool>? WorldObjectPickup { get; set; }
    /// <summary>활성 커서 뒤 실제 월드 우클릭 Pick 관문을 처리한다.</summary>
    /// <remarks>2026-12-14 R6-G5c1에서 추가했다. 근거: cpppj src/client/UserInput.cpp 64~70행의 오른쪽 갈래다. 객체 메뉴 열기는 2.161 R6-G5c2a에서 이었다(파생 항목은 c2b).</remarks>
    public Func<InputEvent, bool>? WorldObjectMenu { get; set; }

    /// <summary>공통 Gump가 소비하지 않은 좌/우 누름에서 열린 팝업을 닫는 장치다. 비어 있으면 닫지 않는다.</summary>
    /// <remarks>2026-12-22 2.377, DN-POPUP-1.</remarks>
    public Action? OutsidePress { get; set; }
    /// <summary>메타맵(Serenisphere)의 선택·섬 이동·링 조작을 처리한다. 소비하면 참이다.</summary>
    /// <remarks>2026-12-20 2.341에서 추가했다. cpppj UberGump처럼 GUI와 모달 뒤에서 받는다. 연결 전에는 메타맵 클릭이 버려졌다.</remarks>
    public Func<InputEvent, bool>? MetaWorldInput { get; set; }
    /// <summary>메타맵의 참가·항해 명령(0x0200006b/6c/e3/fe)을 처리한다. 2026-12-20 2.341에서 추가했다.</summary>
    public Func<InputEvent, bool>? MetaSailCommand { get; set; }
    /// <summary>메뉴에서 선택한 사제 건설 명령을 실제 미리보기 커서로 넘긴다.</summary>
    /// <remarks>2026-12-14 R6-G5c2b2에서 추가했다. 근거: cpppj src/client/CampaignObjectMenuClient.cpp 183~194행의 사제 건설 분기다.</remarks>
    public Func<InputEvent, bool>? PriestBuildCommand { get; set; }
    /// <summary>객체 메뉴의 연구·업그레이드·회수·기도·투하·시전 명령을 실행한다.</summary>
    /// <remarks>2026-12-19 2.301에서 워크샾 명령용으로 추가했고 2.302에서 나머지 객체 명령을 합쳤다. 근거: cpppj CampaignObjectMenuClient.cpp의 Command 분기다.</remarks>
    public Func<InputEvent, bool>? ObjectCommand { get; set; }
    /// <summary>대본·콘솔의 월드 명령(AddRandom·CreateAt·DestroyAt·연기·번개·객체 명령·다리 품질)을 현재 월드에 전달한다.</summary>
    /// <remarks>사용법은 제품 조립에서 한 번 묶는다. 객체 메뉴 명령 뒤에 묻는다. 2026-12-25 DN 2.462에서 추가했다.</remarks>
    public Func<InputEvent, bool>? ScenarioWorldCommand { get; set; }
    /// <summary>공통 모달 뒤 정지 판정 전에 F8 표시 키를 처리한다.</summary>
    public Func<InputEvent, bool>? EditorViewKey { get; set; }
    /// <summary>일반 Gump·명령 뒤 현재 월드의 ESC 문자 사건을 처리한다.</summary>
    public Func<InputEvent, bool>? GameEscape { get; set; }
    /// <summary>현재 월드의 F9 사건을 정지 판정 전에 실제 명령 큐에 예약한다.</summary>
    public Func<InputEvent, bool>? GamePlayerListKey { get; set; }
    /// <summary>참가자 목록 명령 누름을 현재 월드의 중앙 목록에 전달한다.</summary>
    public Action? GamePlayerList { get; set; }
    /// <summary>정지 명령을 현재 월드·시계·음향 장치에 전달한다.</summary>
    public Func<InputEvent, bool>? GamePauseCommand { get; set; }
    /// <summary>종료 요청을 현재 모드의 확인창 또는 종료 예약으로 전달한다.</summary>
    public Func<InputEvent, bool>? GameQuitRequest { get; set; }
    /// <summary>고향·사제 보기 명령을 현재 Player와 카메라에 전달한다.</summary>
    public Func<InputEvent, bool>? GameViewCommand { get; set; }
    /// <summary>무승부 선언 명령을 현재 세션의 실제 참가자 송신에 전달한다.</summary>
    public Func<InputEvent, bool>? GameDrawCommand { get; set; }
    /// <summary>참가자 하위의 채팅 무시 토글(0xee 추가·0xef 해제)을 현재 무시 목록에 전달한다.</summary>
    /// <remarks>2026-12-15 R6-G5a1c에서 추가했다. 근거: cpppj RawPlayerMenu.cpp 122행의 Ignore chat 행과 같은 상태 명령이며, 원문 0042e300 수신 필터·0042e390 조회가 읽는 같은 장기 목록을 쓴다.</remarks>
    public Func<InputEvent, bool>? PlayerIgnoreCommand { get; set; }
    /// <summary>참가자 하위의 귓속말 토글(0x27 추가·0x101 해제)을 현재 채팅 창에 전달한다.</summary>
    /// <remarks>2026-12-15 R6-G5a1c에서 추가했다. 근거: cpppj RawPlayerMenu.cpp 123행의 Whisper To 행과 같은 상태 명령이며, 채팅창 ChatWindow.Handle의 추가·제거 갈래(0042e9e0 접두 검사)에 잇는다.</remarks>
    public Func<InputEvent, bool>? PlayerWhisperCommand { get; set; }
    /// <summary>참가자 하위의 송금 여섯 명령을 현재 세션의 실제 경제·창 장치에 전달한다.</summary>
    /// <remarks>2026-12-15 R6-G5a1c에서 추가했다. 근거: cpppj UberGump.cpp 1707행의 송금 일반 입력 결선이며 고정·X·All 묻기·All 확정을 같은 세션에 잇는다.</remarks>
    public Func<InputEvent, bool>? PlayerSendMoneyCommand { get; set; }
    /// <summary>기술 화면 명령을 현재 세션과 같은 메뉴에 전달한다.</summary>
    public Func<InputEvent, bool>? GameKnowledgeCommand { get; set; }
    /// <summary>서버 메뉴의 RequestMenu·RefreshPlayers 명령이다. 2026-12-25 DN 2.461에서 추가했다.</summary>
    public Func<InputEvent, bool>? ServerMenuCommand { get; set; }
    /// <summary>팁 창·신전 하강·메타맵 구역과 전투 설명·강제 동맹처럼 따로 받는 곳이 없던 일반 명령을 처리한다. 2026-12-25 DN 2.471에서 추가했다.</summary>
    public Func<InputEvent, bool>? RemainingCommand { get; set; }
    /// <summary>원본 게임 메뉴의 SP 가산 명령을 현재 장부에 전달한다.</summary>
    public Func<InputEvent, bool>? GameAddSpCommand { get; set; }
    /// <summary>게임 메뉴의 건물 숨김 명령을 현재 표시 전역에 전달한다.</summary>
    public Func<InputEvent, bool>? GameHideBuildingsCommand { get; set; }
    /// <summary>일반 미션의 F2·Shift+F3·F7 표시 키를 현재 월드에 전달한다.</summary>
    public Func<InputEvent, bool>? GameViewKey { get; set; }
    /// <summary>현재 세션의 지형 테마 재장전 명령을 전달한다.</summary>
    public Func<InputEvent, bool>? GameReloadThemesCommand { get; set; }
    /// <summary>도움말 명령을 현재 전용 창과 같은 입력으로 전달한다.</summary>
    public Func<InputEvent, bool>? QuickHelpCommand { get; set; }
    /// <summary>방향키의 현재 세계·UI 우선순위를 공통 Gump 라우팅 전에 선택한다.</summary>
    public Func<InputEvent, CameraArrowRouting>? GameCameraArrow { get; set; }
    /// <summary>일반 미션의 선택·고향·사제 단축키를 현재 월드에 전달한다.</summary>
    public Func<InputEvent, bool>? GameSelectionKey { get; set; }
    /// <summary>실제 포인터의 카메라 이동 전용 경로를 실행한다. 미연결이면 무시하고 거짓으로 둔다. 1.050에서 DI-4d Pan용으로 추가했다.</summary>
    public Func<InputEvent, bool>? CameraPan { get; set; }
    /// <summary>실제 숫자·기호 입력의 저장 카메라 분배를 실행한다. 미연결이면 무시하고 거짓으로 둔다. 1.050에서 DI-4d 저장 카메라용으로 추가했다.</summary>
    public Func<InputEvent, bool>? SavedCameraKey { get; set; }
    /// <summary>ServerForceBattleStart(0x020000f5) 누름 시 원문 Begin=1을 기록한다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 로그인 대기 중 서버 강제 시작 버튼을 지원하려고 추가했다.</remarks>
    public Action? ForceBattleStart { get; set; }
    /// <summary>StateReconnect(0x020000ab), ForceServerDeath(0x020000a9), DelStateFile(0x020000ac) 누름을 받는다.</summary>
    /// <remarks>2026-12-20 2.353에서 추가했다. 시작 때 "재접속을 시도할까요" 안내의 두 버튼이 이 명령을 보낸다.</remarks>
    public Action<uint>? RecoveryCommand { get; set; }
    /// <summary>LeaveBattle(0x020000c5, reason>=1) 누름 시 원문 전투 이탈 준비를 실행한다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 로그인 진행 창 Abort/Cancel 버튼을 지원하려고 추가했다.</remarks>
    public Func<InputEvent, bool>? LeaveBattle { get; set; }
    /// <summary>숨은 입력줄의 문자 Enter를 실제 Chat 공장으로 연결한다.</summary>
    private Func<InputEvent, bool>? _chatEnter;
    /// <summary>미션의 F3 채팅 전환을 입력줄보다 먼저 처리하는 현재 장치다.</summary>
    public Func<InputEvent, bool>? ChatToggleKey { get; set; }
    /// <summary>새 이름 창을 여는 실제 현재 호스트 장치다.</summary>
    private Action<uint>? _newFort;
    private Func<uint>? _screenFlags;
    private Action<uint>? _changeScreen;
    private Action? _acceptScreen;

    /// <summary>미션·전투 입력의 생산 단축키를 현재 FIFO에 예약한다.</summary>
    /// <remarks>사용법은 공통 GUI와 활성 커서 뒤·선택 키 앞에서 호출한다. 2026-12-22 DN-BRKEY-1-01에서 추가했다.</remarks>
    public Func<InputEvent, bool>? ProductionShortcut { get; set; }
    /// <summary>Pause 가상키(0x130000)를 현재 게임 메뉴 명령 큐에 전달한다.</summary>
    /// <remarks>사용법은 일반 Gump 처리 뒤·커서 정지 관문 앞에서 호출한다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    public Func<InputEvent, bool>? PauseKey { get; set; }
    /// <summary>C 회전 방향 키를 현재 설정과 커서 회전 모드에 반영한다.</summary>
    /// <remarks>사용법은 일반 Gump 처리 뒤·커서 정지 관문 앞에서 호출한다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    public Func<InputEvent, bool>? RotationKey { get; set; }
    /// <summary>Tab 키로 최근 건설 위치 이력을 순환한다.</summary>
    /// <remarks>사용법은 일반 Gump 처리 뒤·커서 정지 관문 앞에서 호출한다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    public Func<InputEvent, bool>? ConstructionHistoryKey { get; set; }
    /// <summary>T 키로 전투 게임 시간 표시를 켜거나 끈다.</summary>
    /// <remarks>사용법은 일반 Gump 처리 뒤·커서 정지 관문 앞에서 호출한다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    public Func<InputEvent, bool>? GameTimeKey { get; set; }
    /// <summary>U 키로 잃은 위치에 카메라를 이동한다.</summary>
    /// <remarks>사용법은 일반 Gump 처리 뒤·커서 정지 관문 앞에서 호출한다. 2026-12-22 DN-BRKEY-1-02에서 추가했다.</remarks>
    public Func<InputEvent, bool>? LostPositionKey { get; set; }
    /// <summary>메인 메뉴 문맥의 ESC를 현재 창·팝업 닫기로 처리한다.</summary>
    /// <remarks>사용법은 GameEscape 앞에서 호출한다. 2026-12-22 DN-ESC-1에서 추가했다.</remarks>
    public Func<InputEvent, bool>? MainMenuEscape { get; set; }

    /// <summary>모든 화면 입력보다 먼저 사건을 가져가는 전용 장치다. 최종 캠페인 엔딩이 쓴다.</summary>
    /// <remarks>2026-12-19 2.284 DN-END-01에서 추가했다. 근거: cpppj UberGump.cpp Event 첫머리의 finalEnding_ 관문이다.</remarks>
    public Func<InputEvent, bool>? ExclusiveInput { get; set; }

    /// <summary>메뉴·안내 명령이 함께 쓰는 실제 문자열 고리다. 자동 검증의 미션 제어 명령 예약이 읽는다.</summary>
    public ScriptStringRing ScriptStrings => _strings;

    /// <summary>현재 메인 메뉴의 HTML 창을 닫는다. 옵션·도움말 팝업이 열려 있으면 cpppj처럼 아무것도 닫지 않는다.</summary>
    /// <remarks>사용법은 메인 메뉴 ESC 처리에서 호출한다. 2026-12-22 DN-ESC-1에서 추가했고,
    /// 같은 날 2.370에서 cpppj 배포판 실제 입력 비교에 맞춰 팝업 닫기를 뺐다.</remarks>
    public void CloseMainMenuWindows()
    {
        // 팝업 메뉴 열도 같은 창 장치의 소유라서 일괄 닫기 전에 걸러야 한다.
        if (_popup?.IsColumnOpen == true) return;
        _windows.RequestCloseAll(blank: true);
        _changed();
    }

    /// <summary>원본 이름표에 없는 대본 명령의 조회 결과다. 이 값의 사건은 아무 일도 하지 않는다.</summary>
    private const uint UnknownScriptCommand = 0xffffffffu;

    /// <summary>Help 등 상위 팝업의 실제 controlled 메뉴를 연결한다.</summary>
    public void BindPopup(HostPopupMenu popup) => _popup = popup ?? throw new ArgumentNullException(nameof(popup));
    /// <summary>실제 편집 맵 선택 전역과 입력 분배기를 연결한다.</summary>
    public void BindEditor(HostEditorSelection editor) => _editor = editor ?? throw new ArgumentNullException(nameof(editor));
    /// <summary>숨은 입력줄의 문자 Enter를 실제 Chat 창의 표시·열기에 연결한다.</summary>
    public void BindChatEnter(Func<InputEvent, bool> openChat) => _chatEnter = openChat ?? throw new ArgumentNullException(nameof(openChat));
    /// <summary>새 Fort 이름 입력 명령을 같은 호스트 모달에 연결한다.</summary>
    public void BindNewFort(Action<uint> show) => _newFort = show ?? throw new ArgumentNullException(nameof(show));
    /// <summary>실제 화면 장치의 현재 모드·변경·확인을 연결한다.</summary>
    public void BindScreenMode(Func<uint> flags, Action<uint> change, Action accept)
    { _screenFlags = flags; _changeScreen = change; _acceptScreen = accept; }

    /// <summary>같은 실제 메뉴·창·큐와 후속 명령 경계를 빌린다.</summary>
    public HostMenuInput(HostMainMenu menu, HostHtmlWindows windows, HostHtmlFactory factory, InputQueue queue,
        ScriptStringRing strings, Action changed, Action<MainMenuAction> unhandled)
    {
        _menu = menu ?? throw new ArgumentNullException(nameof(menu)); _windows = windows ?? throw new ArgumentNullException(nameof(windows)); _factory = factory ?? throw new ArgumentNullException(nameof(factory)); _queue = queue ?? throw new ArgumentNullException(nameof(queue)); _strings = strings ?? throw new ArgumentNullException(nameof(strings)); _changed = changed ?? throw new ArgumentNullException(nameof(changed)); _unhandled = unhandled ?? throw new ArgumentNullException(nameof(unhandled));
        _windows.Submitted = NoteWindowSubmission;
    }

    /// <summary>확인 창 단추가 방금 제출한 Reset All 확정 문자열 토큰이다. 한 번만 소비한다.</summary>
    private uint? _resetSubmission;
    /// <summary>Reset All 확정을 실제로 실행하는 장치다. 미연결이면 아무것도 지우지 않고 명시 실패한다.</summary>
    /// <remarks>2026-12-19 2.289에서 추가했다. 근거: cpppj UberGump.cpp의 patch1101.resetallconfirmed 분기다.</remarks>
    public Action? ResetAllConfirmed { get; set; }

    /// <summary>창 단추가 넣은 Tell 명령이 Reset All 확정이면 그 토큰을 기억한다.</summary>
    private void NoteWindowSubmission(uint code, uint first, uint second)
    {
        if ((code & 0x03ffffff) == 0x02000095 && IsResetAllConfirmTarget(_strings.Resolve(second))) _resetSubmission = second;
    }

    /// <summary>Reset All 확정 Tell 대상인지 판정한다.</summary>
    private static bool IsResetAllConfirmTarget(string target) =>
        string.Equals(target, ProductVersion.CreditsObject + ".ResetAllConfirmed", StringComparison.OrdinalIgnoreCase);

    /// <summary>메인 버튼 명령을 원본처럼 즉시 큐 또는 한 칸의 다음 Tick에 예약한다.</summary>
    public void Post(MainMenuAction action)
    {
        if (action.Command is "AskEditFort" or "RequestQuitApp" or "ScreenModeAbsChange" or "PlayIntro")
            ScriptCommand.QueueScriptCommand(action.Command + "," + action.Argument, _queue, _strings,
                new() { Lookup = DialogScriptCommands.Lookup, Unknown = name => throw new InvalidOperationException("메뉴 명령 조회 실패: " + name) });
        else _pending ??= action;
    }

    /// <summary>한 프레임 앞에 예약된 상위 행동 하나를 소비한다.</summary>
    public void Tick()
    {
        if (_pending is not { } action) return; _pending = null;
        if (action.Command == "Tell") ShowTell(action.Argument);
        else if (action.Command == "Menu" && _popup?.Open(action.Argument) == true) { }
        else if (_popup?.Execute(action) == true) { }
        else _unhandled(action);
    }

    /// <summary>해상도 Tell(<c>SETSIZE</c>)을 처리하는 실제 Game 경계다. 처리하면 참이다.</summary>
    /// <remarks>2026-12-19 2.321에서 DN-RES용으로 추가했다. 그전에는 없는 Tell 섹션으로 무시돼 해상도가 바뀌지 않았다.</remarks>
    public Func<string, bool>? Resolution { get; set; }

    /// <summary>12차 스커미시 Tell 대상을 처리하는 실제 Game 부분이다. 처리했으면 참이다.</summary>
    public Func<string, bool>? Skirmish { get; set; }

    /// <summary>LAN 선택·대기실 본문을 열고 그 창의 serial을 돌려준다.</summary>
    /// <param name="body">$Button=…,Connect,N 단추를 가진 본문이다.</param>
    /// <remarks>2026-12-23 DN 2.397에서 추가했다. 게임이 같은 serial만 닫고 다시 만든다.</remarks>
    public uint ShowLanLobbyWindow(string body)
    {
        // LAN 로비 창을 식별하는 창 이름이다.
        const string name = "Patch1101.LanLobby";
        // cpppj UberLan.inc처럼 폭 440으로 연다. 폭 0(자동)이면 독일어에서 머리글·서버 줄이 몇 글자 폭으로 잘렸다(2026-12-24 DN 2.441 DN-ZIP-01-DE).
        (_, uint serial) = _factory.ShowTell(name, 0, section => section == name ? body : MissionSection?.Invoke(section), 440);
        _changed();
        return serial;
    }

    /// <summary>게임이 만든 본문을 같은 HTML 창 공장으로 연다.</summary>
    /// <param name="body">Tell 본문이다.</param>
    /// <remarks>2026-12-19 2.319에서 스커미시 설정 화면용으로 추가했다.</remarks>
    public void ShowGenerated(string body) => ShowGeneratedBody("Patch1101.SkirmishScreen", body);

    /// <summary>그래픽 API 대체 안내처럼 코드가 만든 한 창의 알림을 연다.</summary>
    /// <param name="body">Tell 본문이다.</param>
    /// <remarks>2026-12-22 DN-GFX-7에서 스커미시와 겹치지 않는 섹션 이름으로 추가했다.</remarks>
    public void ShowNotice(string body) => ShowGeneratedBody("Patch1101.Notice", body);

    /// <summary>모드 관리 화면을 연다.</summary>
    /// <param name="body">Tell 본문이다.</param>
    /// <remarks>2026-12-25 MOD-5a2에서 추가했다.</remarks>
    public void ShowMods(string body) => ShowGeneratedBody("Patch1101.Mods", body);

    /// <summary>커스텀 맵 목록 Tell(<c>LoadEditable</c>)을 전용 창으로 여는 실제 Game 부분이다. 열었으면 참이다.</summary>
    /// <remarks>2027-01-01 2.522(DN-MAPLIST-1)에서 추가했다.</remarks>
    public Func<string, bool>? MapList { get; set; }

    /// <summary>모드 관리 Tell을 처리하는 실제 Game 부분이다. 처리했으면 참이다.</summary>
    public Func<string, bool>? Mods { get; set; }

    /// <summary>이름이 정해진 섹션 본문을 실제 Tell 공장에 넘긴다.</summary>
    /// <param name="name">섹션 이름이다.</param>
    /// <param name="body">Tell 본문이다.</param>
    private void ShowGeneratedBody(string name, string body)
    {
        _ = _factory.ShowTell(name, 0, section => section == name ? body : MissionSection?.Invoke(section));
        _changed();
    }

    /// <summary>Blank는 기존 창을 지연 삭제하고, 나머지는 같은 실제 Tell 공장에 전달한다.</summary>
    public void ShowTell(string target)
    {
        if (_popup?.TrySetDifficulty(target) == true) return; // 현재 문맥에서 설정하거나 차단한 난이도 명령은 HTML로 다시 보내지 않는다.
        if (_popup?.TrySetFrameQuality(target) == true) return; // 출력 프레임 기본/향상 선택이다.
        if (_popup?.TrySetLongPress(target) == true) return; // 길게 누르기 켜짐/꺼짐도 같은 메인 메뉴 제한을 적용한다.
        if (_popup?.TrySetLongPressMs(target) == true) return; // 기준 시간도 같은 메인 메뉴 제한을 적용한다.
        if (HostPopupMenu.IsLegacyFrameRateTarget(target)) return; // 폐기한 숫자 FPS는 상태를 바꾸지 않고 소비한다.
        if (Mods?.Invoke(target) == true) return; // 14차 모드 관리 화면이다(2026-12-25 MOD-5a2).
        if (MapList?.Invoke(target) == true) return; // 메인 메뉴 Edit의 맵 목록 창이다(2027-01-01 2.522).
        if (Skirmish?.Invoke(target) == true) return; // 12차 스커미시 설정 화면·시작이다(2026-12-19 2.319).
        if (Resolution?.Invoke(target) == true) return; // 해상도 변경이다(2026-12-19 2.321).
        if (IsResetAllConfirmTarget(target)) return; // 대본·직접 Tell의 확정은 초기화하지 않는다. 확인 창 단추만 실행한다.
        if (string.Equals(target, "Blank", StringComparison.OrdinalIgnoreCase)) _windows.RequestCloseAll(blank: true);
        // 사용자 제작 대본의 오타 섹션("tel", "tell nodeal" 등)은 원본처럼 창을 열지 않고 지나간다. 게임을 종료하지 않는다. (2026-12-19 2.286)
        else if (!_factory.ShowTell(target, 0, MissionSection).Found) System.Diagnostics.Debug.WriteLine("Tell 섹션 없음: " + target);
        _changed();
    }

    /// <summary>현재 미션 섹션(없으면 전역)을 창 없이 실행해 그 안의 명령만 처리한다.</summary>
    /// <param name="target">섹션 이름이다.</param>
    /// <returns>섹션이 있으면 참이다.</returns>
    /// <remarks>
    /// 근거: cpppj UberGump.cpp의 tellGlobal(mode 1)이다. 미션 [Init]의 $ViewSpot·$GetTechnology 같은 명령이 여기서 실행된다.
    /// 2026-12-20 2.328에서 추가했다.
    /// </remarks>
    public bool RunSilentTell(string target)
    {
        var (found, _) = _factory.ShowTell(target, 1, MissionSection);
        if (found) _changed();
        return found;
    }

    /// <summary>버전 차이 Tell을 실제 HTML 공장에 알린다. 없으면 거짓만 돌려주고 예외로 꾸미지 않는다.</summary>
    public bool TryShowTell(string target, bool globalOnly = false)
    {
        if (_popup?.TrySetDifficulty(target) == true) return true; // 큐/직접 Tell도 동일한 메인 메뉴 제한을 적용한다.
        if (_popup?.TrySetFrameQuality(target) == true) return true;
        if (Skirmish?.Invoke(target) == true) return true;
        if (Resolution?.Invoke(target) == true) return true;
        if (_popup?.TrySetLongPress(target) == true) return true;
        if (_popup?.TrySetLongPressMs(target) == true) return true;
        if (HostPopupMenu.IsLegacyFrameRateTarget(target)) return true; // 폐기한 숫자 FPS는 소비만 한다.
        if (string.Equals(target, "Blank", StringComparison.OrdinalIgnoreCase)) { _windows.RequestCloseAll(blank: true); _changed(); return true; }
        var (found, _) = _factory.ShowTell(target, 0, globalOnly ? null : MissionSection);
        if (found) _changed();
        return found;
    }

    /// <summary>공통 Gump가 먼저 소비한 입력을 제외하고 복원된 일반 명령을 처리한다. true는 앱 종료다.</summary>
    public bool Dispatch(InputEvent input)
    {
        if (ExclusiveInput?.Invoke(input) == true) { _changed(); return false; }
        if (_menu.Tree.LifeState.DialogCount == 0 && ChatToggleKey?.Invoke(input) == true) { _changed(); return false; } // 모달을 보존하면서 F3가 활성 채팅 입력줄에 갇히지 않게 한다.
        // 원문 Guide 제어 사건은 일반 Gump 입력보다 먼저 소비한다(위 1.864 remark).
        if (GuideCommand?.Invoke(input) == true) { _changed(); return false; }
        CameraArrowRouting arrow = GameCameraArrow?.Invoke(input) ?? CameraArrowRouting.Unrelated;
        if (arrow == CameraArrowRouting.WorldHandled) { _changed(); return false; }
        // 언어 변경 알림은 채팅 창을 형제 목록의 맨 앞으로 다시 붙인다. 공통 전달이 형제를 도는 중에 옮기면 순환 검사에 걸려
        // 게임이 종료되므로, 전달하지 않고 채팅 창에 바로 한 번 알린다. 2026-12-27 2.485 DN-EXP-H-05에서 고쳤다.
        if ((input.Code & 0x03ffffff) == GameMenuCommands.LanguageChangedCommand && RemainingCommand?.Invoke(input) == true) { _changed(); return false; }
        if (_menu.Route(input) != 0) { _changed(); return false; }
        // UI가 소비하지 않은 좌/우 누름은 열린 팝업(객체 메뉴·게임 가로 메뉴)을 닫고 같은 사건을 월드에 계속 보낸다.
        // 근거: cpppj UberGump.cpp 1662행. 2026-12-22 2.377에서 배포 ZIP의 팝업이 안 닫히던 결함(DN-POPUP-1)으로 추가했다.
        if ((input.Code & InputCode.Release) == 0 && (input.Code & 0x03ffffff) is InputCode.LeftButton or InputCode.RightButton)
            OutsidePress?.Invoke();
        // 열린 UI가 소비하지 않은 방향키도 같은 사건을 세계에 재진입시키지 않는다.
        if (arrow == CameraArrowRouting.UiOnly) return false;
        // 메타맵은 GUI 뒤에서 자기 분배를 먼저 받는다. 모달이 열려 있으면 세계 입력을 주지 않는다.
        if (_menu.Tree.LifeState.DialogCount == 0 && MetaWorldInput?.Invoke(input) == true) { _changed(); return false; }
        if (_editor?.Dispatch(input) == true) { _changed(); return false; }
        // 원문 Guide/Gump/편집 처리 뒤·Console/공통 정지 앞의 AI/간헐천 세 명령이다.
        if (AiUtilityCommand?.Invoke(input) == true) return false;
        // 편집 SaveGoMain도 같은 위치에서 실제 저장 뒤 next3으로 메뉴 복귀를 예약한다.
        if (EditorSaveGoMain?.Invoke(input) == true) { _changed(); return false; }
        if (EditorTestBattle?.Invoke(input) == true) { _changed(); return false; }
        if (EditorAddIsland?.Invoke(input) == true) { _changed(); return false; }
        if (ViewSpot?.Invoke(input) == true) { _changed(); return false; }
        // 원문 일반 입력처럼 누름에서만 현재 모달 창을 옮긴다. (2026-12-25 DN 2.466)
        if ((input.Code & 0x03ffffff) == Gump.MoveDialog.Command)
        {
            if ((input.Code & InputCode.Release) == 0) { Gump.MoveDialog.Run(_menu.Tree, _strings.Resolve(unchecked((uint)input.Y))); _changed(); }
            return false;
        }
        if (GoMultiplayer?.Invoke(input) == true) { _changed(); return false; }
        if ((input.Code & 0x03ffffff) == RawIntroMenu.PlayIntroCommand)
        {
            _ = RawIntroMenu.DispatchPlayIntroInput(input, _introState ?? throw new InvalidOperationException("PlayIntro의 실제 Native 상태 미연결"));
            _changed(); return false;
        }
        // 숨은 입력줄의 문자 Enter는 실제 Chat 창의 표시·열기가 먼저 소비한다. 표시 중이면 아래로 넘긴다.
        // 멀티플레이 옵션처럼 답해야 하는 창이 떠 있으면 원문(004d8c60)처럼 채팅을 열지 않는다. 2026-12-25 2.471
        if (_menu.Tree.LifeState.CurrentDialog == 0 && _chatEnter?.Invoke(input) == true) { _changed(); return false; }
        uint code = input.Code & 0x03ffffff; bool released = (input.Code & InputCode.Release) != 0;
        // 원본 F1은 같은 일반 입력 큐에 정적 도움말 주제를 예약한다.
        if (code == 0x700000 && !released && QuickHelpCommand is not null) { _queue.PushCommand(0x02000017, 0, 0x61000003); return false; }
        // 원본 F9 예약은 일반 Gump 뒤이면서 공통 월드 정지 관문보다 앞이다.
        if (GamePlayerListKey?.Invoke(input) == true) return false;
        // F8의 편집 강조는 원본에서 정지 검사보다 앞서 실행된다.
        if (_menu.Tree.LifeState.DialogCount == 0 && !released && code == 0x770000 && EditorViewKey?.Invoke(input) == true) { _changed(); return false; }
        if (_menu.Tree.LifeState.DialogCount == 0 && GameViewKey?.Invoke(input) == true) { _changed(); return false; }
        // Pause·회전·건설 이력·게임 시간·잃은 위치 키는 일반 Gump 뒤 월드 커서 관문 앞에서 처리한다.
        // 근거: cpppj UberGump.cpp 1890~1932행. 2026-12-22 DN-BRKEY-1-02에서 추가했다.
        if (PauseKey?.Invoke(input) == true) { _changed(); return false; }
        if (RotationKey?.Invoke(input) == true) { _changed(); return false; }
        if (ConstructionHistoryKey?.Invoke(input) == true) { _changed(); return false; }
        if (GameTimeKey?.Invoke(input) == true) { _changed(); return false; }
        if (LostPositionKey?.Invoke(input) == true) { _changed(); return false; }
        // 원본 공통 관문은 정지 중 월드 커서를 건드리지 않으며 마우스 사건은 소비한다.
        bool cursorPaused = CursorInputPaused?.Invoke() == true;
        if (cursorPaused && (code == InputCode.LeftButton || code == InputCode.RightButton)) { _changed(); return false; }
        // 창 안쪽을 눌렀는데 창이 소비하지 않은 마우스 사건은 여기서 끝낸다. 숫자·회전·생산 키도 창이 열려 있으면 세계로 보내지 않는다. (2.486)
        bool worldBlocked = code < 0x02000000 && WorldInputBlocked?.Invoke(input) == true;
        if (worldBlocked && (code == InputCode.LeftButton || code == InputCode.RightButton)) return false;
        // DI-3: Esc(누름)는 정지하지 않은 잡은 커서가 있을 때만 놓는다.
        if (!cursorPaused && !released && code == 0x1B0000 && (CursorCancel?.Invoke() == true)) { _changed(); return false; }
        // 활성 조각 회전은 저장 카메라와 남은 월드 입력보다 먼저 처리한다.
        if (!cursorPaused && !worldBlocked && CursorRotate?.Invoke(input) == true) { _changed(); return false; }
        if (!cursorPaused && !worldBlocked && CursorDrop?.Invoke(input) == true) { _changed(); return false; }
        // DI-4d: 숫자·기호 입력은 저장 카메라 분배가 먼저 소비한다. 미연결·미소비면 종전 흐름을 유지한다.
        if (!worldBlocked && SavedCameraKey?.Invoke(input) == true) { _changed(); return false; }
        // 생산 단축키는 방향키·커서 입력 다음, 선택 키 앞에서 현재 입력 큐에 예약한다.
        // 근거: cpppj UserInput.cpp의 QueueProductionShortcut 위치. 2026-12-22 DN-BRKEY-1-01에서 추가했다.
        if (!worldBlocked && ProductionShortcut?.Invoke(input) == true) { _changed(); return false; }
        // 공통 Gump와 저장 카메라 뒤에 실제 미션의 선택 키를 처리한다.
        if (GameSelectionKey?.Invoke(input) == true) { _changed(); return false; }
        // 월드 취득은 공통 GUI·활성 커서와 정지 관문 뒤의 좌클릭 누름만 받는다.
        if (!cursorPaused && !released && code == InputCode.LeftButton && WorldObjectPickup?.Invoke(input) == true) { _changed(); return false; }
        // 월드 우클릭은 같은 관문 뒤의 오른쪽 누름만 받는다. 객체 메뉴는 공통 열기 장치가 처리한다. (2.161 R6-G5c2a)
        if (!cursorPaused && !released && code == InputCode.RightButton && WorldObjectMenu?.Invoke(input) == true) { _changed(); return false; }
        // 메뉴 사제 건설은 일반 명령 꼬리에서 원문 순서대로 처리한다.
        if (!released && PriestBuildCommand?.Invoke(input) == true) { _changed(); return false; }
        if (!released && ObjectCommand?.Invoke(input) == true) { _changed(); return false; }
        if (ScenarioWorldCommand?.Invoke(input) == true) { _changed(); return false; }
        if (MetaSailCommand?.Invoke(input) == true) { _changed(); return false; }
        if (code == HostPopupMenu.QueuedSelectCommand && _popup != null) { if (!released) Post(_popup.Select(unchecked((uint)input.Y))); return false; }
        if (code == 0x02000079) { if (!released) { (_newFort ?? throw new InvalidOperationException("새 Fort 이름 창 미연결"))(unchecked((uint)input.Y)); _changed(); } return false; }
        if (code == 0x02000030) { if (!released) { (_changeScreen ?? throw new InvalidOperationException("화면 모드 장치 미연결"))(unchecked((uint)input.Y)); _changed(); } return false; }
        if (code == 0x02000002) { if (!released) { uint previous = (_screenFlags ?? throw new InvalidOperationException("현재 화면 모드 미연결"))(); (_changeScreen ?? throw new InvalidOperationException("화면 모드 장치 미연결"))(previous ^ unchecked((uint)input.Y)); ShowTell($"DirectDrawVerify({previous})"); } return false; }
        if (code == 0x020000e4) { if (!released) { (_acceptScreen ?? throw new InvalidOperationException("화면 모드 확인 미연결"))(); ShowTell("AdjustDirectDraw"); } return false; }
        if (code == 0x020000be) { _windows.RequestCloseAll(); _changed(); return false; }
        if (code == 0x02000089) return false;
        // 사용자 이동점 통지(WorldDestSelected)는 원문에도 받는 쪽이 없어 조용히 소비한다. 2026-12-19 2.305에서 추가했다.
        if (code == 0x02000044) return false;
        // 아래쪽 표시(채팅) 전환은 위의 공통 GUI 경로에서 HUD 루트가 이미 한 번 처리했으므로 여기서는 소비만 한다. 다시 토글하면 상쇄되고,
        // 넘기면 상위 명령 미연결로 종료된다. View 메뉴의 "Hide/Show chat" 행이 이 명령을 보낸다. 2026-12-15 2.181 R6-G5a1에서 추가했다.
        if (code == 0x02000088) return false;
        // 목록 명령의 뗌은 효과 없이 소비하고 누름은 실제 현재 Session에 전달한다.
        if (code == 0x020000f0)
        {
            if (!released) { (GamePlayerList ?? throw new InvalidOperationException("플레이어 목록의 실제 메뉴 미연결"))(); _changed(); }
            return false;
        }
        // 원본 정지 명령은 실제 모드 관문과 뗌을 전용 본체에서 처리한다.
        if (GamePauseCommand?.Invoke(input) == true) { _changed(); return false; }
        if (GameViewCommand?.Invoke(input) == true) { _changed(); return false; }
        if (GameDrawCommand?.Invoke(input) == true) { _changed(); return false; }
        if (PlayerIgnoreCommand?.Invoke(input) == true) { _changed(); return false; }
        if (PlayerWhisperCommand?.Invoke(input) == true) { _changed(); return false; }
        if (PlayerSendMoneyCommand?.Invoke(input) == true) { _changed(); return false; }
        if (GameKnowledgeCommand?.Invoke(input) == true) { _changed(); return false; }
        if (GameAddSpCommand?.Invoke(input) == true) { _changed(); return false; }
        if (GameHideBuildingsCommand?.Invoke(input) == true) { _changed(); return false; }
        if (GameReloadThemesCommand?.Invoke(input) == true) { _changed(); return false; }
        if (QuickHelpCommand?.Invoke(input) == true) { _changed(); return false; }
        if (ServerMenuCommand?.Invoke(input) == true) { _changed(); return false; }
        if (RemainingCommand?.Invoke(input) == true) { _changed(); return false; }
        // e8 영역 하강은 누름에만 현재 부호 있는 번호의 확인 Tell을 시도하고 뗌은 소비만 한다.
        // 근거: cpppj/src/client/UberGump.cpp 1742행의 DispatchNativeMetaZoneRequest. 없는 섹션은 TryShowTell이 조용히 넘겨 원문의 누락 로그와 같이 둔다. 1.815 본체를 같은 일반 입력 꼬리에 연결한다(H-1f3a3c).
        if (NativeMetaObjectInput.DispatchZoneRequest(input, section => { _ = TryShowTell(section); })) return false;
        if (code is 0x020000ab or 0x020000a9 or 0x020000ac) { if (!released) (RecoveryCommand ?? throw new InvalidOperationException("재접속 명령 장치 미연결"))((uint)code); _changed(); return false; }
        if (code == 0x020000f5) { if (!released) (ForceBattleStart ?? throw new InvalidOperationException("강제 전투 시작 장치 미연결"))(); _changed(); return false; }
        if (code == RawBattleLeave.LeaveBattleCommand)
        {
            if (RawBattleLeave.DispatchRetreatConfirmation(input, ShowTell)) { _changed(); return false; }
            if ((LeaveBattle ?? throw new InvalidOperationException("전투 이탈 명령 장치 미연결"))(input)) _changed();
            return false;
        }
        // 원문 일반 명령은 뗌 비트도 구분하지 않으며 NULL과 빈 문자열을 보존한다.
        if (code == Scripting.ScriptCommand.ScriptWarning)
        {
            (ScriptWarning ?? throw new InvalidOperationException("스크립트 경고의 실제 메시지 게시판 미연결"))
                (input.Y == 0 ? null : _strings.Resolve(unchecked((uint)input.Y)));
            _changed(); return false;
        }
        // Help 장치가 아직 없으면 주제 창을 거부한다. 기술 도움말은 설정이 있을 때만 실행한다(2.314).
        // 근거: cpppj/src/client/UberGump.cpp 1223~1224행과 TechnicalHelp.cpp 32행(0.383에서 행을 실제 구성으로 바꿈).
        if (code == 0x02000017) { if (!released) throw new InvalidOperationException("도움말 주제 창 미연결(R3 잔여)"); return false; }
        if (code == 0x02000049) { if (!released) _popup?.LaunchTechnicalHelp(); return false; }
        // Options 음량 하위 행의 실제 명령이다. 기존 Volume 행동(설정 쓰기·음향 반영·팝업 닫기)과 같다.
        // 근거: cpppj/src/client/RawGameMenus.cpp 149행(0x542a8c·0x542a90)과 GameMenuCommands.cpp의 (0x00542a8c→0x020000e6·0x00542a90→0x020000e7) 대응이다.
        // 큐 마스크(0x0100ffff) 뒤 옛 코드는 0x02002a8c·0x02002a90이며, 1.859부터 자식 행은 실제 명령 0x020000e6·0x020000e7을 직접 적는다. 둘 다 같은 실행으로 잇는다.
        if (code == 0x02002a8c || code == 0x02002a90 || code == 0x020000e6 || code == 0x020000e7)
        {
            if (!released) (_popup ?? throw new InvalidOperationException("팝업 메뉴 미연결"))
                .Execute(new("Volume", $"{(code == 0x02002a8c || code == 0x020000e6 ? "soundVolume" : "musicVolume")}={input.Y}"));
            return false;
        }
        // Options 언어 하위 행의 실제 명령이다. 원문 전역 0x542988의 실제 명령 0x020000a5와 같은 번호를 전달한다.
        // 근거: cpppj LanguageRequest.cpp의 DispatchSetLanguage와 같다.
        if (code == 0x020000a5)
        {
            if (!released)
            {
                if ((_popup ?? throw new InvalidOperationException("팝업 메뉴 미연결")).TrySetLanguage(unchecked((uint)input.Y)) == false)
                    throw new InvalidOperationException("언어 번호 범위 오류");
            }
            return false;
        }
        if (code == 0x02000095)
        {
            if (!released)
            {
                uint token = unchecked((uint)input.Y);
                string target = StaticTellText?.Invoke(token) ?? _strings.Resolve(token);
                if (IsResetAllConfirmTarget(target))
                {
                    // 같은 확인 창 단추가 제출한 토큰만 한 번 소비한다. 창은 이미 닫힌 뒤다.
                    bool submitted = _resetSubmission == token;
                    _resetSubmission = null;
                    if (submitted) (ResetAllConfirmed ?? throw new InvalidOperationException("설정 초기화 장치 미연결"))();
                }
                else ShowTell(target);
            }
            return false;
        }
        if (code == 0x0200006d)
        {
            if (!released && input.Y != 0) { _factory.ApplyConfig(_strings.Resolve(unchecked((uint)input.Y))); ConfigApplied?.Invoke(); }
            if (!released) _changed(); return false;
        }
        if (GameQuitRequest?.Invoke(input) == true) { _changed(); return false; }
        if (code == 0x02000094) { if (!released) _queue.PushCommand(0x02000001, 0, 99); return false; }
        if (code == 0x02000001) { if (!released && input.Y != 99) throw new InvalidOperationException("종료 명령 인자 오류"); return !released; }
        if (MainMenuEscape?.Invoke(input) == true) { _changed(); return false; }
        if (GameEscape?.Invoke(input) == true) { _changed(); return false; }
        // 미션 세션의 튜토리얼·배치·내용물·기술·포획·상승 사건 명령은 Guide/Tutorial 프레임이 먼저 소비한다.
        // 직접 미션 진입이나 현재 단계와 다른 사건은 cpp 입력 꼬리처럼 상위 메뉴 미연결로 죽지 않고 소비만 한다. (2026-12-18 2.271)
        if ((input.Code & InputCode.Command) != 0 && IsMissionEventCommand(code)) return false;
        // 대본의 오타 명령(예: 사용자 제작 미션의 "Show Technology")은 이름표에 없어 0xffffffff가 예약된다. 원본처럼 소비자 없이 버린다. (2026-12-19 2.286)
        if (input.Code == UnknownScriptCommand) return false;
        if ((input.Code & InputCode.Command) != 0) _unhandled(new MainMenuAction("Command", code.ToString("x8")));
        return false;
    }

    /// <summary>미션 세션이 입력 큐에 넣는 원문 사건 명령 번호인지 판정한다.</summary>
    /// <param name="code">modifier를 제거한 낮은 26비트 명령 번호다.</param>
    /// <returns>사거리·배치·내용물·기술·포획·상승·운반물 투하 사건이면 참이다.</returns>
    private static bool IsMissionEventCommand(uint code) =>
        code is 0x030000b0u or 0x030000b1u or 0x030000b2u or 0x020000b4u or 0x020000b5u or 0x020000d7u or 0x020000dfu;

    /// <summary>현재 포인터가 화면 안이면 공통 overlay와 등록 노드의 이동 통지를 입력 큐보다 먼저 실행한다.</summary>
    public uint? NotifyPointer(InputEvent pointer)
    {
        CameraPanConsumed = false;
        if ((pointer.Code & InputCode.Outside) != 0)
        {
            // 화면 밖에서는 overlay·방송을 건너뛰되 월드 폴링과 Pan은 원래 순서로 실행한다.
            CursorAfterOverlay?.Invoke(pointer);
            CameraPanConsumed = CameraPan?.Invoke(pointer) == true; return null;
        }
        CursorPosition?.Invoke(pointer.X, pointer.Y);
        // 원문은 overlay·이동 통지와 커서 갱신 뒤 카메라 Pan을 처리한다.
        var life = _menu.Tree.LifeState;
        // 현재 dialog는 다른 관문보다 우선하며 미호출과 실제 반환0을 구분한다.
        bool overlayAllowed = life.CurrentDialog != 0 || ((PointerHostOverlayAllowed?.Invoke() ?? true)
            && (PointerSelectionMode?.Invoke() ?? 0) == 0 && life.Focus == 0 && !(PointerCursorActive?.Invoke() ?? false));
        uint? overlay = overlayAllowed ? _menu.Tree.Input.Overlay(pointer.Code, new(pointer.X, pointer.Y)) : null;
        _menu.Tree.Frame.Broadcast(pointer.Code, unchecked((uint)pointer.X), unchecked((uint)pointer.Y));
        if (overlay is uint value) OverlayHandled?.Invoke(value);
        CursorAfterOverlay?.Invoke(pointer);
        CameraPanConsumed = CameraPan?.Invoke(pointer) == true;
        if (CameraPanConsumed) return null;
        return overlay;
    }

    /// <summary>공통 지연 삭제를 먼저 처리한 뒤 실제 idle 표를 순회한다.</summary>
    public void FinishFrame()
    {
        _menu.Tree.Lifetime.Cleanup(); _menu.Tree.Frame.Idle();
    }
}
