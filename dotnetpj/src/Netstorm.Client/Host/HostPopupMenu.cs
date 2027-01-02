using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostPopupMenu 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>cpppj 상위 메뉴의 실제 controlled 팝업과 선택 명령을 소유한다.</summary>
public sealed class HostPopupMenu
{
    /// <summary>팝업에서 선택한 행을 상위 명령으로 변환하는 전용 코드다.</summary>
    public const uint SelectCommand = 0x01ffffff;
    /// <summary>원본 큐의 명령 마스크를 거친 선택 사건 코드다.</summary>
    public const uint QueuedSelectCommand = (SelectCommand & 0x0100ffff) | InputCode.Command;
    /// <summary>팝업 메뉴의 뿌리 노드를 만드는 메인 메뉴다.</summary>
    private readonly HostMainMenu _root;
    /// <summary>메뉴가 올라가는 HTML 창 장치다.</summary>
    private readonly HostHtmlWindows _windows;
    /// <summary>메뉴 항목을 만드는 HTML 메뉴 장치다.</summary>
    private readonly HostHtmlMenus _menus;
    /// <summary>창 배치의 기준이 되는 화면이다.</summary>
    private readonly Screen _screen;
    /// <summary>편집 선택이 사용하는 시작 장면이다.</summary>
    private readonly HostStartupScene _startup;
    /// <summary>소리 설정이 바뀌면 다시 적용하는 동작이다.</summary>
    private readonly Action _applyAudio;
    /// <summary>설정이 바뀐 것을 알리는 동작이다.</summary>
    private readonly Action _changed;
    /// <summary>메뉴의 선택 번호 순서에 대응하는 행동 표다.</summary>
    private MainMenuAction[] _actions = [];
    /// <summary>선택할 수 있는 그래픽 API와 지원 여부를 조회한다. 없거나 비면 「그래픽 모드」 행을 두지 않는다.</summary>
    /// <remarks>2026-12-22 DN-GFX-7에서 dotnetpj 전용 그래픽 API 선택용으로 추가했다.</remarks>
    public Func<IReadOnlyList<(GraphicsApi Api, bool Supported)>>? GraphicsApis { get; set; }

    /// <summary>지금 출력 장치에서 쓸 수 있는 확대 방법을 메뉴 순서로 조회한다. 하나뿐이면 고를 것이 없으므로 「업스케일링 방법」 행을 두지 않는다.</summary>
    /// <remarks>2026-12-28 DN-FSR31-5(2.491)에서 사용자 지시로 추가했다. DLSS가 더해져 2027-01-02 2.527에서 참·거짓 대신 목록을 받는다.</remarks>
    public Func<IReadOnlyList<Upscaler>>? Upscalers { get; set; }

    /// <summary>팝업 행의 실제 명령 인자로 쓰는 공유 문자열 고리다.</summary>
    private readonly ScriptStringRing _strings;
    /// <summary>음향 장치 준비 판정이다. 거짓이면 소리 행을 사용 안 함으로 그린다.</summary>
    private readonly Func<bool> _soundReady;
    /// <summary>난이도 변경을 허용하는 현재 메인 메뉴 문맥이다. 게임 호스트는 미션 수명을 조회한다.</summary>
    public Func<bool> CanEditDifficulty { get; set; } = () => true;

    /// <summary>라벨 영어 원문을 현재 언어 표기로 바꾼다. 없으면 영어 원문을 그대로 쓴다.</summary>
    /// <remarks>사용법은 Options 행을 만들 때 번역 표가 있으면 번역하고 없으면 영어로 둔다. 근거: d/xlat.언어 파일이 배포 자료에 없을 때 영어 원문을 그대로 쓰는 원본 규칙과 같다. 2026-12-07 DN-LPRC-1에서 6개 언어 라벨용으로 추가했다.</remarks>
    public Func<string, string>? TranslateLabel { get; set; }

    /// <summary>메인 메뉴의 길게 누르기 켜짐/꺼짐 Tell을 처리한다. 정확한 0/1 형식만 저장하고 접두 일치는 소비한다.</summary>
    /// <param name="target">Tell 대상 원문.</param>
    /// <returns>길게 누르기 접두이면 참이다.</returns>
    /// <remarks>사용법은 메뉴 Tell 경로에서 Patch1101.SetLongPress(0|1)을 만났을 때 호출한다. 근거: cpppj LongPressToggleChoice의 호환 행과 같은 Tell 대응이다.</remarks>
    public bool TrySetLongPress(string target)
    {
        const string prefix = "Patch1101.SetLongPress("; // 실제 메뉴가 보내는 설정 대상 접두어다.
        if (!target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !target.EndsWith(')')) return false;
        int? value = LongPress.ParseEnabledTarget(target);
        if (CanEditDifficulty() && value.HasValue)
        {
            _startup.Configuration.SetInt(LongPress.ConfigKey, value.Value); _changed();
        }
        return true;
    }

    /// <summary>메인 메뉴의 길게 누르기 기준 시간 Tell을 처리한다. 선택지 값만 저장하고 접두 일치는 소비한다.</summary>
    /// <param name="target">Tell 대상 원문.</param>
    /// <returns>기준 시간 접두이면 참이다.</returns>
    /// <remarks>사용법은 메뉴 Tell 경로에서 Patch1101.SetLongPressMs(밀리초)을 만났을 때 호출한다. 근거: cpppj LongPressTimeChoices의 호환 행과 같은 Tell 대응이다.</remarks>
    public bool TrySetLongPressMs(string target)
    {
        const string prefix = "Patch1101.SetLongPressMs("; // 실제 메뉴가 보내는 설정 대상 접두어다.
        if (!target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !target.EndsWith(')')) return false;
        int? value = LongPress.ParseMsTarget(target);
        if (CanEditDifficulty() && value.HasValue)
        {
            _startup.Configuration.SetInt(LongPress.MsConfigKey, value.Value); _changed();
        }
        return true;
    }

    /// <summary>메인 메뉴의 난이도 Tell을 처리하며 미션 중의 오래된 선택 명령도 소비하고 차단한다.</summary>
    /// <remarks>2026-12-22 2.356에서 CPP1493의 정확 형식 1~5와 해금 확인을 적용했다.
    /// 잠긴 양끝과 잘못된 값은 소비만 하고 설정을 바꾸지 않는다.</remarks>
    public bool TrySetDifficulty(string target)
    {
        if (!target.StartsWith("Patch1101.SetDifficulty(", StringComparison.OrdinalIgnoreCase)) return false;
        AiDifficultyLevel? selected = DifficultyRules.ParseDifficultyTarget(target);
        if (CanEditDifficulty() && selected is { } level && AiDifficulty.IsDifficultyAvailable(level, DifficultyRules.ReadUnlocks(_startup.Configuration)))
        {
            _startup.Configuration.SetInt(AiDifficulty.DifficultyConfigKey, (int)AiDifficulty.ToValue(level)); _changed();
        }
        return true;
    }

    /// <summary>언어가 실제로 바뀐 직후의 알림이다. 채팅 창 갱신 명령과 메타맵 다시 그리기를 잇는다. 2026-12-25 2.471에서 추가했다.</summary>
    public Action? LanguageChanged { get; init; }

    /// <summary>하위 메뉴의 실제 언어 명령(0x020000a5)을 현재 설정에 반영한다.</summary>
    /// <remarks>사용법은 일반 입력 분배에서 언어 번호를 전달할 때 호출한다. 근거: cpppj LanguageRequest.cpp의 DispatchSetLanguage와 같은 번호→이름 대응이다.
    /// 2026-12-07 1.859에서 H-1f3a4b1 펼침 선택 흐름용으로 추가했다.</remarks>
    public bool TrySetLanguage(uint number)
    {
        // 원문 일곱+클론 하나 번호 중 지원하는 여섯 언어만 실제 설정에 쓴다. 포르투갈어(6)는 소비만 한다.
        string name;
        try { name = RootLanguageNumbers.Name(number); }
        catch (ArgumentOutOfRangeException) { return false; }
        // 같은 언어를 다시 고르면 원문처럼 설정·알림·표시를 모두 건드리지 않는다. 2026-12-25 2.471
        if (number is 0 or 1 or 2 or 3 or 4 or 5 or 7
            && !string.Equals(_startup.Configuration.Configuration.Get("currentLanguage"), name, StringComparison.OrdinalIgnoreCase))
        {
            _startup.Configuration.Set("currentLanguage", name); _root.Relabel(); _changed(); LanguageChanged?.Invoke();
        }
        return true;
    }

    /// <summary>출력 프레임 명령을 설정에 쓴다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>출력 프레임 명령이면 참이다.</returns>
    /// <remarks>사용법: Tell 경로에서 다른 처리보다 먼저 부른다. 2026-12-19 2.317에서 추가했다.</remarks>
    public bool TrySetFrameQuality(string target)
    {
        if (FrameQualityOption.ParseTarget(target) is not { } quality) return false;
        _startup.Configuration.Set(FrameQualityOption.ConfigKey, quality.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _windows.RequestCloseAll(); _changed(); return true;
    }

    /// <summary>폐기한 숫자 FPS Tell을 소비한다. 상태를 바꾸지 않는다.</summary>
    /// <remarks>사용법은 Tell 경로에서 Patch1101.SetFrameRate(*)를 만났을 때 호출한다. 근거: cpppj FrameRateOption.cpp의 IsLegacyFrameRateTarget과 같다.
    /// DN-FR에서 기본/향상으로 교체하기 전까지 옛 메뉴·직접 명령이 파일 열기로 우회하지 않게 한다. 2026-12-07 1.859에서 H-1f3a4b1용으로 추가했다.</remarks>
    public static bool IsLegacyFrameRateTarget(string target)
    {
        const string prefix = "patch1101.setframerate("; // 이전 제품이 저장·메뉴에 쓰던 접두다. 원문처럼 소문자로 비교한다.
        if (target.Length < prefix.Length) return false;
        // target의 앞부분이 접두 문자열과 ASCII 대소문자 구분 없이 같은지 비교한다.
        for (int index = 0; index < prefix.Length; index++)
        {
            char actual = target[index];
            if (actual is >= 'A' and <= 'Z') actual = (char)(actual + 32);
            if (actual != prefix[index]) return false;
        }
        return true;
    }

    /// <summary>실제State와전용Help Back/지식카드가공유하는같은마지막도움말표식이다.</summary>
    public QuickHelpPopupState PopupState { get; }

    /// <summary>실제 FSR 출력 장치가 준비됐는지 조회한다. 없으면 기본 7개 해상도만 보인다.</summary>
    /// <remarks>2026-12-19 2.321에서 DN-RES-3a2용으로 추가했다.</remarks>
    public Func<bool>? FsrAvailable { get; set; }
    /// <summary>「향상된 에셋 사용」 행을 고를 수 있는지 알린다. 묶음이 없거나 손상됐으면 거짓이며 행은 흐리게 보인다. 연결하지 않으면 행이 없다. 2026-12-25 DN-ENH-4</summary>
    public Func<bool>? EnhancedAssetsAvailable { get; set; }

    /// <summary>모드 관리 행의 현재 언어 이름을 돌려준다. null이면 행을 만들지 않는다.</summary>
    /// <remarks>2026-12-25 MOD-5a2에서 추가했다.</remarks>
    public Func<string?>? ModsLabel { get; set; }

    /// <summary>창에 내보내는 표시 크기를 조회한다. 없으면 논리 화면 크기다.</summary>
    /// <remarks>2026-12-19 2.321에서 추가했다.</remarks>
    public Func<(int Width, int Height)>? DisplaySize { get; set; }

    /// <summary>같은 공통 Gump 트리와 메뉴 수명·화면을 사용한다.</summary>
    public HostPopupMenu(HostMainMenu root, HostHtmlWindows windows, HostHtmlMenus menus, Screen screen, HostStartupScene startup, Action changed, Action applyAudio, ScriptStringRing strings, Func<bool>? soundReady = null, QuickHelpPopupState? popupState = null)
    { _root = root; _windows = windows; _menus = menus; _screen = screen; _startup = startup; _changed = changed; _applyAudio = applyAudio; _strings = strings ?? throw new ArgumentNullException(nameof(strings)); _soundReady = soundReady ?? (() => true); PopupState = popupState ?? new(); }

    /// <summary>Help·설정 팝업을 같은 Gump에 부착한다. 하위 메뉴는 원문처럼 미리 만들어 부모 행에 붙인다.</summary>
    public bool Open(string name)
    {
        switch (name.ToLowerInvariant())
        {
            case "help": OpenHelp(); return true;
            case "options": OpenOptions(); return true;
            default: return false;
        }
    }

    /// <summary>Options 팝업의 실제 전체 행을 앵커 버튼에 붙인다.
    /// 근거: cpppj/src/client/RawGameMenus.cpp 107~160행의 <c>Options()</c>를 메인 메뉴 맥락(미션·전투·편집 없음)으로 옮긴 것이다.</summary>
    /// <remarks>2026-11-12 0.384에서 L4a menu-options 비교로 옛 12행 자리표시를 실제 구성으로 바꿨다.
    /// Language·Frame Rate·Difficulty 하위 메뉴와 Anti-Aliasing 토글, 구분선 3개를 더했다.
    /// 하위 메뉴 6종은 원문처럼 미리 만들어 부모 행에 자식으로 붙인다(AddSubmenu). 자식 행의 실제 명령은 큐에 그대로 넣는다.
    /// 자식 펼침 선택 흐름도 원문과 같은 공통 메뉴 엔진을 쓰므로 펼침 장면의 픽셀도 같은 코드에서 나온다.
    /// 음량 선택은 기존 동작(설정 쓰기·음향 반영·팝업 닫기)을 유지하려고 <c>HostMenuInput</c>의 원시 분기에서
    /// <c>Execute</c>로 돌린다.
    /// 후처리 토글 행은 항상 보이며 마지막 진단 행은 원문처럼 항상 사용이다.</remarks>
    private void OpenOptions()
    {
        var actions = new List<MainMenuAction>();
        int items = 0;
        // 설정 값을 정수로 읽는다.
        int Get(string key) => _startup.Configuration.GetInt(key);
        // 없는 설정은 원문처럼 0으로 읽는다(GetInt는 누락에 예외라 ReadInt로 보존한다).
        int GetOr(string key, int fallback) { int value = fallback; _startup.Configuration.ReadInt(key, ref value); return value; }
        // 부모 열의 선택 행이다. 선택 번호와 같은 순서로 행동 표를 채운다.
        void ParentChecked(bool check, byte[] label, MainMenuAction action, bool enabled = true)
        { _menus.Controls.AddChecked(check, label, SelectCommand, (uint)items + 1, true, enabled); actions.Add(action); items++; }
        // 부모 행 라벨도 현재 언어로 번역하고 표시 BYTE로 부호화한다. 2026-12-22 DN-OPTTR-1-01에서 추가했다.
        void ParentLabel(string label, string command, string argument, bool check = false, bool enabled = true)
            => ParentChecked(check, Utf8(label), new(command, argument), enabled);
        // 부모 메뉴 열에 구분선을 넣고 행동 표에도 빈 행동을 더한다.
        void ParentGap() { _menus.Controls.AddSeparator(); actions.Add(new("", "")); items++; }
        // 부모 메뉴 열에 하위 메뉴를 여는 항목을 추가한다.
        void ParentSubmenu(byte[] label, uint child, bool enabled = true)
        { _menus.Controls.AddSubmenu(label, child, enabled); actions.Add(new("", "")); items++; }
        // 자식 열의 실제 명령행이다. 선택하면 실제 명령이 큐에 들어가며 번호표는 쓰지 않는다.
        void ChildChecked(bool check, byte[] label, uint command, uint parameter, bool enabled = true)
            => _menus.Controls.AddChecked(check, label, command, parameter, true, enabled);
        // 자식 열을 새로 열어 행들을 채운 뒤 꺼낸다. 부모 열로 복귀한다.
        uint TakeChild(Action build)
        { _menus.Widgets.BeginVertical(); build(); return _menus.Menu.TakeCurrent(); }
        // 번역표가 있으면 현재 언어 문구를, 없으면 영어 원문을 표시 BYTE로 만든다. 2026-12-22 DN-OPTTR-1-01에서 추가했다.
        byte[] Utf8(string label) => ExtendedText.EncodeDisplayText(TranslateLabel?.Invoke(label) ?? label);
        // 길게 누르기 설정 원문을 읽는다. 누락이면 빈 문자열(기본값 해석)이다.
        string ReadLongPressRaw(string key) { string raw = ""; _startup.Configuration.ReadString(key, ref raw); return raw; }
        // 길게 누르기 라벨을 현재 언어로 바꾼 뒤 표시 바이트로 부호화한다. 번역 표가 없으면 영어 원문이다.
        byte[] LongPressLabel(string english) => ExtendedText.EncodeDisplayText(TranslateLabel?.Invoke(english) ?? english);

        _windows.RequestCloseAll();
        _menus.Widgets.BeginVertical();
        if ((_screen.Flags & ScreenMode.FullScreen) != 0) { ParentLabel("Adjust Direct Draw", "Tell", "AdjustDirectDraw"); ParentLabel("Window Mode", "ScreenModeAbsChange", "10"); }
        else ParentLabel("Direct Draw / Full Screen", "Tell", "DirectDrawManager");
        // 원문3행과1280 폭의 호환4행을 공유한다. FSR12출력은 실제 장치 준비가 성공한 환경에서만 더한다.
        // 근거: cpppj RawGameMenus.cpp 113~115행의 Check(…,0x542948,SETSIZE…)와 GameMenuCommands.cpp의 (0x00542948→0x02000095) 대응이다.
        // 원문 전역 0x542948을 읽으면 실제 Tell 명령 0x02000095가 나오므로 DN도 자식 행에 Tell을 직접 적는다.
        uint resolutions = TakeChild(() =>
        {
            // 체크는 논리 크기가 아니라 창에 내보내는 표시 크기로 읽는다. 2026-12-19 2.321
            (int currentWidth, int currentHeight) = DisplaySize?.Invoke() ?? (_screen.Width, _screen.Height);
            var sizes = FsrAvailable?.Invoke() == true ? ScreenResolutions.Choices.Concat(ScreenResolutions.FsrChoices) : ScreenResolutions.Choices;
            // 고를 수 있는 해상도마다 현재 값에 체크한 메뉴 항목을 만든다.
            foreach (var (width, height) in sizes)
                ChildChecked(currentWidth == width && currentHeight == height,
                    Utf8($"{width} by {height}"), 0x02000095U, _strings.Store($"SETSIZE({width},{height})"));
        });
        ParentSubmenu(Utf8("Resolution"), resolutions);
        // dotnetpj 전용 그래픽 API 선택이다. 장치를 바꾸려면 다시 시작해야 하므로 메인 메뉴에만 둔다. 2026-12-22 DN-GFX-7
        if (CanEditDifficulty() && GraphicsApis?.Invoke() is { Count: > 0 } apis)
        {
            uint graphics = TakeChild(() =>
            {
                GraphicsApi requested = GraphicsApiOption.Parse(_startup.Configuration.Configuration.Get(GraphicsApiOption.ConfigKey));
                // 그래픽 API마다 현재 값에 체크하고 미지원 항목은 비활성인 메뉴 항목을 만든다.
                foreach (var (api, supported) in apis)
                    ChildChecked(api == requested, Encoding.Latin1.GetBytes(GraphicsApiOption.Name(api)), 0x02000095U,
                        _strings.Store(GraphicsApiOption.Target(api)), supported);
            });
            ParentSubmenu(ExtendedText.EncodeDisplayText(GraphicsApiOption.MenuLabel(
                ClientSurfaceGlobals.RootLanguageNumber(_startup.Configuration.Configuration.Get("currentLanguage")))), graphics);
        }
        // 1280보다 큰 출력에 쓰는 업스케일링 방법이다. 다시 시작하지 않고 바로 바뀌므로 미션 중에도 고를 수 있다. 2026-12-28 DN-FSR31-5
        if (Upscalers?.Invoke() is { Count: > 1 } selectable)
        {
            uint upscalers = TakeChild(() =>
            {
                Upscaler current = UpscalerOption.Parse(_startup.Configuration.Configuration.Get(UpscalerOption.ConfigKey));
                // 기본값부터 쓸 수 있는 방법만 놓는다.
                foreach (Upscaler upscaler in selectable)
                    ChildChecked(upscaler == current, Encoding.Latin1.GetBytes(UpscalerOption.Name(upscaler)), 0x02000095U, _strings.Store(UpscalerOption.Target(upscaler)));
            });
            ParentSubmenu(ExtendedText.EncodeDisplayText(UpscalerOption.MenuLabel(
                ClientSurfaceGlobals.RootLanguageNumber(_startup.Configuration.Configuration.Get("currentLanguage")))), upscalers);
        }
        // 6차·13차의 여섯 언어다. 각 언어 자신의 표기를 쓰고 현재 언어에 체크한다(2.316에서 유럽어 셋 추가).
        // 근거: cpppj RawGameMenus.cpp 128~131행의 Check(…,0x542988,번호)와 GameMenuCommands.cpp의 (0x00542988→0x020000a5) 대응이다.
        // 원문 전역 0x542988을 읽으면 실제 언어 명령 0x020000a5가 나오므로 DN도 자식 행에 그 값을 직접 적는다.
        uint languages = TakeChild(() =>
        {
            uint current = RootLanguageNumbers.Find(_startup.Configuration.Configuration.Get("currentLanguage")?.Trim().ToLowerInvariant());
            // 표시 순서는 cpppj LanguageMenuChoices와 같다.
            foreach (GameMenuLanguage choice in GameMenuCompatibility.LanguageChoices(current))
                ChildChecked(choice.Checked, Encoding.Latin1.GetBytes(choice.Label), 0x020000a5U, choice.Number);
        });
        ParentSubmenu(Utf8("Language"), languages);
        // 출력 프레임은 기본·향상 두 가지다(2026-12-19 2.317에서 60/75/120 FPS 목록을 바꿨다).
        // 근거: cpppj RawGameMenus.cpp의 Frame Output과 같은 Tell(Patch1101.SetFrameQuality) 대응이다.
        uint outputs = TakeChild(() =>
        {
            int current = FrameQualityOption.Parse(_startup.Configuration.Configuration.Get(FrameQualityOption.ConfigKey));
            // 기본과 향상 두 프레임 출력 방식의 메뉴 항목을 만든다.
            foreach (var (quality, label) in new[] { (FrameQualityOption.Basic, "Basic"), (FrameQualityOption.Enhanced, "Enhanced") })
                ChildChecked(quality == current, LongPressLabel(label), 0x02000095U, _strings.Store($"Patch1101.SetFrameQuality({quality})"));
        });
        ParentSubmenu(LongPressLabel("Frame Output"), outputs);
        // 11차 난이도 항목이다. 설정이 없거나 범위 밖이면 보통에 체크한다.
        // 근거: cpppj RawGameMenus.cpp 138~141행의 Check(…,0x542948,Patch1101.SetDifficulty…)와 같은 Tell 대응이다.
        // DN도 자식 행에 Tell 0x02000095를 적고 실제 설정은 TrySetDifficulty에서 소비한다.
        if (CanEditDifficulty())
        {
            uint difficulty = TakeChild(() => // 메인 메뉴에서만 만드는 난이도 하위 메뉴 토큰이다.
            {
                int configured = 0; _startup.Configuration.ReadInt("difficulty", ref configured);
                DifficultyUnlocks unlocks = DifficultyRules.ReadUnlocks(_startup.Configuration);
                AiDifficultyLevel level = AiDifficulty.AvailableDifficulty(AiDifficulty.FromValue(unchecked((uint)configured)), unlocks);
                uint language = ClientSurfaceGlobals.RootLanguageNumber(_startup.Configuration.Configuration.Get("currentLanguage"));
                // 해금된 양끝을 포함해 표시 순서는 아주 쉬움→쉬움→보통→어려움→아주 어려움이다. (2026-12-22 CPP1493)
                foreach (AiDifficultyLevel choice in new[] { AiDifficultyLevel.VeryEasy, AiDifficultyLevel.Easy, AiDifficultyLevel.Normal,
                    AiDifficultyLevel.Hard, AiDifficultyLevel.VeryHard })
                {
                    if (!AiDifficulty.IsDifficultyAvailable(choice, unlocks)) continue;
                    string english = choice switch { AiDifficultyLevel.Easy => "Easy", AiDifficultyLevel.Hard => "Hard", AiDifficultyLevel.Normal => "Normal", _ => "" };
                    byte[] label = english.Length != 0 ? LongPressLabel(english) : LongPressLabel(DifficultyRules.ExtremeDifficultyLabel(choice, language));
                    ChildChecked(level == choice, label, 0x02000095U, _strings.Store($"Patch1101.SetDifficulty({(int)AiDifficulty.ToValue(choice)})"));
                }
            });
            ParentSubmenu(Utf8("Difficulty"), difficulty);
        }
        ParentGap();
        // 소리 4행과 음량 하위 2행은 음향 장치 준비 판정을 사용한다(RawGameMenus.cpp 144·150행의 0x5c7b14).
        // 음소거(--mute-audio) 실행이면 거짓이다.
        bool ready = _soundReady();
        ParentLabel("Sound On", "Toggle", "sound", Get("sound") != 0, ready); ParentLabel("Play Music", "Toggle", "music", Get("music") != 0, ready);
        ParentLabel("Wind Noise", "Toggle", "playWind", Get("playWind") != 0, ready); ParentLabel("Speaker Swap L/R", "Toggle", "swapLeftRightSpeakers", Get("swapLeftRightSpeakers") != 0, ready);
        uint soundVolume = TakeChild(() =>
        {
            // 근거: cpppj RawGameMenus.cpp 148~150행의 Check(…,0x542a8c,음량)과 GameMenuCommands.cpp의 (0x00542a8c→0x020000e6) 대응이다.
            // 원문 전역 0x542a8c를 읽으면 실제 음량 명령 0x020000e6이 나오므로 DN도 자식 행에 그 값을 직접 적는다.
            // 설정 키가 없으면 원문 초기값 5에 체크한다(CP1314, ClientAudioOptions.Read와 같은 기본값). 저장된 값은 그대로 쓴다.
            int current = GetOr("soundVolume", 5);
            // 효과음 음량 1~5단계 메뉴 항목을 만든다.
            for (int i = 1; i <= 5; i++) ChildChecked(current == i, Utf8($"Volume {i}"), 0x020000e6U, (uint)i);
        });
        ParentSubmenu(Utf8("Sound Effect Volume"), soundVolume, ready);
        uint musicVolume = TakeChild(() =>
        {
            // 근거: cpppj의 (0x00542a90→0x020000e7) 대응이다. 위와 같은 실제 음악 음량 명령이다.
            // 설정 키가 없으면 원문 초기값 5에 체크한다(CP1314, ClientAudioOptions.Read와 같은 기본값). 저장된 값은 그대로 쓴다.
            int current = GetOr("musicVolume", 5);
            // 음악 음량 1~5단계 메뉴 항목을 만든다.
            for (int i = 1; i <= 5; i++) ChildChecked(current == i, Utf8($"Volume {i}"), 0x020000e7U, (uint)i);
        });
        ParentSubmenu(Utf8("Music Volume"), musicVolume, ready);
        ParentGap();
        ParentLabel("Edge Scroll in Fullscreen", "Toggle", "edgeScroll", Get("edgeScroll") != 0);
        ParentLabel("Auto-Demo", "Toggle", "autoDemo", Get("autoDemo") != 0); ParentLabel("Tell Tips at Startup", "Toggle", "tellTips", Get("tellTips") != 0);
        ParentLabel("Anti-Aliasing", "Toggle", "antiAliasing", GetOr("antiAliasing", 0) != 0);
        // 18차 향상된 에셋이다. 고르면 다음 프레임부터 바뀐다. 2026-12-25 DN-ENH-4
        if (EnhancedAssetsAvailable is { } enhanced)
            ParentLabel(EnhancedAssets.OptionLabel, "Toggle", EnhancedAssets.ConfigKey, GetOr(EnhancedAssets.ConfigKey, 0) != 0, enhanced());
        // 11.01 길게 눌러 오른쪽 클릭 토글·시간 하위 메뉴다. 기본 켜짐이라 설정 누락을 Toggle로 읽지 않고 호출자가 정규화한 값을 Tell 구간으로 저장한다.
        // 근거: cpppj RawGameMenus.cpp의 호환 행(Check 0x542948)과 UberGump.cpp 1347~1349행의 메인 전용 채움이다. 게임 중 ESC Options에는 두지 않는다.
        // 라벨은 현재 언어 번역 표가 있으면 번역하고 없으면 영어를 쓴다(6개 언어).
        if (CanEditDifficulty())
        {
            uint longPressTimes = TakeChild(() =>
            {
                int current = LongPress.NormalizeMs(LongPress.ParseConfigInt(ReadLongPressRaw(LongPress.MsConfigKey)));
                // 길게 누르기 시간 선택지마다 현재 값에 체크한 메뉴 항목을 만든다.
                foreach (int ms in LongPress.MsChoices)
                    ChildChecked(ms == current, LongPressLabel(LongPress.TimeLabel(ms)), 0x02000095U, _strings.Store($"Patch1101.SetLongPressMs({ms})"));
            });
            bool longPressOn = LongPress.NormalizeEnabled(LongPress.ParseConfigInt(ReadLongPressRaw(LongPress.ConfigKey)));
            ParentChecked(longPressOn, LongPressLabel("Long Press Right Click"), new("Tell", $"Patch1101.SetLongPress({(longPressOn ? 0 : 1)})"), true);
            ParentSubmenu(LongPressLabel("Long Press Time"), longPressTimes);
        }
        ParentGap();
        // 서버 진단 통과 표식도 현재 설정값으로 체크한다. 근거: cpppj RawGameMenus.cpp 167행. (2026-12-26 2.477)
        ParentLabel("Pass Server Diagnostic ", "Tell", "ChangeFirewall", Get("passedDiags") != 0);
        // 14차 모드 관리다. 근거: cpppj RawGameMenus.cpp의 modsOptionLabel. 2026-12-25 MOD-5a2
        if (ModsLabel?.Invoke() is { } mods) { ParentGap(); ParentChecked(false, ExtendedText.EncodeDisplayText(mods), new("Tell", ProductVersion.CreditsObject + ".Mods"), true); }
        // 15차 Reset All은 메인 메뉴 Options의 최하단에만 두며 바로 지우지 않고 확인 창을 연다. 근거: cpppj RawGameMenus.cpp 169행. (2026-12-19 2.289)
        if (CanEditDifficulty())
        {
            ParentGap();
            ParentChecked(false, LongPressLabel("Reset All"), new("Tell", ProductVersion.CreditsObject + ".ResetAll"), true);
        }
        _actions = actions.ToArray();
        uint current = _menus.Menu.TakeCurrent();
        ScreenRect anchor = _root.ControlBounds("Options") ?? throw new InvalidOperationException("메인 Options의 현재 버튼 없음");
        // 원문 앵커 공식(baseWidth*0.5+x, y-40)을 같은 실수 연산으로 둔다(RawMenuControls.cpp 1047~1048행).
        float x = anchor.Left + (anchor.Right - anchor.Left) * 0.5f;
        _menus.Widgets.Attach(current, x, anchor.Top - 40, _root.Tree.Create.Entries[0], 0);
        // cpppj RawMenuControls::OpenMainMenuPopup처럼 자식의 상대 깊이를 보존하며 메인 버튼(-83) 앞에 둔다.
        _root.Tree.Tree.AddDepth(current, unchecked((uint)-90 - _root.Tree.Node(current)!.Depth));
        _menus.Menu.AddMenuFlags(current, 0x04000000U);
        _changed();
    }

    /// <summary>Help 팝업의 실제 4행(일반·지식·기술·Version)을 앵커 버튼에 붙인다. 지식은 2026-12-30 DN 2.510(DN-KNOW-2)에서 사용자 요청으로 더했다.
    /// 근거: cpppj/src/client/UberGump.cpp 1211~1229행의 <c>OpenMainMenuPopup(false)</c>.</summary>
    /// <remarks>2026-11-12 0.383에서 L4a menu-help 비교로 옛 1행(About) 자리표시를 실제 구성으로 바꿨다.
    /// 영어는 번역 그대로 쓴다(D4).
    /// 원문의 깊이 조정(<c>AddDepth(-90-depth)</c>)으로 메인 버튼 앞에 그린다. 모달은 지정하지 않는다. 모달을 붙이면
    /// <c>HostGumpDrawing</c>의 모달 게이트가 팝업 아래 버튼까지 숨기므로 게이트도 함께 손봐야 한다(0.382 기록).
    /// 행 선택의 실제 명령은 큐에 그대로 넣는다. 0x17 도움말 주제 창과 0x49 기술 도움말 외부 실행은
    /// <c>HostMenuInput</c>이 받아 처리한다.</remarks>
    private void OpenHelp()
    {
        _windows.RequestCloseAll();
        _menus.Widgets.BeginVertical();
        uint topic = _strings.Store("F1Help");
        _menus.Controls.AddText(ExtendedText.EncodeDisplayText(TranslateLabel?.Invoke("General Help - ~iF1~.") ?? "General Help - ~iF1~."), 0x02000017U, 0x70000000U | topic);
        _menus.Controls.AddText(ExtendedText.EncodeDisplayText(TranslateLabel?.Invoke("Knowledge") ?? "Knowledge"), KnowledgeMenuScript.ShowTechnologyCommand, 0);
        _menus.Controls.AddText(ExtendedText.EncodeDisplayText(TranslateLabel?.Invoke("Technical Help") ?? "Technical Help"), 0x02000049U, 0, true, TechnicalHelpAvailable());
        _menus.Controls.AddText(ExtendedText.EncodeDisplayText(TranslateLabel?.Invoke("Version") ?? "Version"), 0x02000095U, _strings.Store("About"));
        uint current = _menus.Menu.TakeCurrent();
        ScreenRect anchor = _root.ControlBounds("Help") ?? throw new InvalidOperationException("메인 Help의 현재 버튼 없음");
        // 원문 앵커 공식(baseWidth*0.5+x, y)을 같은 실수 연산으로 둔다(RawMenuControls.cpp 1047~1048행).
        float x = anchor.Left + (anchor.Right - anchor.Left) * 0.5f;
        _menus.Widgets.Attach(current, x, anchor.Top, _root.Tree.Create.Entries[0], 0);
        // Options와 같은 깊이 계약으로 도움말 팝업도 메인 버튼보다 앞에 그린다.
        _root.Tree.Tree.AddDepth(current, unchecked((uint)-90 - _root.Tree.Node(current)!.Depth));
        _menus.Menu.AddMenuFlags(current, 0x04004000U);
        _changed();
    }

    /// <summary>옵션·도움말 팝업 열이 지금 화면에 열려 있는지 조회한다.</summary>
    /// <remarks>2026-12-22 2.370에서 메인 메뉴 ESC 처리를 위해 추가했다.</remarks>
    public bool IsColumnOpen => _menus.HasOpenPopup();

    /// <summary>현재 메인 메뉴 팝업과 HTML 창을 함께 닫는다. ESC와 메뉴 닫기 공통 처리다.</summary>
    /// <remarks>사용법은 메인 메뉴 ESC를 실제 메뉴 열기 수명에 전달할 때 호출한다. cpppj 원문 UberGump.cpp Menu close와 ClearPage에 해당한다. 2026-12-22 DN-ESC-1에서 추가했다.</remarks>
    public void Close()
    {
        _menus.RequestClosePopups(_changed);
        _windows.RequestCloseAll();
        _changed();
    }

    /// <summary>기술 도움말(외부 HLP 실행기) 행의 사용 가능 여부를 같은 설정·파일 장치로 판정한다.
    /// 근거: cpppj/src/client/TechnicalHelp.cpp 13~18행(두 설정 읽기+파일 해석).</summary>
    /// <returns>실행기와 도움말 파일이 모두 있으면 참이다.</returns>
    /// <remarks>2026-11-12 0.383에서 Help 팝업 행의 사용·사용 안 함을 맞추려고 추가했다.
    /// 원문의 FileSpec 장치·아카이브·경로 해석 순서와 완전히 같은 판정은 아니며 읽기 가능만 확인한다.</remarks>
    private bool TechnicalHelpAvailable()
    {
        string? exe = _startup.Configuration.Configuration.Get("techHelpExe");
        string? file = _startup.Configuration.Configuration.Get("techHelpFile");
        if (string.IsNullOrEmpty(exe) || string.IsNullOrEmpty(file)) return false;
        return _startup.Files.TryReadAllBytes(exe) is not null && _startup.Files.TryReadAllBytes(file) is not null;
    }

    /// <summary>설정한 실행기로 기술 도움말 파일을 연다. 둘 중 하나가 없으면 아무 일도 하지 않는다.</summary>
    /// <remarks>
    /// 사용법: Help ▸ Technical Help 명령에서 부른다. 원본 설정에는 두 값이 없어 그대로 지나간다.
    /// 근거: cpppj client/TechnicalHelp.cpp의 LaunchTechnicalHelp(00435f10)이며 실행 실패도 무시한다.
    /// 2026-12-19 2.314에서 이 명령이 "실행 미연결"로 게임을 종료하던 것을 고치며 추가했다.
    /// </remarks>
    public void LaunchTechnicalHelp()
    {
        if (!TechnicalHelpAvailable()) return;
        string root = _startup.Files.BaseDirectory;
        string program = _startup.Configuration.Configuration.Get("techHelpExe")!, document = _startup.Configuration.Configuration.Get("techHelpFile")!;
        string local = Path.Combine(root, program);
        var start = new System.Diagnostics.ProcessStartInfo(File.Exists(local) ? local : program) { UseShellExecute = false, WorkingDirectory = root };
        start.ArgumentList.Add(Path.Combine(root, document));
        try { System.Diagnostics.Process.Start(start)?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    /// <summary>현재 설정을 변경하는 팝업 행동을 실행하고 실제 음향 경계에 반영한다.</summary>
    public bool Execute(MainMenuAction action)
    {
        if (action.Command == "Toggle")
        {
            _startup.Configuration.SetInt(action.Argument, _startup.Configuration.GetInt(action.Argument) == 0 ? 1 : 0);
            if (action.Argument is "sound" or "music" or "swapLeftRightSpeakers") _applyAudio();
        }
        else if (action.Command == "Volume")
        {
            int equals = action.Argument.IndexOf('=');
            if (equals < 0) throw new ArgumentException("음량 설정 인자 오류");
            _startup.Configuration.SetInt(action.Argument[..equals], Netstorm.Assets.ConfigNumbers.ParseLong(action.Argument[(equals + 1)..])); _applyAudio();
        }
        else return false;
        _windows.RequestCloseAll(); _changed(); return true;
    }

    /// <summary>현재 행 번호를 원본 상위 메뉴 행동으로 반환한다.</summary>
    public MainMenuAction Select(uint index)
    {
        if (index == 0 || index > _actions.Length) throw new ArgumentOutOfRangeException(nameof(index), "현재 팝업 행 범위 오류");
        return _actions[index - 1];
    }
}
