using System.Buffers.Binary;

namespace Netstorm.Client.Gump; // 원본 게임 하위 메뉴와 실제 설정·세션 조회 경계다.

/// <summary>메뉴 명령의 숫자 DWORD와 문자열 인자를 구별한다.</summary>
/// <param name="Number">문자열이 없을 때 전달할 숫자 DWORD다.</param>
/// <param name="Text">문자열 인자이며 숫자 인자는 null이다.</param>
public readonly record struct GameMenuParameter(uint Number, string? Text)
{
    /// <summary>숫자 인자를 만든다.</summary>
    public static GameMenuParameter Numeric(uint number = 0) => new(number, null);
    /// <summary>문자열 인자를 만든다.</summary>
    public static GameMenuParameter String(string text) => new(0, text ?? throw new ArgumentNullException(nameof(text)));
}

/// <summary>메뉴 설정을 원본처럼 누락 시 기존 값을 유지하며 읽는다.</summary>
public delegate void GameMenuReadInt(string key, ref int value);

/// <summary>호환 Language 하위 메뉴의 한 행이다. 라벨은 번역하지 않고 각 언어 자신의 표기를 쓴다.</summary>
/// <param name="Label">표시 라벨이다. 원문 글꼴 바이트 그대로다.</param>
/// <param name="Number">원문 SetLanguage 명령(0x542988)에 보낼 언어 번호다.</param>
/// <param name="Checked">현재 언어이면 참이다.</param>
/// <remarks>사용법은 Options 작성이 호환 언어 목록을 빌릴 때 쓴다. 근거: cpppj RawGameMenus.h의 GameMenuLanguage다.</remarks>
public readonly record struct GameMenuLanguage(string Label, uint Number, bool Checked);

/// <summary>게임 하위 메뉴가 선택한 시점에 요구하는 실제 게임과 GUI 장치다.</summary>
public sealed class GameMenuGameHooks
{
    /// <summary>편집기 시나리오 추가 행의 실제 명령이며 없으면 원본 메뉴다.</summary>
    public uint? ScenarioCommand { get; set; }
    /// <summary>서로 다른 원본 주소의 현재 전역을 읽는다.</summary>
    public Func<uint, uint>? Global { get; set; }
    /// <summary>표시 라벨의 현재 번역을 읽는다.</summary>
    public Func<string, string>? Translate { get; set; }
    /// <summary>현재 설정 정수를 읽는다.</summary>
    public Func<string, int>? Config { get; set; }
    /// <summary>누락이면 기존 값을 보존하며 설정 정수를 읽는다.</summary>
    public GameMenuReadInt? ReadInt { get; set; }
    /// <summary>지정 소유자의 같은 Player 180바이트를 읽는다.</summary>
    public Func<uint, ReadOnlyMemory<byte>>? Player { get; set; }
    /// <summary>현재 편집 미션 여부를 읽는다.</summary>
    public Func<uint>? EditingMission { get; set; }
    /// <summary>현재 데모 여부를 읽는다.</summary>
    public Func<uint>? Demo { get; set; }
    /// <summary>현재 로그인 수를 읽는다.</summary>
    public Func<uint>? LoggedIn { get; set; }
    /// <summary>소유자의 현재 사제를 조회한다.</summary>
    public Func<uint, uint>? Priest { get; set; }
    /// <summary>사제의 현재 점유 여부를 읽는다.</summary>
    public Func<uint, uint>? PriestBusy { get; set; }
    /// <summary>소유자의 현재 포획 여부를 읽는다.</summary>
    public Func<uint, uint>? Captured { get; set; }
    /// <summary>소유자의 현재 SP를 읽는다.</summary>
    public Func<uint, float>? Money { get; set; }
    /// <summary>현재 신전 타입의 비용을 읽는다.</summary>
    public Func<float>? TempleCost { get; set; }
    /// <summary>현재 의식 여부를 읽는다.</summary>
    public Func<uint>? Ritual { get; set; }
    /// <summary>다른 의식 여부를 읽는다.</summary>
    public Func<uint>? OtherRitual { get; set; }
    /// <summary>세로 메뉴를 생성한다.</summary>
    public Action? Vertical { get; set; }
    /// <summary>현재 메뉴에 구분선을 작성한다.</summary>
    public Action? Separator { get; set; }
    /// <summary>현재 controlled 메뉴를 꺼낸다.</summary>
    public Func<uint>? Take { get; set; }
    /// <summary>현재 메뉴에 번역된 일반 행을 작성한다.</summary>
    public Action<string, uint, GameMenuParameter, uint, uint>? Item { get; set; }
    /// <summary>현재 메뉴에 번역된 체크 행을 작성한다.</summary>
    public Action<uint, string, uint, GameMenuParameter, uint>? Checked { get; set; }
    /// <summary>현재 메뉴에 자식 메뉴를 붙인다.</summary>
    public Action<string, uint, uint, uint>? Submenu { get; set; }
    /// <summary>중앙 표시용 fancy 메뉴를 생성한다.</summary>
    public Action? Fancy { get; set; }
    /// <summary>현재 메뉴에 제목을 작성한다.</summary>
    public Action<string>? Title { get; set; }
    /// <summary>현재 controlled 메뉴 토큰을 읽는다.</summary>
    public Func<uint>? Current { get; set; }
    /// <summary>현재 메뉴의 실제 기본 노드를 조회한다.</summary>
    public Func<uint, GumpCreateNode?>? Node { get; set; }
    /// <summary>현재 메뉴를 지정 좌표와 루트에 부착한다.</summary>
    public Action<int, int, uint>? AttachCurrent { get; set; }
    /// <summary>현재 소유자의 사제 참여 상태를 갱신한다.</summary>
    public Action<uint>? RefreshPriest { get; set; }
    /// <summary>현재 참가자의 랭크를 읽는다.</summary>
    public Func<uint, int>? Rank { get; set; }
    /// <summary>현재 소유자의 기술 레벨을 읽는다.</summary>
    public Func<uint, int>? Level { get; set; }
    /// <summary>현재 랭크의 그림 표시 바이트를 만든다.</summary>
    public Func<int, string>? RankPicture { get; set; }
    /// <summary>번역된 숫자 서식과 현재 값을 결합한다.</summary>
    public Func<string, int, string>? Format { get; set; }
    /// <summary>현재 subscriber의 개별 메뉴를 만든다.</summary>
    public Func<uint, uint>? PlayerMenu { get; set; }
    /// <summary>원본 세 행 뒤에 추가하는 Windows10/11 호환 해상도다. 비어 있으면 원문 동작을 유지한다.</summary>
    /// <remarks>사용법은 Options 작성이 호환 해상도 체크 행을 쓸 때 빌린다. 근거: cpppj RawGameMenus.h의 compatibilityResolutions다.</remarks>
    public IReadOnlyList<(uint Width, uint Height)> CompatibilityResolutions { get; set; } = [];
    /// <summary>후처리 출력 장치가 있을 때만 Anti-Aliasing 토글 행을 표시한다.</summary>
    /// <remarks>사용법은 Options 작성이 안티앨리어싱 토글 행을 넣을지 결정할 때 읽는다. 근거: cpppj RawGameMenus.cpp 155행과 UberGump.cpp ConnectPostProcessMenu다. 2026-12-22 DN-OPTTR-1-04에서 추가했다.</remarks>
    public bool PostProcessOptions { get; set; }
    /// <summary>21차 캠페인의 "다음 웨이브 바로 시작" 행이다(글꼴 바이트 이름, Tell 대상, 고를 수 있는지). null이면 만들지 않아 다른 미션의 목록은 그대로다. 2026-12-29 DN 2.495(DN-KYIS-03)</summary>
    public (string Label, string Target, bool Enabled)? NextWave { get; set; }
    /// <summary>모드 관리 행의 이름이다. 표시 글자 바이트로 넣는다. null이면 행을 만들지 않는다. 2026-12-25 MOD-5a2</summary>
    public string? ModsOptionLabel { get; set; }
    /// <summary>「향상된 에셋 사용」 토글 행을 표시할지다. 묶음을 쓸 수 있을 때만 참으로 채운다. 2026-12-25 DN-ENH-4</summary>
    public bool EnhancedAssetsOption { get; set; }
    /// <summary>FSR 1.0으로 만드는 표시 해상도다. 후처리 장치가 있을 때만 채우며 비면 원문 구성 그대로다.</summary>
    /// <remarks>사용법은 Options 작성이 FSR 해상도 체크 행을 쓸 때 빌린다. 근거: cpppj RawGameMenus.h의 fsrResolutions다.</remarks>
    public IReadOnlyList<(uint Width, uint Height)> FsrResolutions { get; set; } = [];
    /// <summary>현재 표시(목표) 크기다. 있으면 호환·FSR 해상도의 체크를 논리 화면 크기 대신 이 값으로 한다.</summary>
    /// <remarks>사용법은 Options 작성이 체크 판정 때 빌린다. 근거: cpppj RawGameMenus.h의 presentSize다.</remarks>
    public Func<(uint Width, uint Height)>? PresentSize { get; set; }
    /// <summary>원본에 없는 Language 하위 메뉴 항목이다. 비어 있으면 하위 메뉴를 만들지 않아 원문 메뉴 구성·조회 순서를 그대로 둔다.</summary>
    /// <remarks>사용법은 Options 작성이 호환 언어 체크 행을 쓸 때 빌린다. 근거: cpppj RawGameMenus.h의 compatibilityLanguages다.</remarks>
    public IReadOnlyList<GameMenuLanguage> CompatibilityLanguages { get; set; } = [];
    /// <summary>원본에 없는 Frame Output 하위 메뉴(기본/향상)다. 비어 있으면 만들지 않아 원문 구성을 그대로 둔다.</summary>
    /// <remarks>사용법은 Options 작성이 출력 모드 체크 행을 쓸 때 빌린다. 근거: cpppj RawGameMenus.h의 compatibilityFrameQualities다. 2026-12-19 2.317에서 추가했다.</remarks>
    public IReadOnlyList<(string Label, int Quality, bool Checked)> CompatibilityFrameQualities { get; set; } = [];
}

/// <summary>원본 004cb9c0 Edit 하위 메뉴의 행과 다리 상태 선택을 작성한다.</summary>
public sealed class RawGameMenuEdit
{
    /// <summary>같은 실제 메뉴와 명령 전역의 장치다.</summary>
    private readonly GameMenuGameHooks _hooks;
    /// <summary>실제로 선택된 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("편집 하위 메뉴 실제 장치 미연결");
    /// <summary>현재 게임과 메뉴의 장치를 빌린다.</summary>
    public RawGameMenuEdit(GameMenuGameHooks hooks) => _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
    /// <summary>번역 결과의 첫 NUL 앞을 현재 라벨로 보존한다.</summary>
    private string Text(string key)
    {
        string text = Need(_hooks.Translate)(key); int end = text.IndexOf('\0'); return end < 0 ? text : text[..end];
    }
    /// <summary>번역 뒤 명령 전역을 읽어 일반 행을 작성한다.</summary>
    private void Item(string key, uint address, GameMenuParameter parameter = default)
    {
        string label = Text(key); Need(_hooks.Item)(label, Need(_hooks.Global)(address), parameter, 1, 1);
    }
    /// <summary>편집 메뉴와 다리 상태 하위를 작성하고 controlled 토큰을 반환한다.</summary>
    public uint Open()
    {
        Need(_hooks.Vertical)(); Item("Save as...", 0x5428dc, GameMenuParameter.Numeric(1)); Item("Add Island", 0x542780);
        if (_hooks.ScenarioCommand is uint command) Need(_hooks.Item)(Text("Scenario..."), command, GameMenuParameter.Numeric(), 1, 1);
        Need(_hooks.Vertical)(); Item("Cracked", 0x542a4c); Item("Normal", 0x542a4c, GameMenuParameter.Numeric(1));
        Item("Hard", 0x542a4c, GameMenuParameter.Numeric(2));
        uint bridge = Need(_hooks.Take)(); Need(_hooks.Submenu)("Set All Bridge", bridge, 1, 0);
        return Need(_hooks.Take)();
    }
}

/// <summary>원본 004ca4d0 View 하위 메뉴의 현재 모드·설정과 행을 작성한다.</summary>
public sealed class RawGameMenuView
{
    /// <summary>같은 현재 게임과 GUI의 조회 장치다.</summary>
    private readonly GameMenuGameHooks _hooks;
    /// <summary>실제로 선택된 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("보기 하위 메뉴 실제 장치 미연결");
    /// <summary>현재 게임과 메뉴의 장치를 빌린다.</summary>
    public RawGameMenuView(GameMenuGameHooks hooks) => _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
    /// <summary>원본 주소의 현재 전역을 조회한다.</summary>
    private uint Global(uint address) => Need(_hooks.Global)(address);
    /// <summary>번역 결과의 첫 NUL 앞을 현재 라벨로 보존한다.</summary>
    private string Text(string key)
    {
        string text = Need(_hooks.Translate)(key); int end = text.IndexOf('\0'); return end < 0 ? text : text[..end];
    }
    /// <summary>번역 뒤 현재 명령을 읽어 일반 행을 작성한다.</summary>
    private void Item(string key, uint address, GameMenuParameter parameter = default)
    {
        string text = Text(key); Need(_hooks.Item)(text, Global(address), parameter, 1, 1);
    }
    /// <summary>이미 번역한 라벨과 현재 명령으로 체크 행을 작성한다.</summary>
    private void Check(uint check, string label, uint address, GameMenuParameter parameter = default)
        => Need(_hooks.Checked)(check, label, Global(address), parameter, 1);
    /// <summary>설정 반전 문자열과 번역·현재 체크값을 원본 순서로 조회한다.</summary>
    private void Toggle(string key, string label)
    {
        string parameter = key + (Need(_hooks.Config)(key) != 0 ? "=0" : "=1");
        string text = Text(label); uint command = Global(0x5428ac); int check = Need(_hooks.Config)(key);
        Need(_hooks.Checked)(unchecked((uint)check), text, command, GameMenuParameter.String(parameter), 1);
    }
    /// <summary>현재 게임 상태에 맞는 보기 메뉴를 작성하고 controlled 토큰을 반환한다.</summary>
    public uint Open()
    {
        Need(_hooks.Vertical)();
        // 원본은 번역 뒤 현재 미션 상태를 다시 조회해 채팅 행의 포함 여부를 결정한다.
        void Chat()
        {
            string text = Text("Hide/Show chat - ~iF3~."); uint include = Global(0x594fa4) == 0 ? 1u : 0u;
            Need(_hooks.Item)(text, Global(0x542914), GameMenuParameter.Numeric(2), include, 1);
        }
        if (Global(0x594fc8) != 0) { Chat(); Item("Refresh Zones - ~iF9~.", 0x542a0c); }
        if (Global(0x594fb8) != 0 || Global(0x594fbc) != 0)
        {
            Need(_hooks.Separator)(); string label = Text("Hide buildings - ~iF2~."); Check(Global(0x59a8ac), label, 0x542ab8);
            int islands = 0; Need(_hooks.ReadInt)("theammode", ref islands);
            label = Text("Hide/Show Island Themes - ~iShift F3~.");
            Check(islands == 0 ? 1u : 0u, label, 0x542948, GameMenuParameter.String(islands != 0 ? "SetIslands(0)" : "SetIslands(1)"));
            Chat(); Item("View Home Temple - ~iF4~.", 0x5429ac);
            label = Text("View Your Priest - ~iF5~."); uint owner = Global(0x540c70);
            Need(_hooks.Item)(label, Global(0x5429d4), GameMenuParameter.Numeric(owner), 1, 1);
            if (Global(0x5c85a4) == 0) Item("View Netstorm Knowledge - ~iF6~.", 0x542974);
            Toggle("useBanners", "Hide Island Ownership - ~iF7~.");
            if (Global(0x594fa0) != 0) Item("Review Mission Objectives - ~iF8~.", 0x542938);
            Item("View Player List - ~iF9~.", 0x542ab4, GameMenuParameter.Numeric(1));
        }
        return Need(_hooks.Take)();
    }
}

/// <summary>원본 004cbb80 Game 하위 메뉴의 조건과 현재 조회 순서를 복원한다.</summary>
public sealed class RawGameMenuGame
{
    /// <summary>동일 세션과 GUI를 호출 시점마다 읽는 장치다.</summary>
    private readonly GameMenuGameHooks _hooks;
    /// <summary>실제로 선택된 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("게임 하위 메뉴 실제 장치 미연결");
    /// <summary>현재 게임과 메뉴의 장치를 빌린다.</summary>
    public RawGameMenuGame(GameMenuGameHooks hooks) => _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
    /// <summary>원본 주소의 현재 전역을 조회한다.</summary>
    private uint Global(uint address) => Need(_hooks.Global)(address);
    /// <summary>원본 Player의 지정 DWORD를 현재 몸체에서 읽는다.</summary>
    private uint PlayerWord(uint owner, int offset)
    {
        ReadOnlySpan<byte> player = Need(_hooks.Player)(owner).Span;
        if (player.Length < 180 || offset < 0 || offset > 176) throw new ArgumentOutOfRangeException(nameof(offset), "게임 메뉴 Player 범위 오류");
        return BinaryPrimitives.ReadUInt32LittleEndian(player.Slice(offset, 4));
    }
    /// <summary>번역 결과의 첫 NUL 앞만 현재 표시 라벨로 보존한다.</summary>
    private string Text(string key)
    {
        string text = Need(_hooks.Translate)(key); int end = text.IndexOf('\0'); return end < 0 ? text : text[..end];
    }
    /// <summary>번역 뒤 명령 전역을 읽고 일반 행을 작성한다.</summary>
    private void Item(string key, uint address, GameMenuParameter parameter = default)
    {
        string label = Text(key); Need(_hooks.Item)(label, Global(address), parameter, 1, 1);
    }
    /// <summary>미션·편집·전투의 Game 하위 메뉴를 작성하고 controlled 토큰을 반환한다.</summary>
    public uint Open()
    {
        Need(_hooks.Vertical)();
        if (Global(0x5c85a4) != 0)
        {
            Item("Test Battle", 0x5429fc); Need(_hooks.Separator)(); Item("Main Menu", 0x542948, GameMenuParameter.String("LeaveEditMode"));
        }
        else if (Global(0x594fa4) != 0)
        {
            if (Need(_hooks.EditingMission)() != 0) { Item("Return to Editing", 0x5429fc, GameMenuParameter.Numeric(1)); Need(_hooks.Separator)(); }
            if (Need(_hooks.Demo)() == 0)
            {
                Item("Review Mission Objectives - ~iF8~.", 0x542938); Need(_hooks.Separator)();
                Item("Restart Mission", 0x542928); Item("Leave Mission", 0x542924);
            }
            else { Item("Restart Demo", 0x542928); Item("Exit Demo", 0x542924, GameMenuParameter.Numeric(1)); }
        }
        if (Global(0x59507c) == 0)
        {
            if (Global(0x594fbc) != 0 && Global(0x594fa4) == 0)
            {
                // 원본은 반환값을 쓰지 않아도 1~8 소유자의 같은 Player 필드를 순서대로 조회한다.
                for (uint playerIndex = 1; playerIndex <= 8; playerIndex++) _ = PlayerWord(playerIndex, 0x54) & 0x400;
                bool shame = false;
                if (unchecked((int)Need(_hooks.LoggedIn)()) >= 2 && Need(_hooks.Priest)(Global(0x540c70)) != 0)
                {
                    bool mayLeave = PlayerWord(Global(0x540c70), 0x7c) != 0;
                    if (!mayLeave)
                    {
                        float funds = Global(0x595344) != 0 ? Need(_hooks.Money)(Global(0x540c70)) : 0f;
                        float cost = Need(_hooks.TempleCost)();
                        if (!(funds < cost)) mayLeave = Need(_hooks.PriestBusy)(Need(_hooks.Priest)(Global(0x540c70))) == 0;
                    }
                    if (mayLeave && Need(_hooks.Ritual)() == 0 && Need(_hooks.OtherRitual)() == 0) shame = true;
                }
                Item(shame ? "Leave Battle In Shame" : "Leave Battle Honorably", 0x542948,
                    GameMenuParameter.String(shame ? "LeaveEarly" : "LeaveNormal"));
                string label = Text("Declare a Draw"); uint owner = Global(0x540c70);
                ReadOnlyMemory<byte> player = Need(_hooks.Player)(owner);
                if (player.Length < 180) throw new ArgumentOutOfRangeException(nameof(owner), "Draw Player 범위 오류");
                uint enabled = Need(_hooks.Captured)(owner) == 0 ? 1u : 0u;
                uint check = (uint)player.Span[0x50] & 0x80;
                Need(_hooks.Checked)(check, label, Global(0x542a60), GameMenuParameter.Numeric(), enabled);
            }
            if (Global(0x594fc8) != 0) Item("Main Menu", 0x542a08, GameMenuParameter.Numeric(1));
        }
        if (_hooks.NextWave is { } wave)
        {
            uint tell = Global(0x542948); Need(_hooks.Separator)();
            Need(_hooks.Item)(wave.Label, tell, GameMenuParameter.String(wave.Target), 1, wave.Enabled ? 1u : 0u);
        }
        Need(_hooks.Separator)(); Item("Quit Game", 0x542944); return Need(_hooks.Take)();
    }
}

/// <summary>현재 controlled 메뉴와 문자열 고리에 게임 하위 메뉴 작성 장치를 연결한다.</summary>
public static class GameMenuControlsBinding
{
    /// <summary>숫자 인자는 그대로 두고 문자열 인자만 같은 실제 고리에 보관한다.</summary>
    public static void Bind(GameMenuGameHooks hooks, MenuGumpWidgets widgets, MenuGumpControls controls,
        MenuGump menus, Func<string, uint> storeText)
    {
        ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(widgets);
        ArgumentNullException.ThrowIfNull(controls); ArgumentNullException.ThrowIfNull(menus); ArgumentNullException.ThrowIfNull(storeText);
        // 같은 controlled 스택과 원본 Gump 작성기를 사용한다.
        uint Parameter(GameMenuParameter value) => value.Text is null ? value.Number : storeText(value.Text);
        hooks.Vertical = () => _ = widgets.BeginVertical(); hooks.Separator = controls.AddSeparator; hooks.Take = menus.TakeCurrent;
        hooks.Item = (text, code, parameter, include, enabled) => controls.AddText(System.Text.Encoding.Latin1.GetBytes(text), code, Parameter(parameter), include != 0, enabled != 0, false);
        hooks.Checked = (check, text, code, parameter, enabled) => controls.AddChecked(check != 0, System.Text.Encoding.Latin1.GetBytes(text), code, Parameter(parameter), true, enabled != 0);
        hooks.Submenu = (text, child, enabled, check) => controls.AddSubmenu(System.Text.Encoding.Latin1.GetBytes(text), child, enabled != 0, check != 0);
        hooks.Fancy = () => _ = widgets.BeginFancy();
        hooks.Title = text => controls.AddTitle(System.Text.Encoding.Latin1.GetBytes(text));
        hooks.Current = menus.Current;
        hooks.AttachCurrent = menus.AttachCurrent;
    }
}

/// <summary>원본 004ca850 Options 하위 메뉴의 기본 행과 현재 설정을 작성한다.</summary>
public sealed class RawGameMenuOptions
{
    /// <summary>원본 세 가지 4:3 논리 해상도다.</summary>
    private static readonly (uint Width, uint Height)[] OriginalResolutions = [(640, 480), (800, 600), (1024, 768)];
    /// <summary>같은 현재 게임과 GUI의 조회 장치다.</summary>
    private readonly GameMenuGameHooks _hooks;
    /// <summary>실제로 선택한 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("옵션 하위 메뉴 실제 장치 미연결");
    /// <summary>현재 게임과 메뉴의 장치를 빌린다.</summary>
    public RawGameMenuOptions(GameMenuGameHooks hooks) => _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
    /// <summary>원본 주소의 현재 전역을 조회한다.</summary>
    private uint Global(uint address) => Need(_hooks.Global)(address);
    /// <summary>번역 결과의 첫 NUL 앞을 라벨로 보존한다.</summary>
    private string Text(string key)
    {
        string text = Need(_hooks.Translate)(key); int end = text.IndexOf('\0'); return end < 0 ? text : text[..end];
    }
    /// <summary>번역 뒤 현재 명령을 읽어 일반 행을 작성한다.</summary>
    private void Item(string key, uint address, GameMenuParameter parameter = default)
    {
        string text = Text(key); Need(_hooks.Item)(text, Global(address), parameter, 1, 1);
    }
    /// <summary>이미 번역한 라벨과 현재 명령으로 체크 행을 작성한다.</summary>
    private void Check(uint check, string label, uint address, GameMenuParameter parameter = default)
        => Need(_hooks.Checked)(check, label, Global(address), parameter, 1);
    /// <summary>표시 크기가 있으면 그 값으로, 없으면 논리 화면 크기로 해상도 체크 행을 작성한다.</summary>
    /// <param name="width">확인할 폭이다.</param>
    /// <param name="height">확인할 높이이다.</param>
    /// <remarks>사용법은 원본에 없던 호환·FSR 해상도 행이 쓸 때 호출한다. 7차: 표시 크기가 있으면 그 값으로 체크한다(논리 크기와 같은 해상도에서는 결과가 같다). 근거: cpppj RawGameMenus.cpp 117행이다.</remarks>
    private void CheckResolution(uint width, uint height)
    {
        (uint presentWidth, uint presentHeight) = _hooks.PresentSize is { } present ? present() : (Global(0x531860), Global(0x531864));
        bool selected = presentWidth == width && presentHeight == height;
        string resolution = Text($"{width} by {height}");
        Check(selected ? 1u : 0u, resolution, 0x542948, GameMenuParameter.String($"SETSIZE({width},{height})"));
    }
    /// <summary>반전할 설정을 먼저 결정하고 번역과 현재 명령·활성·체크 상태를 순서대로 읽는다.</summary>
    private void Toggle(string key, string label, uint enabledAddress = 0)
    {
        string parameter = key + (Need(_hooks.Config)(key) != 0 ? "=0" : "=1");
        string text = Text(label); uint enabled = enabledAddress != 0 ? Global(enabledAddress) : 1u;
        uint command = Global(0x5428ac); int check = Need(_hooks.Config)(key);
        Need(_hooks.Checked)(unchecked((uint)check), text, command, GameMenuParameter.String(parameter), enabled);
    }
    /// <summary>원본 옵션의 선택 조건과 controlled 하위 메뉴를 순서대로 작성한다.</summary>
    public uint Open()
    {
        Need(_hooks.Vertical)();
        if ((Global(0x5c78d4) & 1) == 0)
        {
            string fullscreen = Text("Direct Draw / Full Screen"); uint enabled = Global(0x5c7910);
            Need(_hooks.Item)(fullscreen, Global(0x542948), GameMenuParameter.String("DirectDrawManager"), 1, enabled);
        }
        else { Item("Adjust Direct Draw", 0x542948, GameMenuParameter.String("AdjustDirectDraw")); Item("Window Mode", 0x5427b8, GameMenuParameter.Numeric(10)); }
        Need(_hooks.Vertical)();
        // 현재 폭이 일치하는 경우에만 높이를 조회하는 원본 단락 순서다.
        foreach (var size in OriginalResolutions)
        {
            bool selected = Global(0x531860) == size.Width && Global(0x531864) == size.Height;
            string resolution = Text($"{size.Width} by {size.Height}");
            Check(selected ? 1u : 0u, resolution, 0x542948, GameMenuParameter.String($"SETSIZE({size.Width},{size.Height})"));
        }
        // 원본에 없던 화면비는 같은 현재 폭/높이 체크와 원본 확인·저장·종료 Tell을 사용한다.
        foreach (var size in _hooks.CompatibilityResolutions ?? []) CheckResolution(size.Width, size.Height);
        // 같은 SETSIZE 흐름으로 1280 폭의 화면을 해당 화면비의 FSR 출력으로 확대한다.
        foreach (var size in _hooks.FsrResolutions ?? []) CheckResolution(size.Width, size.Height);
        string label = Text("Resolution"); uint child = Need(_hooks.Take)(); Need(_hooks.Submenu)(label, child, 1, 0);
        var languages = _hooks.CompatibilityLanguages ?? [];
        if (languages.Count != 0)
        {
            // 6차 한국어: 원본에 없는 Language 하위 메뉴이며 항목마다 현재 언어에 체크하고 원문 SetLanguage 명령(0x542988)에 언어 번호를 보낸다.
            Need(_hooks.Vertical)();
            // 언어마다 현재 선택 표시가 있는 Language 메뉴 항목을 추가한다.
            foreach (var language in languages)
                Check(language.Checked ? 1u : 0u, language.Label, 0x542988, GameMenuParameter.Numeric(language.Number));
            label = Text("Language"); child = Need(_hooks.Take)(); Need(_hooks.Submenu)(label, child, 1, 0);
        }
        var qualities = _hooks.CompatibilityFrameQualities ?? [];
        if (qualities.Count != 0)
        {
            // 출력 프레임 모드는 Tell로 저장하며 다음 프레임부터 표시에 반영된다.
            Need(_hooks.Vertical)();
            // 프레임 출력 품질마다 현재 선택 표시가 있는 메뉴 항목을 추가한다.
            foreach (var quality in qualities)
                Check(quality.Checked ? 1u : 0u, Text(quality.Label), 0x542948, GameMenuParameter.String($"Patch1101.SetFrameQuality({quality.Quality})"));
            label = Text("Frame Output"); child = Need(_hooks.Take)(); Need(_hooks.Submenu)(label, child, 1, 0);
        }
        Need(_hooks.Separator)();
        Toggle("sound", "Sound On", 0x5c7b14); Toggle("music", "Play Music", 0x5c7b14);
        Toggle("playWind", "Wind Noise", 0x5c7b14); Toggle("swapLeftRightSpeakers", "Speaker Swap L/R", 0x5c7b14);
        // 음향 두 채널의 다섯 단계마다 현재 음량을 다시 읽는다.
        for (uint channel = 0; channel < 2; channel++)
        {
            Need(_hooks.Vertical)();
            // 각 단계의 라벨 번역 뒤 현재 볼륨과 명령을 순서대로 조회한다.
            for (uint volume = 1; volume <= 5; volume++)
            {
                label = Text("Volume " + volume);
                Check(Global(channel != 0 ? 0x531904u : 0x531900u) == volume ? 1u : 0u, label,
                    channel != 0 ? 0x542a90u : 0x542a8cu, GameMenuParameter.Numeric(volume));
            }
            label = Text(channel != 0 ? "Music Volume" : "Sound Effect Volume"); child = Need(_hooks.Take)();
            Need(_hooks.Submenu)(label, child, Global(0x5c7b14), 0);
        }
        Need(_hooks.Separator)(); Toggle("edgeScroll", "Edge Scroll in Fullscreen");
        if (Global(0x594fbc) != 0 || Global(0x5c85a4) != 0) Toggle("cursorSnapToGrid", "Cursor Snap To Grid");
        Toggle("autoDemo", "Auto-Demo"); Toggle("tellTips", "Tell Tips at Startup");
        // 후처리 장치가 준비된 환경에서만 게임 중 옵션에도 안티앨리어싱 토글을 둔다. 근거: cpppj RawGameMenus.cpp 155행. 2026-12-22 DN-OPTTR-1-04에서 추가했다.
        if (_hooks.PostProcessOptions) Toggle("antiAliasing", "Anti-Aliasing");
        if (_hooks.EnhancedAssetsOption) Toggle(Display.EnhancedAssets.ConfigKey, Display.EnhancedAssets.OptionLabel);
        if (Global(0x594fa4) != 0 || Global(0x5c85a4) != 0)
        {
            label = Text("Pause - ~iShift-F9~."); Check(unchecked((int)Global(0x55b4b0)) > 0 ? 1u : 0u, label, 0x542a30);
        }
        Need(_hooks.Separator)();
        if (Global(0x594fb8) == 0 && Global(0x594fc8) == 0) Toggle("rotmode", "Counterclockwise Piece Rotation - ~iC~.");
        else
        {
            int passed = 0; Need(_hooks.ReadInt)("passedDiags", ref passed); label = Text("Pass Server Diagnostic ");
            Check(unchecked((uint)passed), label, 0x542948, GameMenuParameter.String("ChangeFirewall"));
        }
        if (_hooks.ModsOptionLabel is { } mods) { Need(_hooks.Separator)(); Item(mods, 0x542948, GameMenuParameter.String("Patch1101.Mods")); } // 14차 모드 관리다.
        return Need(_hooks.Take)();
    }
}

/// <summary>원본 004cbf10의 현재 참가자 목록과 선택 메뉴를 작성한다.</summary>
public sealed class RawGameMenuPlayers
{
    /// <summary>같은 현재 게임·Player와 GUI의 조회 장치다.</summary>
    private readonly GameMenuGameHooks _hooks;
    /// <summary>실제로 선택한 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("플레이어 메뉴 실제 장치 미연결");
    /// <summary>현재 게임과 메뉴의 장치를 빌린다.</summary>
    public RawGameMenuPlayers(GameMenuGameHooks hooks) => _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
    /// <summary>원본 주소의 현재 전역을 조회한다.</summary>
    private uint Global(uint address) => Need(_hooks.Global)(address);
    /// <summary>현재 Player의 비정렬 DWORD를 읽는다.</summary>
    private uint PlayerWord(uint owner, int offset)
    {
        ReadOnlySpan<byte> player = Need(_hooks.Player)(owner).Span;
        if (player.Length < 180 || offset < 0 || offset > 176) throw new ArgumentOutOfRangeException(nameof(offset), "플레이어 메뉴 기록 범위 오류");
        return BinaryPrimitives.ReadUInt32LittleEndian(player.Slice(offset, 4));
    }
    /// <summary>원본 C 문자열의 첫 NUL 앞을 반환한다.</summary>
    private static string CString(string text) { int end = text.IndexOf('\0'); return end < 0 ? text : text[..end]; }
    /// <summary>현재 번역의 첫 NUL 앞을 반환한다.</summary>
    private string Text(string key) => CString(Need(_hooks.Translate)(key));
    /// <summary>원본 메타맵 진단을 지킨 뒤 소유자 번호의 하위 바이트를 읽는다.</summary>
    private uint Number(uint owner)
    {
        if (Global(0x594fc8) != 0) throw new InvalidOperationException("메타맵의 플레이어 메뉴 번호 진단"); return owner & 255;
    }
    /// <summary>원본 ftol의 signed 64비트 절삭 뒤 하위 DWORD를 반환한다.</summary>
    private static int Ftol(double value)
    {
        if (!double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0) return 0;
        return unchecked((int)(uint)(long)value);
    }
    /// <summary>현재 참가자 목록을 작성하고 일반은 꺼내며 fancy는 실제 중앙에 부착한다.</summary>
    public uint Open(bool fancy = false)
    {
        if (Global(0x594fc8) != 0) return 0;
        if (fancy) { Need(_hooks.Fancy)(); Need(_hooks.Title)(Text("Player List\n")); } else Need(_hooks.Vertical)();
        // 실제 Player 1~8을 순회하며 subscriber가 없는 기록은 갱신하지 않는다.
        for (uint owner = 1; owner <= 8; owner++)
        {
            if (PlayerWord(owner, 0x2c) == 0) continue;
            Need(_hooks.RefreshPriest)(owner); uint check = PlayerWord(owner, 0x50) & 0x21;
            string label = "";
            if (Global(0x594fa4) == 0) label = CString(Need(_hooks.RankPicture)(Need(_hooks.Rank)(Number(owner) - 1)));
            ReadOnlySpan<byte> player = Need(_hooks.Player)(owner).Span;
            if (player.Length < 180) throw new ArgumentOutOfRangeException(nameof(owner), "플레이어 이름 기록 범위 오류");
            int length = player.Slice(0x0c, 32).IndexOf((byte)0);
            if (length < 0) throw new ArgumentException("플레이어 이름 NUL 없음");
            label += System.Text.Encoding.Latin1.GetString(player.Slice(0x0c, length));
            if (Global(0x594fa4) == 0)
            {
                string pattern = Text(", Level %d"); label += CString(Need(_hooks.Format)(pattern, (byte)Need(_hooks.Level)(owner)));
                if (Global(0x594fa4) == 0)
                {
                    if ((PlayerWord(owner, 0x50) & 8) != 0) label += Text(" - SERVER");
                    if (Global(0x594fa4) == 0 && Global(0x52f81e + Number(owner)) != 0) label += Text(" OBSERVER");
                }
            }
            uint enabled = Global(0x52f81e + Number(owner)) == 0 ? 1u : 0u;
            uint child = Need(_hooks.PlayerMenu)(PlayerWord(owner, 0x2c));
            Need(_hooks.Submenu)(label, child, enabled, check);
        }
        uint menu = Need(_hooks.Current)();
        if (!fancy) return Need(_hooks.Take)();
        uint parent = Global(0x563e38); int height = unchecked((int)Global(0x531864));
        GumpCreateNode node = Need(_hooks.Node)(menu) ?? throw new InvalidOperationException("플레이어 메뉴 높이 조회 전 소멸");
        int y = Ftol(height / 2 - (double)node.BaseHeight * 0.5);
        int width = unchecked((int)Global(0x531860));
        node = Need(_hooks.Node)(menu) ?? throw new InvalidOperationException("플레이어 메뉴 폭 조회 전 소멸");
        int x = Ftol(width / 2 - (double)node.BaseWidth * 0.5);
        Need(_hooks.AttachCurrent)(x, y, parent); return menu;
    }
}
