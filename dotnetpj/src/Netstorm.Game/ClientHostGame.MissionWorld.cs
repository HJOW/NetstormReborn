// 메뉴 경로 미션 시작을 원문 State7 부모 아래로 옮긴다 (H-3a).
using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// 메뉴 경로 미션 진입의 실제 Game 전환 소비·State7 부모다. 2026-12-07 H-3a1에서 추가했다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 프레임에 Guide가 예약한 미션 전환을 실제 State7 미션 부모로 소비한다.</summary>
    /// <remarks>
    /// 사용법은 제품 프레임 입력에서 메뉴 Tick 뒤·Guide 단계 반복 앞에 한 번 부른다. 예약이 없으면
    /// 아무 것도 하지 않는다. 원문은 같은 전환 큐를 다음 루프에서 `LoadMissionWorld(fort)`로 설치한다
    /// (cpppj `UberGump.cpp`의 loadmissionfort/loadmissionworld 분기: "같은 전환 큐의 다음 루프에서만 설치한다").
    /// Init이 예약한 다음7·Zone 순번·지연 요청을 같은 순서로 넘긴다. 비튜토리얼 전환은 요청을 즉시 작성한다(H-3a3).
    /// </remarks>
    public void PollNativeMissionTransition()
    {
        ClientDialogAction? action = _nativeTransitions.Take();
        if (action is null) return;
        if (action.Command == "LoadMissionFort") LoadOwnedNativeMissionWorld(action.Argument);
        else if (action.Command == "LoadMissionWorld")
        {
            // 비튜토리얼 전환은 Init을 거치지 않으므로 요청을 즉시 작성한다(원문 본체의 `if (!missionFortRequest_)`).
            if (_nativeGuideFortRequest is null) WriteNativeBattleMissionFortRequest(action.Argument);
            LoadOwnedNativeMissionWorld(action.Argument);
        }
        else throw new InvalidOperationException("미션 전환의 원문 명령 위반:" + action.Command);
    }

    /// <summary>같은 State7의 정리·캡처·CD·전투 prefix 뒤 이전 Session 참조 제거를 확인하고 월드 본체를 설치한다.</summary>
    /// <param name="fortName">전환 큐가 다음 루프까지 소유한 요새 이름이다. 비튜토리얼 전환은 요청 작성에 쓴다.</param>
    /// <remarks>
    /// 사용법은 `PollNativeMissionTransition`에서 미션 전환마다 한 번 부른다. 원문
    /// `UberGump::LoadMissionWorld`의 10.78 분기(요청 확인→`RunCampaignMissionStarting`→본체)를 잇는다.
    /// 앞부분(캡처→정리→CD→명령 숨김→복원→전투 모드→장면 시작)은 전투 경로와 같은
    /// `PrepareOwnedNativeBattleStarting`(H-2)을 공유한다. 정리는 이전 미션 Runtime/Session을 반납하므로
    /// 그 뒤 이전 참조가 남아 있으면 원문과 같이 실패한다 (`if (world_) throw`). 본체는 개발용 직접 진입과
    /// 같은 `BuildMissionSession`을 공유한다(H-3a2). 비튜토리얼 미션은 단계 Start가 없으므로 여기서 바로
    /// 공개한다. 단계 Start(3)는 `StartOwnedNativeMission`에서 잇는다.
    /// </remarks>
    public void LoadOwnedNativeMissionWorld(string fortName)
    {
        ArgumentException.ThrowIfNullOrEmpty(fortName);
        GuideMissionOwner owner = _nativeGuideOwner ?? throw new InvalidOperationException("미션 부모의 실제 Guide owner 없음");
        if (owner.Mission is null || owner.Runtime is null)
            throw new InvalidOperationException("미션 부모의 현재 Script/Runtime 계약 위반");
        if (_nativeGuideFortRequest is null)
            throw new InvalidOperationException("미션 Fort 요청 선행 필요");
        LocalMissionStateStorage state = _localState.State;
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span) != 7)
            throw new InvalidOperationException("미션 State7 월드의 실제 다음7 예약 필요");
        // 원문 공통부는 부모 몸체 전에 next7을 current로 복사하고 다음 첫DWORD를 지운다.
        // 전투 경로(`LoadOwnedNativeBattleWorld`)와 같은 순서이며 H-1f3b3b의 next7 소비·committed다.
        state.Next.Span.CopyTo(state.Current.Span);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 0);
        var request = new ClientNativeBattleStartingRequest { Reconnect = false, TextAddress = false };
        PrepareOwnedNativeBattleStarting(request, BeginNativeLoading);
        // 원문은 정리의 실제 반납을 확인한 뒤에만 새 Session을 만든다.
        if (_missionSession is not null || _missionRuntime is not null)
            throw new InvalidOperationException("미션 State cleanup 뒤 이전 World 대여가 남아 있음");
        // 적재 전부터 이 월드는 미션이다. 원본 State 정리가 00594fa4에 미션 값을 쓰고 새 세션 대여도 참으로 시작하므로
        // 적재 중 사제 준비가 요새용 기본 기술 내용물을 따로 만들지 않는다. (2026-12-25 2.468)
        _gameplay.World.MissionPost = true;
        // 안내 미션은 월드를 만들기 전에 자기 정지를 잡는다. 브리핑이 뜰 때까지 게임 시각과 AI·정기 처리가 먼저 돌지 않게 한다.
        // 원문 `UberGump::LoadMissionWorld`의 `PauseMissionWorldEntry`와 같은 위치다. (2026-12-25 2.468)
        GuideMissionRuntime guide = owner.Runtime;
        if (guide.Guided) GuideStagePresentation.PauseForDialog(guide.Gate, () => _clientClock.Clock.IsPaused(), PushNativeGamePause);
        MissionScript script = owner.Mission;
        // 단일 미션은 로컬 서버다. 상태 전환 정리가 권한을 끈 채 월드를 조립하면 서버에서만 만드는 총·화염 프로세스와
        // 종속 폼, aiNoTemple 신전 제거가 빠져 적 대포가 쏘지 않는다. 원본은 접속 준비 뒤 서버로 객체를 올리므로
        // 조립하는 동안에만 권한을 세우고 되돌린다. 이후 값은 수송 바인딩이 정한다. (2026-12-20 2.335)
        bool previousServer = _gameplay.Authority.Server, previousBoss = _gameplay.Authority.Boss;
        HostSession session;
        _gameplay.Authority.Server = true;
        _gameplay.Authority.Boss = true;
        try { session = BuildMissionSession(script, _options.Handle ?? "Player"); }
        finally
        {
            _gameplay.Authority.Server = previousServer;
            _gameplay.Authority.Boss = previousBoss;
        }
        _sessionDump?.BindSession(session);
        // 원문 `UberGump.cpp:1230`처럼 10.78 미션 월드 적재가 세션 수송을 묶되 접속을 앞당기지 않는다.
        // `InternalMission` 역할의 실제 내부 수송을 같은 Runtime 수명으로 대여하며 생성/바인딩으로 접속하지 않는다.
        // 2026-12-10 1.956에서 R6 SL-9d2a 미션 경로 수송 바인딩용으로 추가했다.
        // 사용법: 메뉴 경로 미션 월드 적재마다 한 번 부른다. 미션 반납 뒤에는 세션 반납이 같은 대여를 끊는다.
        HostMissionRuntime boundRuntime = _missionRuntime ?? throw new InvalidOperationException("미션 수송 바인딩의 실제 Runtime 없음");
        CompositeMissionTransport boundTransport = BindNativeCampaignTransport(session, boundRuntime);
        boundTransport.Dispose();
        // 원문 `UberGump.cpp:1239`처럼 10.78 미션 월드 적재가 같은 부모에서 미션 Fort 로그인을 시작한다.
        // `PrepareLocalConnectionForState`(=`Begin(true)`) 상당이며 8 이후는 자연 Tick이 진행한다.
        // 2026-12-10 1.957에서 R6 SL-9d2b 로그인 시작용으로 추가했다.
        StartOwnedNativeMissionFortLoginForState();
        // 로그인이 Fort에 저장된 이름으로 덮은 1번 기록에 현재 미션 이름을 다시 쓴다. (2026-12-20 2.336)
        WriteMissionBattleName(session, script);

        // 원문 `UberGump::FinishMissionWorldLoad`처럼 완료는 Ready 뒤에만 붙인다.
        // 아직 Ready 전이므로 거짓으로 돌아가고 반납 없이 다음 단계로 넘긴다.
        // 2026-12-10 1.958에서 R6 SL-9d2c 완료 설치 게이트용으로 추가했다.
        _ = TryFinishOwnedNativeMissionWorldLoad();

        // 비튜토리얼 미션은 단계 Start가 없으므로 설치 뒤 바로 공개한다. 이때부터 제품 AI 프레임도 허용한다. (2026-12-18 2.277)
        if (!owner.Runtime.Guided)
        {
            CloseNativeLoadingAtGate();
            _nativeBattleMissionRunning = true;
        }
    }

    /// <summary>같은 State7 부모에서 제품 미션 세션의 Fort 로그인을 시작해 Zone 설치까지 잇는다.</summary>
    /// <remarks>
    /// 사용법은 `LoadOwnedNativeMissionWorld`에서 수송 바인딩 뒤에 한 번 부른다. 원문
    /// `UberGump::LoadMissionWorld`의 10.78 분기(`PrepareLocalConnectionForState`=`Begin(true)`,
    /// cpppj `RawCampaignSession.cpp:4183`)를 잇는다. 같은 미션 대본의 선택자로 묶음을 붙인 뒤 첫 읽기로
    /// 보관하고 `Begin(true)`로 시작한 뒤 같은 Guide 요청을 소비해 Zone을 설치해 단계 8에 둔다.
    /// 접속(`Connect`)·송수신(`Pump`)·상태 처리(`Process`/`Poll`), 상태 13 제품 묶음 조립, 완료 설치 게이트는
    /// 여기서 하지 않고 자연 Tick 쪽에서 한다.
    /// 미션 반납 뒤에는 세션 반납이 같은 대여를 끊는다.
    /// </remarks>
    public void StartOwnedNativeMissionFortLoginForState()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("미션 로그인 시작의 실제 월드 미설치");
        HostMissionRuntime runtime = _missionRuntime ?? throw new InvalidOperationException("미션 로그인 시작의 실제 Runtime 없음");
        if (!session.HasCampaignTransport || !ReferenceEquals(runtime.Session, session))
            throw new InvalidOperationException("미션 로그인 시작의 실제 수송 미바인딩(d2a 선행 필요)");
        GuideMissionOwner owner = _nativeGuideOwner ?? throw new InvalidOperationException("미션 로그인 시작의 실제 Guide owner 없음");
        MissionScript script = owner.Mission ?? throw new InvalidOperationException("미션 로그인 시작의 실제 미션 없음");
        MissionFortLoadRequest request = _nativeGuideFortRequest ?? throw new InvalidOperationException("미션 Fort 요청 선행 필요");
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("미션 로그인 시작의 실제 시작 자료 없음");
        if (string.IsNullOrEmpty(request.Fort))
            throw new InvalidOperationException("미션 로그인 시작의 실제 Fort 선택 누락");

        // 같은 미션 대본의 선택자로 묶음을 붙인다(H-3a 세션에는 생성자 묶음이 없다)
        session.AttachMissionFortServicesForState(new HostSessionMissionFortServices
        {
            FileSelect = script.FortFileSelector(),
            FileLoad = new TemplateFileLoadHooks(),
        });

        // 첫 읽기로 보관하고 외부 부모 실행 중으로 시작한다
        _ = session.PrepareMissionFortImage(request.Fort);
        session.BeginMissionFortLogin(true);

        // 같은 Guide 요청을 소비해 Zone을 설치해 단계 8에 둔다(전투 경로 Zone과 같은 실제 장치 모양)
        int ConfigInt(string key, int fallback) { startup.Configuration.ReadInt(key, ref fallback); return fallback; }
        session.InstallMissionFortLoginZone(new LocalMissionZoneHooks
        {
            LoginTimeout = () => ConfigInt("loginTimeout", 30),
            Seconds = () => _surfaceGlobals.WallSeconds(),
            StoreName = (_, _) => { }, // 바로 아래의 바이트판이 있으면 불리지 않는다.
            StoreNameBytes = (subscriber, name) => RawMissionPacketFields.SanitizePlayerName(subscriber, name.Span), // 금지 문자를 지운다. 2026-12-27 DN 2.486
            Serve = session.CampaignTransport.Serve,
            Assertion = expression => _surfaceGlobals.Storage.AssertDisplay(expression, "\\Ns\\O\\Uber.cpp", 0),
        }, unchecked((uint)ConfigInt("gameServerPort", 6799)), request);
        // 원문 State7 끝처럼 천둥·고래 주변음의 다음 기한을 미션 진입 10초 뒤로 다시 잡는다. 메뉴에서 잡힌 기한을 이어 쓰지 않는다.
        // 근거: cpppj RawCampaignSessionLogin.inc 353행 ResetAmbientSoundDeadline. 2026-12-25 2.469
        _localState.ActivityEnd.Value = _surfaceGlobals.WallSeconds() + 10;
        // 원문은 미션에 들어간 첫 프레임에 참가자 로그인이 끝나지 않아 간헐천을 보충하지 않고 다음 기한만 30초 뒤로 잡는다.
        // DN은 같은 프레임에 월드 적재까지 끝내므로 그 기한을 여기서 잡는다. 없으면 시작하자마자 간헐천이 하나 더 생긴다. 2026-12-25 2.470
        _gameplay.GameAux.SecondaryGeyserDeadline = _clientClock.Frame.Value.Game + RawBattleResourceFrame.SingleGeyserSeconds;
    }

    /// <summary>같은 State7 부모에서 제품 미션 월드의 완료 설치 게이트를 확인한다.</summary>
    /// <returns>완료 설치를 수행했으면 참, Ready 전이면 거짓이다.</returns>
    /// <remarks>
    /// 사용법은 `LoadOwnedNativeMissionWorld`에서 로그인 시작 뒤와 자연 Tick(R6)에서 Ready 뒤에 한 번씩 부른다. 원문
    /// `UberGump::FinishMissionWorldLoad`의 앞부분 관문(`LocalConnectionReady` 뒤에만 완료 설치)을 잇는다.
    /// 입력·Tutorial·Start 소비자의 부착점은 기존 DN 소유자를 따른다(입력은 Game 구성 시 `_menuInput` 세션 콜백,
    /// Start는 단계 3 `StartOwnedNativeMission`, Tutorial/브리핑은 R6 단계 4). 자연 Tick이 Ready 뒤에 이 완료 설치를
    /// 다시 부르면 소비자를 붙인다(R6 live Tick·SL-9d3). Ready 뒤에는 9단계 Load와 생산 루트 Idle을 잇는다(R6-G6).
    /// </remarks>
    public bool TryFinishOwnedNativeMissionWorldLoad()
    {
        // 완료 설치 없이 게이트 확인을 진행하지 않는다
        HostSession session = _missionSession ?? throw new InvalidOperationException("미션 완료 설치의 실제 월드 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_missionRuntime.Session, session))
            throw new InvalidOperationException("미션 완료 설치의 실제 Runtime 불일치");

        // Ready 전에는 입력·Tutorial·Start 소비자를 붙이지 않는다
        if (!session.LocalConnectionReady())
            return false;

        // 완전 적재 뒤 9단계 Load를 제품 경로에서 실행한다. 이미 공개된 세션은 다시 적재하지 않는다.
        if (!session.NativeLoaded)
        {
            session.LoadMissionFortWorld(session.BuildMissionFortLoadHooks());
        }

        // 완전 적재 뒤 생산 루트 Idle을 자동 재개한다. 원문 Construct와 같은 자리이며 예산 Idle은 그대로 둔다.
        if (_missionProduction is { RootToken: not 0 } panel && _mainMenu is not null)
        {
            _mainMenu.Tree.Lifetime.SetIdle(panel.RootToken, true);
        }

        return true;
    }

    /// <summary>비튜토리얼 미션의 Fort 요청을 Init과 같은 순서로 즉시 작성해 지연 이미지와 함께 보관한다.</summary>
    /// <param name="fortName">요청할 요새 이름이다. 전환 인자와 같다.</param>
    /// <remarks>
    /// 사용법은 `PollNativeMissionTransition`의 `LoadMissionWorld` 분기에서 지연 요청이 없을 때 한 번 부른다.
    /// `HostTutorialInitialization`의 요청 효과와 같은 선택·복제·순번 장치를 쓴다.
    /// </remarks>
    private void WriteNativeBattleMissionFortRequest(string fortName)
    {
        if (_nativeGuideFortRequest is not null) throw new InvalidOperationException("미션 Fort 요청 중복 작성");
        var request = new MissionFortLoadRequest();
        var requestGlobals = new MissionFortRequestGlobals(_localState.State, _localState.ZonePending, _nativeGuideAddress, () => _gameplay.GameServerPort.Value);
        MissionFortRequest.Write(fortName, requestGlobals, new MissionFortRequestHooks
        {
            SelectFort = selected => request.Fort = SelectNativeGuideFortName(selected),
            Duplicate = packet => MissionFortRequest.CaptureZone(request, packet),
        });
        requestGlobals.CopyNextTo(request.NextSnapshot);
        request.Sequence = requestGlobals.Sequence;
        _nativeGuideFortRequest = request;
    }

    /// <summary>설치된 미션 월드의 단계 Start를 수행하고 로딩을 공개한다.</summary>
    /// <remarks>
    /// 사용법은 단계 3에서 한 번 부른다. 원문 `StartMissionWorld`(`start->Start()`, 004c2b20) 중 본체 설치와
    /// 겹치지 않는 개시 효과만 잇는다. SP/기술/AI/카메라는 `BuildMissionSession` 설치가 이미 수행했다.
    /// 로딩 공개(진행 창 정리·구간 종료)와 시작 완료 표식(`Started=1`)·순번 전진을 수행한다. 단계 4의 실제 프레임(튜토리얼 진행)과 비튜토리얼 전투 미션의 즉시 개시는 여기서 하지 않는다.
    /// </remarks>
    public void StartOwnedNativeMission()
    {
        GuideMissionOwner owner = _nativeGuideOwner ?? throw new InvalidOperationException("Guide Start의 실제 owner 미연결");
        GuideMissionRuntime runtime = owner.Runtime ?? throw new InvalidOperationException("Guide Start의 실제 미션 없음");
        MissionScript script = owner.Mission ?? throw new InvalidOperationException("Guide Start의 실제 대본 없음");
        if (_missionSession is null || _missionRuntime is null)
            throw new InvalidOperationException("미션 Start 전 실제 월드 미설치");
        MissionStartGlobals start = owner.StartGlobals;
        runtime.State.FieldC0 = runtime.State.FieldC4 = 0;
        // 미션 대본에서 설정 키의 값을 읽는다.
        string? Get(string key) => script.Get(key);
        start.DenySalvage = Netstorm.Assets.ConfigNumbers.ParseLong(Get("denySalvage"));
        start.DenyAscend = Netstorm.Assets.ConfigNumbers.ParseLong(Get("denyAscend"));
        start.Aux.AllowAnyCapture = Netstorm.Assets.ConfigNumbers.ParseLong(Get("allowAnyCapture"));
        start.Aux.OrdinaryGeysers = Netstorm.Assets.ConfigNumbers.ParseLong(Get("moreGeysers")) == 0 ? 1u : 0u;
        int demoTimer = Netstorm.Assets.ConfigNumbers.ParseLong(Get("demoRestartTimer"));
        if (demoTimer != 0) runtime.Gate.DemoEndSeconds = (double)demoTimer + _clientClock.Frame.Value.Game;
        // 같은 미션 대본의 시간 안내 섹션과 첫 상대 기한을 원본 Start 위치에서 준비한다.
        MissionTimeSchedule.Initialize(script, runtime, start);
        // 같은 시작 상태를 쓰는 공통 프레임은 Guide 미션에만 설치한다.
        if (runtime.Guided) BindNativeTutorialFrame(runtime, script);
        // 로딩 공개: 진행 창을 닫고 미션 장면을 연다.
        CloseNativeLoadingAtGate();
        runtime.Gate.StartSeconds = _clientClock.Frame.Value.Game;
        runtime.Gate.Started = 1;
        runtime.State.Sequence++;
        runtime.State.Flags &= ~1u;
        // 살아난 월드를 현재 게임 전역에 미션으로 빌린다. 원본 대여의 editor=0·missionPost=true
        // (ClientGameplayGlobals.cpp 36행)에 대응한다. 적재 중 Pop은 이전 값을 쓰고, 살아난 뒤 건설·간헐천·채팅·제목이
        // 미션 값을 읽는다. Editor 플래그는 편집 흐름이 관리하므로 건드리지 않는다.
        // 2026-12-15 2.194 DN-DECK-VISUAL-3에서 추가했다.
        _gameplay.World.MissionPost = true;
        // 원문 MissionStart의 randGeysers다(cpppj GenerateWorldGeysers). 종전 DN 미션 시작은 이 값을 읽지 않아 스커미시와
        // 사용자 제작 미션에 무작위 간헐천이 없었다. 2026-12-19 2.320에서 추가했다.
        if (Netstorm.Assets.ConfigNumbers.ParseLong(Get("randGeysers") ?? "") != 0) _missionSession.GenerateWorldGeysers();
        // 미션이 살아난 뒤 창 제목을 실제 미션으로 갱신한다. 메뉴 표시 때의 요새 제목이 남지 않게 한다.
        // 원문 적재 완료의 RefreshWindowTitle(UberGump.cpp 1291행)에 대응한다.
        // 2026-12-15 2.194 DN-DECK-VISUAL-3에서 추가했다.
        RefreshNativeWindowTitle();
    }
}
