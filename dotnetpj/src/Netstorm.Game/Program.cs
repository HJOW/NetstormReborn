using Netstorm.Assets;
using Netstorm.Client.Automation;
using Netstorm.Client.Display;
using Netstorm.Client.Host.Modding;
using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 Program 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 유일한 Netstorm.exe 진입이며 Netstorm.Client의 실제 논리 화면/입력/장치를 실행한다.
/// 인자: [--window|--fullscreen] [--width N] [--height N] [--fps N] [--frames N]
/// [--fixed-frame-ms N] [--fixed-unix-seconds S] [--ui-script steps.tsv] [--ui-report report.tsv] [--set "k=v;..."] [--log-crash-test 종류] [--quickjs-selftest] [--mission name] [--handle name].
/// 종료 코드 0(정상)·1(실행 오류)·2(인자 오류).
/// 근거: cpppj/src/app/main.cpp 의 --run 진입. (R1-2a, 2026-10-28)
/// </summary>
internal static class Program
{
    /// <summary>정상 종료.</summary>
    private const int Ok = 0;

    /// <summary>실행 오류(스크립트 미완료·그리기 실패 등).</summary>
    private const int RuntimeError = 1;

    /// <summary>인자 오류.</summary>
    private const int UsageError = 2;

    /// <summary>호스트를 만들고 프레임 고리를 돈다.</summary>
    /// <param name="args">명령줄 인자.</param>
    [STAThread]
    private static int Main(string[] args)
    {
        // 7차: 사용자 로그 폴더 구성·갈고리·스트림 복제와 시작 기록이다. 폴더를 못 정해도 시작은 계속한다.
        HostErrorLog.Setup();
        // 7차: 처리기를 거치지 못한 이전 종료의 기록을 로그로 옮기고 이번 실행의 임시 기록을 연다. 2026-12-25 DN 2.463
        HostErrorLog.StartJournal();
        // 창과 그래픽 장치를 만들기 전에 화면 배율 처리 방식을 알린다. 늦으면 Windows가 줄인 좌표로 창이 만들어진다. 2027-01-03 DN-DPI-1(2.531)
        if (WindowsDisplayScaling.Declare() is { } scaling) ErrorLog.Note(scaling);
        // 7차 검사용: 지정한 방식으로 의도적으로 비정상 종료해 로그 파일을 확인한다.
        if (args.Length == 2 && args[0] == "--log-crash-test")
        {
            try
            {
                ErrorLog.CrashForTest(args[1]);
                return Ok;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(HostErrorLog.RecordTopLevelFailure(exception));
                return RuntimeError;
            }
#pragma warning disable CS1058 // 원문 catch(...)처럼 비예외 종료도 같은 로그에 남긴다.
            catch
            {
                Console.Error.WriteLine(HostErrorLog.RecordUnknownFailure());
                return RuntimeError;
            }
#pragma warning restore CS1058
        }
        // 14차: 창과 게임 자료 없이 QuickJS 엔진만 만들어 고정 식을 평가한다. 통과 0, 실패 1이다. 2026-12-25 MOD-2a(2.454)
        if (args is ["--quickjs-selftest"])
        {
            bool passed = ScriptSelfCheck.Run(out string report, out _);
            Console.Out.Write(report);
            return passed ? Ok : RuntimeError;
        }
        HostOptions options;
        try
        {
            options = HostOptions.Parse(args);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine(HostOptions.Usage());
            return UsageError;
        }
        if (options.UiScriptPath is not null && !File.Exists(options.UiScriptPath))
        {
            Console.Error.WriteLine($"UI 스크립트가 없습니다: {options.UiScriptPath}");
            return UsageError;
        }
        // 14차: 모드 엔진을 게임마다 한 번 확인한다. 실패하면 경고만 남기고 모드 없이 계속한다. 2026-12-25 MOD-2a(2.454)
        ScriptSelfCheck.RecordStartup();
        HostFrameDriver? driver = null;
        try
        {
            string? data = GameDataLocator.FindDataDirectory();
            // 탐색기 실행에서 자료가 없으면 빈 창 대신 이유를 알린다. 인자를 준 개발 실행은 자료 없는 창 검사를 그대로 쓴다. 2026-12-25 DN 2.463
            if (data is null && args.Length == 0)
                throw new DirectoryNotFoundException($"게임 자료를 찾지 못했습니다. 압축을 모두 푼 뒤 실행하세요.\nGame data was not found. Extract the whole archive, then run it again.\n{Path.Combine(AppContext.BaseDirectory, "game-data")}");
            // 원문 파일 이름 버퍼에 들어가지 않는 긴 경로는 자료를 읽다 내부 오류로 끝나기 전에 이유를 알린다. 2026-12-25 DN 2.465
            string? userFolder = null;
            try { userFolder = UserDataRoot.Resolve().Root; }
            catch (InvalidOperationException) { }
            if (StartupPathLimit.Describe(data, userFolder) is { } tooLong) throw new PathTooLongException(tooLong);
            // 5차 요구: 옵션은 사용자 루트(Saves/options.cfg)에 읽고 쓴다. 설치 경로는 읽기만 한다.
            // 사용자 루트를 정할 수 없으면 종전 설치 경로 동작으로 둔다.
            string? userOptions = null;
            try { userOptions = UserDataRoot.Resolve().OptionsFile(); }
            catch (InvalidOperationException) { }
            HostStartupScene? startup = data is null ? null : new HostStartupScene(data, options.SettingsText, null, userOptions,
                (owner, names) => owner.InitializeStartup(WindowsCdPresence.CreateHooks(names)),
                owner => owner.Detected.Value = WindowsLanguageOptions.Detect());
            startup?.SaveOptions();
            if (startup != null) options.ApplyStartupConfiguration(startup.Configuration);
            // 같은 Client의 팔레트 읽음 DWORD를 화면 교체보다 오래 소유한다.
            var palette = new ClientPaletteGlobals();
            var screen = new Screen(options.Width, options.Height, palette.Loaded);
            var input = new InputQueue();
            UiScriptRunner? runner = options.UiScriptPath is null && options.UiFollowPath is null && !options.Mcp ? null
                : new UiScriptRunner(options.UiScriptPath is null ? [] : UiScript.ParseFile(options.UiScriptPath), input, screen);
            if (options.UiFollowPath is not null) runner!.Follow(options.UiFollowPath);
            // 고정 시각 모드는 호스트 시계 원점보다 먼저 켠다. 기본 모드에서는 OS 시계를 그대로 읽는다.
            // 근거: cpppj/src/app/main.cpp 의 --fixed-frame-ms 연결. (2026-11-10 L2·L3 장치에서 추가했다)
            var clock = new HostTimeSource();
            if (options.FixedFrameMs != 0)
                clock.EnableFixed(new HostFixedTime(options.FixedFrameMs, UnixSeconds: options.FixedUnixSeconds ?? HostTimeSource.DefaultUnixSeconds));
            driver = new HostFrameDriver(screen, input, runner, clock);
            // 4차 로컬 MCP(검사 전용 --mcp): stdout을 MCP 전용으로 쓰고 같은 UI 스크립트 실행기로 입력한다. 녹화는 사용자 Captures 폴더에 둔다. 2026-12-24 DN 2.424
            McpServer? mcp = null;
            if (options.Mcp)
            {
                mcp = new McpServer(() => { try { return UserDataRoot.Resolve().Captures(); } catch (InvalidOperationException) { return Path.Combine(Path.GetTempPath(), "netstorm-captures"); } }, OperatingSystem.IsWindows() ? () => new McpProcessAudioCapture() : null); // 녹화 소리는 Windows 프로세스 루프백이다(2.426).
                mcp.Start(); driver.BindMcp(mcp);
            }
            using var game = new ClientHostGame(driver, options, startup, clock, palette);
            game.Run();
        }
        catch (Exception exception)
        {
            // 7차: 종료 직전 판정이 자동 로그에 남았으면 그 경로를 안내 문구에 더한다
            string message = HostErrorLog.RecordTopLevelFailure(exception);
            if (args.Length == 0) HostErrorLog.ShowGuiFailure(message); // 탐색기 직접 실행 실패도 사용자가 읽을 수 있게 남긴다.
            Console.Error.WriteLine(message);
            return RuntimeError;
        }
#pragma warning disable CS1058 // 원문 catch(...)처럼 비예외 종료도 같은 로그에 남긴다.
        catch
        {
            string message = HostErrorLog.RecordUnknownFailure();
            if (args.Length == 0) HostErrorLog.ShowGuiFailure(message);
            Console.Error.WriteLine(message);
            return RuntimeError;
        }
#pragma warning restore CS1058
        finally
        {
            // 보고서는 실패해도 남긴다. 경로가 없으면 쓰지 않는다
            if (options.UiReportPath is not null && driver != null)
            {
                File.WriteAllLines(options.UiReportPath, driver.SkippedObservations);
            }
        }
        return Ok;
    }
}
