using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using System.Buffers.Binary;
using System.Text;

namespace Netstorm.Client.Host; // 실제 Game·Session·공통 Gump의 메뉴 조립 경계다.

/// <summary>cpppj UberGump.cpp의 게임 메뉴 작성 부모를 실제 세션과 공통 메뉴에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 세션과 같은 SP 검산 주소를 빌린 가로 메뉴 상태다.</summary>
    private GameMenuBarState? _nativeGameMenuBar;
    /// <summary>참가자 메뉴를 닫거나 세션을 교체해도 유지할 정적 송금 문자열이다.</summary>
    private readonly PlayerMenuState _nativePlayerMenuState = new();

    /// <summary>현재 CS의 같은 참가자 40행을 복사 없이 빌린다.</summary>
    private ReadOnlyMemory<byte> NativeMetaParticipantRecords() => _challenge.Bytes.Slice(RawChallengeState.ParticipantOffset,
        RawChallengeState.ParticipantCount * RawChallengeState.ParticipantBytes);
    /// <summary>현재 게임 메뉴의 마지막 생성순번이며 아직 만들지 않았으면 0이다.</summary>
    public uint NativeGameMenuSerial => _nativeGameMenuBar?.MenuSerial ?? 0;

    /// <summary>현재 참가자의 이름을 실제 Chat 식별자로 풀어 같은 입력창의 귓속말 대상을 조회한다.</summary>
    private byte NativePlayerWhispered(uint subscriber)
    {
        byte[] record = new byte[PlayerIdentityValues.RecordBytes]; RawPlayerIdentity.Initialize(record, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4, 4), subscriber);
        if (!ResolveNativeChatIdentity(record)) return 0;
        int end = record.AsSpan(8, 41).IndexOf((byte)0);
        if (end < 0) throw new InvalidOperationException("참가자 귓속말 이름의 실제 NUL 없음");
        string name = Encoding.Latin1.GetString(record, 8, end);
        return NativeChatWindows.Window.ContainsRecipient(_chatWindowGlobals.Current.Value, name) ? (byte)1 : (byte)0;
    }

    /// <summary>현재 controlled 스택에 같은 실제 세션의 개별 참가자 하위를 작성한다.</summary>
    /// <param name="subscriber">하위를 작성할 현재 구독자다.</param>
    /// <returns>완성된 controlled 자식 메뉴 토큰이다.</returns>
    /// <remarks>주소는 외부 DNS 호출 없이 해석하며 메타 기록은 현재 CS의 실제 부분 뷰를 빌린다.</remarks>
    public uint BuildNativePlayerMenu(uint subscriber)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("참가자 메뉴의 현재 실제 Session 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("참가자 메뉴의 실제 Gump 장치 없음");
        if (!ReferenceEquals(session.Gameplay, _gameplay)) throw new InvalidOperationException("참가자 메뉴의 다른 Game/Session 상태");
        var presentation = new GameMenuGameHooks(); BindNativeGameMenuPresentation(presentation);
        var hooks = new PlayerMenuHooks
        {
            Translate = presentation.Translate, Print = PlayerMenuText.Format,
            AllowSend = () => session.BattleOptions[13] != 0,
            AllowOffer = () => session.BattleOptions[11] != 0,
            AllowBreak = () => session.BattleOptions[12] != 0,
            Ignored = _chatWindowGlobals.Ignored.Contains, Whispered = NativePlayerWhispered,
            ParseAddress = (text, port) => _ = ClientPlayerMenuAddress.Parse(text, unchecked((int)port)),
            Reliability = participant => ClientMetaPlayerReliability.Calculate(session.OwnerMode.Challenge, participant, index => _challenge.Participant(index)),
            Assertion = kind => ErrorLog.Note("참가자 메뉴 원본 진단: " + kind)
        };
        PlayerMenuControlsBinding.Bind(hooks, menus.Widgets, menus.Controls, menus.Menu);
        var identity = new PlayerIdentityReads
        {
            Address = () => _gameplay.LocalAddress.Value,
            UnknownName = () => "SOMEONE",
            MetaView = NativeMetaParticipantRecords
        };
        return session.OpenSessionPlayerMenu(subscriber, [], _chatGlobals.Records, identity, _nativePlayerMenuState, hooks);
    }

    /// <summary>현재 적재된 미션·편집 세션의 게임 메뉴를 같은 실제 Gump 루트에 작성한다.</summary>
    /// <param name="playerList">참이면 원본처럼 중앙 참가자 목록을 직접 작성한다.</param>
    /// <returns>부착된 메뉴의 실제 토큰이다.</returns>
    /// <remarks>메뉴 명령 입력과 개별 참가자·치트 하위는 별도 연결이 필요하며 미연결 갈래는 명시 실패한다.</remarks>
    public uint OpenNativeGameMenu(bool playerList = false)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("게임 메뉴의 현재 실제 Session 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("게임 메뉴의 실제 메뉴 장치 없음");
        var startup = _startup ?? throw new InvalidOperationException("게임 메뉴의 실제 시작 설정 없음");
        IntBox tracking = session.GameMenuTrackingOffset();
        if (_nativeGameMenuBar is null || !ReferenceEquals(_nativeGameMenuBar.Checksum, tracking))
            _nativeGameMenuBar = new GameMenuBarState(tracking);
        menus.SetPalette(_driver.Screen.Colors());
        menus.OpenAttached(() =>
        {
            var hooks = new GameMenuGameHooks(); BindNativeGameMenuOuter(hooks);
            GameMenuControlsBinding.Bind(hooks, menus.Widgets, menus.Controls, menus.Menu, _scriptStrings.Store);
            hooks.Node = menus.Tree.Node;
            hooks.PlayerMenu = BuildNativePlayerMenu;
            // 편집 화면의 Edit 메뉴에만 시나리오 편집 행을 더한다. 2026-12-19 2.323
            if (_gameplay.World.Editor != 0) hooks.ScenarioCommand = EditorScenarioController.OpenCommand;
            hooks.CompatibilityResolutions = GameMenuCompatibility.Resolutions;
            // FSR 장치가 준비된 환경에서만 12개 출력 행을 더하고, 체크는 표시 크기로 읽는다. 2026-12-19 2.321
            hooks.PresentSize = () => (unchecked((uint)NativeDisplaySize.X), unchecked((uint)NativeDisplaySize.Y));
            hooks.FsrResolutions = GpuScalingReady ? Netstorm.Client.Display.ScreenResolutions.FsrChoices : [];
            int frameQuality = Netstorm.Client.Display.FrameQualityOption.Parse(startup.Configuration.Configuration.Get(Netstorm.Client.Display.FrameQualityOption.ConfigKey));
            hooks.CompatibilityFrameQualities = [("Basic", 0, frameQuality == 0), ("Enhanced", 1, frameQuality == 1)];
            hooks.CompatibilityLanguages = GameMenuCompatibility.LanguageChoices(
                ClientSurfaceGlobals.RootLanguageNumber(startup.Configuration.Configuration.Get("currentLanguage")));
            hooks.PostProcessOptions = GpuScalingReady; // 후처리 장치가 준비된 환경에서만 게임 중 Anti-Aliasing 행을 노출한다. 2026-12-22 DN-OPTTR-1-04
            hooks.EnhancedAssetsOption = EnhancedAssetsAvailable; // 2026-12-25 DN-ENH-4
            hooks.ModsOptionLabel = ModsOptionLabel() is { } modsLabel ? GameMenuCompatibility.FontBytes(modsLabel) : null; // 2026-12-25 MOD-5a2
            hooks.NextWave = KeepIslandMenuRow(); // 2026-12-29 DN-KYIS-03
            session.BindGameMenuSession(hooks);
            if (playerList) return new RawGameMenuPlayers(hooks).Open(true);
            Func<uint, uint> globals = hooks.Global!;
            var bar = new GameMenuBarHooks
            {
                Prepare = session.PrepareGameMenus,
                Translate = hooks.Translate,
                // 출하 설정에 helpWord가 없으면 캐시를 바꾸지 않고 현재 언어의 기본 제목을 표시한다.
                About = () => _localState.HelpWord.Value ?? TranslateNativeChatText("Help"),
                TechnicalHelp = () =>
                {
                    string? executable = startup.Configuration.Configuration.Get("techHelpExe");
                    string? file = startup.Configuration.Configuration.Get("techHelpFile");
                    return !string.IsNullOrEmpty(executable) && !string.IsNullOrEmpty(file)
                        && startup.Files.TryReadAllBytes(executable) is not null && startup.Files.TryReadAllBytes(file) is not null ? 1u : 0u;
                },
                Read = value => value switch
                {
                    GameMenuBarValue.Editor => globals(0x5c85a4),
                    GameMenuBarValue.Battle => globals(0x594fbc),
                    GameMenuBarValue.Mission => globals(0x594fa4),
                    GameMenuBarValue.Cheat => globals(0x5cab30),
                    GameMenuBarValue.Width => unchecked((uint)_driver.Screen.Width),
                    GameMenuBarValue.Left => unchecked((uint)NativeMapView().Left),
                    GameMenuBarValue.Root => menus.MenuRoot,
                    _ => throw new ArgumentOutOfRangeException(nameof(value), "게임 메뉴의 실제 전역 종류 오류")
                },
                Child = child => child switch
                {
                    GameMenuBarChild.Game => new RawGameMenuGame(hooks).Open(),
                    GameMenuBarChild.Edit => new RawGameMenuEdit(hooks).Open(),
                    GameMenuBarChild.View => new RawGameMenuView(hooks).Open(),
                    GameMenuBarChild.Options => new RawGameMenuOptions(hooks).Open(),
                    GameMenuBarChild.Players => new RawGameMenuPlayers(hooks).Open(),
                    GameMenuBarChild.Cheat => menus.CreateCheatMenu(hooks.Translate ?? throw new InvalidOperationException("치트 메뉴의 실제 번역 없음"), () => globals(0x54287c)),
                    _ => throw new ArgumentOutOfRangeException(nameof(child), "게임 메뉴의 실제 하위 종류 오류")
                }
            };
            RawGameMenuBar.BindControls(bar, menus.Widgets, menus.Controls, menus.Menu, menus.Tree.Node, _scriptStrings.Store);
            return new RawGameMenuBar(_nativeGameMenuBar!, bar).Open();
        }, () => _menuDirty = true, false);
        return menus.Popup;
    }
}
