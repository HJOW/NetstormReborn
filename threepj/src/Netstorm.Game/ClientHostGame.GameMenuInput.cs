using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 현재 Game의 ESC 문자 사건을 같은 월드와 메뉴에 연결한다.

/// <summary>cpppj UberGump.cpp의 미션·메타 ESC 사건을 실제 Game 장치로 분배한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>원본 테마 재장전의 뗌·메타맵 관문 뒤에 같은 실제 세션을 조회한다.</summary>
    private bool DispatchNativeReloadThemes(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != 0x02000123u) return false;
        if ((input.Code & InputCode.Release) != 0 || _surfaceGlobals.Storage.OwnerMode.Challenge) return true;
        return (_missionSession ?? throw new InvalidOperationException("테마 재장전의 실제 Session 없음")).DispatchReloadThemes(input);
    }

    /// <summary>원본 게임 메뉴의 SP 가산을 현재 모드와 같은 로컬 장부에 전달한다.</summary>
    private bool DispatchNativeGameMenuAddSp(InputEvent input) => GameMenuAddSp.Dispatch(input,
        () => _gameplay.World.Editor, () => _gameplay.World.MissionPost,
        amount => _surfaceGlobals.Storage.Reward().AddSp(_gameplay.Player.BattleOwner, amount));

    /// <summary>게임 메뉴의 건물 숨김 명령을 현재 표시·월드 갱신 전역에 전달한다.</summary>
    private bool DispatchNativeGameMenuHideBuildings(InputEvent input) => GameMenuHideBuildings.Dispatch(input, _gameplay.HideBuildings, _surfaceGlobals.WorldRedraw);

    /// <summary>지식 화면의 정적 themeHelp 문자열을 대표하는 장기 토큰이다.</summary>
    private const uint NativeKnowledgeThemeHelpToken = 0x61000001u;

    /// <summary>기술 화면의 세 일반 명령을 현재 세션과 공통 Gump에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <returns>지식 화면 명령이면 참이다.</returns>
    public bool DispatchNativeKnowledgeCommand(InputEvent input)
    {
        if (DispatchNativeRitualChoice(input)) return true;
        uint code = input.Code & 0x03ffffffu;
        if (code == KnowledgeMenuScript.GetTechnologyCommand) return DispatchNativeGetTechnology(input);
        if (code is not (KnowledgeMenuScript.ShowTechnologyCommand or GameMenuCommands.ShowTecSideMenuCommand or GameMenuCommands.ShowTecMenu2Command)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        HostSession? session = _missionSession;
        if (session is null && code == KnowledgeMenuScript.ShowTechnologyCommand && OpenNativeMainMenuKnowledge()) return true;
        if (_nativeLoadingActive || !NativeGameMenuSessionReady(session)) return true;
        HostSession current = session ?? throw new InvalidOperationException("지식 화면의 실제 Session 없음");
        var menus = _htmlMenus ?? throw new InvalidOperationException("지식 화면의 실제 메뉴 없음");
        var startup = _startup ?? throw new InvalidOperationException("지식 화면의 실제 시작 장치 없음");
        var storage = _surfaceGlobals.Storage;
        if (current.MissionPlayer.PlayerKnown != 0 && !current.OwnerMode.Challenge && !current.HasCursorRuntimeForState)
        {
            if (!current.HasActiveSelection) _ = EnsureNativeUserSelection(current, storage.Types, storage);
            PrepareNativeCursorWorld(current);
        }
        var definitions = (storage.Source() as IRawSurfaceSpellAssetSource ?? throw new InvalidOperationException("지식 화면의 실제 TYPE 정의 없음")).Definitions;
        var state = new KnowledgeMenuState
        {
            Width = _driver.Screen.Width, Height = _driver.Screen.Height,
            Language = ClientSurfaceGlobals.RootLanguageNumber(startup.Configuration.Configuration.Get("currentLanguage") ?? "english")
        };
        KnowledgeMenuKind kind = code == GameMenuCommands.ShowTecSideMenuCommand ? KnowledgeMenuKind.Side
            : code == GameMenuCommands.ShowTecMenu2Command ? KnowledgeMenuKind.World : KnowledgeMenuKind.Storm;
        _knowledgeCards = menus.OpenKnowledge(current, state, definitions, _surfaceGlobals.Construction.ConstructionExcludedTypes, kind,
            TranslateNativeChatText, type => type < storage.Types.Count ? TranslateNativeChatText(storage.Types[(int)type].Description)
                : throw new ArgumentOutOfRangeException(nameof(type), "지식 화면 TYPE 범위 오류"),
            NativeKnowledgeThemeHelpToken, command => _stateResources.Popup.Mark(command), () => _menuDirty = true);
        return true;
    }

    /// <summary>메인 메뉴에서 미션 없이 지식 창을 연다. 모든 유닛을 활성으로 표시한다.</summary>
    /// <returns>창을 열었으면 참이다. 메인 메뉴가 보이지 않거나 메타맵이면 거짓이다.</returns>
    /// <remarks>
    /// 도움말 메뉴의 「지식」 행과 유닛 도움말의 뒤로 가기가 같은 명령으로 부른다. 근거: cpppj UberGump.cpp의 메인 메뉴 지식 분기(CP1593).
    /// 2026-12-30 DN 2.510(DN-KNOW-1)에서 추가했다.
    /// </remarks>
    private bool OpenNativeMainMenuKnowledge()
    {
        var storage = _surfaceGlobals.Storage;
        if (_nativeLoadingActive || _mainMenu is not { IsShowing: true } || storage.OwnerMode.Challenge || _htmlMenus is not { } menus || _startup is not { } startup) return false;
        menus.SetPalette(_driver.Screen.Colors()); // 미션에서 돌아온 뒤에도 현재 팔레트의 글자색을 쓴다.
        var state = new KnowledgeMenuState
        {
            Width = _driver.Screen.Width, Height = _driver.Screen.Height, TempleProduct = _gameplay.GameAux.TempleProductTypeBox.Value,
            Language = ClientSurfaceGlobals.RootLanguageNumber(startup.Configuration.Configuration.Get("currentLanguage") ?? "english")
        };
        _knowledgeCards = menus.OpenMainMenuKnowledge(storage.Types, state, AssetTables.Definitions, TranslateNativeChatText,
            type => type < storage.Types.Count ? TranslateNativeChatText(storage.Types[(int)type].Description) : throw new ArgumentOutOfRangeException(nameof(type), "지식 화면 TYPE 범위 오류"),
            NativeKnowledgeThemeHelpToken, command => _stateResources.Popup.Mark(command), () => _menuDirty = true);
        return _knowledgeCards.Count != 0;
    }

    /// <summary>메인 메뉴의 지식 창이 떠 있으면 카드 밖의 누름과 ESC로 닫고 그 입력을 소비한다.</summary>
    /// <param name="input">다른 화면 입력보다 먼저 받은 사건이다.</param>
    /// <returns>창을 닫았으면 참이다. 그 누름은 뒤의 메인 메뉴 버튼에 닿지 않는다.</returns>
    /// <remarks>2026-12-30 DN 2.510(DN-KNOW-2)에서 추가했다. 미션의 F6 창은 전과 같이 일반 바깥 누름 처리를 쓴다.</remarks>
    private bool DispatchNativeMainMenuKnowledgeClose(InputEvent input)
    {
        if (_missionSession is not null || _knowledgeCards.Count == 0 || _htmlMenus is not { } menus) return false;
        bool escape = GameMenuCommands.IsEscapeKeyPress(input);
        bool press = (input.Code & InputCode.Release) == 0 && (input.Code & 0x03ffffffu) is InputCode.LeftButton or InputCode.RightButton;
        if ((!escape && !press) || menus.KnowledgeContains(_knowledgeCards, input.X, input.Y) is not { } inside || (press && inside)) return false;
        menus.RequestClosePopups(() => _menuDirty = true); return true;
    }

    /// <summary>대본의 GetTechnology 명령으로 현재 미션의 로컬 플레이어에게 기술을 지급한다.</summary>
    /// <param name="input">y에 TYPE 번호를 담은 일반 입력 사건이다.</param>
    /// <returns>명령을 소비했으므로 참이다.</returns>
    /// <remarks>2026-12-19 2.290에서 사용자 제작 미션의 기술 지급이 무시되던 빈틈을 채우려고 추가했다.
    /// 근거: cpppj ThemeTechnologyCommand.cpp의 DispatchGetTechnologyInput과 RawCampaignSession::LearnNewTechnology(원문492a30)다.</remarks>
    private bool DispatchNativeGetTechnology(InputEvent input)
    {
        if ((input.Code & InputCode.Release) != 0) return true;
        HostSession? session = _missionSession;
        if (_nativeLoadingActive || !NativeGameMenuSessionReady(session)) return true;
        LearnNativeDaisLocalTechnology(session!, unchecked((uint)input.Y),
            _menuInput ?? throw new InvalidOperationException("기술 지급 안내의 실제 메뉴 입력 없음"));
        return true;
    }

    /// <summary>현재 공개된 월드가 게임 메뉴의 실제 세션 조회를 사용할 수 있는지 확인한다.</summary>
    private bool NativeGameMenuSessionReady(HostSession? session)
    {
        if (session is null || session.PlayerRecordViewsReleased) return false;
        if (session.NativeLoaded || session.OwnerMode.Challenge) return true;
        if (_missionRuntime is null || _missionRuntime.Released || !ReferenceEquals(_missionRuntime.Session, session)) return false;
        session.EnablePreparedMissionGameMenus(); return true;
    }

    /// <summary>현재 미션·준비된 메타 월드의 F9를 같은 입력 큐에 예약한다.</summary>
    /// <param name="input">일반 Gump가 소비하지 않은 실제 키 사건이다.</param>
    /// <returns>명령을 예약했으면 참이다.</returns>
    public bool QueueNativePlayerListKey(InputEvent input)
    {
        // 실제 F9 누름이 아니면 세션 조회나 준비 플래그를 변경하지 않는다.
        if ((input.Code & (InputCode.Release | InputCode.Control)) != 0
            || (input.Code & 0x03ffffffu) != (0x78u << InputCode.VirtualKeyShift)) return false;
        HostSession? session = _missionSession;
        return !_nativeLoadingActive && NativeGameMenuSessionReady(session)
            && GameMenuCommands.QueuePlayerListKey(input, _driver.Input);
    }

    /// <summary>게임 정지 명령을 같은 현재 월드·게시판·시계·음향에 전달한다.</summary>
    /// <param name="input">일반 Gump가 소비하지 않은 실제 입력이다.</param>
    /// <returns>정지 명령을 소비했으면 참이다.</returns>
    public bool DispatchNativeGameMenuPause(InputEvent input) => GameMenuPause.Dispatch(input, new GameMenuPauseHooks
    {
        Mission = () => _gameplay.World.MissionPost ? 1u : 0u,
        Editor = () => _gameplay.World.Editor,
        Paused = () => _clientClock.Clock.IsPaused(),
        Status = enabled => NativeWarnings.PauseStatus(enabled),
        // 아직 아무것도 든 적이 없는 미션에는 커서 장치가 없고 취소할 것도 없다. 2026-12-19 2.315에서
        // 게임 메뉴 Pause(Shift+F9)가 "세션 커서 수명 미연결"로 종료하던 것을 고쳤다.
        CancelCursor = () =>
        {
            HostSession current = _missionSession ?? throw new InvalidOperationException("게임 정지의 실제 Session 없음");
            if (current.HasCursorRuntimeForState) current.CancelCursorForState();
        },
        PauseClock = PushNativeGamePause, ResumeClock = PopNativeGamePause,
        MuteSound = () => NativeStateAudio.PushMute(), ResumeSound = () => NativeStateAudio.PopMute()
    });

    /// <summary>종료 요청을 같은 현재 모드의 확인창과 실제 입력 큐에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <returns>종료 요청을 소비했으면 참이다.</returns>
    public bool DispatchNativeGameQuitRequest(InputEvent input) => GameMenuQuitRequest.Dispatch(input, new GameMenuQuitRequestHooks
    {
        Editor = () => _gameplay.World.Editor,
        Fort = () => _surfaceGlobals.Storage.OwnerMode.Fort ? 1u : 0u,
        Challenge = () => _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0u,
        Tell = target => (_menuInput ?? throw new InvalidOperationException("종료 요청의 실제 Tell 미연결")).ShowTell(target),
        Queue = (code, first, second) => _driver.Input.PushCommand(code, first, second)
    });

    /// <summary>고향·사제 보기 명령을 같은 현재 Player와 즉시 카메라에 연결한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <returns>보기 명령을 소비했으면 참이다.</returns>
    public bool DispatchNativeGameMenuView(InputEvent input) => GameMenuViewCommands.Dispatch(input, new GameMenuViewHooks
    {
        PlayerKnown = () => _gameplay.Player.PlayerKnown,
        Challenge = () => _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0u,
        LocalOwner = () => _gameplay.Player.BattleOwner,
        Player = owner => owner < 9 ? (_missionSession ?? throw new InvalidOperationException("보기 명령의 실제 Session 없음")).PlayerRecords.AsMemory(checked((int)owner * 180), 180)
            : throw new ArgumentOutOfRangeException(nameof(owner), "보기 명령의 현재 Player 범위 오류"),
        CenterObject = CenterNativeGameMenuObject,
        ViewPriest = ViewNativeGameMenuPriest,
        Assertion = line => _surfaceGlobals.Storage.AssertDisplay("local player", @"\Ns\O\Uber.cpp", line)
    });

    /// <summary>현재 SID를 같은 Session의 즉시 카메라와 월드 뷰로 전달한다.</summary>
    private void CenterNativeGameMenuObject(uint sid)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("보기 명령의 실제 Session 없음");
        session.CenterMenuObject(sid, _driver.Screen.Width, _driver.Screen.Height, () => CommitNativeGameMenuCamera(session));
    }

    /// <summary>현재 사제 참여 대상을 같은 Session의 즉시 카메라와 월드 뷰로 전달한다.</summary>
    private void ViewNativeGameMenuPriest(uint owner)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("사제 보기 명령의 실제 Session 없음");
        session.ViewMenuPriest(owner, _driver.Screen.Width, _driver.Screen.Height, () => CommitNativeGameMenuCamera(session));
    }

    /// <summary>실제 지도 영역으로 즉시 적용하고 변경된 뷰를 표면·효과·음향에 전파한다.</summary>
    private void CommitNativeGameMenuCamera(HostSession session)
    {
        var view = _gameplay.Camera.RendererView; int beforeX = view.Pixels[0], beforeY = view.Pixels[1]; uint beforeZoom = view.Zoom;
        ConfigureMissionCameraViewport(session); session.CommitCameraNow();
        if (beforeX != view.Pixels[0] || beforeY != view.Pixels[1] || beforeZoom != view.Zoom)
        {
            PublishNativeCameraWorldView(session); _menuDirty = true;
        }
    }

    /// <summary>참가자 하위의 채팅 무시 토글을 같은 Client의 장기 무시 목록에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다. Y가 대상 구독자다.</param>
    /// <returns>무시 명령을 소비했으면 참이다.</returns>
    /// <remarks>cpp RawPlayerMenu.cpp 122행 Ignore chat 행의 상태 명령(0xee 추가·0xef 해제)이다. 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public bool DispatchNativePlayerIgnoreCommand(InputEvent input)
    {
        return PlayerIgnoreInput.Dispatch(input, _chatWindowGlobals.Ignored);
    }

    /// <summary>참가자 하위의 귓속말 토글을 현재 채팅 창의 실제 수신자 접두에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다. Y가 대상 구독자다.</param>
    /// <returns>귓속말 명령을 소비했으면 참이다.</returns>
    /// <remarks>cpp RawPlayerMenu.cpp 123행 Whisper To 행의 상태 명령(0x27 추가·0x101 해제)이다. 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public bool DispatchNativePlayerWhisperCommand(InputEvent input)
    {
        return PlayerWhisperInput.Dispatch(input, NativeChatWindows.BubblePlayerWhisper);
    }

    /// <summary>참가자 하위의 송금 명령을 현재 세션의 실제 경제·창 장치에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다. Y가 대상 소유자다.</param>
    /// <returns>송금 명령을 소비했으면 참이다.</returns>
    /// <remarks>cpppj UberGump.cpp 1707~1711행의 송금 일반 입력 결선이다. 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public bool DispatchNativePlayerSendMoneyCommand(InputEvent input)
    {
        if (!PlayerSendMoneyInput.IsSendMoneyCommand(input.Code)) return false;
        HostSession session = _missionSession ?? throw new InvalidOperationException("송금 일반 입력의 실제 Session 없음");
        if (!ReferenceEquals(session.Gameplay, _gameplay)) throw new InvalidOperationException("송금의 다른 Game/Session 상태");
        return PlayerSendMoneyInput.Dispatch(input, MoneyInputHooks(session));
    }

    /// <summary>같은 실제 세션의 현재 SP·Player·AI 지갑·로컬 송신을 송금 입력에 빌린다.</summary>
    /// <param name="session">현재 전투 세션이다.</param>
    /// <returns>메뉴·숫자 창이 같은 실제 장치를 쓰는 송금 갈고리다.</returns>
    /// <remarks>사용법은 일반 송금 분배와 숫자 창 확정이 호출한다. 근거: cpppj RawCampaignSession.cpp 4733행의 MoneyInputHooks와 같다.</remarks>
    private PlayerSendMoneyHooks MoneyInputHooks(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        byte[] players = session.PlayerRecords;
        return new PlayerSendMoneyHooks
        {
            Local = () => session.MissionPlayer.BattleOwner,
            Known = () => session.MissionPlayer.PlayerKnown,
            Editor = () => _gameplay.World.Editor,
            Mission = () => _gameplay.World.MissionPost,
            Checking = () => unchecked((uint)_gameplay.AiDebug.Checking.Value),
            Money = () => BitConverter.UInt32BitsToSingle(session.Sp.Get(session.MissionPlayer.BattleOwner)),
            CanAfford = amount => _gameplay.World.Editor != 0 || amount <= BitConverter.UInt32BitsToSingle(session.Sp.Get(session.MissionPlayer.BattleOwner)),
            Flags = owner => owner >= 9 ? throw new ArgumentOutOfRangeException(nameof(owner), "송금 대상 Player 범위 오류")
                : BinaryPrimitives.ReadUInt32LittleEndian(players.AsSpan(checked((int)owner * 180 + 0x50), 4)),
            AddLocal = amount => _surfaceGlobals.Storage.Reward().AddSp(session.MissionPlayer.BattleOwner, amount),
            AddOwner = (owner, amount) => _surfaceGlobals.Storage.Reward().AddSp(owner, amount),
            Wallet = (owner, amount) => _surfaceGlobals.Storage.Reward().CreditWallet(owner, amount),
            Send = packet => { _ = session.SendMissionRequest(9, new Memory<byte>(packet)); },
            NumberDialog = ShowNativeSendMoneyDialog,
            AskAll = target => (_menuInput ?? throw new InvalidOperationException("송금 묻기의 실제 Tell 미연결")).ShowTell($"asksend({target})"),
            Assertion = () => ErrorLog.Note("송금 inSingle 원문 진단"),
            AssertionAt = (expression, file, line) => ErrorLog.Note($"송금 원문 진단: {expression} ({file}:{line})"),
        };
    }

    /// <summary>원본 송금 숫자 창을 같은 실제 저장 창에 열고 현재 세션 경제로 확정한다.</summary>
    /// <param name="target">송금 대상 소유자다.</param>
    /// <remarks>사용법은 송금 X 입력의 숫자 창 갈고리다. 근거: cpppj UberGump.cpp 1709~1710행·UberEditor.inc 38행의 OpenSendMoneyDialog와 같다.</remarks>
    private void ShowNativeSendMoneyDialog(uint target)
    {
        var dialog = _saveFortDialog ?? throw new InvalidOperationException("송금 숫자 창의 실제 저장 창 미연결");
        HostSession session = _missionSession ?? throw new InvalidOperationException("송금 숫자 창의 실제 Session 없음");
        if (!ReferenceEquals(session.Gameplay, _gameplay)) throw new InvalidOperationException("송금 숫자 창의 다른 Game/Session 상태");
        uint token = dialog.ShowMoney(target);
        dialog.BindScenario(token, new SaveFortDialogContext
        {
            SendMoneyAccept = text => PlayerSendMoneyInput.ConfirmSendMoney(target, text, MoneyInputHooks(session)),
        });
        _menuDirty = true;
    }

    /// <summary>동맹 요청·파기·수락과 무승부 선언 명령을 현재 세션의 실제 참가자 송신에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <returns>네 명령 중 하나를 소비했으면 참이다.</returns>
    /// <remarks>cpppj UberGump.cpp 1753~1757행의 HandleAllianceRequestInput 결선을 DN 세션 전송에 잇는다. 2026-12-15 R6-G5a1b에서 추가했다. 2026-12-23 DN 2.394에서 동맹 세 명령을 더했다.</remarks>
    public bool DispatchNativeGameMenuAlliance(InputEvent input)
    {
        // 0xfb 요청·0xfa 파기·0x7e 수락·0xdb 무승부다.
        if ((input.Code & 0x03ffffffu) is not (0x020000fbu or 0x020000fau or 0x0200007eu or GameMenuCommands.DeclareDrawCommand)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        HostSession session = _missionSession ?? throw new InvalidOperationException("동맹·무승부 명령의 실제 Session 없음");
        return RawPlayerParticipation.HandleAllianceRequestInput(input.Code, input.Y, _chatWindowGlobals.AllianceRequests, session.PlayerRecords.AsSpan(), new AllianceRequestInputHooks
        {
            Clock = () => _clock.Milliseconds,
            Tell = text => (_menuInput ?? throw new InvalidOperationException("무승부 안내의 실제 Tell 없음")).ShowTell(text),
            LocalOwner = () => session.MissionPlayer.BattleOwner,
            Send = packet => { _ = session.SendMissionRequest(9, new Memory<byte>(packet)); },
        });
    }

    /// <summary>현재 월드의 ESC 문자 사건을 실제 선택·커서·메뉴에 전달한다.</summary>
    /// <param name="input">일반 Gump와 명령 뒤 남은 실제 입력이다.</param>
    /// <returns>월드 ESC가 소비했으면 참이다.</returns>
    /// <remarks>준비된 미션 또는 메타의 같은 Session을 사용하며, 모달과 로딩은 월드 분기로 넘기지 않는다.</remarks>
    public bool DispatchNativeGameMenuEscape(InputEvent input)
    {
        HostSession? session = _missionSession;
        return GameMenuEscape.Dispatch(input, new GameMenuEscapeHooks
        {
            Blocked = () => _nativeLoadingActive,
            WorldAvailable = () => NativeGameMenuSessionReady(session),
            PopupEmpty = () => (_mainMenu ?? throw new InvalidOperationException("게임 ESC의 실제 루트 없음")).Tree.LifeState.DialogCount == 0,
            CloseDialog = CloseNativeDialogByEscape,
            ResetSelection = () =>
            {
                HostSession current = session ?? throw new InvalidOperationException("게임 ESC의 실제 Session 없음");
                if (!current.HasActiveSelection) _ = EnsureNativeUserSelection(current, _surfaceGlobals.Storage.Types, _surfaceGlobals.Storage);
                _ = current.SelectViaActiveSelection(0, 0, 0);
            },
            CursorLockDepth = () => (session ?? throw new InvalidOperationException("게임 ESC의 실제 Session 없음")).Gameplay.Cursor.LockDepth,
            CancelCursor = () => (session ?? throw new InvalidOperationException("게임 ESC의 실제 Session 없음")).CancelCursorForState(),
            ClosePopups = () => (_htmlMenus ?? throw new InvalidOperationException("게임 ESC의 실제 메뉴 장치 없음")).RequestClosePopups(() => _menuDirty = true),
            ToggleMenu = ToggleNativeGameMenu
        });
    }

    /// <summary>게임 중 모달 창이 떠 있을 때의 ESC다. 안내 창은 닫고, 단계 브리핑은 그대로 두며, 옵션 창 위에서는 게임 메뉴 줄을 여닫는다.</summary>
    /// <returns>ESC를 소비했으면 참이다. 글자 입력창처럼 여기서 다루지 않는 창이면 거짓이다.</returns>
    /// <remarks>
    /// 근거: cpppj UberGump.cpp의 ESC 분기(`Tell Blank`·`ToggleGameMenu`)다. LAN 창은 창만 닫으면 대기실이 남으므로 Cancel과 같게 처리한다.
    /// 2026-12-25 DN 2.466에서 추가했다. 그 전에는 퇴각 확인 같은 창에서 ESC가 아무 일도 하지 않았다.
    /// </remarks>
    private bool CloseNativeDialogByEscape()
    {
        if (_htmlWindows?.AnyOpen == true)
        {
            HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("게임 ESC의 실제 메뉴 장치 없음");
            if (_nativeBriefingSerial != 0 && menus.ReferenceLiveSerial(_nativeBriefingSerial) != 0) return true;
            if (_lanSerial.Value != 0 && menus.ReferenceLiveSerial(_lanSerial.Value) != 0) _driver.Input.PushCommand(0x020000c4, 0, 6);
            else (_menuInput ?? throw new InvalidOperationException("게임 ESC의 실제 Tell 없음")).ShowTell("Blank");
            return true;
        }

        if (_multiplayerOptions?.IsOpen != true) return false;
        ToggleNativeGameMenu();
        return true;
    }
}
