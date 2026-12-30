// 14차 모드를 게임 프레임에 잇는다. 게임 값은 사본으로만 주고, 모드 명령은 사람 입력과 같은 큐로만 받는다.
using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host.Modding;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>모드의 시작·조회·입력·종료를 맡는 부분이다.</summary>
/// <remarks>2026-12-25 MOD-4(2.455)에서 cpppj <c>client/ClientMods</c>와 <c>UberGump</c>의 모드 호출을 옮겼다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>모드 실행기다. 켜진 모드가 있을 때만 만든다.</summary>
    private ModSessionRunner? _mods;
    /// <summary>모드 설정 관리자다.</summary>
    private ModManager? _modManager;
    /// <summary>게임을 켠 뒤 모드 설정을 확인했는지다.</summary>
    private bool _modsChecked;
    /// <summary>모드에 보이는 시각이다.</summary>
    private readonly ModGameClock _modClock = new();
    /// <summary>모드가 보고 있는 월드다. 월드가 바뀌면 새 미션 번호를 준다.</summary>
    private WeakReference<HostSession>? _modWorld;
    /// <summary>모드에 이미 종료를 알린 월드다. 정리되는 동안 다시 시작하지 않게 한다.</summary>
    private WeakReference<HostSession>? _modRetiredWorld;
    /// <summary>게임을 켠 뒤 모드가 본 미션 수다. 공개 미션 번호에 쓴다.</summary>
    private long _modSerial;
    /// <summary>현재 월드의 공개 미션 번호다.</summary>
    private string _modSession = "";
    /// <summary>미션 접속을 마쳤을 때의 난수 값 사본이다.</summary>
    private uint _modSeed;
    /// <summary>모드의 키 명령에 붙일 커서 위치다.</summary>
    private ModPointer _modPointer;

    /// <summary>모드를 쓸 수 있는 실행인지다. 고정 시각과 입력 스크립트 검사는 화면이 달라지지 않게 모드를 읽지도 않는다.</summary>
    private bool ModsAllowed => _startup is not null && _options.FixedFrameMs == 0 && _options.UiScriptPath is null;

    /// <summary>실행기를 처음 쓸 때 만든다.</summary>
    private ModSessionRunner Mods() => _mods ??= new ModSessionRunner(new ModSessionHost
    {
        Snapshot = ModSnapshot,
        SessionSeed = () => _modSeed,
        BeginInput = () => { InputEvent current = Poll(0); _modPointer = new(current.X, current.Y); },
        Commit = (output, sequence, id) =>
        {
            ModInputResult result = ModInputBoundary.Queue(output, sequence, id, ModSnapshot(), _driver.Input, ModInputBlocked(), _modPointer);
            if (result.Pointer is { } pointer) _modPointer = pointer;
            return result.Results;
        },
        HoldClock = PushNativeGamePause, ReleaseClock = PopNativeGamePause,
        Fault = (id, package, error) => { _modLanBattle?.MarkFault(id, package); _modManager?.Fault(id, package, error); },
    }, !ModsAllowed);

    /// <summary>모드 관리자를 처음 쓸 때 만든다. 배포 자료가 없으면 예외다.</summary>
    private ModManager Manager() => _modManager ??= new ModManager(UserDataRoot.Resolve(), ModTrustedSources.Load(), (packages, sources) => Mods().SetNextPackages(packages, sources), PickModFile);

    /// <summary>파일 열기 창으로 모드 파일을 고른다. 고르는 동안 게임 시계를 멈춘다.</summary>
    /// <remarks>2026-12-25 MOD-5a2에서 추가했다. Windows가 아니면 zenity나 kdialog를 쓴다.</remarks>
    private string? PickModFile()
    {
        PushNativeGamePause();
        try { return OperatingSystem.IsWindows() ? ModFilePicker.Pick(WindowsSdlWindow.NativeHandle(Window.Handle)) : ModFilePicker.PickPortable(); }
        finally { PopNativeGamePause(); }
    }

    /// <summary>옵션 메뉴에 넣을 모드 관리 행의 이름이다. 모드를 쓸 수 없는 실행이면 null이고 행을 만들지 않는다.</summary>
    private string? ModsOptionLabel() => ModsAllowed ? ModManagementPage.Label(ModLanguage) : null;
    /// <summary>현재 언어 번호다.</summary>
    private uint ModLanguage => ClientSurfaceGlobals.RootLanguageNumber(_startup?.Configuration.Configuration.Get("currentLanguage"));

    /// <summary>모드 관리 화면의 Tell을 처리한다. 다른 대상이면 교체 확인을 취소하고 거짓을 돌려준다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <remarks>2026-12-25 MOD-5a2에서 추가했다.</remarks>
    private bool DispatchModsTell(string target)
    {
        if (!ModManagementPage.IsTarget(target)) { _modManager?.CancelPending(); return false; }
        if (!ModsAllowed || _menuInput is not { } menu) return true;
        string body;
        try { body = Manager().Handle(target, ModLanguage); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException) { ErrorLog.RecordException("Open mod management", error); body = ModManagementPage.UnavailableBody(ModLanguage); }
        if (body.Length != 0) menu.ShowMods(body);
        return true;
    }

    /// <summary>게임을 켠 뒤 한 번, 설치한 모드가 있으면 읽어 다음 미션에 넘긴다. 없으면 엔진을 만들지 않는다.</summary>
    private void LoadStartupMods()
    {
        if (_modsChecked) return;
        _modsChecked = true;
        if (!ModsAllowed) return;
        try { if (File.Exists(ModStore.StatePath(UserDataRoot.Resolve()))) Manager().Initialize(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException) { ErrorLog.RecordException("Startup mods", error); }
    }

    /// <summary>모드가 볼 수 있는 미션 월드다. 메뉴·메타맵·편집기·접속 중에는 null이다.</summary>
    /// <param name="mission">미션 이름이다.</param>
    private HostSession? ModWorld(out string mission)
    {
        mission = "";
        if (_missionSession is not { PlayerRecordViewsReleased: false } session || _nativeLoadingActive || session.OwnerMode.Challenge || _gameplay.World.Editor != 0 || _gameplay.RuntimeCallActive(session)) return null;
        // LAN 전투는 참가자끼리 모드를 합의하고 로그인까지 마친 뒤에만 보인다(2026-12-25 DN 2.457 MOD-5b3).
        bool lan = _modLanBattle is not null;
        if (lan ? !_modLanBattle!.Ready || !session.LocalConnectionReady() : !_gameplay.World.MissionPost) return null;
        string? name = lan ? "LAN" : (_nativeGuideOwner?.Mission ?? CurrentMissionScript)?.Name;
        if (name is null) return null;
        if (_modRetiredWorld is { } retired && retired.TryGetTarget(out HostSession? old) && ReferenceEquals(old, session)) return null;
        // DN 미션은 참가자를 월드와 함께 넣으므로 로그인 단계 대신 자기 번호와 참가 표시로 접속 완료를 판정한다.
        uint owner = session.MissionPlayer.BattleOwner;
        if (session.MissionPlayer.PlayerKnown == 0 || owner is 0 or > 8 || (session.PlayerRecords[(int)owner * 180 + 0x50] & 1) == 0 || !session.Sp.Initialized) return null;
        mission = name;
        return session;
    }

    /// <summary>모드에 줄 조회 사본이다. 게임 상태와 난수를 바꾸지 않는다.</summary>
    private ModJson ModSnapshot()
    {
        int width = _driver.Screen.Width, height = _driver.Screen.Height;
        if (ModWorld(out string mission) is not { } session) return ModInputBoundary.EmptySnapshot(width, height);
        if (_modWorld is null || !_modWorld.TryGetTarget(out HostSession? observed) || !ReferenceEquals(observed, session))
        {
            _modWorld = new(session); _modSession = "session-" + ++_modSerial; _modClock.Reset();
            _modSeed = _modLanBattle?.Seed ?? _stateResources.FortCoreSeed.Value;
            // LAN은 관리 화면의 다음 설정이 아니라 대기실에서 고정한 모드를 쓴다.
            if (_modLanBattle is { } battle) Mods().SetSessionPackages(_modSession, battle.SessionPackages(), battle.Frozen.Sources);
        }
        ScreenRect map = NativeMapView();
        uint local = session.MissionPlayer.BattleOwner;
        ModJson state = ModJson.Object().Set("sessionId", _modSession).Set("mission", mission).Set("gameSeconds", _modClock.Observe(_clientClock.Frame.Value.Game))
            .Set("localOwner", local is >= 1 and <= 8 ? (long)local : new ModJson()).Set("paused", _clientClock.Clock.IsPaused())
            .Set("logicalSize", ModJson.Object().Set("width", width).Set("height", height))
            .Set("mapRect", ModJson.Object().Set("left", map.Left).Set("top", map.Top).Set("right", map.Right).Set("bottom", map.Bottom));
        ModJson players = ModJson.Array(), selection = new();
        // 사람이 참가했거나 인공지능이 있는 번호만 보인다.
        for (uint owner = 1; owner <= 8; owner++)
        {
            if ((session.PlayerRecords[(int)owner * 180 + 0x50] & 1) == 0 && session.AiBrains.GetValueOrDefault(owner) == 0) continue;
            ModJson allies = ModJson.Array();
            for (uint other = 1; other <= 8; other++) if (other != owner && session.Alliances[owner * 9 + other] != 0) allies.Push((long)other); // 방향이 있는 동맹표다.
            players.Push(ModJson.Object().Set("owner", (long)owner).Set("stormPower", (long)ModInputBoundary.PublicStormPower(BitConverter.UInt32BitsToSingle(session.Sp.Get(owner)))).Set("allies", allies));
        }
        uint selected = session.Gameplay.Selection.Selected.Value;
        if (selected >= 5 && selected < session.Pool.Capacity)
        {
            ReadOnlySpan<byte> raw = session.Pool.Slot((int)selected);
            // 빈 칸과 지형은 선택으로 보이지 않는다.
            if ((raw[11] & 7) == 0 && raw[10] >= 70)
                selection = ModJson.Object().Set("typeId", raw[10]).Set("owner", raw[34]).Set("health", session.Reward.HasHitPoints((int)selected) ? (long)BinaryPrimitives.ReadUInt32LittleEndian(raw[26..]) : 0L);
        }
        return ModInputBoundary.ValidateSnapshot(ModJson.Object().Set("state", state).Set("players", players).Set("selection", selection));
    }

    /// <summary>창·메뉴·채팅·글자 입력이 열려 있거나 사람이 마우스를 누르고 있어 모드 명령을 받지 않을 때인지다.</summary>
    private bool ModInputBlocked()
    {
        if (_mainMenu is not { } menu || _textEntry is not { } entry) return true;
        if (menu.Tree.LifeState.CurrentDialog != 0 || menu.Tree.LifeState.Focus != 0 || (_htmlMenus?.State.Instances ?? 0) != 0 || (_htmlWindows?.State.Instances ?? 0) != 0
            || NativeArrowHelpOpen() || (_nativeChatGeometry?.InputVisible() ?? 0) != 0 || entry.AcceptsCharacters()) return true;
        // 사람이 누르는 중에 모드가 떼면 끌기가 끊긴다.
        foreach (uint button in (ReadOnlySpan<uint>)[InputCode.LeftButton, InputCode.RightButton, InputCode.MiddleButton]) if ((Poll(button).Code & InputCode.Release) == 0) return true;
        return false;
    }

    /// <summary>사람 입력을 모두 넣은 뒤, 큐를 처리하기 직전에 모드 명령을 넣는다.</summary>
    private void ModsBeforeInput() => _mods?.BeforeInput();
    /// <summary>프레임의 게임 처리와 그리기가 끝난 뒤 모드에 사건을 보낸다.</summary>
    private void ModsAfterFrame() { LoadStartupMods(); _mods?.AfterFrame(); }
    /// <summary>미션이 끝날 때 월드를 반납하기 전에 모드를 끝낸다. 여러 곳에서 불러도 처음 한 번만 알린다.</summary>
    /// <param name="reason">끝난 이유다. <see cref="ModSessionRunner.End"/>를 따른다.</param>
    private void EndMods(string reason)
    {
        if (_mods is null) return;
        _modRetiredWorld = _modWorld;
        _mods.End(reason);
    }
    /// <summary>게임을 끝내거나 설정을 초기화할 때 모드를 모두 반납한다. 그 뒤의 오류는 저장하지 않는다.</summary>
    private void DisposeMods()
    {
        EndMods("destroy");
        RetireLanModBattle();
        CloseLanRecovery();
        _modManager?.Dispose(); _modManager = null;
        _mods?.Dispose(); _mods = null;
        _modsChecked = true;
    }
}
