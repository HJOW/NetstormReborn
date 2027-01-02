using Netstorm.Client.Automation;
using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostFrameDriver 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 창 없이도 도는 호스트 프레임 골격. 논리 화면·입력 큐를 소유하고 UI 스크립트 실행기를 프레임 번호에 맞춰 부른다.
/// MonoGame 쪽(<c>Netstorm.Client.Host</c> 프로젝트)은 이 골격에 창·그리기·실제 입력을 붙이기만 한다.
/// 근거: cpppj/src/app/main.cpp 의 --run 프레임 고리. (R1-2a, 2026-10-28)
/// </summary>
public sealed class HostFrameDriver
{
    /// <summary>논리 화면. 호스트가 <see cref="Screen.Output"/>을 붙인 뒤 그린다.</summary>
    public Screen Screen { get; }

    /// <summary>스크립트·실제 입력이 함께 넣는 입력 큐.</summary>
    public InputQueue Input { get; }

    /// <summary>끝난 프레임 수. 스크립트 단계의 프레임 번호와 같은 기준이다(1부터).</summary>
    public ulong Frame { get; private set; }

    /// <summary>관측 단계를 처리한 마지막 프레임. 따라잡기 Update 뒤에도 한 프레임씩 AfterFrame을 부른다.</summary>
    private ulong _ended;

    /// <summary>현재 호스트가 설치한 입력 소비자. 미설치 상태에서는 큐를 보존한다.</summary>
    private Func<InputEvent, bool>? _inputHandler;

    /// <summary>UI 스크립트 실행기. 스크립트가 없으면 null이다.</summary>
    private readonly UiScriptRunner? _runner;

    /// <summary>프레임마다 전진시키는 현재 시각 공급원. null이면 시각을 전진시키지 않는다.</summary>
    private readonly HostTimeSource? _clock;

    /// <summary>
    /// 화면·큐·실행기를 묶는다. 화면 크기는 호출자가 정한다.
    /// </summary>
    /// <param name="screen">논리 화면.</param>
    /// <param name="input">입력 큐.</param>
    /// <param name="runner">UI 스크립트 실행기(없으면 null).</param>
    /// <param name="clock">프레임마다 전진시킬 시각 공급원(없으면 null).</param>
    public HostFrameDriver(Screen screen, InputQueue input, UiScriptRunner? runner = null, HostTimeSource? clock = null)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(input);
        Screen = screen;
        Input = input;
        _runner = runner;
        _clock = clock;
    }

    /// <summary>프레임 번호를 올리고 시각을 한 프레임 전진시킨 뒤 스크립트의 이번 프레임 입력 단계를 큐에 넣는다. 실제 입력 펌프보다 먼저 부른다.</summary>
    /// <param name="captureBeforeInput">같은시각전진뒤스크립트관측전에실제Client프레임을고정하는선택장치다.</param>
    public void BeginFrame(Action? captureBeforeInput = null)
    {
        Frame++;
        _clock?.Advance();
        captureBeforeInput?.Invoke();
        _runner?.BeforeInput(Frame);
        if (_mcp is { } mcp && _mcpView is { } view)
        {
            // 4차 MCP 입력 동작은 같은 UI 스크립트 실행기로 이번 프레임에 넣고, 실패는 그 호출의 오류로 돌려준다(cpppj ReportInputError). 2026-12-24 DN 2.424
            foreach ((string op, string arg) in mcp.BeforeInput(Frame, view))
            {
                try { _runner!.Execute(Frame, op, arg); }
                catch (Exception error) when (error is InvalidOperationException or ArgumentException or NotSupportedException or FormatException) { mcp.ReportInputError(Frame, error.Message); break; }
            }
        }
    }

    /// <summary>4차 로컬 MCP 서버(검사 전용 --mcp)다. 없으면 null이다. 2026-12-24 DN 2.424에서 추가했다.</summary>
    private Netstorm.Client.Automation.McpServer? _mcp;
    /// <summary>MCP 도구가 읽는 게임 보기다. 2026-12-24 DN 2.424에서 추가했다.</summary>
    private Netstorm.Client.Automation.IMcpGameView? _mcpView;

    /// <summary>4차 MCP 서버를 연결한다. 실행기가 반드시 있어야 한다(Program이 --mcp에서 빈 실행기를 만든다).</summary>
    /// <param name="mcp">시작한 MCP 서버다.</param>
    /// <remarks>2026-12-24 DN 2.424에서 추가했다.</remarks>
    public void BindMcp(Netstorm.Client.Automation.McpServer mcp)
    {
        _mcp = mcp ?? throw new ArgumentNullException(nameof(mcp));
        if (_runner is null) throw new InvalidOperationException("MCP는 UI 스크립트 실행기가 필요하다");
    }

    /// <summary>MCP 도구가 읽을 게임 보기를 연결한다. MCP가 없으면 아무것도 하지 않는다.</summary>
    /// <param name="view">게임 보기다.</param>
    /// <remarks>2026-12-24 DN 2.424에서 추가했다.</remarks>
    public void BindMcpView(Netstorm.Client.Automation.IMcpGameView view) => _mcpView = _mcp is null ? null : view ?? throw new ArgumentNullException(nameof(view));

    /// <summary>MCP 서버가 켜져 있는지다.</summary>
    public bool McpEnabled => _mcp is not null;

    /// <summary>스크립트가 있으면 생성된 현재 화면의 실제 컨트롤 조회기를 연결한다.</summary>
    /// <param name="controls">현재 화면의 라벨 조회기.</param>
    public void BindControlLocator(IUiControlLocator controls)
    {
        ArgumentNullException.ThrowIfNull(controls);
        _runner?.BindControls(controls);
    }

    /// <summary>session-dump 단계의 실제 상태 저장 장치를 연결한다. 실행기가 없으면 아무것도 하지 않는다.</summary>
    /// <param name="dump">덤프 경로를 받아 파일을 쓰는 장치.</param>
    public void BindSessionDump(Action<string> dump)
    {
        ArgumentNullException.ThrowIfNull(dump);
        _runner?.BindSessionDump(dump);
    }

    /// <summary>script-command 단계의 원문 명령 예약 장치를 연결한다. 실행기가 없으면 아무것도 하지 않는다.</summary>
    /// <param name="command">원문 명령 문자열을 입력 큐에 예약하는 장치다.</param>
    public void BindScriptCommand(Action<string> command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _runner?.BindScriptCommand(command);
    }

    /// <summary>test-carrier 단계의 검사 전용 시험 운반체 준비 장치를 연결한다. 실행기가 없으면 아무것도 하지 않는다.</summary>
    /// <param name="testCarrier">소유자 번호 문자열을 받는 장치다.</param>
    /// <remarks>2026-12-24 DN 2.428에서 추가했다.</remarks>
    public void BindTestCarrier(Action<string> testCarrier)
    {
        ArgumentNullException.ThrowIfNull(testCarrier);
        _runner?.BindTestCarrier(testCarrier);
    }

    /// <summary>test-object 단계의 검사 전용 시험 객체 준비 장치를 연결한다. 실행기가 없으면 아무것도 하지 않는다.</summary>
    /// <param name="testObject">"소유자,TYPE이름" 문자열을 받는 장치다.</param>
    /// <remarks>2026-12-24 DN 2.431에서 추가했다.</remarks>
    public void BindTestObject(Action<string> testObject)
    {
        ArgumentNullException.ThrowIfNull(testObject);
        _runner?.BindTestObject(testObject);
    }

    /// <summary>자동 입력이 지정한 현재 포인터를 호스트 폴링에 제공한다. 자동 입력이 없으면 null이다.</summary>
    public InputEvent? ScriptPointer => _runner?.ScriptPointer;

    /// <summary>실제 Guide·UI 소비자를 연결한다. 반환값 true는 즉시 종료 요청이다.</summary>
    /// <param name="handler">같은 큐에서 꺼낸 입력을 처리하는 현재 호스트 소비자.</param>
    public void BindInputHandler(Func<InputEvent, bool> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _inputHandler = handler;
    }

    /// <summary>현재 소비자가 있으면 큐를 순서대로 처리한다. discard가 참이면 Pan처럼 큐만 비운다. 처리 중 추가된 입력도 같은 호출에서 읽고 종료 요청 뒤에는 남겨 둔다.</summary>
    /// <returns>소비자가 즉시 종료를 요청하면 true.</returns>
    public bool ProcessInput(bool discard = false)
    {
        // 원본 Pan 경로는 같은 큐의 모든 사건을 분배 없이 Pop한다.
        if (discard)
        {
            // 입력을 버려야 할 때 큐가 빌 때까지 사건을 꺼내 없앤다.
            while (!Input.Empty) _ = Input.Pop(false);
            return false;
        }
        if (_inputHandler is null) return false;
        // 각 처리기가 같은 큐에 추가한 사건도 원본 입력 고리처럼 이어서 소비한다.
        while (!Input.Empty)
            if (_inputHandler(Input.Pop(false))) return true;
        return false;
    }

    /// <summary>
    /// 그리기가 끝난 뒤 밀린 프레임의 캡처·관측 단계를 한 프레임씩 처리하고 위치를 전진한다.
    /// 고정 시간 따라잡기로 Update가 여러 번 돈 뒤 Draw가 한 번만 돌아도 중간 프레임을 건너뛰지 않는다.
    /// </summary>
    public void EndFrame()
    {
        // 아직 마감하지 않은 프레임마다 실행기의 프레임 후처리를 호출한다.
        while (_ended < Frame)
        {
            _ended++;
            _runner?.AfterFrame(_ended);
        }
        // 4차 MCP 캡처·대기 완료 응답은 그리기 뒤 현재 프레임에서 처리한다. 2026-12-24 DN 2.424
        if (_mcp is { } mcp && _mcpView is { } view) mcp.AfterFrame(Frame, view);
    }

    /// <summary>
    /// 프레임 제한에 닿았는지. 제한이 0이면 창을 닫을 때까지 돌므로 항상 거짓이다.
    /// </summary>
    /// <param name="frames">--frames 값.</param>
    public bool ShouldExit(ulong frames) => (frames != 0 && Frame >= frames) || _runner?.QuitRequested == true || _mcp?.QuitRequested == true;

    /// <summary>
    /// 스크립트가 있으면 남은 단계 없이 끝났는지 확인한다. 프레임 제한·오류로 남은 단계를 조용히 지나치지 않기 위한 마무리 검사다.
    /// </summary>
    public void Finish() => _runner?.RequireFinished();

    /// <summary>건너뛴 관측 단계("프레임:동작" 형식). 스크립트가 없으면 비어 있다.</summary>
    public List<string> SkippedObservations => _runner?.SkippedObservations ?? [];
}
