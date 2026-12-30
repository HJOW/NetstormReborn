using Netstorm.Client.Input;

// 실제 10.78 메뉴가 읽는 명령 전역의 초기 ID와 스크립트 이름을 현재 입력 큐에 연결한다.
namespace Netstorm.Client.Input;

// 실제 10.78 메뉴가 읽는 명령 전역의 초기 ID를 현재 제품의 동일 명령 ID로 해석한다.
public static class GameMenuCommands
{
    /// <summary>5429a8의 원문 초기 DWORD다.</summary>
    /// <remarks>사용법은 주소표 조회 때 초기 간헐천 명령 값을 적는다. cpppj client/AiUtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CreateInitialGeysersCommand = 0x020000adu;

    /// <summary>5429f8의 원문 초기 DWORD다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/AiUtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint BrainCrankMoneyCommand = 0x020000c1u;

    /// <summary>5428d8의 원문 초기 DWORD다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/AiUtilityCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint AiParamSetCommand = 0x02000078u;

    /// <summary>5429d0의 실제 초기 일반 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 MakeAi 명령 값을 적는다. cpppj client/MakeAiCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint MakeAiCommand = 0x020000b7u;

    /// <summary>542760의 실제 진단 명령이며 기본 메뉴 노출은 바꾸지 않는다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/DrawWater.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint DrawWaterCommand = 0x0200001au;

    /// <summary>542a34의 조건부 AI 메뉴 실제 현재 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/AiDebugCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint AiReportingCommand = 0x020000d0u;

    /// <summary>542a38의 실제 진단 전환 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/AiDebugCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint DebugSwitchCommand = 0x020000d1u;

    /// <summary>542964의 실제 일반 입력 전용 Help 출력 부모 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/QuickHelpList.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CreateHelpListCommand = 0x0200009cu;

    /// <summary>542764의 원문 두 현재 옵션 명령 중 글꼴 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/PresentationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangeFontFaceCommand = 0x0200001bu;

    /// <summary>542a68의 원문 두 현재 옵션 명령 중 음질 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/PresentationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangeSoundQualityCommand = 0x020000ddu;

    /// <summary>542b84의 원문 추가 지식 선택 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/RawKnowledgeMenu.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ShowTecSideMenuCommand = 0x02000132u;

    /// <summary>542b88의 원문 추가 지식 선택 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/RawKnowledgeMenu.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ShowTecMenu2Command = 0x02000133u;

    /// <summary>542988의 원문 두 언어 명령 중 설정 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/LanguageRequest.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint SetLanguageCommand = 0x020000a5u;

    /// <summary>54298c의 원문 두 언어 명령 중 변경 알림 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/LanguageRequest.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint LanguageChangedCommand = 0x020000a6u;

    /// <summary>PlayIntro 이름의 초기 DWORD다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/IntroMenu.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint PlayIntroCommand = 0x020000d8u;

    /// <summary>RecheckCD의 이름·메타·큐 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. 실제 CD 재탐색이 아니라 현재 serial 정리다. cpppj client/RecheckCdInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint RecheckCdCommand = 0x020000fdu;

    /// <summary>연속 화면 저장의 이름과 정수 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/CaptureInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CaptureCommand = 0x0200009du;

    /// <summary>원문 URL의 이름·숫자·HTML 버튼 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/UrlInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint UrlCommand = 0x0200005bu;

    /// <summary>현재 Runtime 생성 부모만 허용하는 일반 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/CreateAtInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CreateAtCommand = 0x020000e0u;

    /// <summary>원문 DestroyAt의 문자열 토큰 일반 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/DestroyAtInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint DestroyAtCommand = 0x020000e1u;

    /// <summary>원본 542954의 명령 번호다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/AddRandomInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint AddRandomCommand = 0x02000098u;

    /// <summary>원문의 제단 업그레이드 요청 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/RitualChoiceInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint UpgradeAltarCommand = 0x020000d4u;

    /// <summary>원문의 기술 선택 6b 요청 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/RitualChoiceInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint GetNewTechCommand = 0x020000d5u;

    /// <summary>원문의 시간 초과 SP 보상 선택 요청 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj client/RitualChoiceInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint RequestStormpowerCommand = 0x020000f9u;

    /// <summary>54279c의 세 설정 명령 중 팔레트 명령이다.</summary>
    /// <remarks>사용법은 특별 주소 조회 때 사용한다. cpppj client/ConfigurationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangePalCommand = 0x02000029u;

    /// <summary>54291c의 세 설정 명령 중 우선순위 명령이다.</summary>
    /// <remarks>사용법은 특별 주소 조회 때 사용한다. cpppj client/ConfigurationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ChangePriorityCommand = 0x0200008au;

    /// <summary>542a10의 세 설정 명령 중 Fort 종류 명령이다.</summary>
    /// <remarks>사용법은 특별 주소 조회 때 사용한다. cpppj client/ConfigurationCommandInput.h와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint SetFortTypeCommand = 0x020000c7u;

    /// <summary>보호 PE543148의 명시 owner View 명령이다.</summary>
    /// <remarks>사용법은 주소표 조회 때 사용한다. cpppj GameMenuCommands.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint ViewPriestCommand = 0x020000b8u;

    /// <summary>00542a60의 실제 무승부 선언 명령이다.</summary>
    /// <remarks>사용법은 게임 메뉴 무승부 행의 실제 분배 때 사용한다. cpppj GameMenuCommands.cpp와 같고 2026-12-15 R6-G5a1b에서 추가됐다.</remarks>
    public const uint DeclareDrawCommand = 0x020000dbu;

    /// <summary>00542xxx는 원문 주소 식별자다. 런타임 호스트 포인터로 역참조하지 않는다.</summary>
    /// <remarks>사용법은 주소 조회 때 순서대로 비교한다. 64쌍이며 cpppj GameMenuCommands.cpp와 같은 순서다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static readonly (uint Address, uint Command)[] Commands =
    [
        (0x005429a8u, CreateInitialGeysersCommand),
        (0x005429f8u, BrainCrankMoneyCommand),
        (0x005428d8u, AiParamSetCommand),
        (0x005429d0u, MakeAiCommand),
        (0x005427a4u, 0x0200002bu),
        (0x00542760u, DrawWaterCommand),
        (0x00542a34u, AiReportingCommand),
        (0x00542a38u, DebugSwitchCommand),
        (0x00542964u, CreateHelpListCommand),
        (0x00542764u, ChangeFontFaceCommand),
        (0x00542a68u, ChangeSoundQualityCommand),
        (0x00542b84u, ShowTecSideMenuCommand),
        (0x00542b88u, ShowTecMenu2Command),
        (0x00542988u, SetLanguageCommand),
        (0x0054298cu, LanguageChangedCommand),
        (0x00542984u, 0x020000a4u),
        (0x00542b40u, 0x0200011cu),
        (0x00542b44u, 0x0200011eu),
        (0x00542a54u, PlayIntroCommand),
        (0x00542ae8u, RecheckCdCommand),
        (0x00542968u, CaptureCommand),
        (0x00542864u, UrlCommand),
        (0x00542a74u, CreateAtCommand),
        (0x00542a78u, DestroyAtCommand),
        (0x00542954u, AddRandomCommand),
        (0x0054287cu, 0x02000061u),
        (0x00542780u, 0x02000022u),
        (0x005427b8u, 0x02000030u),
        (0x005428acu, 0x0200006du),
        (0x005428dcu, 0x02000079u),
        (0x00542914u, 0x02000088u),
        (0x00542924u, 0x0200008cu),
        (0x00542928u, 0x0200008du),
        (0x00542938u, 0x02000091u),
        (0x00542944u, 0x02000094u),
        (0x00542948u, 0x02000095u),
        (0x0054295cu, 0x0200009au),
        (0x005427acu, 0x0200002du),
        (0x00542a44u, UpgradeAltarCommand),
        (0x00542a48u, GetNewTechCommand),
        (0x00542ad8u, RequestStormpowerCommand),
        (0x00542970u, 0x0200009fu),
        (0x00542974u, 0x020000a0u),
        (0x005429acu, 0x020000aeu),
        (0x005429d4u, 0x020000b8u),
        (0x005429fcu, 0x020000c2u),
        (0x00542a08u, 0x020000c5u),
        (0x00542a0cu, 0x020000c6u),
        (0x00542a20u, 0x020000cbu),
        (0x00542a30u, 0x020000cfu),
        (0x00542a28u, 0x020000cdu),
        (0x00542a4cu, 0x020000d6u),
        (0x00542a60u, DeclareDrawCommand),
        (0x00542ae0u, 0x020000fbu),
        (0x00542adcu, 0x020000fau),
        (0x005428f0u, 0x0200007eu),
        (0x00542a8cu, 0x020000e6u),
        (0x00542a90u, 0x020000e7u),
        (0x00542aa0u, 0x020000ebu),
        (0x00542ab4u, 0x020000f0u),
        (0x00542ab8u, 0x020000f1u),
        (0x00542700u, 0x02000001u),
        (0x005429ecu, 0x020000beu),
        (0x00542b54u, 0x02000123u),
    ];

    /// <summary>등록한 원문 전역과 동일 명령 ID의 첫 쌍만 반환한다.</summary>
    /// <param name="address">조회할 원문 전역 주소다.</param>
    /// <returns>같은 명령 ID며 없으면 비어 있다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 주소 조회 때 호출한다. cpppj GameMenuCommands.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint? GameMenuCommandValue(uint address)
    {
        // 개발자 Ctrl+Shift+F7도 원문의 NextStage 전역과 같은 명령을 큐에 예약한다.
        if (address == 0x00542a40u)
        {
            return 0x020000d3u;
        }

        // 세 설정 명령의 원문 현재 전역도 같은 숫자 조회로 연결한다.
        if (address == 0x0054279cu)
        {
            return ChangePalCommand;
        }

        if (address == 0x0054291cu)
        {
            return ChangePriorityCommand;
        }

        if (address == 0x00542a10u)
        {
            return SetFortTypeCommand;
        }

        // 주소와 명령 숫자를 뒤바꾸지 않는다.
        foreach ((uint source, uint value) in Commands)
        {
            if (source == address)
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>원본 이름 비교 전체를 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 이름이다.</returns>
    /// <remarks>사용법은 원문 이름표 체인 뒤의 직접 이름 조회 때 호출한다. 이름 비교만 원문 ASCII 대소문자를 무시한다. cpppj GameMenuCommands.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string LowerName(string name)
    {
        char[] lowered = new char[name.Length];
        // 명령 이름의 ASCII 대문자를 소문자로 바꾼 글자 배열을 만든다.
        for (int index = 0; index < name.Length; index++)
        {
            char value = name[index];
            lowered[index] = value is >= 'A' and <= 'Z' ? (char)(value + 32) : value;
        }

        return new(lowered);
    }

    /// <summary>원본 name→ID표에서 확인한 메뉴 확인창의 필수 이름이다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>같은 명령 ID며 미등록은 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트·HTML·메뉴 버튼 이름 조회 때 호출한다. 체인 순서는 원문과 같고 직접 이름표는 보호 PE의 실제 이름만 허용하며 신규 메뉴를 추가하지 않는다. cpppj GameMenuCommands.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint GameMenuScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        uint makeAi = MakeAiCommandInput.MakeAiCommandScriptCode(name);
        if (makeAi != 0xffffffffu)
        {
            return makeAi;
        }

        uint ai = AiUtilityCommandInput.AiUtilityCommandScriptCode(name);
        if (ai != 0xffffffffu)
        {
            return ai;
        }

        uint createAt = CreateAtInput.CreateAtScriptCode(name);
        if (createAt != 0xffffffffu)
        {
            return createAt;
        }

        uint water = DrawWaterCommandInput.DrawWaterScriptCode(name);
        if (water != 0xffffffffu)
        {
            return water;
        }

        uint aiDebug = AiDebugCommandInput.AiDebugCommandScriptCode(name);
        if (aiDebug != 0xffffffffu)
        {
            return aiDebug;
        }

        uint helpList = QuickHelpCommandInput.CreateHelpListScriptCode(name);
        if (helpList != 0xffffffffu)
        {
            return helpList;
        }

        uint presentation = PresentationCommandInput.PresentationCommandScriptCode(name);
        if (presentation != 0xffffffffu)
        {
            return presentation;
        }

        uint utility = UtilityCommandInput.UtilityCommandScriptCode(name);
        if (utility != 0xffffffffu)
        {
            return utility;
        }

        uint configured = ConfigurationCommandInput.ConfigurationCommandScriptCode(name);
        if (configured != 0xffffffffu)
        {
            return configured;
        }

        uint effect = ScenarioEffectInput.ScenarioEffectScriptCode(name);
        if (effect != 0xffffffffu)
        {
            return effect;
        }

        uint @object = ScenarioObjectInput.ScenarioObjectScriptCode(name);
        if (@object != 0xffffffffu)
        {
            return @object;
        }

        uint vortex = VortexCommandInput.VortexCommandScriptCode(name);
        if (vortex != 0xffffffffu)
        {
            return vortex;
        }

        string key = LowerName(name);
        if (key == "metarefresh")
        {
            return 0x020000c6u;
        }

        if (key == "battledesc")
        {
            return 0x020000f3u;
        }

        if (key == "jointestbattle")
        {
            return 0x0200002bu;
        }

        if (key == "chalsailjoinbattle")
        {
            return 0x0200006bu;
        }

        if (key == "chalsailpos")
        {
            return 0x0200006cu;
        }

        if (key == "chalforcejoinbattle")
        {
            return 0x020000e3u;
        }

        if (key == "chaljoinbattlenowarning")
        {
            return 0x020000feu;
        }

        if (key == "querydecendtochallevel")
        {
            return 0x020000e8u;
        }

        if (key == "decendtochallevel")
        {
            return 0x020000a4u;
        }

        if (key == "requestmenu")
        {
            return 0x0200011cu;
        }

        if (key == "refreshplayers")
        {
            return 0x0200011eu;
        }

        if (key == "requestalliance")
        {
            return 0x020000fbu;
        }

        if (key == "breakalliance")
        {
            return 0x020000fau;
        }

        if (key == "confirmalliance")
        {
            return 0x0200007eu;
        }

        if (key == "declaredraw")
        {
            return 0x020000dbu;
        }

        if (key == "serverforcebattlestart")
        {
            return 0x020000f5u;
        }

        if (key == "delstatefile")
        {
            return 0x020000acu;
        }

        if (key == "statereconnect")
        {
            return 0x020000abu;
        }

        if (key == "forceserverdeath")
        {
            return 0x020000a9u;
        }

        if (key == "setlanguage")
        {
            return SetLanguageCommand;
        }

        if (key == "languagechanged")
        {
            return LanguageChangedCommand;
        }

        if (key == "playintro")
        {
            return PlayIntroCommand;
        }

        if (key == "url")
        {
            return UrlCommand;
        }

        if (key == "capture")
        {
            return CaptureCommand;
        }

        if (key == "recheckcd")
        {
            return RecheckCdCommand;
        }

        if (key == "addrandom")
        {
            return AddRandomCommand;
        }

        if (key == "destroyat")
        {
            return DestroyAtCommand;
        }

        if (key == "changemoney")
        {
            return 0x02000061u;
        }

        if (key == "playsound")
        {
            return 0x0200009au;
        }

        if (key == "viewpriest")
        {
            return 0x020000b8u;
        }

        if (key == "setallbridge")
        {
            return 0x020000d6u;
        }

        if (key == "digup")
        {
            return 0x0200002du;
        }

        if (key == "quitapp")
        {
            return 0x02000001u;
        }

        if (key == "requestquitapp")
        {
            return 0x02000094u;
        }

        if (key == "menujustclosed")
        {
            return 0x020000beu;
        }

        if (key == "reloadtheams")
        {
            return 0x02000123u;
        }

        if (key == "pause")
        {
            return 0x020000cfu;
        }

        if (key == "techhelp")
        {
            return 0x02000049u;
        }

        if (key == "getnewtech")
        {
            return GetNewTechCommand;
        }

        if (key == "requeststormpower")
        {
            return RequestStormpowerCommand;
        }

        if (key == "upgradealtar")
        {
            return UpgradeAltarCommand;
        }

        if (key == "getfulldeck")
        {
            return 0x020000cdu;
        }

        if (key == "toggleminimap")
        {
            return 0x02000037u;
        }

        if (key == "togglebottomgump")
        {
            return 0x02000088u;
        }

        if (key == "addisland")
        {
            return 0x02000022u;
        }

        if (key == "savegomain")
        {
            return 0x020000cbu;
        }

        if (key == "telltip")
        {
            return 0x020000ebu;
        }

        if (key == "newfort")
        {
            return 0x02000079u;
        }

        if (key == "screenmodeabschange")
        {
            return 0x02000030u;
        }

        if (key == "screenmodechange")
        {
            return 0x02000002u;
        }

        if (key == "acceptscreenmodechange")
        {
            return 0x020000e4u;
        }

        return 0xffffffffu;
    }

    /// <summary>실제 큐 연결 허용과 선택 후 미연결 명령 진단에 같은 표를 쓴다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <returns>실제 메뉴·하위 명령이면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 메뉴 명령 분류 때 호출한다. 설정·유틸리티는 같은 분배가 처리하는 명령만 허용하고, 주소표 값과 TechnicalHelp·화면 조정/확인 세 기본 전역을 함께 허용한다. cpppj GameMenuCommands.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsGameMenuCommand(uint code)
    {
        if (ConfigurationCommandInput.IsConfigurationCommand(code))
        {
            return true;
        }

        if (UtilityCommandInput.IsUtilityCommand(code))
        {
            return true;
        }

        // 같은 값의 주소 항목이 여럿이어도 허용 결과는 같다.
        foreach ((uint _, uint value) in Commands)
        {
            if (value == code)
            {
                return true;
            }
        }

        return code == 0x02000049u || code == 0x02000002u || code == 0x020000e4u;
    }

    /// <summary>원문은 uVar&amp;03ffffff 전체가 1b일 때만 ESC이며 일반 명령 ID의 하위 BYTE를 키로 쓰지 않는다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <returns>ESC 누름이면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 ESC 판정 때 호출한다. cpppj GameMenuCommands.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool IsEscapeKeyPress(InputEvent input)
    {
        // 실제 키보드의 ESC는 키 코드(0x1b0000)와 글자(0x1b) 두 사건으로 온다. 글자만 받아야 게임 메뉴가
        // 열리자마자 다시 닫히지 않는다. 2.354에서 키 코드도 받게 한 것을 2026-12-22 2.370에서 되돌렸다.
        return (input.Code & InputCode.Release) == 0 && (input.Code & 0x03ffffffu) == 0x1bu;
    }

    /// <summary>원본 004d95ce의 F9/Shift+F9를 Player List/정지 명령으로 예약하며 뗌과 Ctrl은 거부한다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="queue">같은 실제 입력 큐다.</param>
    /// <returns>예약했으면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 F9 판정 때 호출한다. Alt는 별도로 거부하지 않으며 Shift만 목적 명령을 바꾼다. cpppj GameMenuCommands.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool QueuePlayerListKey(InputEvent input, InputQueue queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        if ((input.Code & (InputCode.Release | InputCode.Control)) != 0)
        {
            return false;
        }

        if ((input.Code & 0x03ffffffu) != ((uint)0x78 << InputCode.VirtualKeyShift))
        {
            return false;
        }

        queue.PushCommand((input.Code & InputCode.Shift) != 0 ? 0x020000cfu : 0x020000f0u, 0, 0);
        return true;
    }
}
