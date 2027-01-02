using System.Globalization;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostOptions 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// MonoGame 호스트의 실행 인자. 원본 실행 파일의 <c>--run</c> 인자 중 호스트 골격이 쓰는 부분만 받는다.
/// 근거: cpppj/src/app/main.cpp 의 --run/--window/--frames/--ui-script/--ui-report/--set (R1-2a, 2026-10-28).
/// 미션·그리기·소리의 전체 연결 전에는 <c>--mission</c>·<c>--view</c> 등을 받지 않는다. 설정은 시작 Config에 전달한다.
/// </summary>
public sealed class HostOptions
{
    /// <summary>논리 화면 폭(기본 1024). --width/--set SCREENW 로 정한다.</summary>
    public int Width { get; private set; } = 1024;

    /// <summary>논리 화면 높이(기본 768). --height/--set SCREENH 로 정한다.</summary>
    public int Height { get; private set; } = 768;

    /// <summary>창에 내보내는 표시 폭이다. 0이면 논리 폭과 같다. FSR 출력(1920·2560·3840)에서만 논리 폭보다 크다.</summary>
    /// <remarks>2026-12-19 2.321에서 DN-RES-1a용으로 추가했다. <see cref="Width"/>는 게임이 그리는 논리 크기다.</remarks>
    public int DisplayWidth { get; private set; }

    /// <summary>창에 내보내는 표시 높이다. 0이면 논리 높이와 같다.</summary>
    /// <remarks>2026-12-19 2.321에서 추가했다.</remarks>
    public int DisplayHeight { get; private set; }

    /// <summary>초당 프레임 수(기본 40). --fps/--set maxFPS 로 정한다.</summary>
    public int FramesPerSecond { get; private set; } = FrameQualityOption.LogicFramesPerSecond;

    /// <summary>시작부터 전체화면 borderless 로 여는지. --fullscreen이면 참이다.</summary>
    public bool Fullscreen { get; private set; }

    /// <summary>실행할 프레임 수. 0이면 창을 닫을 때까지 돈다. --frames 로 정한다.</summary>
    public ulong Frames { get; private set; }

    /// <summary>고정 시각 모드의 프레임당 가상 밀리초(1~60000). 0이면 기본 OS 시계다. --fixed-frame-ms 로 정한다.</summary>
    public uint FixedFrameMs { get; private set; }

    /// <summary>고정 시각 원점의 유닉스 초. null이면 기본 2000-01-01이다. --fixed-unix-seconds 로 정하며 --fixed-frame-ms 없이 단독으로 쓸 수 없다.</summary>
    public int? FixedUnixSeconds { get; private set; }

    /// <summary>UI 스크립트 경로. 없으면 null이다. --ui-script 로 정한다.</summary>
    public string? UiScriptPath { get; private set; }

    /// <summary>실행 중에 덧붙인 UI 단계를 읽는 파일이다. --ui-follow 로만 정하는 검사 전용 값이며 일반 실행에서는 null이다.</summary>
    /// <remarks>2026-12-23 DN 2.393에서 추가했다.</remarks>
    public string? UiFollowPath { get; private set; }
    /// <summary>4차 로컬 MCP 서버를 켤지다(검사 전용 --mcp). 2026-12-24 DN 2.424에서 추가했다.</summary>
    public bool Mcp { get; private set; }

    /// <summary>건너뛴 관측 보고서 경로. 없으면 null이다. --ui-report 로 정한다.</summary>
    public string? UiReportPath { get; private set; }

    /// <summary>바로 들어갈 미션 이름. 없으면 null이다. --mission 으로 정한다.</summary>
    /// <remarks>2026-11-12 0.398에서 L2 미션 진입용으로 추가했다. 브리핑 화면을 거치지 않고 세션을 조립한다.</remarks>
    public string? Mission { get; private set; }

    /// <summary>미션 1번의 핸들. 없으면 null이다. --handle 로 정한다.</summary>
    /// <remarks>2026-11-12 0.398에서 L2 미션 진입용으로 추가했다. 대본 이름이 아니라 실제 핸들이 1번 기록에 들어간다.</remarks>
    public string? Handle { get; private set; }

    /// <summary>데모 진입 여부. --demo 로 정하면 미션 스크립트 값과 관계없이 데모 1로 진입한다.</summary>
    /// <remarks>2026-11-25 0.998에서 R4-7a 데모 3경로 진입용으로 추가했다. 근거: cpppj UberGump.cpp 1716행의 StartDemo→BeginMission(이름, 1). guardmyback·dissolvedalliance 대본에는 demo 키가 없어 강제 지정이 필요하다.</remarks>
    public bool Demo { get; private set; }

    /// <summary>시험 전용 아군 AI 여부다. --test-ally-ai 로만 켜며 일반 실행에는 영향이 없다.</summary>
    /// <remarks>2026-12-19 2.311에서 추가했다. 로컬 플레이어에도 게임 내장 AI를 붙여 포획·희생·승리 흐름을 자동으로 시험한다.
    /// 근거: cpppj CampaignTestPlay.cpp의 --test-ally-ai다. 데모에는 원래 로컬 AI가 있어 적용하지 않는다.</remarks>
    public bool TestAllyAi { get; private set; }

    /// <summary>시험 전용 로컬 플레이어 시작 Storm Power 값이다. --test-start-sp N 으로만 정하며 일반 실행에서는 null이다.</summary>
    /// <remarks>2026-12-22 2.365 DN-COST-1에서 추가했다. 생산 비용 부족·일치·초과 경계를 실제 제품 미션에서 재현하려고
    /// 미션 시작 잔액만 바꾼다. 근거: cpppj CampaignTestPlay.cpp의 --test-start-sp와 RawCampaignMissionStartBindings.cpp의 로컬 자금 덮어쓰기다.
    /// 일반 실행·메뉴에는 노출하지 않는다.</remarks>
    public int? TestStartSp { get; private set; }

    /// <summary>시험 전용: 로컬/동맹 AI의 20차 전략 판본 고정값이다. --test-ally-policy legacy|improved 로만 정하며 일반 실행에서는 null이다.</summary>
    /// <remarks>2026-12-24 CP-AI20 이식에서 추가했다. 근거: cpppj CampaignTestPlay.cpp의 --test-ally-policy다. 기존/개선 비교 시험에 쓴다.</remarks>
    public AiPolicy? TestAllyPolicy { get; private set; }

    /// <summary>시험 전용: 적 AI의 20차 전략 판본 고정값이다. --test-enemy-policy legacy|improved 로만 정하며 일반 실행에서는 null이다.</summary>
    /// <remarks>2026-12-24 CP-AI20 이식에서 추가했다. 근거: cpppj CampaignTestPlay.cpp의 --test-enemy-policy다.</remarks>
    public AiPolicy? TestEnemyPolicy { get; private set; }

    /// <summary>시험 전용 미션 옵션(--test-ally-ai/--test-start-sp/--test-ally-policy/--test-enemy-policy)이 하나라도 지정되어 일반 게임과 달라지면 참이다.</summary>
    /// <remarks>2026-12-24 CP-AI20 이식에서 추가했다. 근거: cpppj CampaignTestPlayOptions::Active다. 상태 덤프의 aiplan 행 관문에 쓴다.</remarks>
    public bool TestPlayActive => TestAllyAi || TestStartSp.HasValue || TestAllyPolicy.HasValue || TestEnemyPolicy.HasValue;

    /// <summary>시험 전용 상대 접속 포트다. --test-peer-port N 으로만 정하며 일반 실행에서는 null이다.</summary>
    /// <remarks>2026-12-22 2.384 DN-MP-05-01에서 추가했다. 한 PC에서 두 클라이언트를 띄우면 두 번째의 gameServerPort를
    /// 비워 두어야 해서(6799는 첫 번째, 6800은 서버) 주최자 확인 접속이 자기 포트로 가 전투 시작 조건을 채우지 못한다.
    /// 이 값이 있으면 로그인의 상대 접속만 이 포트로 보낸다. 자기 수신 포트(gameServerPort)는 그대로다. 일반 실행·메뉴에 노출하지 않는다.</remarks>
    public int? TestPeerPort { get; private set; }

    /// <summary>음향 장치를 만들지 않는지. --mute-audio 이면 참이다.</summary>
    /// <remarks>2026-11-12 0.384에서 cpppj `--mute-audio`와의 L4a 비교를 맞추려고 추가했다.
    /// 음소거이면 음향 장치 준비 판정(옵션 메뉴의 소리 행 사용 여부)이 거짓이다.</remarks>
    public bool MuteAudio { get; private set; }

    /// <summary>--set 으로 받은 현재 설정. 같은 이름은 마지막 값이다.</summary>
    public IReadOnlyDictionary<string, string> Settings => _settings;

    /// <summary>같은 현재 설정을 원본 Config 시작 인자 형식으로 반환한다.</summary>
    public string SettingsText => string.Join(';', _settings.Select(pair => pair.Key + "=" + pair.Value));

    /// <summary>--set 설정 뭉치의 실제 저장소.</summary>
    private readonly Dictionary<string, string> _settings = new(StringComparer.Ordinal);
    private bool _widthExplicit, _heightExplicit, _fullscreenExplicit;

    /// <summary>직접 인자가 없는 값에 현재 설정 파일의 저장값을 적용한다.</summary>
    public void ApplyStartupConfiguration(ConfigInterface config) => ApplyStartupConfiguration(config, OperatingSystem.IsWindows() || OperatingSystem.IsLinux());

    /// <summary>설정 파일의 시작 값을 적용한다. FSR 출력 가능 여부를 직접 정한다.</summary>
    /// <param name="config">시작 설정이다.</param>
    /// <param name="fsrPossible">FSR 출력을 시도할 수 있는 환경인지다. 거짓이면 큰 저장값을 1280 폭으로 복구한다.</param>
    /// <remarks>2026-12-19 2.321에서 추가했다.</remarks>
    public void ApplyStartupConfiguration(ConfigInterface config, bool fsrPossible)
    {
        int width = config.GetInt("SCREENW"), height = config.GetInt("SCREENH");
        if (!_widthExplicit && width > 0) Width = width;
        if (!_heightExplicit && height > 0) Height = height;
        // 설정에는 표시 크기를 저장하고 화면은 논리 크기로 할당한다. 큰 출력은 FSR을 쓸 수 있는 환경에서만 남긴다.
        // 실제 GPU 준비는 창을 만든 뒤에 알 수 있어, 실패하면 Game이 같은 논리 크기의 창으로 되돌린다.
        var normalized = ScreenResolutions.Normalize(Width, Height, fsrPossible);
        DisplayWidth = unchecked((int)normalized.Width); DisplayHeight = unchecked((int)normalized.Height);
        var logical = ScreenResolutions.LogicalSize(DisplayWidth, DisplayHeight);
        Width = unchecked((int)logical.Width); Height = unchecked((int)logical.Height);
        config.Configuration.Set("SCREENW", DisplayWidth.ToString(CultureInfo.InvariantCulture));
        config.Configuration.Set("SCREENH", DisplayHeight.ToString(CultureInfo.InvariantCulture));
        // FSR은 직접 고르지 않는다. 표시 크기가 FSR 출력이면 켜고 아니면 끈다(CP1389와 같다).
        config.Configuration.Set("fsr1", ScreenResolutions.IsFsr(DisplayWidth, DisplayHeight) ? "1" : "0");
        // 옛 maxFPS는 더 쓰지 않는다. 두 출력 모드의 논리 프레임은 원본 75이며 --fps는 검사용이다. (2026-12-19 2.317)
        // 누락·무효한 출력 모드는 기본으로 바로잡는다. 근거: cpppj ClientMain.cpp의 ReadFrameQuality.
        config.Configuration.Set(FrameQualityOption.ConfigKey,
            FrameQualityOption.Parse(config.Configuration.Get(FrameQualityOption.ConfigKey)).ToString(CultureInfo.InvariantCulture));
        if (!_fullscreenExplicit && config.Configuration.Get("startInFullScreen") != null) Fullscreen = config.GetInt("startInFullScreen") != 0;
    }

    /// <summary>기본값으로 만든다.</summary>
    private HostOptions()
    {
    }

    /// <summary>
    /// 명령줄 인자를 해석한다. 알 수 없는 인자·빠진 값·범위 밖 숫자는 사용법 오류로 거부한다.
    /// </summary>
    /// <param name="args">프로그램 인자.</param>
    public static HostOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var options = new HostOptions();
        // 명령줄 인수를 차례로 해석해 실행 옵션을 채운다.
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--window":
                    options.Fullscreen = false;
                    options._fullscreenExplicit = true;
                    break;
                case "--fullscreen":
                    options.Fullscreen = true;
                    options._fullscreenExplicit = true;
                    break;
                case "--width":
                    options.Width = TakePositiveInt(args, ref i, "--width");
                    options._widthExplicit = true;
                    break;
                case "--height":
                    options.Height = TakePositiveInt(args, ref i, "--height");
                    options._heightExplicit = true;
                    break;
                case "--fps":
                    options.FramesPerSecond = TakePositiveInt(args, ref i, "--fps");
                    break;
                case "--frames":
                    options.Frames = TakeNonNegativeLong(args, ref i, "--frames");
                    break;
                case "--fixed-frame-ms":
                    options.FixedFrameMs = TakeFixedFrameMs(args, ref i);
                    break;
                case "--fixed-unix-seconds":
                    options.FixedUnixSeconds = TakeUnixSeconds(args, ref i);
                    break;
                case "--ui-script":
                    options.UiScriptPath = TakeValue(args, ref i, "--ui-script");
                    break;
                case "--ui-follow":
                    options.UiFollowPath = TakeValue(args, ref i, "--ui-follow");
                    break;
                case "--ui-report":
                    options.UiReportPath = TakeValue(args, ref i, "--ui-report");
                    break;
                case "--mcp":
                    // 4차 로컬 MCP(stdio JSON-RPC)를 켠다. 검사·분석 전용이며 일반 실행에는 노출되지 않는다. 2026-12-24 DN 2.424
                    options.Mcp = true;
                    break;
                case "--mission":
                    options.Mission = TakeValue(args, ref i, "--mission");
                    break;
                case "--handle":
                    options.Handle = TakeValue(args, ref i, "--handle");
                    break;
                case "--demo":
                    options.Demo = true;
                    break;
                case "--test-ally-ai":
                    options.TestAllyAi = true;
                    break;
                case "--test-start-sp":
                    options.TestStartSp = TakeTestStartSp(args, ref i);
                    break;
                case "--test-ally-policy":
                    // 20차: 아군 AI 전략 판본 고정이다. 2026-12-24 CP-AI20
                    options.TestAllyPolicy = TakeTestPolicy(args, ref i, "--test-ally-policy");
                    break;
                case "--test-enemy-policy":
                    // 20차: 적 AI 전략 판본 고정이다. 2026-12-24 CP-AI20
                    options.TestEnemyPolicy = TakeTestPolicy(args, ref i, "--test-enemy-policy");
                    break;
                case "--test-peer-port":
                    options.TestPeerPort = TakeTestPeerPort(args, ref i);
                    break;
                case "--mute-audio":
                    options.MuteAudio = true;
                    break;
                case "--set":
                    options.ApplySettings(TakeValue(args, ref i, "--set"));
                    break;
                default:
                    throw new ArgumentException($"알 수 없는 호스트 인자: {args[i]}", nameof(args));
            }
        }
        // 화면 크기와 프레임 속도는 --set 과 직접 인자 중 뒤에 나온 값이 이긴다
        if (options.FixedUnixSeconds.HasValue && options.FixedFrameMs == 0)
            throw new ArgumentException("호스트 인자 --fixed-unix-seconds 는 --fixed-frame-ms 와 함께 사용해야 합니다", nameof(args));
        return options;
    }

    /// <summary>사용법을 돌려준다. 오류 종료 때 그대로 출력한다.</summary>
    public static string Usage() =>
        "사용법: Netstorm.exe [--window|--fullscreen] [--width N] [--height N] [--fps N] [--frames N] [--fixed-frame-ms N] [--fixed-unix-seconds S] [--ui-script steps.tsv] [--ui-report report.tsv] [--mute-audio] [--mission name] [--handle name] [--demo] [--set \"k=v;k=v...\"]";

    /// <summary>고정 시각 프레임 밀리초(1~60000)를 읽는다.</summary>
    private static uint TakeFixedFrameMs(string[] args, ref int index)
    {
        string value = TakeValue(args, ref index, "--fixed-frame-ms");
        if (!uint.TryParse(value, out uint number) || number == 0 || number > HostTimeSource.MaxFrameMilliseconds)
            throw new ArgumentException($"호스트 인자 --fixed-frame-ms 는 1~60000이어야 합니다: {value}", nameof(args));
        return number;
    }

    /// <summary>고정 시각 원점의 유닉스 초(0 이상)를 읽는다.</summary>
    private static int TakeUnixSeconds(string[] args, ref int index)
    {
        string value = TakeValue(args, ref index, "--fixed-unix-seconds");
        if (!int.TryParse(value, out int number) || number < 0)
            throw new ArgumentException($"호스트 인자 --fixed-unix-seconds 는 0 이상이어야 합니다: {value}", nameof(args));
        return number;
    }

    /// <summary>시험 전용 시작 Storm Power(0~10000000)를 읽는다.</summary>
    /// <remarks>2026-12-22 2.365 DN-COST-1에서 실제 생산 비용 경계를 재현하려고 추가했다. 범위 밖 값과 숫자가 아닌 값은 인자 오류로 거부한다.</remarks>
    private static int TakeTestStartSp(string[] args, ref int index)
    {
        string value = TakeValue(args, ref index, "--test-start-sp");
        if (!int.TryParse(value, out int number) || number < 0 || number > 10000000)
            throw new ArgumentException($"호스트 인자 --test-start-sp 는 0~10000000이어야 합니다: {value}", nameof(args));
        return number;
    }

    /// <summary>시험 전용 20차 전략 판본 이름을 읽는다. legacy(기존)와 improved(개선)만 받으며 대소문자는 가리지 않는다.</summary>
    /// <remarks>2026-12-24 CP-AI20 이식에서 추가했다. 근거: cpppj CampaignTestPlay.cpp의 ParsePolicy다. 그 밖의 값과 값 누락은 인자 오류로 거부한다.</remarks>
    private static AiPolicy TakeTestPolicy(string[] args, ref int index, string flag)
    {
        string value = TakeValue(args, ref index, flag);
        return value.ToLowerInvariant() switch
        {
            "legacy" => AiPolicy.Legacy1078,
            "improved" => AiPolicy.Improved20,
            _ => throw new ArgumentException($"호스트 인자 {flag} 는 legacy/improved여야 합니다: {value}", nameof(args)),
        };
    }

    /// <summary>시험 전용 상대 접속 포트(1~65535)를 읽는다.</summary>
    /// <remarks>2026-12-22 2.384 DN-MP-05-01에서 추가했다. 범위 밖 값과 숫자가 아닌 값은 인자 오류로 거부한다.</remarks>
    private static int TakeTestPeerPort(string[] args, ref int index)
    {
        string value = TakeValue(args, ref index, "--test-peer-port");
        if (!int.TryParse(value, out int number) || number < 1 || number > 65535)
            throw new ArgumentException($"호스트 인자 --test-peer-port 는 1~65535이어야 합니다: {value}", nameof(args));
        return number;
    }

    /// <summary>다음 인자를 양의 정수로 읽는다.</summary>
    private static int TakePositiveInt(string[] args, ref int index, string flag)
    {
        string value = TakeValue(args, ref index, flag);
        if (!int.TryParse(value, out int number) || number <= 0)
        {
            throw new ArgumentException($"호스트 인자 {flag} 는 양의 정수여야 합니다: {value}", nameof(args));
        }
        return number;
    }

    /// <summary>다음 인자를 0 이상 정수로 읽는다.</summary>
    private static ulong TakeNonNegativeLong(string[] args, ref int index, string flag)
    {
        string value = TakeValue(args, ref index, flag);
        if (!ulong.TryParse(value, out ulong number))
        {
            throw new ArgumentException($"호스트 인자 {flag} 는 0 이상 정수여야 합니다: {value}", nameof(args));
        }
        return number;
    }

    /// <summary>다음 인자를 값으로 읽는다.</summary>
    private static string TakeValue(string[] args, ref int index, string flag)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ArgumentException($"호스트 인자 {flag} 뒤에 값이 필요합니다", nameof(args));
        }
        return args[++index];
    }

    /// <summary>
    /// <c>k=v;k=v</c> 뭉치를 해석한다. 아는 호스트 키(SCREENW·SCREENH·maxFPS)는 바로 적용하고, 나머지는 세션용으로 보관한다.
    /// 빈 조각은 건너뛰고, <c>=</c>가 없는 조각은 거부한다.
    /// </summary>
    /// <param name="settings"><c>;</c> 로 이은 설정 뭉치.</param>
    private void ApplySettings(string settings)
    {
        // 세미콜론으로 나뉜 설정 조각을 하나씩 적용한다.
        foreach (string piece in settings.Split(';'))
        {
            if (string.IsNullOrWhiteSpace(piece))
            {
                continue;
            }
            int equals = piece.IndexOf('=');
            if (equals <= 0)
            {
                throw new ArgumentException($"호스트 --set 조각에 = 이 없습니다: {piece}", nameof(settings));
            }
            string key = piece[..equals].Trim();
            string value = piece[(equals + 1)..].Trim();
            _settings[key] = value;
            // 원본 설정 이름(대소문자 구분)을 호스트 기본값에 바로 반영한다
            if (key is "SCREENW" or "SCREENH" or "maxFPS")
            {
                if (!int.TryParse(value, out int number) || number <= 0)
                {
                    throw new ArgumentException($"호스트 --set {key} 는 양의 정수여야 합니다: {value}", nameof(settings));
                }
                if (key == "SCREENW")
                {
                    Width = number;
                    _widthExplicit = true;
                }
                else if (key == "SCREENH")
                {
                    Height = number;
                    _heightExplicit = true;
                }
                // maxFPS는 값만 검사하고 제품 프레임에는 쓰지 않는다(2026-12-19 2.317).
            }
        }
    }
}
