using System.Diagnostics;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Netstorm.Client.Automation;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Core.Rules;
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// MonoGame 출력 호스트. 논리 화면(<see cref="Screen"/>)을 정수 최근접 확대·검정 여백으로 내보내고,
/// 창·전체화면 전환, 마우스 역변환·커서 제한, 키·글자·버튼 → <see cref="InputQueue"/>, 프레임 루프를 맡는다.
/// 실제 타이틀 화면을 표시할 수 있으며 메뉴·세션 조립은 아직 남아 있다.
/// 근거: cpppj/src/app/main.cpp 의 --run 고리, Screen.cpp 의 창 복사, InputEvent.cpp 의 창 프로시저 넣기. (R1-2a, 2026-10-28)
/// </summary>
public sealed partial class ClientHostGame : Game
{
    /// <summary>전체화면 전환 키. 입력 큐에는 넣지 않고 호스트가 가로챈다.</summary>
    private const Keys FullscreenKey = Keys.F11;

    /// <summary>원문의 화면 모드 키(0x7b). 전체화면에서만 소프트웨어 커서 비트를 바꾸고 창 모드에서는 아무것도 하지 않는다.</summary>
    /// <remarks>근거: cpppj ScreenMouseKey.cpp(004d6e34)다. 2026-12-23 DN 2.389(DN-ZIP-02)에서 F12가 게임을 종료하던 결함으로 추가했다.</remarks>
    private const Keys ScreenModeKey = Keys.F12;

    /// <summary>그래픽 장치 관리자.</summary>
    private readonly GraphicsDeviceManager _graphics;

    /// <summary>창 없이도 도는 프레임 골격.</summary>
    private readonly HostFrameDriver _driver;

    /// <summary>실행 인자.</summary>
    private readonly HostOptions _options;

    /// <summary>실제 데이터에서 준비한 시작 화면. 자료가 없으면 null이다.</summary>
    private readonly HostStartupScene? _startup;

    /// <summary>실제 버튼 트리를 소유하는 초기 메인 메뉴.</summary>
    private HostMainMenu? _mainMenu;

    /// <summary>메뉴와 같은 노드·입력 큐를 사용하는 HTML 창 소유자.</summary>
    private HostHtmlWindows? _htmlWindows;

    /// <summary>HTML 다중 줄 본문과 슬라이더 소유자.</summary>
    private HostHtmlText? _htmlText;
    /// <summary>실제 공통 트리에 조립한 문자 입력창 소유자.</summary>
    private HostTextEntry? _textEntry;

    /// <summary>HTML 창의 실제 controlled 메뉴 열.</summary>
    private HostHtmlMenus? _htmlMenus;

    /// <summary>현재 설정과 공통 트리를 사용하는 전체 HTML 창 생성기.</summary>
    private HostHtmlFactory? _htmlFactory;

    /// <summary>공통 트리의 표시 수집·정렬·출력 장치.</summary>
    private HostGumpDrawing? _gumpDrawing;

    /// <summary>현재 메인 메뉴의 공통 입력과 상위 명령 소비자.</summary>
    private HostMenuInput? _menuInput;
    /// <summary>실제 편집 맵 목록과 다음 State 선택 소유자.</summary>
    private HostEditorSelection? _editor;
    /// <summary>실제 공통 UI의 Fort 이름 입력 창이다.</summary>
    private HostSaveFortDialog? _saveFortDialog;

    /// <summary>--mission 진입으로 조립한 현재 미션 세션이다. 없으면 메뉴만 돈다.</summary>
    private HostSession? _missionSession;
    /// <summary>공통 패킷 분배기의 실제 소유자다. R11 송수신 펌프가 소비한다.</summary>
    private RawPacketDispatch? _packetDispatch;
    /// <summary>완성한 실제 세션/같은 물리/음향·표시·UI 전체를 보유하는 현재 Runtime이다.</summary>
    private HostMissionRuntime? _missionRuntime;
    /// <summary>현재 미션의 관측 연결이다. 실제 미션 반납에서 같은 연결을 끊을 수 있도록 호스트가 보관한다.</summary>
    private HostSessionDump? _sessionDump;
    /// <summary>미션/메뉴보다 오래 같은 표면과 프로세스 장치를 소유한다.</summary>
    private readonly ClientSurfaceGlobals _surfaceGlobals;

    /// <summary>HTML과 상위 메뉴가 공유할 원본 80칸 스크립트 문자열 고리.</summary>
    private readonly ScriptStringRing _scriptStrings = new();

    /// <summary>메뉴 버튼이 쓰는 현재 시각 공급원이다. 고정 모드에서는 프레임마다 전진하는 가상 시계다.</summary>
    private readonly HostTimeSource _clock;

    /// <summary>상태 덤프가 읽는 현재 Kernel이다. F3 세션이 생기면 같은 인스턴스를 세션에 넘긴다.</summary>
    private readonly Kernel _kernel = new();

    /// <summary>상태 덤프가 읽는 게임 난수다. 시작 화면이 있으면 구름 생성이 소비한 같은 인스턴스를 쓴다(0.381). F3 세션이 생기면 같은 인스턴스를 세션에 넘긴다.</summary>
    private readonly GameRandom _gameRandom;

    /// <summary>장기 SP/지형의 같은 holdrand DWORD를 빌린 CRT다. Subscriber·덤프·모든 Session이 같은 인스턴스를 쓴다.</summary>
    private readonly CrtRandom _crtRandom;

    /// <summary>공유 SP 저장소의 재시드 모드 상자다. 클라이언트 시작 때 1회만 쓴다.</summary>
    /// <remarks>2026-11-12 0.464에서 cpppj ClientMain 349행의 실제 공통 SP 초기화와 같은 위치(호스트 시작 1회)로 옮기려고 추가했다. 원본 004391ed. 미션 시작 때는 다시 초기화하지 않는다(0.463 근본 원인 수정).</remarks>
    private readonly UIntBox _spModeBox = new() { Value = 0 };

    /// <summary>공유 SP 저장소의 CRT 상태 상자다. 시작 reseed가 쓴 값을 미션 세션과 공유한다.</summary>
    /// <remarks>2026-11-12 0.464에서 추가했다. 세션별 상자를 두면 미션마다 CRT 사슬이 끊기므로 호스트가 소유한다.</remarks>
    private readonly UIntBox _spCrtBox = new() { Value = 1u };

    /// <summary>클라이언트 시작 때 1회 초기화하는 공유 SP 저장소다. 미션 세션이 빌려 쓴다.</summary>
    /// <remarks>2026-11-12 0.464에서 추가했다. 미션별 reseed+재초기화는 원본에 없어 0.463에서 근본 원인으로 확정했다.</remarks>
    private readonly ClientSpGlobals _spGlobals;

    /// <summary>미션 교체에서도 같은 현재 TYPE·권한·표본·진단 주소를 유지한다.</summary>
    private readonly ClientGameplayGlobals _gameplay;

    /// <summary>미션 교체에서 배열을 다시 만들지 않는 실제 정적 SID 목록이다.</summary>
    private readonly RawStateSidLists _sidLists;

    /// <summary>같은 Client 수명으로 유지하는 실제 CS 슬롯·할당 owner다. 0x7b·0x7c ···후크 결합 수신기가 같은 인스턴스를 공유한다.</summary>
    /// <remarks>2026-11-24 0.966에서 R4-6 전송·수신 묶음용으로 추가했다. 근거: cpppj ClientCampaignTransport.cpp의 client.ChallengeGlobals() 장기 소유.</remarks>
    private readonly ClientChallengeGlobals _challenge = new();

    /// <summary>같은 Client 수명의 실제 임시 고리와 VFS 경로 고리 공유자다. 메뉴와 세션보다 먼저 만들고 그 소비자 뒤에 반납한다.</summary>
    /// <remarks>2026-11-25 0.985에서 R4-6 시작·수명 묶음용으로 추가했다. 근거: cpppj ClientMain.cpp 253행의 files_.FileNameOwner 공유.</remarks>
    private readonly ClientStaticStrings _staticStrings;

    /// <summary>미션 프로세스보다 오래 사는 실제 소리 표·장치·재생기다.</summary>
    private HostMissionAudio? _missionAudio;

    /// <summary>같은 Client 수명의 주변음 기한·종류·강제값이다. 메뉴·미션 경로가 같은 난수를 프레임마다 소비한다.</summary>
    /// <remarks>2026-11-19 0.633에서 R4-4 정기 처리용으로 추가했다. 근거: cpppj ClientMain 602행의 매 프레임 UpdateAmbientSound와 ClientLocalStateGlobals 146~147행의 최초 BSS 0이다.</remarks>
    private readonly AmbientSoundState _ambientSound = new();

    /// <summary>모든 미션의 실제 State/Zone/Clock과 기존 저장모드/주변음 기한을 공유한다.</summary>
    private readonly ClientLocalStateGlobals _localState;

    /// <summary>같은 Client의 실제 Registry/동기화와 약한 Source 장부다.</summary>
    private readonly ClientConnectionGlobals _connections;

    /// <summary>같은 미션 연소의 실제SHP/팔레트/소리 대여가 프로세스보다 오래 살아 있게 한다.</summary>
    private HostMissionBurning? _missionBurning;

    /// <summary>배포 자산의 원본 커서와 SDL 핸들.</summary>
    private HostOriginalCursor? _cursor;

    /// <summary>버튼 트리가 요청한 다음 메뉴 재그리기.</summary>
    private bool _menuDirty;

    /// <summary>그리기 묶음.</summary>
    private SpriteBatch? _batch;

    /// <summary>논리 화면 텍스처 출력.</summary>
    private MonoGameScreenOutput? _output;

    /// <summary>창 모드로 돌아올 때 복구할 클라이언트 크기.</summary>
    private Point _windowedSize;

    /// <summary>전체 화면으로 가기 전의 창 안쪽 좌표. 처음부터 전체 화면이면 null이다. 2027-01-03 DN-WINPOS-1(2.532)에서 추가했다.</summary>
    private Point? _windowedPosition;

    /// <summary>전체 화면을 거쳐 다음 창 전환 때 자리를 되돌려야 하는지. 창 크기만 바꿀 때는 거짓이라 창이 움직이지 않는다.</summary>
    private bool _restoreWindowPosition;

    /// <summary>마지막 물리 폴링 뒤 관측한 가상 키 눌림.</summary>
    private readonly HashSet<int> _pressedSince = [];

    /// <summary>창이 받은 버튼 사건이다. 설치하지 못한 환경에서는 null이며 프레임마다 버튼 상태를 읽는다.</summary>
    private SdlMouseButtons? _mouseEvents;

    /// <summary>이전 프레임의 마우스 상태(버튼 가림용).</summary>
    private MouseState _previousMouse;

    /// <summary>
    /// 화면·큐·실행기 골격과 인자로 만든다.
    /// </summary>
    /// <param name="construction">base Game 생성 전에 같은 팔레트 소유자 인계를 확인한 원래 인자다.</param>
    private ClientHostGame(PaletteConstruction construction)
    {
        HostFrameDriver driver = construction.Driver;
        HostOptions options = construction.Options;
        HostStartupScene? startup = construction.Startup;
        HostTimeSource? clock = construction.Clock;
        _paletteGlobals = construction.Palette;
        _driver = driver;
        _nativeOptionGlobals.Window.LogicalWidth = driver.Screen.Width; _nativeOptionGlobals.Window.LogicalHeight = driver.Screen.Height;
        _displaySize = options.DisplayWidth > 0 ? new Point(options.DisplayWidth, options.DisplayHeight) : new Point(driver.Screen.Width, driver.Screen.Height);
        _nativeOptionGlobals.Window.PresentWidth = _displaySize.X; _nativeOptionGlobals.Window.PresentHeight = _displaySize.Y;
        _options = options;
        _startup = startup;
        _longPressPump = new HostLongPressPump(startup?.Configuration);
        _nativeCdGlobals = startup?.CdGlobals ?? new ClientCdGlobals();
        _nativeLanguageGlobals = startup?.LanguageGlobals ?? new ClientLanguageGlobals();
        _staticStrings = new ClientStaticStrings(startup?.Files.FileNameOwner);
        _startupColors = startup is null ? null : new HostStartupColorMaps(startup, InitializeNativePrefix, PrepareStartupColorAssets, null, _paletteGlobals);
        _gameplay = new(_subscriberGlobals);
        // 원본 00439928처럼 숫자 저장 화면 10칸을 시작할 때 비운다.
        RawSavedCameraKey.InitializeSavedCameraPositions(_gameplay.Camera.SavedPositions);
        if (startup is not null) _gameplay.DifficultyGeyserCapacity = NativeDifficultyGeyserCapacity;
        if (startup is not null)
        {
            int compress = _gameplay.GameAux.SquidTransmission.Compress, trace = _nativeOptionGlobals.Trace.Log.Level;
            startup.Configuration.ReadInt("cs", ref compress); _gameplay.GameAux.SquidTransmission.Compress = compress;
            startup.Configuration.ReadInt("tracelevel", ref trace); _nativeOptionGlobals.Trace.Log.Level = trace;
        }
        _chatGlobals = new(OriginalEdition.Patch1078, () => _subscriberGlobals.MySubscriber.Value);
        if (_startup is { } diagnosticStartup) _gameplay.AiDebug.ReadOptions(diagnosticStartup.Configuration);
        _gameRandom = startup?.Random ?? new GameRandom();
        _nativeRandom = new(_gameRandom, _spCrtBox, _spModeBox, _stateResources.FortCoreSeed);
        _crtRandom = _nativeRandom.Crt;
        _clock = clock ?? new HostTimeSource();
        _localState = new ClientLocalStateGlobals(_gameplay, _ambientSound);
        // 원본 옵션 해석에서 helpWord를 표시 바이트로 한 번 부호화해 같은 Client 캐시에 둔다.
        if (_startup is { } helpStartup) _localState.HelpWord.ReadOptions(helpStartup.Configuration);
        _connections = new ClientConnectionGlobals(_localState);
        _monitorOptions = startup is null ? null : new ClientMonitorOptions(_localState.MonitorTime, _connections.Activity, startup.Configuration);
        if (startup is not null)
        {
            _nativeLanguageOptions = new(_nativeLanguageGlobals, startup.Configuration);
            _nativeValueOptions = new(startup.Configuration, _gameplay, _localState, _connections, _nsInfoGlobals, _stateResources.ReadOnlyForts);
            InterpretNativeValueOptions(); BindNativeMainMenuValues();
        }
        _clientClock = new ClientClockGlobals(_localState);
        // cpppj ClientMain 349행의 실제 공통 SP 초기화와 같은 위치다: 클라이언트 시작 때 1회만 reseed+초기화하고 미션 시작 때는 다시 하지 않는다(0.464, 원본 004391ed).
        // 세션 시작 흐름의 미션별 reseed는 원본에 없어 0.463에서 근본 원인으로 확정했다.
        _spGlobals = new ClientSpGlobals(_gameRandom, _spCrtBox, _spModeBox, () => _clock.UnixSeconds);
        _spGlobals.Store.Initialize();
        // 같은 SP/Template owner를 먼저 마련한 뒤 첫 Process 전에 장기 장치를 설치한다.
        _surfaceGlobals = new ClientSurfaceGlobals(_gameplay, _clientClock, _kernel, () => _clock.Milliseconds, installDevices: owner =>
        {
            owner.Storage.BindSerializationGlobals(_stateResources.Templates.SerializationGlobals);
            // 표시 진단의 TYPE/프레임 상세를 assertion보다 먼저 같은 오류 파일에 남긴다.
            owner.BindDisplayDiagnostics(NativeDisplayAssertion);
            owner.Storage.BindGraphTrace(WriteNativeDiagnosticLog);
            // 첫 공통 삭제기 전에 PATCH 원본의 현재 가상표와 진단 경로를 선택한다.
            owner.Storage.EnablePatchDestroyDiagnostics();
            owner.BindNativeTransmission(_connections, ClearNativeUserSelection);
            owner.BindNativeContentCommand(_driver.Input);
            // RU-1 Root 첫 장치 나머지: PostPop·Resource·Reward/현재 데모·Deletion·PlayerRecords를 실제 owner로 조립한다.
            // 근거: cpppj ClientMain.cpp 447~455·468~488·525행. Transmission·Process 선택은 0.838에서 완료했다.
            owner.BindNativeRootFirstDevices(
                _spGlobals,
                _gameRandom,
                () => (CurrentMissionGuide?.Gate.Demo ?? 0) != 0,
                RefreshNativeStormPower,
                (x, y, type) =>
                {
                    var selection = new Netstorm.Client.Input.RawUserSelection(
                        owner.Storage.Pool,
                        owner.Storage.Types,
                        _gameplay.Selection.SelectionState(),
                        new Netstorm.Client.Input.UserSelectionHooks());
                    selection.Remember(x, y, type);
                },
                sid =>
                {
                    HostMissionAudio audio = _missionAudio ?? throw new InvalidOperationException("공통 삭제 소리의 실제 장기 음향 장치 미연결");
                    _ = audio.PlayAmbient("unitLost.wav", 0, 0, 0, 1, 0); // 우선순위 1이라 재생 자리가 차도 난다. 2026-12-27 DN 2.486
                    _ = sid;
                });
            // 공통 삭제 다음에 실제 장기 finder/피해 효과를 연결하며 큰 효과는 선택 시 현재 Runtime을 유지한다.
            owner.BindNativeDamageableDevices(sound =>
                (_missionAudio ?? throw new InvalidOperationException("피해 삭제 소리의 실제 장기 음향 장치 미연결")).PlayDamageableSound(sound));
            // 제단·다이스 고유 삭제는 같은 현재 의식 세션과 실제 Damageable 부모를 빌린다.
            owner.BindNativeDaisDeletionDevices();
            // 비행 유닛이 죽을 때의 홈 비행장 통지도 같은 현재 세션을 빌린다.
            owner.BindNativeAviaryHomeDevices();
            // 순수 Dude 본문은 장기에 두고 큰 이동만 현재 Session/Runtime을 대여한다.
            owner.BindNativeDudeDevices();
            // 장기 주문도 현재 실제 Session/전체 Runtime의 플레어·대상/효과 수신만 빌린다.
            owner.BindNativeBombDevices();
            // 같은 장기 목록/Player를 쓰는 신전 삭제도 첫 Session 대여 전에 준비한다.
            owner.BindNativeRegionLifecycle(RefreshNativeProduction);
            owner.BindNativeSurfaceLifetime((x, y, name, flags) =>
                (_missionAudio ?? throw new InvalidOperationException("다리 삭제의 실제 장기 음향 없음")).PlayEffectAt(x, y, name, flags));
            // 마나 볼트는 같은 현재 카메라 snapshot과 실제 위치 음향을 첫 미션 전에 연결한다.
            owner.BindNativeManaDevices((x, y, name) =>
                (_missionAudio ?? throw new InvalidOperationException("마나 볼트의 실제 장기 음향 없음")).PlayEffectAt(x, y, name, 0));
            owner.BindNativeContentDevices(_connections, _driver.Input, CancelNativeContentCursor, PlayNativeContentSound);
        }, worldRedraw: startup?.Cloud.WorldRedrawBox);
        _sidLists = _surfaceGlobals.Storage.SidLists;
        BindStateResourceOwners();
        if (startup is not null)
            _nativeOptionsInterpreter = new(startup.Configuration, _gameplay, _localState, _connections, _chatWindowGlobals,
                _monitorOptions!, _nativeLanguageOptions!, _nativeValueOptions!, startup.Cloud, _nativeOptionGlobals, PacketRecordOwner.Requested);
        // 원문SP초기화정상복귀뒤서버파일을읽어잘못된목록의실패prefix도같이보존한다.
        LoadRootServerList();
        _graphics = new GraphicsDeviceManager(this);
        // cpppj처럼 수직 동기 없이 시계로만 속도를 맞춘다. 켜 두면 내보내기가 30ms를 기다려 1-1이 초당 20장이었다.
        // 2026-12-19 2.317에서 추가했다.
        _graphics.SynchronizeWithVerticalRetrace = false;
        Content.RootDirectory = "Content";
        // 고정 시각 모드(L2·L3 결정론 수집)에서는 따라잡기 Update를 끄고 그리기당 한 번씩만 틱한다.
        // 근거: MonoGame 고정 단계는 벽시계가 느리면 Draw당 Update를 여러 번 호출해 미션 시계·난수 소비가 실행 환경에 종속된다.
        // timeline-0631 관측에서 같은 시드·같은 바이너리의 DN 덤프가 따라잡기(+2틱)로 어긋남을 확인했다. 제품 기본값(고정 끔)은 그대로 둔다.
        // 2026-11-19 0.631에서 R4-2 미션 틱 결정론용으로 추가했다.
        IsFixedTimeStep = options.FixedFrameMs == 0;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / options.FramesPerSecond);
        // 원본 루프처럼 갱신 한 번에 그리기 한 번만 한다. MonoGame 기본값(0.5초)은 갱신이 한 프레임 시간보다 길 때
        // 갱신을 몰아서 실행해 화면이 초당 두 번쯤만 바뀌었다. 게임 시각은 벽시계를 쓰므로 느린 PC에서도 흐름은 같다.
        // 2026-12-19 2.317에서 추가했다.
        MaxElapsedTime = TargetElapsedTime;
        IsMouseVisible = true;
        BindKeyboardEvents();
        // 글자 입력은 WM_CHAR처럼 아래 코드에 넣고 그때 눌린 수정키 비트를 함께 싣는다.
        Window.TextInput += (_, arguments) =>
        {
            KeyboardState keys = Keyboard.GetState();
            // Alt+Enter는 전체화면 전환이므로 같은 Enter 글자를 게임에 넣지 않는다.
            if (arguments.Character is '\r' or '\n' && (keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt))) return;
            if (arguments.Character == '\r') _enterCharacters++;
            if (HostInputMapper.TextCode(arguments.Character,
                keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift),
                keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl),
                keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt)) is { } code) _driver.Input.Push(code, 0, 0);
        };
    }

    /// <summary>창 닫기 정리를 이미 시작했는지다. 정리 중 다시 들어오지 않게 한다.</summary>
    private bool _nativeExitGuard;

    /// <summary>창이 닫힐 때 요새·전투·메타맵이면 원문 State 정리를 한 번 실행한다. 개인 요새와 진행 중인 전투가 이때 저장된다.</summary>
    /// <param name="sender">종료를 알린 게임이다.</param><param name="args">종료 사건이다.</param>
    /// <remarks>근거: cpppj ClientAllocationFailure.cpp의 CleanupNativeGameForExit(WM_DESTROY)다. 2026-12-25 2.471에서 추가했다.</remarks>
    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        base.OnExiting(sender, args);
        var mode = _surfaceGlobals.Storage?.OwnerMode;
        if (_nativeExitGuard || args.Cancel || mode is null || !(mode.Fort || mode.Battle || mode.Challenge)) return;
        _nativeExitGuard = true;
        CleanupNativeWorld(0);
    }

    /// <summary>HTML 창과 메뉴 효과음 장치 및 그래픽 자원을 해제한다.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_missionRuntime is { } runtime && _gameplay.RuntimeCallActive(runtime.Session)) throw new InvalidOperationException("실제 Runtime 배송 종료 전 호스트 종료");
            _mouseEvents?.Dispose(); _mouseEvents = null;
            DisposeMods(); // 모드의 종료 사건은 월드와 시계가 살아 있을 때 보낸다.
            // 영상의 End/PCM/scalar는 같은 화면·음향·정지 장치가 살아 있을 때 먼저 반납한다.
            _nativeMovies?.Dispose(); _nativeMovies = null;
            _nativeTitleBitmaps?.Dispose(); _nativeTitleBitmaps = null; _nativeTitlePump?.Dispose(); _nativeTitlePump = null;
            ClearNativeThunderFlashes();
            ReleaseNativeEditorPackets();
            _connections.ShutdownDevices();
            _nativeMetaTransport?.Dispose(); _nativeMetaTransport = null;
            _nodeServer?.Dispose(); _nodeServer = null; // 연결을 먼저 닫은 뒤 이 게임이 연 서버를 끝낸다. 2026-12-28 R10-11
            _nativeEditorTransport?.Dispose(); _nativeEditorTransport = null;
            // 전체 HUD의 파생 분배와 소유 노드를 자식 공장보다 먼저 반납한다.
            ReleaseNativeUberRoot();
            _nativeBackgroundGifs?.Dispose(); _nativeBackgroundGifs = null;
            // 임시 HUD 사건 연결을 공통 트리와 채팅창보다 먼저 반납한다.
            _missionHudRouting?.Dispose(); _missionHudRouting = null;
            // 미니맵의 노드와 월드 알림 대여를 세션 및 공통 트리보다 먼저 반납한다.
            _nativeMinimap?.Dispose(); _nativeMinimap = null;
            // 생산 Form과 UI 노드는 해당 물리와 세션을 반납하기 전에 정리한다.
            _missionProduction?.Dispose(); _missionProduction = null;
            _nativeChatWindows?.Dispose();
            _nativeWarnings?.Dispose(); _nativeWarnings = null;
            // 메타 이름표의 Form을 공통 UI와 실제 Form 물리보다 먼저 반납한다.
            ReleaseNativeMetaSceneLabels();
            // 객체 안내의 Form과 노드를 공통 트리와 실제 Form보다 먼저 반납한다.
            _nativeObjectHints?.Dispose(); _nativeObjectHints = null;
            DisposeNativeMissionLoading();
            // 전용 도움말 그림과 노드는 공통 HTML과 트리보다 먼저 반환한다.
            _quickHelpNodes?.CloseAll(); _quickHelpNodes = null;
            _quickHelpPictures?.Dispose(); _quickHelpPictures = null;
            _htmlWindows?.CloseAll();
            _gumpFormRuntime?.Dispose(); _gumpFormRuntime = null;
            // 객체 출력기는 빌린 세션·색표보다 먼저 반납한다.
            _worldSprites = null; _worldSpriteState = null;
            _sessionDump?.BindSession(null);
            _missionSession?.ReleasePlayerRecordViews();
            _missionRuntime?.Dispose(); _missionRuntime = null;
            _nativeBattleLoginState = null;
            _nativeBattleClockSynchronization = null;
            _nativeBattleUsesTextAddress = false;
            ClearNativeUserSelectionOwner();
            ReleaseCurrentMissionData();
            _missionBurning?.Dispose();
            _missionAudio?.Dispose();
            _editor?.Dispose();
            _textEntry?.Dispose();
            _htmlFactory?.Dispose();
            _softwareCursorOverlay.Remove();
            ReleaseNativeRenderer();
            _cursor?.Dispose();
            _packetRecord?.Dispose();
            _startupColors?.Dispose();
            _monitorOptions?.Dispose();
            ReleaseNativeMainMenuValues();
            ReleaseExtendedFontLanguage();
            _nativeLanguageOptions?.Dispose();
            _driver.Screen.Output = null;
            ReleaseFrameOutput();
            ReleaseEnhancedAssets();
            _output?.Dispose(); _output = null;
            _batch?.Dispose(); _batch = null;
        }
        // GL 콘텍스트를 만들지 않은 DX12 출력은 MonoGame의 GL 스왑을 실행하지 않는다.
        if (disposing)
        {
            _vulkan?.Dispose(); _vulkan = null;
            _dx12?.Dispose(); _dx12 = null; _dx12Rgba = null;
            _fsr?.Dispose(); _fsr = null;
        }
        base.Dispose(disposing);
    }

    /// <summary>창 크기와 모드를 정한다. 시작 모드는 인자가 정한다.</summary>
    /// <remarks>2026-12-13 2.050에서 Windows 창 아이콘 지정을 추가했다. SDL 창의 타이틀 바·작업 표시줄에 실행 파일과 같은 Netstorm 아이콘을 붙여 cpppj Win32 창과 같게 한다. 실패해도 초기화는 계속한다.</remarks>
    protected override void Initialize()
    {
        _windowedSize = _displaySize;
        if (_options.Fullscreen)
        {
            ApplyFullscreen(true);
        }
        else
        {
            ApplyWindowed();
        }
        // 실행 파일 아이콘은 0.807에서 맞췄고 여기서는 실제 창의 표시 아이콘만 붙인다.
        if (OperatingSystem.IsWindows())
        {
            try { WindowsWindowIcon.TryApply(Window.Handle); }
            catch (Exception) { }
        }
        base.Initialize();
    }

    /// <summary>텍스처 출력을 붙이고 첫 화면 전체를 올린다.</summary>
    protected override void LoadContent()
    {
        // 같은 Client domain은 보존하고 새 GPU 출력만 연결한다. 이전 출력이 가진 텍스처도 함께 반납한다.
        _driver.Screen.Output = null;
        _output?.Dispose(); _batch?.Dispose();
        _batch = new SpriteBatch(GraphicsDevice);
        _output = new MonoGameScreenOutput(GraphicsDevice, _driver.Screen);
        _driver.Screen.Output = _output;
        // 무거운 초기화 동안 흰 빈 창 대신 원본 로딩 화면을 보인다. 2026-12-19 2.325
        PresentNativeLoadingScreen();
        // 메뉴가 해상도 목록을 만들기 전에 실제 FSR 장치를 준비한다. 2026-12-19 2.321
        PrepareNativeFsr();
        _nativeDomainStartup.Run(InitializeNativeDomain);
        ApplyEnhancedAssets();
        _driver.Screen.Update(new ScreenRect(0, 0, _driver.Screen.Width, _driver.Screen.Height));
        _previousMouse = Mouse.GetState();
        _mouseEvents = SdlMouseButtons.TryInstall();
    }

    /// <summary>장기 Native 메뉴/입력/미션을 한 번 만든다. 부분 실패 뒤 전체 domain을 다시 만들지 않는다.</summary>
    private void InitializeNativeDomain()
    {
        if (_startup is null) return;
        _startup.Cloud.BindNativeGifFiles(() => new WindowsBaseFileDevice());
        DrawStartupScreen();
        PrepareNativeRenderer();
        InitializeNativeMenuPrefix();
        // 원문439859는 초기42를 먼저 예약한다. 개발용 직접 미션 경로의 교체는 전체 Guide 부모에서 수행한다.
        if (string.IsNullOrEmpty(_options.Mission)) TitleBitmapLifetime.Request(_localState.State.Next);
        _mainMenu = new HostMainMenu(_startup, _driver.Screen, new GumpButtonTreeHooks
        {
            Now = () => _clock.NowSeconds,
            Poll = Poll,
            Sound = () => _missionAudio?.PlayGlobal("button.wav"),
            Redraw = (_, _) => _menuDirty = true,
            HandleBase = (_, _, _, _) => 0
        }, action => (_menuInput ?? throw new InvalidOperationException("메인 메뉴 입력 소유자 미연결")).Post(action), introAvailable: _localState.IntroAvailable.Value != 0,
            invalidateDecoration: rect => { NativeRenderer.Invalidate(rect); _menuDirty = true; }, translate: TranslateOuter, generate: WindowsBitmapFont.Generate, outline: WindowsBitmapFont.DrawOutlineGlyph, subtitle: WindowsBitmapFont.GenerateWestern);
        // 현재 언어에 맞춰 갈무리11(일본어는 Noto Sans JP) 확장 글꼴과 한일 일반 굵기 캐시를 적용한다. 원본 1252 글자는 기존 .chfnt, 확장 글자만 외부 글꼴로 그린다.
        BindExtendedFontLanguage();
        InitializeNativeGumpForms();
        _htmlWindows = new HostHtmlWindows(_mainMenu, _driver.Input, () => _clock.NowSeconds,
            DispatchNativeHtmlWindowLink);
        _htmlWindows.BindParser(_startup, raw => ScriptCommand.QueueScriptCommand(raw, _driver.Input, _scriptStrings,
            new ScriptCommandHooks { Lookup = DialogScriptCommands.Lookup, Unknown = name => Debug.WriteLine("HTML 스크립트 명령 미연결: " + name) }));
        _htmlText = new HostHtmlText(_mainMenu, _htmlWindows, _driver.Screen, Poll, (_, _) => _menuDirty = true,
            cursor => _cursor.Set((GameCursor)cursor), PlayNativeInterfaceSound);
        _htmlText.Bind(_htmlWindows);
        BindLongPressUi();
        InitializeNativeWarningMessages();
        InitializeNativeTextPictures();
        InitializeNativeProductionContext();
        BindNativeMapView(() => (_mainMenu ?? throw new InvalidOperationException("현재 지도 영역의 실제 메뉴 owner 미설치")).CurrentMapView);
        // 입력칸의 복사·붙여넣기 키가 쓰는 실제 클립보드다. 2.460까지는 없어서 그 키가 게임을 끝냈다.
        var clipboard = new TextClipboard(SdlClipboard.Read, SdlClipboard.Write);
        _textEntry = new HostTextEntry(_mainMenu, _htmlWindows, _htmlText, _driver.Screen,
            () => _clock.NowSeconds, (_, _) => _menuDirty = true, clipboard.Read, clipboard.Write);
        InitializeNativeChatEditing();
        InitializeNativeChatGeometry();
        _htmlMenus = new HostHtmlMenus(_mainMenu, _htmlWindows, _htmlText, _startup, _driver.Screen, (_, _) => _menuDirty = true);
        // 메뉴 객체 참조와 장기 UI 삭제 통지가 같은 실제 Form 풀을 사용한다.
        _htmlMenus.BindObjectForms(_surfaceGlobals.Storage.GumpForms());
        InitializeNativeObjectHints();
        // 비용 표시도 같은 실제 메뉴/Form·게임 시계·카메라를 공유한다.
        InitializeNativeFloatingSp();
        _htmlMenus.BindInput(_driver.Input, PlayNativeInterfaceSound, (_, _) => _menuDirty = true);
        InitializeNativeChatWindows();
        InitializeNativeChatSubmit();
        InitializeNativeMinimap();
        InitializeNativeHudDock();
        InitializeNativeBackgroundGifs();
        InitializeNativeUberRoot();
        _htmlFactory = new HostHtmlFactory(_mainMenu, _htmlWindows, _htmlMenus, _startup, _driver.Screen, _driver.Input,
            _scriptStrings, () => _clock.NowSeconds, _ => 0,
            name => Debug.WriteLine("HTML 메타 명령 미연결: " + name));
        InitializeNativeSacrificeMenu();
        InitializeNativeServerMenu();
        InitializeNativeChatReceive();
        InstallClientPacketDispatch();
        _menuInput = new HostMenuInput(_mainMenu, _htmlWindows, _htmlFactory, _driver.Input, _scriptStrings,
            () => _menuDirty = true, DispatchNativeMainMenuCommand);
        _menuInput.Skirmish = target => DispatchSkirmishTell(target) || DispatchKeepIslandTell(target);
        _menuInput.Mods = DispatchModsTell; // 2026-12-25 MOD-5a2
        _menuInput.MapList = DispatchMapListTell; // 2027-01-01 2.522 DN-MAPLIST-1
        _menuInput.Resolution = target => DispatchResolutionTell(target) || DispatchGraphicsApiTell(target) || DispatchUpscalerTell(target);
        // 참가자 메뉴의 정적 송금 토큰은 입력 고리 대신 같은 장기 버퍼에서 읽는다.
        _scriptStrings.ReserveToken(_nativePlayerMenuState.MissionTextToken);
        _scriptStrings.ReserveToken(_nativePlayerMenuState.LobbyTextToken);
        _scriptStrings.ReserveToken(NativeKnowledgeThemeHelpToken);
        _menuInput.StaticTellText = _nativePlayerMenuState.ResolveText;
        // Warning 명령은 같은 장기 메시지 게시판과 실제 문자열 고리를 사용한다.
        _menuInput.ScriptWarning = text => { if (text is null) NativeWarnings.AddNull(); else NativeWarnings.Add(text); };
        _menuInput.BindNativeIntro(_localState.State);
        _menuInput.ConfigApplied = ApplyNativeAudioOptions; // 대본·ESC 메뉴의 소리 토글도 옵션 메뉴와 같은 장치 적용을 탄다.
        _menuInput.BindPopup(new HostPopupMenu(_mainMenu, _htmlWindows, _htmlMenus, _driver.Screen, _startup, () => _menuDirty = true, ApplyNativeAudioOptions, _scriptStrings, () => !_options.MuteAudio && NativeSoundOptionsAvailable, _stateResources.Popup)
            { CanEditDifficulty = () => _missionSession is null, TranslateLabel = TranslateOuter, FsrAvailable = () => GpuScalingReady, DisplaySize = () => (_displaySize.X, _displaySize.Y), GraphicsApis = AvailableGraphicsApis, Upscalers = AvailableUpscalers, EnhancedAssetsAvailable = () => EnhancedAssetsAvailable, ModsLabel = ModsOptionLabel, LanguageChanged = NotifyNativeLanguageChanged }); // 미션 수명 동안에는 선택지와 직접 명령을 모두 제한한다. 라벨 번역은 같은 현재 언어 표를 쓴다.
        // RU-3c 숨은 입력줄의 문자 Enter를 실제 Chat 창의 표시·열기로 연결한다. 표시 중이면 아래로 넘긴다.
        _menuInput.BindChatEnter(input => NativeChatWindows.OpenInput(input));
        _menuInput.ChatToggleKey = input => _missionSession is not null && NativeChatWindows.ToggleKey(input); // F3는 표시 중인 입력줄보다 먼저 같은 도킹 부모로 보낸다.
        _menuInput.BindScreenMode(() => _driver.Screen.Flags, ChangeScreenMode, AcceptScreenMode);
        // WP-5b: Edit 작업본 루트를 사용자 CustomMaps로 둔다. 설치 경로는 읽기만 하고 새 맵은 CustomMaps에 저장된다.
        // 사용자 루트를 정할 수 없으면 종전 형제 작업본 동작으로 둔다.
        EditorCatalogWorkspace? editorWorkspace = null;
        // 가져오기 장부는 cpppj와 같은 Editor 폴더에 둔다. 한 판본에서 지운 맵이 다른 판본에서 되살아나지 않는다. (2026-12-25 DN 2.464)
        try { UserDataRoot userRoot = UserDataRoot.Resolve(); editorWorkspace = new EditorCatalogWorkspace(_startup.Files, userRoot.CustomMaps(), metadataRoot: userRoot.Editor()); _htmlFactory.BindUserGuides(userRoot.CustomMaps()); }
        catch (InvalidOperationException) { }
        _editor = new HostEditorSelection(_startup, _scriptStrings, _menuInput.ShowTell, workspace: editorWorkspace, sharedTemplates: _stateResources.Templates, fortNames: _stateResources.FortNames, importLoading: NativeEditorImportLoading(), stateNext: _localState.State.Next);
        _htmlFactory.BindMapCatalog(_editor.Catalog, _htmlMenus, _scriptStrings, () => _editor.CurrentName, () => _editor.PendingName,
            value => Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(TranslateOuter(value)))); // Edit 맵 목록 이동 행 번역을 원문 표시 BYTE로 연결한다. 2026-12-22 DN-OPTTR-1-03
        _menuInput.BindEditor(_editor);
        BindNativeEditorMaps(_editor); // 편집 맵 저장소의 알림과 편집 상태를 연결한다. 2026-12-31 2.518
        // R4-5d: 같은 메뉴 입력이 현재 전투 Session의 AI/간헐천 세 명령을 원문 순서로 전달한다.
        BindNativeAiUtilityCommand();
        // H-1f3b1: 같은 메뉴 입력의 Guide 제어 사건을 실제 Game 소유 Guide에 원문 순서로 전달한다.
        BindNativeGuideCommands();
        // H-1f4c: 편집 SaveGoMain은 실제 현재 지도를 저장한 뒤 next3으로 메뉴 복귀를 예약한다.
        _menuInput.EditorSaveGoMain = input => _missionSession is { NativeLoaded: true } && _gameplay.World.Editor != 0
            && DispatchNativeEditorSaveGoMain(input);
        // 2.296: 편집 Test Battle 시작·복귀다.
        _menuInput.EditorTestBattle = DispatchNativeEditorTestBattle;
        _menuInput.MetaWorldInput = DispatchNativeMetaInput;
        _menuInput.MetaSailCommand = DispatchNativeMetaSailInput;
        _menuInput.ServerMenuCommand = DispatchNativeServerMenuCommand;
        _menuInput.RemainingCommand = DispatchNativeRemainingCommand;
        // 2.326: 편집 Add Island 창을 연다.
        _menuInput.EditorAddIsland = DispatchNativeEditorAddIsland;
        // 2.328: 대본의 시작 화면 지정이다.
        _menuInput.ViewSpot = DispatchNativeViewSpot;
        // H-1f3a3b3d1: 진행 창 Start(ServerForceBattleStart)와 Abort/Cancel(LeaveBattle)을 원문 부모에 연결한다.
        BindNativeBattleInputCommands();
        var fortConfirmation = new HostFortNameConfirmation(_startup, _mainMenu, _textEntry, _driver.Input, _scriptStrings, _editor.Workspace, _menuInput.ShowTell,
            NativeSaveAsHeader, SaveNativeEditorFortAs, _editor.Maps.Taken);
        _saveFortDialog = new HostSaveFortDialog(_mainMenu, _htmlWindows, _htmlText, _textEntry, _startup, _driver.Screen,
            fortConfirmation.Confirm, _menuInput.ShowTell);
        _menuInput.BindNewFort(mode => _saveFortDialog.Show(mode, 1, _editor.CurrentName));
        // DI-3: 실제 포인터 이동을 현재 커서 위치에 반영하고, Esc는 잡은 커서가 있을 때만 놓는다.
        _menuInput.CursorPosition = (x, y) =>
        {
            _gameplay.Cursor.ScreenX = x; _gameplay.Cursor.ScreenY = y;
            if (_missionSession is { CursorPositionReady: false } session) _ = session.RefreshCursorPlacement();
        };
        // 포인터 overlay는 같은 현재 선택 모드와 커서 잠금 깊이를 읽는다.
        _menuInput.PointerSelectionMode = () => _missionSession is null ? 0u : _gameplay.Selection.Mode.Value;
        _menuInput.PointerCursorActive = () => _missionSession is { } current && current.Gameplay.Cursor.LockDepth == 0;
        // 기본 화살표 판정은 실제 커서 갱신보다 먼저 실행한다.
        _menuInput.OverlayHandled = overlay => { if (overlay == 0) _cursor?.Set(GameCursor.Arrow); };
        // 포인터 통지 뒤 같은 선택 좌표와 현재 설정으로 활성 커서를 갱신한다.
        _menuInput.CursorAfterOverlay = pointer =>
        {
            HostSession? session = _missionSession;
            if (session is null) return;
            // 원본 월드 폴링 좌표는 화면 밖과 커서 잠금 중에도 현재 선택 강조가 공유한다.
            session.Gameplay.Selection.MouseX.Value = pointer.X; session.Gameplay.Selection.MouseY.Value = pointer.Y;
            if (session.Gameplay.Cursor.LockDepth != 0) { PollNativeMovementCursor(session, pointer); TraceNativeSelection(session); return; }
            TraceNativeSelection(session);
            if ((pointer.Code & InputCode.Outside) != 0 || !session.CursorPositionReady) return;
            HostStartupScene startup = _startup ?? throw new InvalidOperationException("커서 설정의 실제 시작 장치 미연결");
            int snap = 0, cannotPlace = 0;
            startup.Configuration.ReadInt("cursorSnapToGrid", ref snap); startup.Configuration.ReadInt("cursorShowCannotPlace", ref cannotPlace);
            session.Gameplay.CursorGlobals.SnapToGrid.Value = unchecked((uint)snap);
            session.Gameplay.CursorGlobals.Placement.PlacementFlags = unchecked((uint)cannotPlace);
            session.MoveCursor(pointer.X, pointer.Y);
        };
        _menuInput.CursorInputPaused = () => _missionSession is not null && _clientClock.Clock.IsPaused();
        _menuInput.WorldInputBlocked = NativeWorldInputBlocked; // 열린 창·UI 위의 누름은 지도에 닿지 않는다(2026-12-27 2.486).
        _menuInput.CursorCancel = () => _missionSession?.TryCancelCursor() == true;
        // 원문 입력 때마다 같은 설정의 회전 모드를 재해석하고 활성 조각에 전달한다.
        _menuInput.CursorRotate = input =>
        {
            HostSession? session = _missionSession; if (session is null) return false;
            (_nativeValueOptions ?? throw new InvalidOperationException("커서 회전의 실제 설정 미연결")).InterpretCursor();
            return session.TryRotateCursor(input);
        };
        // 공통 GUI 뒤 활성 커서의 누름을 같은 세션의 내려놓기에 전달한다.
        _menuInput.CursorDrop = input =>
        {
            HostSession? session = _missionSession; if (session is null) return false;
            return session.TryDropCursor(input);
        };
        // 빈 커서의 편집 선택 모드만 같은 현재 월드의 객체 취득으로 전달한다.
        _menuInput.WorldObjectPickup = HandleNativeWorldPrimaryClick;
        // 오른쪽 누름 Pick 관문은 같은 활성 커서·정지 관문 뒤에 연결한다. 메뉴 열기는 R6-G5c2다.
        _menuInput.WorldObjectMenu = HandleNativeWorldObjectMenu;
        // UI 밖 누름은 열린 팝업을 닫는다. 메뉴가 아직 설치되지 않은 화면에서는 닫을 것이 없다(2026-12-22 2.377).
        _menuInput.OutsidePress = () => _htmlMenus?.RequestClosePopups(() => _menuDirty = true);
        // 미션·전투 입력의 생산·회전·건설 이력·게임 시간·잃은 위치·정지 키를 원문 순서로 연결한다.
        // 근거: cpppj UserInput.cpp와 UberGump.cpp 1890~1932행. 2026-12-22 DN-BRKEY-1-01·02에서 추가했다.
        _menuInput.ProductionShortcut = QueueNativeProductionShortcut;
        _menuInput.PauseKey = DispatchNativePauseKey;
        _menuInput.RotationKey = DispatchNativeRotationKey;
        _menuInput.ConstructionHistoryKey = DispatchNativeConstructionHistoryKey;
        _menuInput.GameTimeKey = DispatchNativeGameTimeKey;
        _menuInput.LostPositionKey = DispatchNativeLostPositionKey;
        // 메인 메뉴 창·팝업 ESC는 미션 ESC와 분리해 현재 창을 닫는다. 2026-12-22 DN-ESC-1
        _menuInput.MainMenuEscape = input =>
        {
            if (_missionSession is not null || !GameMenuCommands.IsEscapeKeyPress(input)) return false;
            if (_nativeLoadingActive) return true;
            _menuInput.CloseMainMenuWindows();
            return true;
        };
        // 메뉴 사제 건설은 같은 일반 명령 꼬리에 연결한다. 근거: cpppj CampaignObjectMenuClient.cpp 183~194행이다.
        _menuInput.PriestBuildCommand = HandleNativePriestBuildCommand;
        _menuInput.ObjectCommand = HandleNativeObjectCommand;
        _menuInput.ScenarioWorldCommand = DispatchNativeScenarioWorldCommand;
        _menuInput.EditorViewKey = DispatchNativeEditorViewKey;
        // 원본 ESC 문자 사건은 같은 현재 선택·커서·게임 메뉴 수명에 전달한다.
        _menuInput.GameEscape = input => DispatchNativeScenario(input) || DispatchNativeGameMenuEscape(input);
        // F9는 현재 세션의 명령 큐에 예약하고 목록 명령은 같은 중앙 메뉴를 연다.
        _menuInput.GamePlayerListKey = QueueNativePlayerListKey;
        _menuInput.GamePlayerList = () => _ = OpenNativeGameMenu(true);
        _menuInput.GamePauseCommand = DispatchNativeGameMenuPause;
        _menuInput.GameQuitRequest = DispatchNativeGameQuitRequest;
        _menuInput.GoMultiplayer = DispatchNativeGoMultiplayer;
        _menuInput.GameViewCommand = DispatchNativeGameMenuView;
        _menuInput.GameDrawCommand = input => DispatchNativeScenario(input) || DispatchNativeGameMenuAlliance(input);
        _menuInput.PlayerIgnoreCommand = DispatchNativePlayerIgnoreCommand;
        _menuInput.PlayerWhisperCommand = DispatchNativePlayerWhisperCommand;
        _menuInput.PlayerSendMoneyCommand = DispatchNativePlayerSendMoneyCommand;
        _menuInput.GameKnowledgeCommand = DispatchNativeKnowledgeCommand;
        _menuInput.GameAddSpCommand = DispatchNativeGameMenuAddSp;
        _menuInput.GameHideBuildingsCommand = DispatchNativeGameMenuHideBuildings;
        _menuInput.GameReloadThemesCommand = DispatchNativeReloadThemes;
        _menuInput.GameViewKey = DispatchNativeMissionViewKey;
        // 전용 도움말은 같은 공통 메뉴·본문·입력과 현재 TYPE을 빌린다.
        InitializeNativeQuickHelp();
        _menuInput.QuickHelpCommand = DispatchNativeQuickHelp;
        _menuInput.GameCameraArrow = DispatchNativeCameraArrow;
        _menuInput.GameSelectionKey = DispatchNativeMissionSelectionKey;
        // DI-4d: 이동 전용 경로는 미션 세션의 Pan에, 숫자·기호 입력은 저장 카메라 분배에 맡긴다. 미션 없으면 거짓으로 종전 흐름을 유지한다.
        _menuInput.CameraPan = PollNativeCameraPan;
        _menuInput.SavedCameraKey = input => _missionSession?.DispatchSavedCameraKey(input) == true;
        _gumpDrawing = new HostGumpDrawing(_mainMenu, _htmlText, _htmlMenus, _driver.Screen, _textEntry);
        // R5-4c1: 미션 중 메인 메뉴 배경 숨김. 같은 트리의 임무 UI는 그대로 그리고 입력도 그대로 전달한다.
        // 근거: cpppj UberGump.cpp 2111~2112행의 MainMenu 단계 조건이다. 미션 세션이 생기면 메뉴 돌 버튼·배경을 건너뛴다.
        _mainMenu.IsMissionActive = () => _missionSession is not null;
        _gumpDrawing.IsMissionActive = () => _missionSession is not null;
        _driver.BindControlLocator(_mainMenu);
        // 최종 캠페인 엔딩은 모든 화면 입력보다 먼저 확인·종료 사건을 받는다. 2.284 DN-END-01이다.
        // 섬 추가 창은 모달이라 열려 있는 동안 입력을 먼저 받는다. 메인 메뉴의 지식 창도 바깥 누름과 ESC를 먼저 받아 뒤의 버튼이 눌리지 않게 한다(2.510).
        _menuInput.ExclusiveInput = input => DispatchNativeFinalEnding(input) || DispatchNativeEditorIslandInput(input) || DispatchNativeMainMenuKnowledgeClose(input);
        // 15차 Reset All 확정은 사용자 Saves의 명시 파일만 초기화한 뒤 게임을 종료한다. 2.289이다.
        _menuInput.ResetAllConfirmed = ResetAllSettingsAndExit;
        _driver.BindInputHandler(_menuInput.Dispatch);
        // 메뉴/미션모두같은Client Frame번호/게임시각을기록한다. world1의ProcessTime도같은Frame주소를빌린다.
        // 근거: cpppj SessionStateDump.cpp의 DumpSessionState(world 0 부분). (2026-11-10 L2·L3 장치에서 추가했다)
        _sessionDump = new HostSessionDump(_kernel, _gameRandom, _crtRandom, () => _clientClock.Frame.Value.Number, () => BitConverter.DoubleToUInt64Bits(_clientClock.Frame.Value.Game));
        // 덤프 형식은 그대로 두고, 같은 경로+".camera"에 현재 카메라 원점(화면 픽셀 x·y)을 곁들여 쓴다. 자동 입력 도구가 월드 좌표를 DN 화면점(x*16-원점x, y*11-원점y)으로 옮기는 데 쓴다.
        // (2026-12-24 DN 2.427 DN-CP1522-1-02: 섬 위치에 따라 카메라가 지도 끝에 붙어 고정 기준점 가정이 틀리던 교차 시험용)
        _driver.BindSessionDump(path =>
        {
            _sessionDump.Write(path);
            var camera = _gameplay.Camera.Snapshot;
            File.WriteAllText(path + ".camera", camera.Pixels[0].ToString(System.Globalization.CultureInfo.InvariantCulture) + "\t" + camera.Pixels[1].ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n");
        });
        // 4차 로컬 MCP(검사 전용 --mcp)가 읽는 상태·보고·배치 후보 보기다. MCP가 꺼져 있으면 연결하지 않는다. 2026-12-24 DN 2.424
        _driver.BindMcpView(new NativeMcpView(this));
        // 자동 검증의 script-command는 cpppj ui-script처럼 원문 미션 제어 명령을 같은 입력 큐에 예약한다. 2.284에서 추가했다.
        _driver.BindScriptCommand(QueueNativeScriptStep);
        // 검사 전용 test-carrier: LAN 전투 서버(방장) 세션에서 소유자 사제 곁에 결정 실은 벌프를 만든다. 서버가 아니면 거부한다. 2026-12-24 DN 2.428(DN-CP1522-1-03)
        _driver.BindTestCarrier(argument =>
        {
            HostSession session = _missionSession ?? throw new InvalidOperationException("test-carrier: 현재 전투 세션 없음");
            if (!_gameplay.Authority.Server) throw new InvalidOperationException("test-carrier: 서버에서만 준비한다");
            var types = _surfaceGlobals.Storage.Types;
            // "소유자,상대,dx,dy"는 상대 사제를 이미 담은 제단을 만든다. 2026-12-25 DN 2.460(대전 희생 보상 창 확인)
            if (argument.Split(',') is { Length: 4 } sacrifice)
            {
                uint daisType = (uint)Enumerable.Range(0, types.Count).First(index => types[index].Name == "dais");
                (int dais, int captured) = session.CreateTestSacrifice(uint.Parse(sacrifice[0], System.Globalization.CultureInfo.InvariantCulture), uint.Parse(sacrifice[1], System.Globalization.CultureInfo.InvariantCulture), daisType,
                    type => type < (uint)types.Count && types[(int)type].Name.Contains("priest", StringComparison.OrdinalIgnoreCase),
                    float.Parse(sacrifice[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(sacrifice[3], System.Globalization.CultureInfo.InvariantCulture));
                Console.Error.WriteLine($"test-sacrifice\t{argument}\t{dais}\t{captured}");
                return;
            }
            uint bulf = (uint)Enumerable.Range(0, types.Count).First(index => types[index].Name == "bulf");
            (int sid, int content) = session.CreateTestCarrier(uint.Parse(argument, System.Globalization.CultureInfo.InvariantCulture), bulf,
                type => type < (uint)types.Count && types[(int)type].Name.Contains("priest", StringComparison.OrdinalIgnoreCase));
            Console.Error.WriteLine($"test-carrier\t{argument}\t{sid}\t{content}");
        });
        // 검사 전용 test-object "소유자,TYPE이름|번호[,dx,dy[,+12 WORD]]": 같은 서버 세션 준비로 지정 TYPE 객체 하나를 사제 곁에 만든다(비 벌룬·아이스 타워 정기 관찰). 2026-12-24 DN 2.431(R6-02)
        _driver.BindTestObject(argument =>
        {
            HostSession session = _missionSession ?? throw new InvalidOperationException("test-object: 현재 전투 세션 없음");
            if (!_gameplay.Authority.Server) throw new InvalidOperationException("test-object: 서버에서만 준비한다");
            string[] parts = argument.Split(',');
            if (parts.Length is not (2 or 4 or 5)) throw new ArgumentException("test-object 인자는 \"소유자,TYPE[,dx,dy[,+12 WORD]]\"이다");
            float dx = parts.Length == 4 ? float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) : -3, dy = parts.Length == 4 ? float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture) : 0;
            var types = _surfaceGlobals.Storage.Types;
            // TYPE은 이름이나 번호로 준다.
            uint type = uint.TryParse(parts[1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out uint number) && number < (uint)types.Count ? number
                : (uint)Enumerable.Range(0, types.Count).First(index => string.Equals(types[index].Name, parts[1], StringComparison.OrdinalIgnoreCase));
            int sid = session.CreateTestObject(uint.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), type,
                kind => kind < (uint)types.Count && types[(int)kind].Name.Contains("priest", StringComparison.OrdinalIgnoreCase), dx, dy);
            // 다섯째 값은 객체 +12 WORD(간헐천의 스톰 파워 등)를 서버 슬롯에 직접 쓴다. 2026-12-24 DN 2.433
            if (parts.Length == 5) System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(sid)[12..], ushort.Parse(parts[4], System.Globalization.CultureInfo.InvariantCulture));
            Console.Out.WriteLine($"test-object\t{argument}\t{type}\t{sid}");
        });
        // --mission은 cpppj의 StartMission처럼 메뉴의 MissionBegin(데모는 StartDemo)과 같은 제품 경로로 시작한다.
        // 안내(Guide)·브리핑·수송·로그인·AI 실행 허용이 메뉴 진입과 같아지며, 세션 덤프는 미션 월드 적재가 연결한다.
        // 2026-12-20 2.335에서 직접 세션 조립(StartMission)을 대신했다.
        if (!string.IsNullOrEmpty(_options.Mission) && _startup is not null)
        {
            QueueNativeScriptStep((_options.Demo ? "StartDemo," : "MissionBegin,") + _options.Mission);
        }
        _gumpDrawing.Draw();
        _menuDirty = false;
        // 원문 Uber 생성자는 이미 예약된42를 보존하며 그 밖의 기본 시작만3으로 예약한다.
        // --mission 직접 진입도 cpppj처럼 메인 메뉴 준비(SP 정리·주변음 기한)를 먼저 거쳐 메뉴에서 고른 미션과 같은 난수 위치로 시작한다. 2026-12-25 2.468
        if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span) != 42) RequestNativeMainMenu();
    }

    /// <summary>같은 실제 고리의 소유자를 조회한다. 조회 자체는 예약과 할당을 하지 않는다. 0.985에서 추가됐다.</summary>
    /// <remarks>cpppj ClientMain 1534행의 StaticStrings 조회를 이식했다. 메뉴와 세션보다 오래 산다.</remarks>
    public ClientStaticStrings StaticStrings() => _staticStrings;

    /// <summary>원문 004b5470의 저장 상태 이름을 같은 경로 고리로 계산한 실제 파일 위치다. 설치 폴더에는 쓰지 않는다. 0.985에서 추가됐다.</summary>
    /// <remarks>cpppj SavedStateFiles의 게임 폴더와 사용자 Saves 분기를 이식했다.</remarks>
    public string SavedStatePath()
    {
        string gameDirectory = _startup?.Files.BaseDirectory ?? AppContext.BaseDirectory;
        string userFile = Path.Combine(UserDataRoot.Resolve().Saves(), "!state.dat");
        return SavedStateFiles.SavedStateFilePath(gameDirectory, _staticStrings.FileNames(), userFile);
    }

    /// <summary>원문 메뉴 입력의 ServerForceBattleStart·LeaveBattle 명령을 현재 Game 상태·저장소에 연결한다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 로그인 진행 창의 Start·Abort 버튼을 제품과 검사 경로에 함께 연결하려고 추가했다.</remarks>
    public void BindNativeBattleInputCommands()
    {
        HostMenuInput input = _menuInput ?? throw new InvalidOperationException("전투 입력 명령의 실제 메뉴 입력 없음");
        input.ForceBattleStart = () => _localState.Begin.Value = 1;
        // cpp 004d80ec의 a9/ab는 재접속, ac는 저장 상태 삭제다. ab만 저장 파일 복구(reloadFile)다. (2026-12-20 2.353)
        input.RecoveryCommand = command =>
        {
            if (command == 0x020000ac) DeleteNativeSavedState();
            else RequestNativeBattleReconnect(_missionSession, command == 0x020000ab);
        };
        input.LeaveBattle = eventInput =>
        {
            HostSession? battleSession = _missionSession;
            RawBattleLeave.PrepareLeave(eventInput.Y, new BattleLeaveStateGlobals
            {
                Abort = new BattleAbortStateGlobals
                {
                    State = _localState.State,
                    AbortPending = _localState.AbortPending,
                    Outcome = _stateResources.Music.ResultStateBox,
                    MissionPost = () => _gameplay.World.MissionPost,
                    Editor = () => _gameplay.World.Editor,
                    Metamap = () => _surfaceGlobals.Storage.OwnerMode.Challenge,
                    Battle = () => _surfaceGlobals.Storage.OwnerMode.Battle,
                },
                ScriptBreak = _localState.ScriptBreak,
                SourceType = _localState.SourceType,
                PlayerKnown = () => _gameplay.Player.PlayerKnown,
            },
            () =>
            {
                if (_startup is not null) DeleteNativeSavedState();
            },
            // 원문 SendBattleLeaveForState와 같이 항상 로컬 9번에 이탈 패킷을 보낸다. 상대가 없어도 보내며, 세션이 없으면 명시 실패한다.
            () => RawBattleLeave.SendForState((target, bytes) => { _ = (battleSession ?? throw new InvalidOperationException("전투 이탈 송신의 실제 Session 없음")).CampaignTransport.Send(target, bytes); }));
            return true;
        };
    }

    /// <summary>타입·프레임·표시 모양 표를 미션 객체 저장소에 연결한다.</summary>
    public static void InstallMissionStorageTables(RawSurfaceStorage storage, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, IReadOnlyList<SquidDisplayShape> shapes)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(frames);
        ArgumentNullException.ThrowIfNull(shapes);
        if (frames.Count != types.Count || shapes.Count != types.Count)
        {
            throw new ArgumentException("미션 저장소 표 크기 불일치", nameof(types));
        }

        if (storage.Types.Count != 0 || storage.Frames.Count != 0 || storage.Shapes.Count != 0)
        {
            throw new InvalidOperationException("미션 저장소 표 중복 설치");
        }

        storage.Types.AddRange(types.Select(type => type.Clone()));
        storage.Frames.AddRange(frames.Select(frame => new RiftTypeFrames(frame.Codes)));
        storage.Shapes.AddRange(shapes.Select(shape => shape.Clone()));
    }

    /// <summary>--mission 진입의 세션 데이터 조립이다. 요새 적재·목록·SP·AI·참가자를 묶고 소유한다.</summary>
    /// <param name="mission">들어갈 미션 이름.</param>
    /// <param name="handle">미션 1번의 핸들.</param>
    /// <param name="demo">데모 진입 강제값. null이면 미션 스크립트의 demo 값을 쓴다.</param>
    /// <remarks>2026-11-12 0.398에서 미션 시작 흐름으로 추가했다. 대본·타입 표는 목록용으로 한 번 더 연다.
    /// 0.401에서 동맹 마스크 기록을 연결했다.
    /// 0.406에서 로컬 1번의 가입·준비·Ready packet 송신을 연결했다(구독자 1은 mySubscriber 기본값이며 전송 갈고리는 기록만 한다).
    /// 0.407에서 단독 바인딩 Zone 설치를 연결했다(조합 검사와 같은 입력·순서).
    /// 2026-11-25 0.998에서 R4-7a 데모 3경로 진입용으로 demo 강제값을 추가했다. 근거: cpppj UberGump.cpp 1716행의 StartDemo→BeginMission(이름, 1). 대본에 demo 키가 없는 guardmyback·dissolvedalliance 데모 진입에 쓴다.</remarks>
    private HostSession StartMission(string mission, string handle, uint? demo = null)
    {
        if (_startup is null) throw new InvalidOperationException("미션 진입에 시작 화면 없음");
        if (_missionRuntime is not null) throw new InvalidOperationException("기존 실제 Runtime 반납 전 미션 재시작");
        if (_surfaceGlobals.Storage.Borrowed()) throw new InvalidOperationException("장기 Surface 반납 전 일반 미션 초기화 금지");
        MissionScript script = CreateCurrentMissionData(mission, demo);
        return BuildMissionSession(script, handle);
    }

    /// <summary>전투 소유자 기록에 현재 미션의 로컬 이름을 덮어쓴다. 일반 미션은 번역한 You, 데모는 대본의 로컬 AI 이름이다.</summary>
    /// <remarks>사용법: 미션 월드를 조립할 때와, Fort의 저장 이름이 덮이는 로그인 시작 뒤에 부른다.
    /// 로그인 뒤 다시 쓰지 않아 메뉴 미션의 이름이 Fort 저장값이던 결함을 고치며 2026-12-20 2.336에서 분리했다.</remarks>
    /// <param name="session">이름을 쓸 미션 세션이다.</param>
    /// <param name="script">데모의 로컬 AI 이름을 읽을 현재 대본이다.</param>
    private void WriteMissionBattleName(HostSession session, MissionScript script)
    {
        var startup = _startup ?? throw new InvalidOperationException("전투 이름의 실제 시작 자료 없음");
        string language = startup.Configuration.Configuration.Get("currentLanguage") ?? "english";
        byte[]? languageBytes = startup.Files.TryReadAllBytes("d/xlat." + language);
        var table = languageBytes is null ? null : Netstorm.Assets.XlatTable.FromFileBytes(languageBytes);
        string name = table?.Translate("You") ?? "You";
        if ((CurrentMissionGuide?.Gate.Demo ?? 0) != 0)
        {
            // 데모의 로컬 자리도 AI가 잡는다. 대본에 이름이 없으면 원본 AI 초기 갱신처럼 defaultAiName을 쓴다(DemoStormRages의 "Evil Duke"). 2026-12-25 DN 2.468
            string? demoName = script.Get("ai" + session.MissionPlayer.BattleOwner.ToString(System.Globalization.CultureInfo.InvariantCulture) + "Name")?.Trim('"');
            name = demoName is { Length: > 0 } ? demoName : startup.Configuration.PathSpec("defaultAiName");
        }

        byte[] encoded = Netstorm.Core.Original.ExtendedText.EncodeDisplayText(name);
        var bytes = new byte[encoded.Length + 1];
        Array.Copy(encoded, 0, bytes, 0, encoded.Length);
        session.FillHandleName(bytes);
        session.WriteBattleName();
    }

    /// <summary>미션 대본으로 세션·월드를 조립해 소유한다. 개발용 직접 진입과 메뉴 원문 부모가 공유하는 본체다.</summary>
    /// <param name="script">적재할 미션 대본. 개발용은 직접 생성하고 메뉴 경로는 Guide 소유를 빌린다.</param>
    /// <param name="handle">미션 1번의 핸들.</param>
    /// <remarks>
    /// 사용법은 State7 앞부분(정리·캡처·CD·전투 prefix) 뒤에 한 번 부른다. 개발용 직접 진입은 `StartMission`이
    /// 대본 생성까지 마치고 부르고, 메뉴 경로는 `LoadOwnedNativeMissionWorld`가 Guide 대본으로 부른다(H-3a2).
    /// SP/기술/AI/카메라는 이 본체가 수행하므로 단계 Start는 개시 표식·공개만 잇는다.
    /// </remarks>
    private HostSession BuildMissionSession(MissionScript script, string handle)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentException.ThrowIfNullOrEmpty(handle);
        if (_startup is null) throw new InvalidOperationException("미션 본체 설치에 시작 화면 없음");
        HostAssetTables assets = AssetTables;
        RiftTypeTable types = assets.TypeTable;
        // 새 미션을 조립할 때 이전 비튜토리얼 메뉴 미션의 AI 실행 표식을 지운다. 제품 메뉴 공개 뒤 다시 켠다. (2026-12-18 2.277)
        _nativeBattleMissionRunning = false;
        MissionFortLoadResult fort = MissionFortLoad.Load(_startup, script, types);
        MissionPlayers players = MissionPlayers.Load(key => script.Get(key), fort.Fort, types, 6500);
        // 직접 미션 진입도 메뉴 Header의 techAllowed 제한 표를 실제 생산 금지 표에 적용한다. (2026-12-18 2.279)
        Array.Clear(_gameplay.ProductionRestrictions);
        MissionTechnology.Apply(script, types.Find, _gameplay.ProductionRestrictions);
        // 독립 일반 월드의 fresh 설치에서만 정적 목록의 기존 배열을 초기화한다.
        _sidLists.PrepareGeneralWorld();
        // 기존 일반 World의 fresh 입력만 준비한다. Native prepared 대여/반납은 장기 선택을 유지한다.
        _gameplay.Selection.ResetForGeneralWorld();
        _gameplay.ResetCursorForGeneralWorld();
        _gameplay.ResetProductionFinderForGeneralWorld();
        // 같은Client의장기Surface를빌린다. 미션시작마다Pool/권한/바람/프로세스시각을다시만들지않는다.
        RawSurfaceStorage storage = _surfaceGlobals.Storage;
        // 기존 일반 미션의 새 Host 기본값은 이 명시 부모가 준비한다. prepared 대여와 Host 생성자는 현재 상태를 보존한다.
        RawGraphStorage.ResetTable(storage.Graph);
        Array.Clear(storage.TotalMade.LocalCounts); Array.Clear(storage.TotalMade.LocalSecondaryCounts); Array.Clear(storage.TotalMade.GlobalCounts);
        storage.PostPopState.Depth = 0; storage.PostPopState.ProductionDirty = 0; storage.PostPopState.CurrentTotalCost = 0;
        storage.OwnerMode.Fort = false; storage.OwnerMode.Battle = true; storage.OwnerMode.Challenge = false;
        storage.Links.Battle = true; storage.Links.Mission = true;
        // 현재개발용일반미션부모가같은장기옵션을명시Reset한다. 전체Native로그인설치시원문부모위치로인계한다.
        RawMissionBattleOptions.Reset(OriginalEdition.Patch1078, _gameplay.BattleOptions);
        // 적재 도중의 실패와 완성된 Runtime 모두 같은 실제 Surface 대여를 유지한다.
        RawSurfaceStorage.Use? pendingSurface = storage.AcquirePrepared();
        HostSession? session = null;
        // 적재 실패에서도 이 호출이 만든 외부 연소장치만 반납한다.
        HostMissionBurning? pendingBurning = null;
        // 첫 Native HUD 부착도 같은 실제 Runtime을 빌리며 전체 시작 실패 시 이 owner를 반납한다.
        HostMissionRuntime? pendingRuntime = null;
        // 이 시작 호출이 설치한 미니맵 월드 알림만 실패 시 반납한다.
        bool minimapBound = false;
        try
        {
            session = new HostSession(_kernel, _gameRandom, _crtRandom, sharedSp: _spGlobals.Store, sharedCrtBox: _spCrtBox, sharedGameplay: _gameplay, sharedLists: _sidLists, pool: storage.Pool, sharedLocal: _localState, sharedConnections: _connections, sharedPlayerRecords: _gameplay.PlayerRecords, sharedProcessTime: _clientClock.GameTime, sharedPlayerProcesses: _surfaceGlobals.Processes, sharedTemplates: _stateResources.Templates, sharedWorldFrames: assets.Frames, sharedSurface: _surfaceGlobals, sharedConstruction: _surfaceGlobals.Construction);
            // 미션 데모 값을 실제 현재 Guide 게이트에서 읽어 데모 로컬 AI 생성과 AI 경제·전략 판정에 공급한다. (2026-12-18 2.275)
            session.BindAiDemo(() => CurrentMissionGuide?.Gate.Demo ?? 0);
            session.BindAiBlockingGump(NativeBlockingGumpOpen);
            // 원문 MissionStart가 AI 뇌를 만든 뒤에만 AI 프레임이 돌도록 Guide 시작 표식과 비튜토리얼 메뉴 공개 표식을 공급한다. (2026-12-18 2.276·2.277)
            session.BindAiStarted(() => CurrentMissionGuide?.Gate.Started != 0 || _nativeBattleMissionRunning);
            // 개발용일반미션의실제manager1을최초읽기의같은이미지/경로로설치한다. Native로그인의지연파일선택은별도부모에서연결한다.
            MissionFortSourceImage image = fort.SourceImage ?? throw new InvalidOperationException("현재미션의최초요새이미지미연결");
            session.Templates.InstallFile(1, fort.Fort, image.Image, image.FileName, types.Types.Count);
            // 단독 바인딩 Zone을 먼저 설치한다. 조합 검사와 같은 입력(구독자 1·핸들 이름)이며 구독자·flags 0x08·이름을 둔다.
            // 이름·서브 갈고리는 실제 전송이 없어 기록만 하며 포트는 검사와 같은 값으로 둔다.
            var zone = new byte[LocalMissionZone.ZoneHead + LocalMissionZone.ZoneClient];
            zone[14] = 1;
            int zoneSlot = LocalMissionZone.ZoneHead;
            zone[zoneSlot] = 0;
            // 구독자 DWORD를 little endian으로 쓴다(mySubscriber 기본값 1).
            for (int index = 0; index < 4; ++index)
                zone[zoneSlot + 1 + index] = unchecked((byte)(1u >> (8 * index)));
            byte[] zoneHandle = System.Text.Encoding.Latin1.GetBytes(handle);
            Array.Copy(zoneHandle, 0, zone, zoneSlot + 9, zoneHandle.Length);
            var zoneNames = new List<(uint Subscriber, string Name)>();
            var zonePorts = new List<uint>();
            var zoneAssertions = new List<string>();
            LocalMissionZone.Install(zone, session.PlayerRecords, session.MissionPlayer, new LocalMissionZoneGlobals(),
                new LocalMissionZoneHooks
                {
                    LoginTimeout = () => 30,
                    Seconds = () => 0.0,
                    StoreName = (subscriber, name) => zoneNames.Add((subscriber, name)),
                    Serve = port => zonePorts.Add(port),
                    Assertion = zoneAssertions.Add,
                }, 6799u);
            // CRT 상태 상자는 호스트가 시작 때 reseed한 공유 상자를 세션이 그대로 쓴다. 미션마다 초기화하지 않는다(0.464).
            // SP도 호스트 시작 때 1회 초기화한 공유 저장소를 그대로 쓴다. 미션 시작 때 reseed+재초기화하지 않는다(0.464, 0.463 근본 원인 수정).
            // 시험 전용 시작 Storm Power(--test-start-sp)는 스크립트 시작 자금을 읽은 뒤 로컬 플레이어(1번) 값만 덮어쓴다.
            // 2026-12-22 2.365 DN-COST-1에서 실제 생산 비용 경계를 제품 미션에서 재현하려고 추가했다. 일반 실행에는 이 값이 없다.
            if (_options.TestStartSp is int testStartSp)
                players.Players[1].StormPower = testStartSp;
            // 시험 전용 아군 AI(--test-ally-ai)는 AI 생성 때 읽는다. 2.311에서 추가했다.
            session.TestAllyAi = _options.TestAllyAi;
            // 20차 개선 AI: 시험 전용 전략 판본 고정값과 편집 시험(Test Battle) 여부를 AI 생성 전에 넣는다. 일반 실행에서는 모두 기본값이다. (2026-12-24 CP-AI20)
            session.TestAllyPolicy = _options.TestAllyPolicy;
            session.TestEnemyPolicy = _options.TestEnemyPolicy;
            session.TestPlayActive = _options.TestPlayActive;
            session.AiPolicyEditing = _gameplay.World.Editor != 0 || (CurrentMissionGuide?.Mode ?? 0u) != 0;
            // 플레이어와 동맹의 가산·전략은 스커미시에서도 메인 옵션 난이도를 쓴다(공통 난이도 계약). 2026-12-27 2.487
            session.AllyDifficulty = () => DifficultyRules.CurrentDifficulty(_startup.Configuration);
            // 보유 자금 가산은 플레이어·동맹·적 모두 튜토리얼 1~6에서 뺀다. 2026-12-27 2.488
            session.DifficultyStartMoney = !DifficultyRules.IsTutorialMission(script.Name);
            AddNativeFriendlyStartMoney(players, script);
            session.PrepareAiSettings(players, key => script.Get(key));
            session.StartPlayers(players, handle);
            session.StartPlayerMasks(players);
            // 첫 로그인의 요새 순서를 둔다. 0x5c 순서 수·0x60 풀 예측 커서 쓰기이며 요새 이미지 흐름은 여기서 하지 않는다.
            session.WriteFortOrder(1u);
            // 로컬 1번을 로그인 순서와 같이 올린다. 구독자 1은 Zone 기본 mySubscriber이며 Zone은 위에서 설치한 것을 쓴다.
            // 전송 갈고리는 실제 전송이 없어 기록만 하며 덤프 행을 바꾸지 않는다.
            var sentPlayers = new List<(uint Owner, uint Target)>();
            session.JoinPlayer(1u, 1u, 1u, new PlayerJoinHooks { SendPlayer = (owner, target) => sentPlayers.Add((owner, target)) });
            // 요새 수신 표시를 켠다. 여기서는 실제 이미지·시각 packet을 주고받지 않는다.
            session.WriteFortReceived(1u);
            session.MarkReady(1u);
            var readyPackets = new List<byte[]>();
            session.SendReady(0u, new PlayerReadyHooks { IsBoss = true, Broadcast = readyPackets.Add, Assertion = _ => { } });
            // 월드 적재의 번역 장치가 쓰는 같은 언어표와 You 바이트다.
            string language = _startup.Configuration.Configuration.Get("currentLanguage") ?? "english";
            byte[]? languageBytes = _startup.Files.TryReadAllBytes("d/xlat." + language);
            var table = languageBytes is null ? null : Netstorm.Assets.XlatTable.FromFileBytes(languageBytes);
            byte[] encoded = Netstorm.Core.Original.ExtendedText.EncodeDisplayText(table?.Translate("You") ?? "You");
            var translated = new byte[encoded.Length + 1];
            Array.Copy(encoded, 0, translated, 0, encoded.Length);
            WriteMissionBattleName(session, script);
            // 월드 적재를 세션 공유 저장소로 실행한다. 번역·설정·지형 생성·화신 생성은 실제로 연결하고
            IReadOnlyList<RiftTypeDefinition> worldDefinitions = assets.Definitions;
            // 지형 Pop 공간 등록 장치. SHP 실측 크기로 해시 단계를 정한다(cpppj SquidRenderer::Shapes, 0.466).
            byte[] shpRaw = assets.ShapeImage;
            List<SquidDisplayShape> popShapes = assets.Shapes;
            // 첫 메뉴 전에 준비한 장기 TYPE/Frame/SHP를 미션 공장과 공간 장치도 그대로 빌린다.
            session.BuildTerrainPopDevices(storage.Types, popShapes, storage.FactoryExecutor(), storage.Hash, storage.Spots);
            // 공유 프레임을 쓰는 실제 Game 경로는 FillWorldFrames를 부를 수 없으므로 정의만 먼저 빌린다.
            // 2026-12-10 1.966에서 R6-live4b 회귀 수정용으로 추가했다.
            session.BindWorldTypeDefinitions(worldDefinitions);
            // 요새 객체 적재 장치. 지형 Pop과 같은 해시·spots·표시를 공유한다(cpppj RawCampaignWorldRuntime, 0.467).
            // 공장·실행기 일원화(0.597·0.599): 두 장치의 생성 공장과 건물 공간을 저장소 실행기로 통일한다. 표는 0.596에서 저장소에 넣었다.
            // 건물 공간의 섬 타입은 세션 지형 값으로 맞춘다(HasIsland 판정에 쓴다).
            storage.BuildingSpaceState.IslandType = session.TerrainGlobals.IslandType;
            session.BuildFortObjectDevices(storage.Types, session.WorldFrames, storage.FactoryExecutor(), storage.BuildingExecutor());
            // R4-2 적재 중 postPop용 섬 후처리 서비스 설치. 호출 연결·깊이 흐름은 0.602~0.604에서 이었다.
            session.BuildIslandPostPopDevices(storage.Types, session.WorldFrames);
            // 월드 그래프 재구성 장치. 같은 해시·spots·프레임 표를 공유한다(cpppj RawCampaignWorldRuntime 65·83행, 0.470).
            session.BuildWorldGraphDevices(storage.Types);
            // R4-2 그래프 per-Pop 번호 부여. 같은 호출의 공간 등록 뒤 영역 무효화·표면 추가와 ResetGraph가 실행된다.
            session.WireTerrainPostPopGraph();
            // R6-G4: 미션 게임 배치 파이프라인 설치. live AI의 배치 판정(MayPlace)이 같은 장기 파이프라인에 닿는다.
            // 근거: AI 배치·선택·스캔·평가 갈고리의 MayPlaceMissionFortGameplay 호출이다. 설치만 하고 풀·난수를 건드리지 않아 시작 덤프에는 닿지 않는다.
            session.BuildMissionFortPlacementDevices(storage.Types, worldDefinitions, popShapes);
            // 같은 Player·공통 Pop·프로세스에 실제 사제/보호막 후처리를 등록한다.
            if (_missionAudio is null) throw new InvalidOperationException("미션의 실제 장기 WorldAudio 미설치");
            session.BuildPriestWorldDevices(MakeNativePriestEffects(_missionAudio, session));
            // 건설 진행음도 같은 미션의 Sound47을 빌리므로 음향/사제 장치 설치 뒤 표시 장치를 조립한다.
            pendingBurning = new HostMissionBurning(session, _startup, _driver.Screen, storage.Types, worldDefinitions, popShapes, shpRaw, _missionAudio, ColorSortInput.OwnerTables);
            // 연구/기술 표시도 같은 실제 내용물·SP·Player Deck과 현재 Gump/입력 장치를 사용한다.
            var productionUi = (_mainMenu ?? throw new InvalidOperationException("미션 생산의 실제 Gump 소유자 미연결")).Tree;
            session.BuildProductionWorldDevices(new()
            {
                CarrierContent = _missionAudio.CarrierContentHooks(session),
                ConfigInt = key => _startup.Configuration.GetInt(key),
                Gump = id => id < productionUi.Create.Entries.Length ? productionUi.Create.Entries[id]
                    : throw new ArgumentOutOfRangeException(nameof(id), "생산 Gump 등록ID 물리 범위"),
                Handle = (token, ev, first, second) =>
                {
                    _ = (productionUi.EventHooks.Handle ?? throw new InvalidOperationException("생산 실제 Gump 가상 처리 미연결"))(token, ev, first, second);
                },
                Command = (code, first, second) => _driver.Input.PushCommand(code, unchecked((int)first), unchecked((int)second)),
                Log = (kind, text) => ErrorLog.Note($"미션 생산 종류{kind}: {text}"),
                CancelCursor = session.CancelCursor,
                PriestTaken = NativePriestTakenNoticeHooks(_missionAudio),
                // 연구 요청(채널9)도 같은 미션 요청 경로로 보낸다. 없으면 연구 시설의 요청이 명시 실패했다. (2026-12-19 2.287)
                Send = (target, packet) => _ = session.SendMissionRequest(unchecked((int)target), packet.ToArray()),
            });
            // 크랩 수신도 같은 실제 내용물 Form과 전역 우선순위1 음향을 빌린다.
            HostMissionAudio stealAudio = _missionAudio;
            session.BuildCarrierStealReceiveWorldDevices(() => { _ = stealAudio.PlayAmbient("crabSteal.wav", 0, 0, 0, 1, 0); });
            // R6 나머지 조각: 회수 수신 장치를 실제 장기 전역·보상·수송에 잇는다. 송신은 호출 시점에 조회한다.
            // 근거: cpppj RawCampaignSession.cpp ConnectMotion의 salvage.send 호출 시점 조회(CP1467)와 원문 44c2f0 환불·4436f0 수신 순서다.
            session.BuildProductSalvageCommandWorldDevices(storage.Types, ShowNativeConstructionTell);
            // RU-3b Root와 메시지 공장과 바깥 UI 장치를 실제 미션 Root가 만들고 소유한다. 생산 공장은 위 세션 장치, 채팅 공장은 메뉴 경로로 이미 소유한다.
            // 근거: 0.987. 미션 진입 경로에서 NSInfo 창 생성과 메시지 공장 공유를 집중 검사로 확인한다.
            HostRootFactorySet rootFactories = EnsureRootFactories(storage);
            // 요새의 비행 생산 시설도 적재 중 실제 PostPop을 호출하므로 수신/공장 부모를 먼저 공개한다.
            // RU-2 나머지: 고정 26F가 Root 공급값으로 실제 수신을 마친다.
            // 근거: cpppj RawCampaignSession.cpp 5325~5562행의 ReceiveFixedGameplayPacket과 CampaignClientServices 112·114·190행의 names/screenSize 공급.
            // 언어/이름은 같은 실제 설정 owner, 화면은 같은 실제 Screen, Tell/Log/명령은 같은 실제 로그·입력 owner를 빌린다.
            // FormPacket은 같은 세션 수명 동안 실제 바이트를 보관한다.
            {
                string rootLanguage = _startup.Configuration.Configuration.Get("currentLanguage") ?? "english";
                var rootNames = new RawSquidName(session.Pool, storage.Types, new SquidNameHooks
                {
                    Language = () => ClientSurfaceGlobals.RootLanguageNumber(rootLanguage),
                    Translate = bytes => Encoding.Latin1.GetBytes(TranslateNativeChatText(ExtendedText.DecodeDisplayText(bytes.Span))),
                    Substitute = bytes => ExtendedText.EncodeDisplayText(_startup.Configuration.SubstituteLocal(ExtendedText.DecodeDisplayText(bytes.Span))),
                    // 신전·워크샾처럼 레벨이 붙는 이름은 현재 가상 레벨을 읽는다. 2026-12-19 2.310: 없어서 AI 사제 이동의 이름 기록에서 종료했다.
                    Level = sid => new NativeFortSaveVirtual(_surfaceGlobals).Level(unchecked((uint)sid)),
                });
                var formPackets = new List<byte[]>();
                session.BindSquidPacketDevices(storage, rootNames, new HostSquidPacketEffects
                {
                    Tell = bytes => ShowNativeConstructionTell(System.Text.Encoding.Latin1.GetString(bytes.Span)),
                    Log = (level, text) => ErrorLog.Note($"원본 로그 {level}: {text}"),
                    Command = (code, first, second) => _driver.Input.PushCommand(code, unchecked((int)first), unchecked((int)second)),
                    ScreenSize = () => ClientSurfaceGlobals.RootScreenSize(_driver.Screen),
                    FormPacket = buffer => formPackets.Add(buffer.ToArray()),
                    ConstructionMoney = (player, notice) => ClientConstructionPacketSender.SendMoney(_gameplay, _surfaceGlobals, _connections, player, notice),
                    ConstructionFinancial = NativeConstructionFinancial(),
                    // WP-4a 파생 수신·변경·원격 삭제는 같은 Host의 전체 가상 삭제 분배로 보낸다. 일반 삭제 Pre/Post로 대신하지 않는다.
                    // 근거: cpppj RawCampaignSession.cpp의 고정 수신 2d/2e/65·53h·62h와 개발자 destroy·간헐천 채집 삭제가 같은 세션 분배를 쓴다.
                    // 호출 시점에 WP-3 분배가 설치되어 있으므로 지연 조회로 잇는다.
                    VirtualDestroy = (sid, flags) => session.DestroyWorldObject(sid, flags),
                    // 실제 채취 통지가 기존 간헐천 본체의 위치 음향까지 도달하도록 연결한다.
                    PlayAtFile = (x, y, name, flags) => stealAudio.PlayEffectAt(x, y, name, flags),
                });
            }
            // 지형 바인딩 조립. 세션 저장소를 묶고 생성 입력을 바인딩한다. 지형 진단 저널은 빈 기록기로 둔다.
            session.TerrainDiagnostics.Context = _ => { };
            session.TerrainDiagnostics.Stamp = _ => { };
            var terrainBinding = session.BuildTerrainBinding(storage.Types, session.TerrainDiagnostics, new IslandRuntimeHooks
            {
                SetResidenceOwner = session.SetFortObjectOwner, // 현재 실제 거주 구역도 같은 가상 Owner 분배기를 사용한다.
                Assertion = RecordIslandAssertion, // 원본처럼 기록만 남기고 계속한다. 지도 가장자리에 닿은 시작 섬에서 실제로 온다. (2027-01-02 2.529)
            });
            // 농지 군집 배치 실결선. Generate 현장의 빈 place를 실제 파이프라인·단일·군집으로 잇는다.
            // 근거: cpppj RawCampaignSession.cpp 1826~1858행과 RawNormalTerrainWorldBinding.cpp 36~40행이다. (2026-11-18 0.614)
            session.BuildFarmPlacementDevices(storage.Types, worldDefinitions, popShapes);
            // 지역 칠하기·소유권 투표 실결선. 요새 적재 중 신전 배치가 투표·도장을 일으킨다.
            // 근거: cpppj RawCampaignSession.cpp 1266~1267행의 ownership 조립이다. (2026-11-18 0.619)
            session.BuildRegionOwnershipDevices(storage.Types, () =>
            {
                int mode = 1;
                _startup.Configuration.ReadInt("theammode", ref mode);
                return unchecked((uint)mode);
            });
            _missionAudio?.BindTempleImpact(session, worldDefinitions); // 신전이 놓일 때의 소리. 2026-12-27 2.485 DN-EXP-S-07
            session.BindRegionProductionRefresh(RefreshNativeProduction); // 신전 사건 뒤 현재 덱을 원본 사건으로 갱신한다. 2026-12-25 2.468
            // 요새의 buried도 최초 적재 때 같은 장기 몸체로 두 정기를 예약한다.
            // 보상 선택은 현재 로딩 깊이 관문이 막으며 장치를 적재 뒤에 공개하지 않는다.
            session.BuildGemRewardWorldDevices(_surfaceGlobals.Construction);
            // 사제 배치 준비는 요새 적재와 스커미시 섬 생성 뒤에 같은 본체를 쓴다.
            void PreparePriests() => session.PrepareMissionFortPriests(_surfaceGlobals, count =>
                    {
                        // 원문 번역·서식 뒤 설정을 쓰며 키가 없으면 영어 원문을 그대로 쓴다.
                        string format = table?.Translate("%d Priest%s") ?? "%d Priest%s";
                        string text = format.Replace("%d", count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Replace("%s", count == 1 ? "" : "s");
                        _startup.Configuration.Set("global.priests", text); // 설정에는 화면 바이트가 아닌 원래 글자를 둔다. Latin1로 옮기면 한글이 ?가 됐다. 2026-12-27 2.485
                    },
                    refreshProduction: null,
                    log: (kind, text) => ErrorLog.Note($"미션 사제 배치 종류{kind}: {text}"));
            var worldOrder = new List<string>();
            // 카메라 초기 위치는 요새 적재와 스커미시 섬 생성 뒤에 같은 본체를 쓴다.
            void ResetWorldCamera()
            {
                        worldOrder.Add("camera");
                        // R5-4c 미션 입장 카메라 고향. 같은 저장소·화면·소유자로 내 사제·월드 가운데를 목표로 둔다. 즉시 뒤집기는 매 프레임 제품 루프가 수행한다.
                        // 근거: cpppj ClientRendererFrame.cpp의 ResetCamera 결선이다. 시작 덤프에는 닿지 않는다.
                        session.ResetMissionCamera(new CameraHomeState
                        {
                            LocalPlayer = session.MissionPlayer.BattleOwner,
                            Fort = storage.OwnerMode.Fort,
                            Battle = storage.OwnerMode.Battle,
                            Challenge = storage.OwnerMode.Challenge,
                            Width = _driver.Screen.Width,
                            Height = _driver.Screen.Height,
                            WorldWidth = session.Gameplay.Camera.Target.Limits[0],
                            WorldHeight = session.Gameplay.Camera.Target.Limits[1],
                        }, storage.Types, _driver.Screen.Width, _driver.Screen.Height);
                    }
            RawCampaignWorldLoad worldLoad = session.BuildWorldLoad(
                new IslandRuntimeHooks
                {
                    SetResidenceOwner = session.SetFortObjectOwner, // 현재 실제 거주 구역도 같은 가상 Owner 분배기를 사용한다.
                    Assertion = RecordIslandAssertion, // 원본처럼 기록만 남기고 계속한다. 지도 가장자리에 닿은 시작 섬에서 실제로 온다. (2027-01-02 2.529)
                },
                new FortWorldLoadHooks
                {
                    TemplatePresent = session.Templates.HasManager,
                    Territory = slot =>
                    {
                        worldOrder.Add($"territory:{slot}");
                        // 실제 요새 Territory 120바이트를 읽는다. 섹션이 없으면 누락으로 거부한다.
                        return session.Templates.SelectTerritory(slot);
                    },
                    CurrentTemplate = session.Templates.Template,
                    Assertion = _ => throw new InvalidOperationException("시작 흐름의 Territory 진단은 원본 분류와 불일치한다"),
                    LoadingDepthChanged = _ => throw new InvalidOperationException("시작 흐름은 깊이 효과를 요청하지 않는다"),
                    BuilderAssertion = _ => throw new InvalidOperationException("시작 흐름의 빌더 진단은 원본 분류와 불일치한다"),
                    Generate = (_, _) => { },
                    Objects = (fortTemplate, slot) =>
                    {
                        worldOrder.Add($"fortObjects:{slot}");
                        // 실제 요새 객체 적재 live 연결. Terrain·Money·Meta와 같은 풀·깊이로 둔다(0.467).
                        session.LoadFortObjects(fortTemplate, slot);
                    },
                    Money = (_, _) => { },
                    Badges = (_, _) => { },
                    Technology = (_, _) => { },
                    PopulateIsland = (_, _) => { },
                    RebuildGraph = mode => session.RebuildWorldGraph(mode),
                },
                storage.Types,
                // 화신 생성·소유자·찾기의 실제 장치 연결(0.475).
                session.BuildPlayerWorldHooks(),
                new CampaignWorldLoadHooks
                {
                    TranslateYou = () =>
                    {
                        worldOrder.Add("translate");
                        return translated;
                    },
                    SetConfig = HostSession.BuildSetConfigHook(_startup.Configuration),
                    RefreshWindowTitle = () => worldOrder.Add("title"),
                    BuilderAssertion = assertion => worldOrder.Add($"builderDiag:{assertion}"),
                    Generate = (state, region) =>
                    {
                        worldOrder.Add($"generate:{region}");
                        // 실제 지형 생성과 농지 군집 배치 실결선. 빈 place 대신 세션 군집을 실행한다.
                        terrainBinding.GenerateOriginal(state.Owner, state.Bounds, region, session.Game, session.TerrainCrt, session.BuildTerrainStampHooks(storage.Types), (area, farmRegion, quantity) => session.PlaceFarm(area, farmRegion, quantity));
                    },
                    CurrentTemplate = slot =>
                    {
                        worldOrder.Add($"template:{slot}");
                        return session.Templates.Template(slot);
                    },
                    Objects = (fortTemplate, slot) =>
                    {
                        worldOrder.Add($"objects:{slot}");
                        // 실제 요새 객체 적재 live 연결. 캠페인 부모가 부르는 같은 FortTemplate·칸 경로다(0.467).
                        session.LoadFortObjects(fortTemplate, slot);
                    },
                    RebuildGraph = graph =>
                    {
                        worldOrder.Add($"graph:{graph}");
                        // 실제 그래프 재구성 live 연결. territory 갈고리와 같은 세션 엔진을 공유한다(0.470).
                        session.RebuildWorldGraph(graph);
                    },
                    ResetCamera = ResetWorldCamera,
                    PreparePriests = PreparePriests,
                });
            // 요새의 장기 후처리도 적재 중 현재 Session을 조회하므로 실제 준비 Runtime을 먼저 공개한다.
            // NativeLoaded는 변경하지 않으며 실패 시 기존 catch가 프로세스·장치·대여를 순서대로 회수한다.
            pendingRuntime = HostMissionRuntime.CreatePrepared(session, storage, pendingSurface, pendingBurning!, _missionAudio!, _mainMenu!, productionUi, _nativeChatWindows ?? throw new InvalidOperationException("미션 채팅의 실제 공장 없음"), rootFactories);
            pendingSurface = null;
            // 원문 Session 적재 초기와 같은 전체 Native World 가상 삭제 분배를 먼저 설치한다. 로컬 시작 기술 초기화(기존 내용물 삭제)와 뒤의 모든 내용물 후처리가 같은 분배를 쓴다. (2026-12-18 2.273)
            session.BuildWorldDeletionRootDevices();
            // 저장된 다이스·제단과 내용물이 최초 적재에서도 같은 실제 후처리를 쓰도록 월드 적재 전에 의식 장치를 연결한다.
            // 근거: cpppj RawCampaignSession::Load의 ConnectMotion/ConnectRitual 뒤 runtime->Load 순서다.
            BindNativeDaisSessionEntryPoints(session, _missionAudio ?? throw new InvalidOperationException("미션 Dais 진입점의 실제 장기 음향 미설치"), _menuInput ?? throw new InvalidOperationException("미션 Dais 진입점의 실제 메뉴 입력 미설치"), worldDefinitions);
            // 적재 중 내용물 통지는 pin 없이 진행한다. 본체 설치 뒤 Runtime이 pin을 넘겨받는다.
            // 근거: 세션 `WorldLoadBypassesContentPin`(H-3a2).
            session.WorldLoadBypassesContentPin = true;
            try
            {
                session.ApplyMissionBattleOptions(); // 원문은 로그인에서 받은 전투 옵션을 월드 적재보다 먼저 적용한다. 2026-12-25 2.468
                worldLoad.Load();
                // 스커미시는 빈 미션 fort를 적재한 뒤 참가자 섬을 LAN 규칙으로 만든다(2026-12-19 2.320).
                if (SkirmishPlanFor(script) is { } skirmish)
                {
                    session.BuildSkirmishWorld(_surfaceGlobals, skirmish, types, _stateResources.FortTypeConversion, (kind, text) => WriteNativeDiagnosticLog(unchecked((int)kind), text));
                    PreparePriests();
                    ResetWorldCamera();
                }
            }
            finally
            {
                session.WorldLoadBypassesContentPin = false;
            }
            // 원문 Session::Load 완료와 같은 생산 유지·갱신 관문을 공개한다. (2026-12-18 2.273)
            session.CompleteMissionWorldLoad();
            session.StartPlayerSp(players); // 원문은 월드 적재 뒤 로그인 패킷과 MissionStart에서 SP를 쓴다. 2026-12-25 2.468
            // 원문은 로그인 접속(Connected)의 UI 모드 통지가 시작 기술보다 먼저 와서, 이미 있는 생산창의 다리·지원 격자가
            // 현재 기술 내용물과 양식으로 이어진다. 같은 통지를 같은 자리에서 보내 SID 배정 순서를 맞춘다. 2026-12-25 2.468
            if (_missionProduction is { RootToken: not 0 }) ApplyNativeHudMode(1);
            // 원문 MissionStart처럼 로컬 기술을 비우고 대본 시작 기술 내용물을 실제 Player에 추가한다. AI 생성보다 먼저 실행해 원문 SID 순서를 유지한다. (2026-12-18 2.273)
            session.StartLocalPlayerTechnology(players, types);
            // 미션 시작의 AI 생성 시 난이도 옵션을 읽어 적 AI에만 적용한다. 0.641에서 옵션을 연결했다.
            // 2026-12-22 2.356에서 해금 상태를 반영한 현재 난이도와 스커미시 AI별 선택 난이도를 분리했다.
            AiDifficultyLevel difficulty = DifficultyRules.CurrentDifficulty(_startup.Configuration);
            session.CreateMissionAiBrains(
                players, types, worldDefinitions,
                () => System.Text.Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(_startup.Configuration.PathSpec("defaultAiName"))),
                destroyTemple: session.BuildAiTempleDestroy(),
                difficulty: (owner, settings) => SkirmishDifficulty(script, owner) is { } skirmishLevel
                    ? (uint)skirmishLevel
                    : session.ResolveMissionAiDifficulty(difficulty, owner, settings));
            // R6-G1: AI 세션 진입점 6종을 실제 Game 장치에 잇는다. 개발용 직접 진입 경로도 같은 제품 결선을 공유한다.
            BindNativeAiSessionEntryPoints(session, _missionAudio ?? throw new InvalidOperationException("미션 AI 진입점의 실제 장기 음향 미설치"));
            // WP-2 제품 Root의 전체 Path/Start/Motion 설치. R6-G4에서 Dude 대피 결선으로 실제 정지/도착·음향·밀어내기를 함께 잇는다.
            // 입력·포획 갈고리는 명시 거부하며 미션 진입·대기 덤프에는 닿지 않는다.
            // 근거: cpppj RawCampaignSession.cpp 3806~3807행의 anchorState와 3929행의 motion 조립이다.
            // R6-G4: 주변 Dude 대피의 실제 속도·정지/도착·음향·밀어내기를 같은 로컬 경로에 잇는다. 일반 전투 Motion 모듈과 같은 결선이다.
            // 근거: cpppj CampaignClientServices.cpp 317행의 motion path stepSound와 RawCampaignSession.cpp 3939행 ConnectRitual 전 motion 조립이다.
            session.BuildDudeNoticeWorldDevices(worldDefinitions);
            (_missionAudio ?? throw new InvalidOperationException("미션 Dude 이동 소리의 실제 장기 음향 미설치")).BindDudeMotion(session, worldDefinitions);
            // 일반 미션의 운반체 도착도 같은 현재 Motion과 공간의 회피를 사용한다.
            session.BuildCarrierEscapeWorldDevices();
            // R6 나머지 조각: 이동 수신 장치를 실제 선택·경로·수송에 잇는다. 송신은 호출 시점에 조회한다.
            // 근거: cpppj RawCampaignSession.cpp ConnectMotion의 이동 send 호출 시점 조회(CP1467)와 원문 428570 수신 순서다.
            session.BuildProductCarrierMoveWorldDevices(storage.Types);
            // R6 나머지 조각: 운반체 집기(0x4f 포획) 수신을 실제 내용물 생성·삭제·입력 큐에 잇는다.
            // 근거: cpppj RawCampaignSession.cpp ConnectMotion 뒤 집기 결선과 원문 426520 수신 순서다. (2026-12-17 2.215)
            session.BuildCarrierPickupWorldDevices(_surfaceGlobals.Construction, _driver.Input);
            // R6-G4: 미션 경로의 실제 건설 본체(보상·에너지·총표적·취소·배치·통지·확정·요청·명령·운반) 설치. live AI 배치가 로컬 건설 본체에 닿는다.
            // 근거: 일반 전투 CarrierDrop 모듈과 Devastation 비행 기반의 같은 설치 순서다. 설치만 하고 풀·난수를 건드리지 않아 시작 덤프에는 닿지 않는다.
            session.BuildGunTargetWorldDevices(worldDefinitions);
            // 생산 시설이 만드는 비행체의 피격·낙하도 Editor와 같은 실제 피해 부모를 빌린다.
            session.BuildDudeSpawnTaskDevices();
            session.BuildGunImpactDevices();
            session.BindNativeDamageableWorld();
            session.BuildDamageOwnerWorldDevices(WriteNativeDiagnosticLog);
            session.BuildPriestDamageWorldDevices();
            BindNativeGeneralDamageWorld(session);
            // R6 나머지 조각: 운반물 투하(0x50 수확·내려놓기) 수신에 필요한 공통 객체 명령과 Drop 좌표를 실제 배치·손상 본체에 잇는다.
            // 근거: cpppj RawCampaignSession.cpp ConnectCarrierDrop와 원문 444bc0 수신 순서다. (2026-12-17 2.215)
            session.BuildObjectCommandWorldDevices();
            BindNativeVortexWorld(session);
            session.BuildCarrierDropPointWorldDevices(_surfaceGlobals.Construction);
            // 요새의 생산 시설이 첫 프레임에 만드는 비행체도 현재 전체 후처리와 음향을 사용한다.
            stealAudio.BindFlyerWorld(session, () => _clientClock.Clock.IsPaused());
            session.BuildConstructionFailureWorldDevices(_surfaceGlobals.Construction);
            session.BuildConstructionPlaceWorldDevices(_surfaceGlobals.Construction, NativeConstructionFinancial());
            session.BuildConstructionNoticeWorldDevices(_surfaceGlobals.Construction, () => NativeRenderer.InvalidateAll());
            ClientConstructionGlobals replayOwner = _surfaceGlobals.Construction;
            session.BuildConstructionConfirmWorldDevices(replayOwner, replayOwner.ReplayEffects(
                (x, y) => { float limit = _gameplay.WorldCells.Value; return 0f < x && x < limit && 0f < y && y < limit; },
                null));
            session.BuildConstructionRequestWorldDevices(_surfaceGlobals.Construction);
            session.BuildConstructionCommandWorldDevices();
            // R6-G4: 건설 운반 Builder 설치. live AI 사제 이동의 운반 본체가 실제 경로에 닿는다.
            // 근거: 일반 전투 Builder 모듈과 같은 설치 순서다. 에너지는 같은 Native 공급 본체로 먼저 잇는다.
            session.BuildNativeEnergyWorldDevices(worldDefinitions);
            session.BuildConstructionBuilderWorldDevices(_surfaceGlobals.Construction, worldDefinitions);
            // R6 나머지 조각: 사제 기도(0x6d) 수신을 실제 기도·이동·내용물·의식 예약 본체에 잇는다.
            // 근거: cpppj RawCampaignSession.cpp ConnectPriestPrayer와 원문 493f80 수신 순서다. (2026-12-17 2.216)
            session.InstallNativePriestPrayerDevices(worldDefinitions, _surfaceGlobals.Construction);
            // WP-3 MetaZone 전체 Native World 자산 가상 삭제 분배는 Runtime 공개 직후로 옮겨 설치했다. (2026-12-18 2.273)
            // R6 나머지 조각: 0x61 애시드 포획을 실제 Dissolve 입자·가상 삭제·위치 음향에 잇는다.
            // 근거: cpppj RawCampaignSession.cpp ConnectAcidZap의 최초61h 수신 전 결선이다. (2026-12-17 2.221)
            BindNativeAcidZapWorld(session);
            BindNativeBridgeDecay(session, pendingBurning ?? throw new InvalidOperationException("다리 붕괴의 실제 입자 시각 미설치"));
            // R6 나머지 조각: 운반물 투하(0x50) 요청·수신 본체를 실제 입력·선택·회피 장치에 잇는다.
            // 근거: cpppj RawCampaignSession.cpp ConnectCarrierDrop와 RawCampaignCarrierDrop 부모 결선이다. (2026-12-17 2.215)
            session.BuildCarrierDropWorldDevices(NativeCarrierDropPresentation(session));
            // R6 나머지 조각: Devastation 주문·상태·소환·트리즌·힐·피해·Meltdown을 실제 제품 미션 세션에 잇는다.
            // 근거: cpppj RawCampaignSession.cpp의 Devastation 준비 순서와 고정 주문 수신 0x41e320·0x41e860·0x420bf0·0x4205f0·0x4207a0이다. (2026-12-17 2.218)
            BindNativeDevastationWorld(session);
            // R4-2b: 실제 GunProcess 애니메이션·투사체·빔·피해 장치가 준비된 뒤 전투 공장을 같은 세션에 결선한다.
            stealAudio.BindArcherCombatWorld(session, worldDefinitions);
            // R6 나머지 조각: 동맹·커서(마나·사정거리)·로컬/월드 간헐천·다리 사건·Kernel을 실제 제품 미션 세션에 잇는다.
            // 근거: cpppj RawCampaignSession.cpp ConnectCarrierDrop 앞 동맹/커서/간헐천 설치와 ConnectBuilding·최종 Regular 위치다. (2026-12-17 2.217)
            HostWarningMessages missionWarnings = _nativeWarnings ?? throw new InvalidOperationException("미션 동맹 상태의 실제 메시지 UI 미설치");
            session.InstallNativeAllianceDevices(
                _chatWindowGlobals.Ignored.Contains, ShowNativeConstructionTell,
                packet => _surfaceGlobals.Storage.BroadcastAssetPacket(packet.ToArray()),
                (kind, owner, target) => missionWarnings.BattleStatus(unchecked((int)kind), unchecked((int)owner), unchecked((int)target)));
            session.BuildCursorManaWorldDevices();
            session.BuildCursorRangeWorldDevices((color, text) => WriteNativeDiagnosticLog(unchecked((int)color), text));
            session.BuildLocalGeyserWorldDevices(_surfaceGlobals.Construction, ReadNativeGeyserConfig, _surfaceGlobals.WallSeconds);
            session.BuildWorldGeyserWorldDevices(new()
            {
                ConfigInt = ReadNativeGeyserConfig, WallSeconds = _surfaceGlobals.WallSeconds,
                Demo = () => CurrentMissionGuide?.Gate.Demo ?? 0, Log = text => WriteNativeDiagnosticLog(0x1d, text),
                SkirmishPlayers = () => (uint)(SkirmishPlanFor(script)?.Islands.Count ?? 0),
            });
            session.BuildBridgeEventWorldDevices();
            session.BuildKernelWorldDevices(WriteNativeDiagnosticLog);
            // AI·메뉴의 시설 업그레이드 요청(58h) 본체를 잇는다. 본체가 없으면 AI 시설 생산에서 게임이 종료됐다.
            // 송신은 AI 이동·회수와 같은 미션 요청 경로를 쓴다. (2026-12-19 2.287)
            // 근거: cpppj RawCampaignSession.cpp 3181~3184행 FactoryUpgradeCommandHooks 조립이다. (2026-12-19 2.285)
            session.BuildFactoryUpgradeCommandWorldDevices(new()
            {
                Send = (target, packet) => _ = session.SendMissionRequest(unchecked((int)target), packet.ToArray()),
                Broadcast = packet => _surfaceGlobals.Storage.BroadcastAssetPacket(packet.ToArray()),
                Log = (kind, text) => ErrorLog.Note($"미션 업그레이드 요청 종류{kind}: {text}"),
            });
        // R5-1 미션 카메라 장치 조립. 실제 화면 이동·dirty·다시 그리기를 제품 장치에 잇는다.
        // 근거: cpppj UberGumpCamera.cpp의 CommitCameraNow·ApplyCameraFrame 결선이다. 시작 덤프에는 닿지 않는다.
        BindMissionCameraDevices(session);
        // R5-2d3 미션 월드 수집 장치 조립. 같은 저장소·화면 크기로 타일·객체 수집기를 묶는다. 수집은 참조만 빌려 적재 뒤에도 같은 장치를 쓴다.
        // 근거: cpppj ClientRendererFrame.cpp의 Collect가 같은 Pool/해시/타입/셰이프로 수집기를 다시 만드는 결선이다. 시작 덤프에는 닿지 않는다.
        session.BuildWorldDrawingDevices(storage.Hash, storage.Pool, storage.Types, storage.Shapes, NativeMapView, _driver.Screen.Width, _driver.Screen.Height);
        // R5-3c3 미션 월드 프레임 구동 장치. 앞단·구름·SHP·타일 모드를 묶으며 수집기는 위 세션 조립을 쓴다.
        // 근거: cpppj ClientRendererFrame의 수집기 재생성과 DrawEntry 표시기 소유다. 시작 덤프에는 닿지 않는다.
        BindMissionWorldDrawing(shpRaw, session, worldDefinitions);
        // R5-4b 미션 HUD 구분선·도크 배치. 실제 지도 영역을 트리에 기록하며 메뉴·패널은 손대지 않는다.
        // 근거: cpppj HudDock.cpp의 kMoved 배치와 UberRootGump.Construct의 구분선 기본 배치다.
        EnsureMissionHudDividers();
        // R5-4c2 미션 생산 덱 틀 부착. 예산 HELP와 생산창 HELP로 DN-MP-01 우클릭 메뉴를 검증한다. 내용물·동기화 본체는 R6/R11이다.
        // 근거: cpppj RawProductionControls.cpp 184~186행과 UberRootGump.cpp 86행이다. 시작 덤프에는 닿지 않는다.
        EnsureMissionProductionDeck();
        // R5-4c3 미션 미니맵 부착. 왼쪽 아래 80×75에 현재 지형을 갱신해 그린다.
        // 근거: cpppj RawMinimapControls.cpp의 Open 뒤 80×75 부착과 HudDock.cpp의 왼쪽 아래 도킹이다. 시작 덤프에는 닿지 않는다.
        BuildNativeKeepIsland(session, script); // 21차 캠페인의 시작 배치다. 장치를 모두 설치한 뒤, 미니맵을 처음 그리기 전에 놓는다. 2026-12-29 DN-KYIS-02
        NativeMinimap.BindStorageExecutors();
        minimapBound = true;
        // 같은 세션이 별도로 보유한 지형·Player의 공간 변경도 같은 미니맵 큐로 보낸다.
        session.BindMinimapNotifications(NativeMinimap);
        EnsureMissionMinimap();
            // 실제 구분선의 오른쪽 아래에 채팅창을 부착한다. 채팅 입력도 같은 부모를 사용한다.
            // 근거: UberRootGump의 세로·채팅 구분선 slave와 HudDock의 크기 및 위치 계산이다.
            AttachMissionChat();
            // 단일 미션의 첫 지역(+0x78)은 소용돌이→섬 소유자→첫 지역 사슬이 적재 중 기록한다(R6: 신전 Pop·postPop 표시와 함께).
            // 전투섬 배정 region 갈고리는 MP 전투 경로의 makeBattleIsland에서만 쓰므로 시작 흐름에서 직접 기록하지 않는다(0.477 정정).
            _missionRuntime = pendingRuntime;
            pendingRuntime = null;
            _missionSession = session;
            _missionBurning = pendingBurning;
            return session;
        }
        catch
        {
            // 미완성 미션의 객체 출력 참조가 세션 반납 뒤 남지 않게 한다.
            _worldSprites = null; _worldSpriteState = null;
            // 이번 시작이 설치한 알림만 세션 물리보다 먼저 반납한다.
            if (minimapBound) NativeMinimap.UnbindWorld();
            // 적재 중 예외에서도 같은 Host 프로세스를 장치보다 먼저 반납한다.
            session?.ReleasePlayerRecordViews();
            pendingBurning?.Dispose();
            pendingRuntime?.Dispose();
            pendingSurface?.Dispose();
            throw;
        }
    }

    /// <summary>ui-script의 "이름,인자" 미션 제어 명령을 실제 문자열 고리와 입력 큐에 예약한다.</summary>
    /// <param name="command">원문 미션 제어 명령 문자열이다.</param>
    /// <remarks>2026-12-19 2.284에서 메뉴 경로 미션 진입을 자동 검증하려고 추가했다.</remarks>
    private void QueueNativeScriptStep(string command)
    {
        int comma = command.IndexOf(',');
        string name = comma < 0 ? command : command[..comma];
        string argument = comma < 0 ? "" : command[(comma + 1)..];
        var menu = _menuInput ?? throw new InvalidOperationException("ui-script 명령의 메뉴 입력 미연결");
        // 검사 전용 로컬 검색 진입이다. cpppj app/main.cpp의 CLI ui-script `test-local-server-search local`과 같이 일반 Fort State4/6에서
        // 원본 로컬 서버 선택 요청(next19·+0x40 0·+0x44 0xffffffff)만 예약하고 이후 발견·서버 실행·로그인은 실제 State34~38에 맡긴다.
        // 2.397 뒤 제품 메뉴는 메타 검색에 닿지 않아 DN-CP1547-1-02·DN-CP1548-1-02 실제 확인에 쓴다. (2026-12-24 2.412)
        if (string.Equals(name, "test-local-server-search", StringComparison.Ordinal))
        {
            if (argument != "local") throw new ArgumentException("로컬 검색 검사는 local 인자만 허용: " + command);
            uint phase = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Phase.Span);
            if (phase is not (4 or 6)) throw new InvalidOperationException("로컬 검색 검사는 일반 Fort State4/6에서만 시작 가능: " + phase);
            RequestNativeLocalServerSelection(fromOptions: true);
            return;
        }
        // 검사 전용: 서버 메뉴 한 쪽을 요청하는 원문 RequestMenu 명령을 넣는다(원본에서도 서버 페이지의 단추로만 온다). 2026-12-25 DN 2.461
        if (name == "test-refresh-players") { _driver.Input.PushCommand(RefreshPlayersCommand, 0, 0); return; }
        if (name == "test-server-menu")
        {
            _driver.Input.PushCommand(RequestMenuCommand, 0, unchecked((int)menu.ScriptStrings.Store(argument)));
            return;
        }
        if (name == "test-keep-island") { TestKeepIsland(argument); return; }
        // StartDemo는 제어 명령 표 밖의 Demo 목록 명령이라 같은 입력 큐에 그 번호로 예약한다. ui-script에서도 쓴다. (2026-12-25 DN 2.468)
        if (name == "StartDemo")
        {
            ScriptCommand.QueueScriptCommand(command, _driver.Input, menu.ScriptStrings, new() { Lookup = _ => StartDemoCommand, Unknown = _ => { } });
            return;
        }
        if (MissionGuideInput.QueueControlAction(name, argument, _driver.Input, menu.ScriptStrings)) return;
        // 미션 제어가 아닌 이름은 대본 본문과 같은 이름표·문자열 고리로 예약한다. (2026-12-25 DN 2.462)
        ScriptCommand.QueueScriptCommand(command, _driver.Input, menu.ScriptStrings, new ScriptCommandHooks
        {
            Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new ArgumentException("지원하지 않는 ui-script 명령: " + command),
        });
    }

    /// <summary>
    /// 스크립트 입력 → 실제 입력 → 연결된 Guide/UI 순으로 처리한다. F11은 전체화면 전환에 쓴다.
    /// </summary>
    /// <param name="gameTime">경과 시각.</param>
    protected override void Update(GameTime gameTime)
    {
        // 이전 프레임의 커서 픽셀을 모든 화면 갱신보다 먼저 되돌린다.
        Netstorm.Client.Automation.ExperienceTrace.Phase("대기");
        BeginNativeSoftwareCursorFrame();
        ApplyNativeThreadPriority();
        try { _driver.BeginFrame(PrepareNativeFrameInput); }
        catch (NativeTitleQuit) { Exit(); return; } // 실제 창 닫기는 State41 후반을 합성하지 않고 프레임워크 정상 종료로 전달한다.
        Netstorm.Client.Automation.ExperienceTrace.Phase("준비");
        PumpKeyboard();
        PumpMouse();
        UpdateNativeInputMethod();
        // 최종 캠페인 엔딩 중에는 월드·메뉴를 갱신하지 않고 그림과 종료 입력만 처리한다. 2.284 DN-END-01이다.
        if (_finalEnding.Active)
        {
            if (RunNativeFinalEndingFrame()) { Exit(); return; }
            base.Update(gameTime);
            return;
        }
        PollNativeTutorialPointer(); // 원문004d65a7: 가장자리 스크롤·포인터 통지보다 먼저 현재 안내에 폴링 사건을 넘긴다. 2026-12-25 2.468
        // AGENTS.md 전체화면 가장자리 스크롤: 실제 포인터를 갱신한 뒤 같은 카메라 목표에 매 프레임 적용한다.
        // 원문은 포인터를 Alt 키 코드로 폴링해 같은 사건으로 화면 이동 여부도 판정한다. 2026-12-27 2.483 DN-EXP-I-02
        InputEvent pointer = Poll(0x120000);
        if (_missionSession is { } edgeMission && !_localState.IsMovieUpdateLocked) PollNativeEdgeScroll(edgeMission, pointer);
        _menuInput?.NotifyPointer(pointer);
        ModsBeforeInput(); // 14차: 사람 입력 뒤에만 모드 명령을 넣는다. 2026-12-25 MOD-4b
        // Pan이 소비한 프레임은 같은 입력 큐를 버리고 일반 명령을 분배하지 않는다.
        if (_driver.ProcessInput(_menuInput?.CameraPanConsumed == true)) { Exit(); return; }
        // SL-7: 영상 갱신 잠금 중에는 설정 저장·주변음·바람·미션 프레임을 건너뛰고 idle·그리기만 실행한다.
        // 근거: cpppj ClientMain.cpp 598행(원문439abe은 Moviegump 소유 0054dc58의 양수만 검사)과 618행(잠금 중 Idle만 계속). 영상 재생(R6) 없이는 잠기지 않는다.
        bool movieLocked = _localState.IsMovieUpdateLocked;
        Netstorm.Client.Automation.ExperienceTrace.Phase("입력");
        ReplaceUnavailableUpscaler(); // 쓸 수 없게 된 업스케일링 저장값을 바로 아래에서 함께 저장한다. 2027-01-01 DN-FSR31-6(2.521)
        if (_startup?.Configuration.Configuration.Changed == true && !movieLocked) _startup.SaveOptions();
        // 원문439ae3: 입력 뒤·주변음 앞에서 현재 World Session의 Login 타이머를 매 프레임 한 번 실행한다.
        // Login이 없는 메타/편집 Session은 아무 것도 하지 않는다. 일반 전투와 미션 Fort 타이머는 각자 준비된 쪽만 돈다.
        if (!movieLocked)
        {
            _missionSession?.RunGeneralBattleLoginTimer();
            RunNativeMissionFortLoginFrameTimer();
        }
        if (_clientClock.Initialized && !movieLocked)
        {
            // 원문439aeb/439af0의주변음→바람은입력/설정저장뒤이며Kernel보다먼저같은난수를소비한다.
            // 같은 장기 바람과 현재 실제 모달/번쩍임도 메뉴에서 진행한다.
            RawAmbientSound.Step(_ambientSound, _gameRandom, new AmbientSoundHooks
            {
                WallSeconds = () => _clientClock.Clock.WallSeconds(_clock.Milliseconds),
                // SL-3c: 미션 음향이 있을 때만 주변음을 실제 재생기에 전달한다. 메뉴에서는 종전처럼 조용하다.
                Sound = (name, loop, volume, pan, priority, limit) => { _missionAudio?.PlayAmbient(name, loop, volume, pan, priority, limit); },
                CurrentDialog = () => _mainMenu?.Tree.LifeState.CurrentDialog ?? 0u,
                Flash = brightness => RequestNativeThunderFlash(brightness),
            });
            _surfaceGlobals.Storage.UpdateAmbientWind(_gameRandom);
            UpdateNativeMonitorTime();
            UpdateNativeWorldScene();
        }
        // 실제 표시가 있으면 메뉴/미션 모두 갱신한다. State 반납 뒤 새 HUD의 crop도 같은 원문 갱신이 처리한다.
        // 근거: cpppj ClientMain.cpp의481320은 영상 잠금만 검사하고 지연 삭제·Idle·Kernel보다 먼저 실행한다.
        if (!movieLocked && _nativeMinimap?.Refresh() == true) _menuDirty = true;
        // 원문439b13/439b18의지연삭제와Idle은현재입력뒤·Kernel준비앞에서실행한다.
        _menuInput?.FinishFrame();
        UpdateNativeEditorIslandWindow();
        Netstorm.Client.Automation.ExperienceTrace.Phase("주변");
        // 원문 메인 메뉴 Idle: 조작이 없으면 자동 데모를 시작한다. 2026-12-23 R7-01
        if (!movieLocked) UpdateNativeAutoDemo();
        // 미션 프레임의 월드·건설 효과(연소 준비·Kernel 정기)는 현재 Runtime pin 안에서 실행한다.
        // 근거: 원문 프레임 처리의 월드 pin 보유다. WP-4d에서 실제 설치했다. 미션 없으면 종전대로 둔다.
        // SL-7: 영상 갱신 잠금 중에는 미션 프레임도 건너뛴다.
        if (_missionSession is { } mission && !movieLocked)
        {
            // cpp처럼 월드 프레임 앞에서 전투 연결의 하트비트와 무응답을 감시한다.
            PollNativeConnectionHealth();
            RunNativeWorldFrame(mission);
        }
        // 메뉴의 번개/장기 프로세스도 같은 원문 Kernel 위치에서 실행한다. Movie 잠금은 그대로 건너뛴다.
        else if (_clientClock.Initialized && !movieLocked) _kernel.RunFrame();
        // 원문 439b34: 월드 프레임 뒤·전투 종료 판정 앞에서 마법 결정·주기 수입·간헐천 보충의 기한을 처리한다. 2026-12-25 DN 2.470
        if (_clientClock.Initialized && !movieLocked) PollNativeBattleResources();
        // 원문 439b39: 전투 중이면 10초마다 재접속 저장을 쓴다. 게임이 정지해 있어도 실제 벽시각으로 센다. 2026-12-25 DN 2.471
        if (!movieLocked) PollNativeReconnectSave();
        // 원문 439b3e: 주기 저장 뒤·시간 안내 앞에서 네트워크 전투의 종료를 판정한다. 2026-12-23 DN 2.394
        if (!movieLocked) PollNativeBattleCompletion();
        // 전투 중 T로 켠 게임 시간 안내를 매 프레임 갱신한다. 근거: cpppj ClientMain.cpp 652행. 2026-12-22 DN-BRKEY-1-02
        if (!movieLocked && _nativeWarnings is not null && _missionSession is not null
            && _surfaceGlobals.Storage.OwnerMode.Battle && _gameplay.ShowGameTime.Value != 0)
            _nativeWarnings.GameTimeStatus();
        bool menuDrew = false;
        Netstorm.Client.Automation.ExperienceTrace.Phase("월드");
        ApplyEnhancedAssets(); // 옵션에서 「향상된 에셋 사용」을 바꿨으면 이번 그리기부터 적용한다. 2026-12-25 DN-ENH-4
        // 튜토리얼 목표 표시: 원본 Frame·Compose 끝의 두 호출과 같은 그리기 전 위치에서 갱신한다.
        UpdateNativeTutorialObjective();
        UpdateKeepIslandStatus(); // 21차 캠페인의 웨이브 표시다. 2026-12-29 DN-KYIS-03
        if (_menuDirty && _gumpDrawing is not null && _startup is not null)
        {
            // R5-4c: 타이틀 화면은 메뉴에서만 그리고 미션에서는 월드·임무 UI만 그린다.
            // 근거: 미션 진입 뒤에도 시작 화면을 다시 그리면 구름·타이틀이 월드를 덮는다. 팔레트 준비는 첫 호출에 끝났다.
            if (_missionSession is null) DrawStartupScreen();
            _gumpDrawing.Draw(); _menuDirty = false; menuDrew = true;
        }
        // DI-1: 미션 중 Root UI(생산·채팅·HUD)도 같은 메뉴 트리의 수집·그리기 경로로 그린다. 메뉴 경로는 바꾸지 않는다.
        // 근거: 미션 Root가 같은 공통 트리에 부착되며(RU-3c) 메뉴 그리기는 트리 수집·정렬·분배를 그대로 쓴다. 전체 화면 대조는 R5 D2에서 한다.
        if (!menuDrew && _missionSession is not null && _gumpDrawing is not null && _startup is not null)
        {
            _gumpDrawing.Draw();
        }
        DrawNativeCursorPreviewAboveUi(); // 포인터가 UI 위면 든 조각이 UI 앞에 보인다. 2026-12-27 2.486 DN-EXP-I-16
        // 원문439b96처럼 현재 그리기 뒤 같은 Chat 입력줄 전환 요청을 한 번 소비한다.
        ConsumeNativeChatInputToggle();
        ModsAfterFrame(); // 14차: 프레임의 최종 상태로 모드 사건을 보낸다. 2026-12-25 MOD-4a
        // 종료 입력 뒤 메뉴로 넘어가기 전까지는 마지막 엔딩 그림을 월드 위에 유지한다. 2.284 DN-END-01이다.
        PresentNativeFinalEnding();
        // 공통 월드와 UI가 모두 그려진 뒤 현재 소프트웨어 커서를 맨 위에 합성한다.
        EndNativeSoftwareCursorFrame();
        SleepNativeFrame();
        // 원문 436532: 그리기 뒤 프레임 끝에서 현재 카메라(배율 포함)를 사본에 옮긴다. 2026-12-27 2.485 DN-EXP-F-03
        _gameplay.Camera.CopyRendererSnapshot();
        // 원문 439c33: 그리기 뒤 프레임 끝에서 전투 의식의 대기 결과를 안내·보상으로 바꾼다. 2026-12-27 2.484 DN-EXP-F-02
        if (_missionSession is { PlayerRecordViewsReleased: false } results && !_nativeLoadingActive && _surfaceGlobals.Storage.OwnerMode.Battle && _menuInput is { } resultMenu)
            results.NotifyPlayerResults(resultMenu.ShowTell);
        Netstorm.Client.Automation.ExperienceTrace.Phase("그리기");
        base.Update(gameTime);
    }

    /// <summary>검정 여백 위에 정수 배율 화면을 그리고 스크립트 관측 단계를 처리한 뒤 프레임 제한을 확인한다.</summary>
    /// <param name="gameTime">경과 시각.</param>
    protected override void Draw(GameTime gameTime)
    {
        PresentNativeMidpoint();
        DrawNativeOutput();
        Netstorm.Client.Automation.ExperienceTrace.Phase("출력");
        _driver.EndFrame();
        if (_driver.ShouldExit(_options.Frames))
        {
            _driver.Finish();
            Exit();
        }
        base.Draw(gameTime);
    }

    /// <summary>논리 화면·중간 프레임을 DX12 또는 MonoGame GL 백버퍼로 그린다. 텍스처 업로드와 스왑체인 소유는 presenter에 맡긴다.</summary>
    /// <param name="source">GL 경로에서 표시할 중간 프레임 Texture2D다. null이면 논리 화면을 쓴다.</param>
    /// <param name="sourceRgba">DX12 경로에서 표시할 RGBA 바이트 배열이다. null이면 논리 화면을 변환한다.</param>
    /// <param name="sourceWidth">DX12 중간 프레임의 원본 폭이다.</param>
    /// <param name="sourceHeight">DX12 중간 프레임의 원본 높이다.</param>
    private void DrawNativeOutput(Texture2D? source = null, byte[]? sourceRgba = null, int sourceWidth = 0, int sourceHeight = 0)
    {
        bool antiAlias = NativeAntiAliasing;
        _temporalPresent = null;
        Netstorm.Client.Display.Screen screen = _driver.Screen;
        Rectangle client = Window.ClientBounds;
        ScreenRect output = OutputRect(client.Width, client.Height);
        // 「향상된 에셋」의 두 배 층은 논리 화면을 그대로 내보낼 때만 쓴다. 2026-12-25 DN-ENH-2
        if (source is null && sourceRgba is null && PresentNativeEnhanced(output, client, antiAlias)) return;
        if (_vulkan is not null || _dx12 is not null)
        {
            // GPU 출력 장치에는 8비트 화면 또는 중간 프레임 RGBA 전체를 직접 올린다. 일반 화면은 재사용 버퍼로 변환한다.
            byte[] pixels;
            int width = screen.Width, height = screen.Height;
            if (sourceRgba is null)
            {
                int bytes = screen.Width * screen.Height * ScreenTextureConverter.BytesPerPixel;
                if (_dx12Rgba is null || _dx12Rgba.Length != bytes) _dx12Rgba = new byte[bytes];
                ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(0, 0, screen.Width, screen.Height), _dx12Rgba);
                pixels = _dx12Rgba;
                PrepareTemporalInputs(pixels, width, height); // 시간 누적으로 확대할 때와 진단을 켰을 때만 계산한다. 2026-12-28 DN-FSR31-3(2.491)
            }
            else
            {
                pixels = sourceRgba; width = sourceWidth; height = sourceHeight;
            }
            if (_vulkan is not null)
            {
                PresentNativeVulkan(pixels, width, height, output, client.Width, client.Height, antiAlias);
                if (_vulkan is not null) return;
            }
            if (_dx12 is not null)
            {
                PresentNativeDx12(pixels, width, height, output, client.Width, client.Height, antiAlias);
                if (_dx12 is not null) return;
            }
            // 장치 손실 복구가 OpenGL로 내려갔으면 현재 설정과 사각형을 다시 읽어 아래 GL 경로로 그린다.
            antiAlias = NativeAntiAliasing;
            output = OutputRect(client.Width, client.Height);
        }
        GraphicsDevice.Clear(Color.Black);
        if (FsrActive || antiAlias)
        {
            // FSR은 논리 화면의 RGBA를 직접 올려 확대한다. 중간 표본은 같은 크기의 보간 결과를 쓴다. 2026-12-19 2.321
            byte[] pixels = source is null ? ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(0, 0, screen.Width, screen.Height))
                : System.Runtime.InteropServices.MemoryMarshal.AsBytes(_frameInterpolation.Midpoint.AsSpan()).ToArray();
            _fsr!.Present(pixels, screen.Width, screen.Height, output, GraphicsDevice.PresentationParameters.BackBufferHeight, antiAlias, FsrActive);
            return;
        }
        if (_batch is not null && _output is not null)
        {
            var destination = new Rectangle(output.Left, output.Top, output.Right - output.Left, output.Bottom - output.Top);
            // 정수 배율은 PointClamp 로 화소를 뭉개지 않는다
            _batch.Begin(samplerState: SamplerState.PointClamp);
            _batch.Draw(source ?? _output.Texture, destination, Color.White);
            _batch.End();
        }
    }

    /// <summary>그리기에 쓰는 정수 맞춤 사각형. 마우스 역변환과 같은 값을 쓴다.</summary>
    /// <param name="clientWidth">클라이언트 폭.</param>
    /// <param name="clientHeight">클라이언트 높이.</param>
    internal ScreenRect OutputRect(int clientWidth, int clientHeight) => FsrActive
        // FSR 출력은 정수 배율이 아니라 화면비를 유지한 가장 큰 사각형이다. 마우스 역변환도 같은 값을 쓴다.
        ? ScreenPresentation.FitScreenPresentation(_driver.Screen.Width, _driver.Screen.Height, Math.Max(1, clientWidth), Math.Max(1, clientHeight))
        : HostPresentation.IntegerFitRect(_driver.Screen.Width, _driver.Screen.Height, Math.Max(1, clientWidth), Math.Max(1, clientHeight));

    /// <summary>마우스 버튼 눌림·뗌을 논리 좌표와 함께 입력 큐에 넣는다. 전체화면에서는 창 밖 커서를 안으로 모은다.</summary>
    private void PumpMouse()
    {
        MouseState current = Mouse.GetState();
        Rectangle client = Window.ClientBounds;
        // 전체화면 커서 제한: 창 밖이면 안쪽 가장자리로 옮긴다
        // 다른 창으로 전환한 동안에는 커서를 돌려준다(cpppj Screen.cpp도 비활성이면 제한을 푼다). 2026-12-27 2.483 DN-EXP-I-06
        if ((_driver.Screen.Flags & ScreenMode.FullScreen) != 0 && IsActive)
        {
            ScreenPoint? confined = HostInputMapper.ConfinePoint(current.X, current.Y,
                Math.Max(1, client.Width), Math.Max(1, client.Height));
            if (confined is not null)
            {
                Mouse.SetPosition(confined.Value.X, confined.Value.Y);
                current = Mouse.GetState();
            }
        }
        ScreenRect output = OutputRect(client.Width, client.Height);
        ScreenPoint logical = ScreenPresentation.MapScreenPresentationPoint(
            new ScreenPoint(current.X, current.Y), output, _driver.Screen.Width, _driver.Screen.Height);
        if (_mouseEvents is { } events)
        {
            // 짧은 클릭도 누름과 뗌을 모두, 누른 순간의 좌표로 넣는다. 2026-12-27 2.483 DN-EXP-I-12
            while (events.TryTake(out var item))
            {
                ScreenPoint at = ScreenPresentation.MapScreenPresentationPoint(new(item.X, item.Y), output, _driver.Screen.Width, _driver.Screen.Height);
                ButtonState now = item.Down ? ButtonState.Pressed : ButtonState.Released, before = item.Down ? ButtonState.Released : ButtonState.Pressed;
                ref bool accepted = ref item.Button == HostMouseButton.Left ? ref _acceptedLeft : ref item.Button == HostMouseButton.Right ? ref _acceptedRight : ref _acceptedMiddle;
                // 게임이 받지 않은 누름의 뗌과 이미 받은 누름의 중복은 건너뛴다.
                if (accepted != item.Down) accepted = FilterButton(now, before, accepted, item.X >= 0 && item.Y >= 0 && item.X < client.Width && item.Y < client.Height, item.Button, at);
            }
            if (!IsActive)
            {
                // 다른 창에서 뗀 버튼은 사건이 오지 않을 수 있으므로 실제로 떼어진 누름을 놓는다.
                if (_acceptedLeft && current.LeftButton == ButtonState.Released) _acceptedLeft = FilterButton(ButtonState.Released, ButtonState.Pressed, true, false, HostMouseButton.Left, logical);
                if (_acceptedRight && current.RightButton == ButtonState.Released) _acceptedRight = FilterButton(ButtonState.Released, ButtonState.Pressed, true, false, HostMouseButton.Right, logical);
                if (_acceptedMiddle && current.MiddleButton == ButtonState.Released) _acceptedMiddle = FilterButton(ButtonState.Released, ButtonState.Pressed, true, false, HostMouseButton.Middle, logical);
            }
            _lastPumpLogical = logical; PumpLongPressFrame(); _previousMouse = current;
            return;
        }
        // 비활성 창이나 클라이언트 영역 밖에서 시작한 누름은 게임 입력이 아니다. 받은 누름의 뗌은 밖에서도 전달한다.
        bool canStart = CanStartPress(current, client);
        _acceptedLeft = FilterButton(current.LeftButton, _previousMouse.LeftButton, _acceptedLeft, canStart, HostMouseButton.Left, logical);
        _acceptedRight = FilterButton(current.RightButton, _previousMouse.RightButton, _acceptedRight, canStart, HostMouseButton.Right, logical);
        _acceptedMiddle = FilterButton(current.MiddleButton, _previousMouse.MiddleButton, _acceptedMiddle, canStart, HostMouseButton.Middle, logical);
        _lastPumpLogical = logical;
        PumpLongPressFrame();
        _previousMouse = current;
    }

    /// <summary>창이 활성이고 포인터가 클라이언트 영역 안이어서 새 버튼 누름을 받을 수 있는지 판정한다. 2026-12-20 2.331</summary>
    private bool CanStartPress(MouseState mouse, Rectangle client) =>
        IsActive && mouse.X >= 0 && mouse.Y >= 0 && mouse.X < client.Width && mouse.Y < client.Height;

    // 게임이 눌림으로 받은 버튼이다. 창 밖에서 시작한 누름은 뗄 때까지 거짓으로 남는다.
    private bool _acceptedLeft, _acceptedRight, _acceptedMiddle;

    /// <summary>한 버튼의 장치 상태를 창 안 누름만 남기도록 거른 뒤 입력으로 넣는다. 새로 받은 상태를 돌려준다. 2026-12-20 2.331</summary>
    private bool FilterButton(ButtonState current, ButtonState previous, bool wasAccepted, bool canStart,
        HostMouseButton button, ScreenPoint logical)
    {
        bool accepted = HostInputMapper.AcceptButton(current == ButtonState.Pressed, previous == ButtonState.Pressed,
            wasAccepted, canStart);
        PushButton(accepted ? ButtonState.Pressed : ButtonState.Released,
            wasAccepted ? ButtonState.Pressed : ButtonState.Released, button, logical);
        return accepted;
    }

    /// <summary>버튼 상태가 바뀌었을 때만 누름·뗌 사건을 넣는다. 왼쪽은 길게 누르기 펌프를 거친다.</summary>
    private void PushButton(ButtonState current, ButtonState previous, HostMouseButton button, ScreenPoint logical)
    {
        if (button == HostMouseButton.Left)
        {
            // 왼쪽 상태가 바뀌었을 때만 펌프로 보낸다. 지난 누름 기록은 변환과 무관하게 물리 그대로 둔다.
            if (current == ButtonState.Pressed && previous != ButtonState.Pressed) _pressedSince.Add(1);
            uint modifiers = CurrentMouseModifiers();
            if (current == ButtonState.Pressed && previous != ButtonState.Pressed)
                _longPressPump.LeftDown(logical.X, logical.Y, modifiers, _clock.NowSeconds, _driver.Input);
            else if (current != ButtonState.Pressed && previous == ButtonState.Pressed)
                _longPressPump.LeftUp(logical.X, logical.Y, modifiers, _driver.Input);
            return;
        }
        if (current == previous)
        {
            return;
        }
        if (current == ButtonState.Pressed)
        {
            // 다른 버튼을 누르면 보류 중인 왼쪽 누름을 취소하고 원래 누름을 즉시 낸다.
            _longPressPump.Cancel(_driver.Input);
            _pressedSince.Add(button switch { HostMouseButton.Left => 1, HostMouseButton.Right => 2, _ => 4 });
        }
        // 원본처럼 Ctrl·Shift·Alt 비트를 함께 싣는다. 2026-12-27 2.483 DN-EXP-I-09
        _driver.Input.Push(HostInputMapper.ButtonCode(button, released: current == ButtonState.Released) | CurrentMouseModifiers(),
            logical.X, logical.Y);
    }

    /// <summary>스크립트 포인터를 우선하고 그 외에는 현재 장치와 창 상태를 논리 좌표로 폴링한다.</summary>
    /// <param name="code">원본 가상 키 또는 마우스 버튼 코드.</param>
    private InputEvent Poll(uint code)
    {
        InputEvent? scripted = HostInputMapper.ScriptPoll(code, _driver.ScriptPointer);
        if (scripted is not null) return scripted.Value;
        uint kept = code & 0x43ffffffu;
        int key = (int)(kept >> InputCode.VirtualKeyShift);
        MouseState mouse = Mouse.GetState();
        KeyboardState keyboard = Keyboard.GetState();
        Rectangle client = Window.ClientBounds;
        // 폴링도 입력 큐와 같이 창 안에서 시작한 누름만 눌림으로 본다.
        bool canStart = _mouseEvents is null && CanStartPress(mouse, client); // 사건을 받는 환경에서는 큐에 넣은 누름만 눌림이다.
        bool down = key switch
        {
            1 => HostInputMapper.AcceptButton(mouse.LeftButton == ButtonState.Pressed, _previousMouse.LeftButton == ButtonState.Pressed, _acceptedLeft, canStart),
            2 => HostInputMapper.AcceptButton(mouse.RightButton == ButtonState.Pressed, _previousMouse.RightButton == ButtonState.Pressed, _acceptedRight, canStart),
            4 => HostInputMapper.AcceptButton(mouse.MiddleButton == ButtonState.Pressed, _previousMouse.MiddleButton == ButtonState.Pressed, _acceptedMiddle, canStart),
            0x10 => keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift), // MonoGame은 좌우를 나눠 알리고 원문은 공통 번호로 묻는다.
            0x11 => keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl),
            0x12 => keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt),
            >= 1 and <= 255 => keyboard.IsKeyDown((Keys)key),
            _ => false
        };
        InputEvent polled = HostInputMapper.PhysicalPoll(code, down, _pressedSince.Remove(key), IsActive,
            new ScreenPoint(mouse.X, mouse.Y), OutputRect(client.Width, client.Height), _driver.Screen.Width, _driver.Screen.Height);
        // 보류·변환 중에는 왼쪽 폴링의 누름/지난 누름을 숨겨 큐와 일치시킨다. 합성 폴링은 그대로 둔다.
        return new InputEvent(_longPressPump.FilterPoll(polled.Code), polled.X, polled.Y);
    }

    /// <summary>창 모드와 전체화면 borderless 를 바꾼다. 논리 화면 크기는 그대로 두고 다음 실행도 같은 모드로 시작하게 한다.</summary>
    private void ToggleFullscreen() => ChangeScreenMode(ConfiguredScreenMode((_driver.Screen.Flags & ScreenMode.FullScreen) == 0));

    /// <summary>화면 모드를 바꾼다. 실패하면 기록하고 이전 모드로 돌아가며 실제 결과를 다음 실행 모드로 저장한다.</summary>
    /// <param name="requested">바라는 모드 비트다.</param>
    /// <remarks>2026-12-25 2.471에서 복구·저장·메타맵 다시 그리기를 cpppj와 같은 순서로 묶었다.</remarks>
    private void ChangeScreenMode(uint requested) => ScreenModeTransition.Run(requested, new()
    {
        Current = () => _driver.Screen.Flags,
        Change = SetScreenMode,
        Diagnostic = text => WriteNativeDiagnosticLog(0x1d, text),
        Remember = full => _startup?.Configuration.SetInt("startInFullScreen", full),
        Refresh = () => _localState.MetaRefresh.Value++,
    });

    /// <summary>원본 절대 모드를 같은 화면 장치에 적용하고 실제 현재 비트를 설정에 공개한다.</summary>
    /// <param name="requested">적용할 모드 비트다. 지원하지 않는 조합은 예외다.</param>
    private void SetScreenMode(uint requested)
    {
        if (!ScreenGeometry.ScreenModeIsLegal(ScreenPresentation.ModernScreenMode(requested), true)) throw new InvalidOperationException("지원하지 않는 화면 모드 조합");
        bool currentFull = (_driver.Screen.Flags & ScreenMode.FullScreen) != 0, nextFull = (requested & ScreenMode.FullScreen) != 0;
        if (nextFull != currentFull) { if (nextFull) ApplyFullscreen(false); else ApplyWindowed(); }
        else if (ScreenPresentation.ModernScreenMode(requested) != _driver.Screen.Flags) ClearNativeThunderFlashes();
        if (!_driver.Screen.SetMode(requested)) throw new InvalidOperationException("지원하지 않는 화면 모드 조합");
        uint actual = _driver.Screen.Flags;
        if (_startup != null)
        {
            var config = _startup.Configuration;
            config.SetInt("global.ddFullScreen", (actual & ScreenMode.FullScreen) != 0 ? 1 : 0);
            config.SetInt("global.ddBackBufferDib", (actual & ScreenMode.BackBufferDib) != 0 ? 1 : 0);
            config.SetInt("global.ddFlipping", (actual & ScreenMode.Flipping) != 0 ? 1 : 0);
            config.SetInt("global.ddClouds", (actual & ScreenMode.Clouds) != 0 ? 1 : 0);
            config.SetInt("global.ddAnimating", (actual & ScreenMode.Animating) != 0 ? 1 : 0);
            config.SetInt("global.ddParallax", (actual & ScreenMode.Parallax) != 0 ? 1 : 0);
            config.SetInt("global.ddSoftwareMouse", (actual & ScreenMode.SoftwareMouse) != 0 ? 1 : 0);
            config.SetInt("global.ddFourPage", 0);
        }
        _menuDirty = true;
    }

    /// <summary>미리 본 전체화면 모드만 확인 시 workingFullScreenFlags에 기록한다.</summary>
    private void AcceptScreenMode()
    {
        if (_startup != null && (_driver.Screen.Flags & ScreenMode.FullScreen) != 0)
            _startup.Configuration.SetInt("workingFullScreenFlags", unchecked((int)_driver.Screen.Flags));
    }

    /// <summary>창 또는 전체화면에 저장된 모드 비트를 읽는다. 저장값이 없으면 기본값이다.</summary>
    /// <param name="fullscreen">전체화면 설정을 읽을지다.</param><returns>전체화면 비트를 맞춘 모드다.</returns>
    private uint ConfiguredScreenMode(bool fullscreen)
    {
        string key = fullscreen ? "workingFullScreenFlags" : "windowScreenFlags";
        ConfigInterface? config = _startup?.Configuration;
        return ScreenPresentation.ConfiguredScreenMode(fullscreen, config?.Configuration.Get(key) is null ? null : config.GetInt(key));
    }

    /// <summary>선택한 창/전체화면 설정 비트를 현재 화면에 적용하고 불법 조합은 원본 기본값으로 복구한다.</summary>
    /// <param name="fullscreen">적용할 실제 전체화면 여부다.</param>
    private void ApplyConfiguredScreenMode(bool fullscreen)
    {
        uint requested = ConfiguredScreenMode(fullscreen);
        if (!_driver.Screen.SetMode(requested) && !_driver.Screen.SetMode(ScreenPresentation.ConfiguredScreenMode(fullscreen, null)))
            throw new InvalidOperationException("화면 기본 모드 적용 실패");
    }

    /// <summary>창 모드로 돌린다. 모드 전환은 저장 팔레트를 다시 적용한다(원본과 같은 순서).</summary>
    private void ApplyWindowed()
    {
        ClearNativeThunderFlashes();
        _graphics.HardwareModeSwitch = false;
        Window.IsBorderless = false;
        _graphics.PreferredBackBufferWidth = _windowedSize.X;
        _graphics.PreferredBackBufferHeight = _windowedSize.Y;
        _graphics.ApplyChanges();
        if (_restoreWindowPosition) RestoreWindowPosition();
        ApplyConfiguredScreenMode(false);
    }

    /// <summary>전체 화면에서 막 돌아온 창을 전에 있던 자리로 옮긴다. 테두리가 다시 붙은 뒤에 호출해야 제목 표시줄 높이를 알 수 있다.</summary>
    /// <remarks>2027-01-03 DN-WINPOS-1(2.532)에서 추가했다.</remarks>
    private void RestoreWindowPosition()
    {
        _restoreWindowPosition = false;
        var bounds = SdlLibrary.Bounds(Window.Handle); Point now = Window.Position;
        var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        (int x, int y) = WindowPlacement.AfterFullscreen(_windowedPosition is { } saved ? (saved.X, saved.Y) : null, (_windowedSize.X, _windowedSize.Y),
            (now.X - bounds.Left, now.Y - bounds.Top, bounds.Right - now.X - bounds.Width, bounds.Bottom - now.Y - bounds.Height), (display.Width, display.Height));
        Window.Position = new Point(x, y);
    }

    /// <summary>전체화면 borderless 로 바꾼다. 모니터 장치 모드는 바꾸지 않는다.</summary>
    /// <param name="first">시작부터 전체화면인지.</param>
    private void ApplyFullscreen(bool first)
    {
        ClearNativeThunderFlashes();
        if (!first)
        {
            _windowedSize = new Point(
                Math.Max(1, Window.ClientBounds.Width), Math.Max(1, Window.ClientBounds.Height));
            _windowedPosition = Window.Position;
        }
        _restoreWindowPosition = true;
        _graphics.HardwareModeSwitch = false;
        Window.IsBorderless = true;
        _graphics.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
        _graphics.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
        Window.Position = Point.Zero;
        _graphics.ApplyChanges();
        ApplyConfiguredScreenMode(true);
    }
}
