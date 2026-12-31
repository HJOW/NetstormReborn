using System.Globalization;
using Netstorm.Client.Display;
using Netstorm.Client.Input;

// MCP 도구와 자동 조작의 네임스페이스다. 이 파일에는 UiStep, IUiControlLocator, UiScript 등 형식이 있다.
namespace Netstorm.Client.Automation;

/// <summary>
/// 자동 UI 스크립트의 한 단계. 줄 형식은 "프레임⇥동작⇥인자"(탭 구분)이며 cpppj <c>--ui-script</c>와 같다.
/// 근거: cpppj/src/app/main.cpp 의 UiStep. (2026-10-28 R1-2에서 이식)
/// </summary>
/// <param name="Frame">이 단계를 실행할 클라이언트 프레임 번호(1부터).</param>
/// <param name="Operation">동작 이름(click, esc, key, snapshot 등).</param>
/// <param name="Argument">동작의 인자. 컨트롤 라벨, 좌표, 키 이름, 저장 경로 등이며 없으면 빈 문자열이다.</param>
public sealed record UiStep(ulong Frame, string Operation, string Argument);

/// <summary>
/// 컨트롤 라벨을 화면 좌표로 바꾸는 조회기. 실제 Gump 트리(R3)가 구현한다. 라벨 클릭을 쓰는 스크립트가 같은 문법으로 두 구현에서 돌게 하는 접점이다.
/// </summary>
public interface IUiControlLocator
{
    /// <summary>라벨에 해당하는 컨트롤의 클릭 좌표를 돌려준다. 현재 화면에 없으면 null이다.</summary>
    /// <param name="label">컨트롤 라벨.</param>
    ScreenPoint? ControlPoint(string label);
}

/// <summary>
/// UI 스크립트 파서. 프레임 번호는 양수이고 오름차순이어야 하며, 순서가 뒤바뀐 입력은 조용히 누락하지 않고 거부한다.
/// 근거: cpppj/src/app/main.cpp 의 ReadUiSteps. (2026-10-28 R1-2에서 이식)
/// </summary>
public static class UiScript
{
    /// <summary>
    /// 스크립트 줄들을 읽는다. 빈 줄과 '#'로 시작하는 줄은 건너뛰고, 줄 끝의 CR은 지운다. 첫 탭 앞이 프레임, 둘째 탭까지가 동작, 그 뒤 전부가 인자다.
    /// 탭이 없거나 프레임이 0이거나 앞 단계보다 작으면 <see cref="ArgumentException"/>이다.
    /// </summary>
    /// <param name="lines">스크립트의 줄들.</param>
    public static List<UiStep> Parse(IEnumerable<string> lines)
    {
        var steps = new List<UiStep>();
        // 줄마다 한 단계를 읽는다.
        foreach (string raw in lines)
        {
            string line = raw.EndsWith('\r') ? raw[..^1] : raw;
            if (line.Length == 0 || line[0] == '#') continue;
            int first = line.IndexOf('\t');
            if (first < 0) throw new ArgumentException("UI script needs tab-separated fields");
            int second = line.IndexOf('\t', first + 1);
            string frameText = line[..first];
            if (!ulong.TryParse(frameText, NumberStyles.None, CultureInfo.InvariantCulture, out ulong frame)) throw new ArgumentException($"UI frame is not a number: {frameText}");
            string operation = second < 0 ? line[(first + 1)..] : line[(first + 1)..second];
            string argument = second < 0 ? string.Empty : line[(second + 1)..];
            if (frame == 0 || (steps.Count > 0 && frame < steps[^1].Frame)) throw new ArgumentException("UI frames must be positive and sorted");
            steps.Add(new UiStep(frame, operation, argument));
        }
        return steps;
    }

    /// <summary>UTF-8 스크립트 파일을 읽는다.</summary>
    /// <param name="path">스크립트 경로.</param>
    public static List<UiStep> ParseFile(string path) => Parse(File.ReadLines(path));
}

/// <summary>
/// UI 스크립트 실행기. 클라이언트 프레임 루프가 프레임마다 <see cref="BeforeInput"/>(입력 주입)과 <see cref="AfterFrame"/>(그리기 뒤 캡처)을 부른다.
/// 모든 입력은 실제 <see cref="InputQueue"/>로만 보내며 게임 상태를 직접 바꾸지 않는다. 같은 스크립트를 cpppj와 dotnetpj가 각자 돌려 캡처를 비교한다.
/// 현재 지원하는 동작: esc, key, keyup, pointer, click/down/up/right/click-if/up-if/outside(좌표 "screen:x,y" 또는 라벨 조회기), snapshot, session-dump(연결된 저장 장치가 있을 때).
/// report·refresh는 cpppj 내부 상태 보고라 dotnetpj에서는 관측 없이 건너뛰며 <see cref="SkippedObservations"/>에 남긴다.
/// 그 밖의 동작(kernel-tell, require, when, snapshot-output, test-* 등)은 <see cref="NotSupportedException"/>이다.
/// 근거: cpppj/src/app/main.cpp 의 beforeInput/afterFrame. (2026-10-28 R1-2에서 이식)
/// </summary>
public sealed class UiScriptRunner
{
    /// <summary>키 이름 → Win32 가상 키 번호. 검사도 실제 가상 키 번호를 같은 큐에 넣는다.</summary>
    private static readonly Dictionary<string, uint> VirtualKeys = new()
    {
        // 편집·클립보드 키는 2026-12-25 DN 2.460에서 추가했다.
        ["insert"] = 0x2d, ["delete"] = 0x2e,
        ["pageup"] = 0x21, ["pagedown"] = 0x22, // 맵 목록 창의 페이지 키다. 2027-01-01 2.522에서 추가했다.
        ["left"] = 0x25, ["up"] = 0x26, ["right"] = 0x27, ["down"] = 0x28, ["f1"] = 0x70, ["f2"] = 0x71, ["f3"] = 0x72, ["home"] = 0x73, ["priest"] = 0x74, ["f6"] = 0x75, ["f7"] = 0x76, ["f8"] = 0x77, ["f9"] = 0x78,
        // Tab·Pause처럼 글자로 오지 않는 물리 키의 가상 코드도 시험 스크립트에서 누를 수 있게 한다. 2026-12-22 DN-BRKEY-1-02 검증 도구 보강
        ["tab"] = 0x09, ["pause"] = 0x13,
    };

    /// <summary>실행할 단계들(프레임 오름차순).</summary>
    private readonly List<UiStep> _steps;

    /// <summary>입력을 넣을 실제 입력 큐.</summary>
    private readonly InputQueue _input;

    /// <summary>화면 크기 검사와 기본 캡처에 쓰는 논리 화면.</summary>
    private readonly Screen _screen;

    /// <summary>라벨 클릭의 좌표 조회기. Gump가 없으면 null이다.</summary>
    private IUiControlLocator? _controls;

    /// <summary>snapshot 동작의 저장 방식. 기본은 <see cref="ScreenCapture.WriteBitmap"/>이다.</summary>
    private readonly Action<string> _snapshot;

    /// <summary>session-dump 동작의 저장 방식. 없으면 해당 단계를 거부한다.</summary>
    private Action<string>? _sessionDump;

    /// <summary>script-command 동작을 실제 원문 명령 예약으로 바꾸는 장치. 없으면 해당 단계를 거부한다.</summary>
    private Action<string>? _scriptCommand;

    /// <summary>test-carrier 동작(검사 전용 시험 운반체 준비) 장치다. 없으면 해당 단계를 거부한다. 2026-12-24 DN 2.428에서 추가했다.</summary>
    private Action<string>? _testCarrier;

    /// <summary>test-object 동작("test-object 소유자,TYPE이름") 장치다. 없으면 해당 단계를 거부한다. 2026-12-24 DN 2.431에서 추가했다.</summary>
    private Action<string>? _testObject;

    /// <summary>다음에 실행할 단계의 위치. AfterFrame에서만 앞으로 간다.</summary>
    private int _next;

    /// <summary>Draw를 기다리는 관측 단계와 독립적으로 진행하는 입력 위치.</summary>
    private int _nextInput;

    /// <summary>실행기를 만든다.</summary>
    /// <param name="steps"><see cref="UiScript.Parse"/>의 결과.</param>
    /// <param name="input">입력 큐.</param>
    /// <param name="screen">논리 화면.</param>
    /// <param name="controls">컨트롤 라벨 조회기(없으면 라벨 클릭은 실패).</param>
    /// <param name="snapshot">snapshot 저장 동작(없으면 BMP 캡처).</param>
    public UiScriptRunner(IReadOnlyList<UiStep> steps, InputQueue input, Screen screen, IUiControlLocator? controls = null, Action<string>? snapshot = null)
    {
        _steps = [.. steps];
        _input = input;
        _screen = screen;
        _controls = controls;
        _snapshot = snapshot ?? (path => ScreenCapture.WriteBitmap(path, screen));
    }

    /// <summary>실행 중에 덧붙인 단계를 읽는 파일이다. --ui-follow가 없으면 null이다.</summary>
    private string? _followPath;

    /// <summary><see cref="_followPath"/>에서 이미 읽은 완성된 줄 수다.</summary>
    private int _followLines;

    /// <summary>덧붙인 quit 단계를 실행했는가. 호스트는 프레임 제한과 같은 경로로 정상 종료한다.</summary>
    public bool QuitRequested { get; private set; }

    /// <summary>
    /// 검사 전용 대화식 입력을 연다. 파일 끝에 "간격⇥동작⇥인자" 줄을 덧붙이면 15프레임 안에 읽어, 마지막 단계(또는 현재 프레임)보다
    /// 간격 프레임 뒤에 실행한다. 줄바꿈으로 끝난 줄만 읽는다. 화면을 보고 다음 입력을 정해야 하는 두 참가자 검사에 쓴다.
    /// </summary>
    /// <param name="path">덧붙일 파일 경로다. 아직 없어도 된다.</param>
    /// <remarks>2026-12-23 DN 2.393에서 추가했다. 메타맵의 섬 위치가 접속마다 달라 고정 스크립트로는 같은 링에 앉을 수 없었다.</remarks>
    public void Follow(string path) => _followPath = string.IsNullOrEmpty(path) ? throw new ArgumentException("UI follow 경로가 비어 있습니다", nameof(path)) : path;

    /// <summary>덧붙은 줄을 읽어 단계 목록 끝에 넣는다. 다른 프로세스가 쓰는 중이면 다음 주기에 다시 읽는다.</summary>
    /// <param name="frame">현재 클라이언트 프레임 번호다.</param>
    private void ReadFollowed(ulong frame)
    {
        if (_followPath is null || frame % 15 != 0 || !File.Exists(_followPath)) return;
        string text;
        try
        {
            using var stream = new FileStream(_followPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (IOException) { return; }
        string[] lines = text.Split('\n');
        // 마지막 조각은 아직 덜 쓴 줄일 수 있어 남겨 둔다.
        for (; _followLines < lines.Length - 1; _followLines++)
        {
            // 따라 읽는 파일의 새 줄에서 나온 단계를 현재 프레임 이후의 시점으로 바꿔 추가한다.
            foreach (UiStep step in UiScript.Parse([lines[_followLines]]))
            {
                ulong last = _steps.Count > 0 ? _steps[^1].Frame : 0;
                _steps.Add(step with { Frame = Math.Max(last, frame) + step.Frame });
            }
        }
    }

    /// <summary>현재 화면의 실제 컨트롤 조회기를 연결한다. 메뉴 생성 전 만들어진 실행기에 사용한다.</summary>
    /// <param name="controls">현재 화면의 라벨 조회기.</param>
    public void BindControls(IUiControlLocator controls) => _controls = controls ?? throw new ArgumentNullException(nameof(controls));

    /// <summary>session-dump 단계의 실제 상태 저장 장치를 연결한다. 호스트가 세션 장치를 만든 뒤에 부른다.</summary>
    /// <param name="sessionDump">덤프 경로를 받아 파일을 쓰는 장치.</param>
    public void BindSessionDump(Action<string> sessionDump) => _sessionDump = sessionDump ?? throw new ArgumentNullException(nameof(sessionDump));

    /// <summary>script-command 단계의 실제 원문 명령 예약 장치를 연결한다.</summary>
    /// <param name="scriptCommand">"MissionBegin,finalconfrontation" 같은 원문 명령 문자열을 입력 큐에 예약하는 장치다.</param>
    /// <remarks>2026-12-19 2.284에서 cpppj ui-script의 script-command와 같은 미션 진입 검증을 위해 추가했다.</remarks>
    public void BindScriptCommand(Action<string> scriptCommand) => _scriptCommand = scriptCommand ?? throw new ArgumentNullException(nameof(scriptCommand));

    /// <summary>test-carrier 단계("test-carrier 소유자")의 검사 전용 시험 운반체 준비 장치를 연결한다.</summary>
    /// <param name="testCarrier">소유자 번호 문자열을 받아 서버 세션에 결정 실은 벌프를 만드는 장치다.</param>
    /// <remarks>2026-12-24 DN 2.428에서 DN이 서버인 Drop·Pickup 교차 시험(DN-CP1522-1-03)을 위해 추가했다.</remarks>
    public void BindTestCarrier(Action<string> testCarrier) => _testCarrier = testCarrier ?? throw new ArgumentNullException(nameof(testCarrier));

    /// <summary>test-object 단계의 검사 전용 시험 객체 준비 장치를 연결한다.</summary>
    /// <param name="testObject">"소유자,TYPE이름" 문자열을 받아 서버 세션에 객체를 만드는 장치다.</param>
    /// <remarks>2026-12-24 DN 2.431에서 비 벌룬·아이스 타워의 실제 정기 처리 관찰(R6-02)을 위해 추가했다.</remarks>
    public void BindTestObject(Action<string> testObject) => _testObject = testObject ?? throw new ArgumentNullException(nameof(testObject));

    /// <summary>
    /// 검사 폴링이 쓰는 마우스 상태. pointer·클릭·outside가 바꾸며 입력 큐에는 넣지 않는다.
    /// 호스트의 폴링 구현이 실제 마우스 대신 이 값을 읽는다. 값이 없으면 null이다.
    /// </summary>
    public InputEvent? ScriptPointer { get; private set; }

    /// <summary>건너뛴 관측 단계("프레임:동작" 형식). 호출자가 보고서에 남긴다.</summary>
    public List<string> SkippedObservations { get; } = [];

    /// <summary>모든 단계를 실행했는가.</summary>
    public bool Finished => _next >= _steps.Count;

    /// <summary>
    /// 이번 프레임의 입력 단계를 실제 입력 큐에 넣는다. 현재 위치부터 프레임 번호가 같은 단계만 처리하며, 앞선 프레임에 못 한 단계가 남아 있으면
    /// 뒤 단계도 막힌다(cpppj와 같은 동작이며 마지막에 <see cref="RequireFinished"/>가 알린다). 위치는 <see cref="AfterFrame"/>에서만 전진한다.
    /// </summary>
    /// <param name="frame">현재 클라이언트 프레임 번호.</param>
    public void BeforeInput(ulong frame)
    {
        ReadFollowed(frame);
        // 지난 관측은 Draw를 기다려도 입력 위치는 진행한다. 놓친 입력은 뒤 단계도 막는다.
        while (_nextInput < _steps.Count && _steps[_nextInput].Frame <= frame)
        {
            UiStep step = _steps[_nextInput];
            bool observation = step.Operation is "snapshot" or "report" or "refresh" or "session-dump";
            if (step.Frame < frame && !observation) return;
            if (step.Frame == frame && !observation) Input(step);
            _nextInput++;
        }
    }

    /// <summary>
    /// 그리기를 마친 뒤 같은 프레임의 캡처·관측 단계를 처리하고 위치를 전진한다. snapshot은 저장하고, report·refresh는 건너뛰며 기록한다.
    /// </summary>
    /// <param name="frame">현재 클라이언트 프레임 번호.</param>
    public void AfterFrame(ulong frame)
    {
        // 위치부터 같은 프레임의 단계를 처리한다.
        while (_next < _steps.Count && _steps[_next].Frame == frame)
        {
            UiStep step = _steps[_next++];
            if (step.Operation == "snapshot") _snapshot(step.Argument);
            else if (step.Operation == "session-dump") Dump(step);
            else if (step.Operation is "report" or "refresh") SkippedObservations.Add($"{step.Frame}:{step.Operation}");
        }
    }

    /// <summary>MCP 입력 동작 하나를 이번 프레임에 바로 실행한다. 단계 목록·위치는 바꾸지 않는다.</summary>
    /// <param name="frame">현재 프레임 번호다.</param>
    /// <param name="operation">허용된 입력 동작 이름이다.</param>
    /// <param name="argument">동작 인자다.</param>
    /// <remarks>사용법은 4차 MCP 서버가 BeforeInput에서 돌려준 동작마다 부른다. 실패는 예외로 알려 호출자가 해당 MCP 호출을 오류로 끝낸다. 2026-12-24 DN 2.424에서 추가했다.</remarks>
    public void Execute(ulong frame, string operation, string argument) => Input(new UiStep(frame, operation, argument));

    /// <summary>session-dump 단계를 처리한다. 빈 경로는 거부하고 미연결 장치는 NotSupportedException으로 알린다.</summary>
    /// <param name="step">덤프 경로를 인자로 가진 단계.</param>
    private void Dump(UiStep step)
    {
        if (string.IsNullOrEmpty(step.Argument))
            throw new ArgumentException("UI session-dump 출력 경로가 비어 있습니다");
        (_sessionDump ?? throw new NotSupportedException("UI 동작 미이식: session-dump (해당 계층을 옮긴 뒤 지원한다)"))(step.Argument);
    }

    /// <summary>모든 단계를 실행하지 못했으면 예외를 던진다. 프레임 제한이나 오류로 남은 단계를 조용히 지나치지 않기 위한 마무리 검사다.</summary>
    public void RequireFinished()
    {
        if (!Finished) throw new InvalidOperationException("UI script ended before all steps ran");
    }

    /// <summary>단계 하나의 입력 동작을 실행한다. 지원하지 않는 동작은 <see cref="NotSupportedException"/>이다.</summary>
    private void Input(UiStep step)
    {
        switch (step.Operation)
        {
            case "quit":
                QuitRequested = true;
                return;
            case "esc":
                _input.Push(0x1b, 0, 0);
                return;
            case "text":
                Text(step);
                return;
            case "key":
            case "keyup":
                Key(step);
                return;
            case "pointer":
                ScriptPointer = ParsePointer(step.Argument);
                return;
            case "command":
                Command(step);
                return;
            case "script-command":
                (_scriptCommand ?? throw new NotSupportedException("UI 동작 미이식: script-command (해당 계층을 옮긴 뒤 지원한다)"))(step.Argument);
                return;
            case "test-carrier":
                (_testCarrier ?? throw new NotSupportedException("UI 동작 미연결: test-carrier"))(step.Argument);
                return;
            case "test-object":
                (_testObject ?? throw new NotSupportedException("UI 동작 미연결: test-object"))(step.Argument);
                return;
            case "click" or "click-if" or "down" or "up" or "up-if" or "right" or "outside":
                Pointer(step);
                return;
            default:
                throw new NotSupportedException($"UI 동작 미이식: {step.Operation} (해당 계층을 옮긴 뒤 지원한다)");
        }
    }

    /// <summary>command 단계: 실제 InputQueue에 일반 명령 코드를 넣는다. 인자는 "code" 또는 "code,y"이고 0x 접두는 16진이다.</summary>
    /// <param name="step">명령 코드와 선택 y 인자를 가진 단계다.</param>
    /// <remarks>2026-12-05 1.798에서 상단 메뉴 껍데기가 아직 그려지지 않는 Editor SaveGoMain을
    /// 실제 입력 큐 경로로 검증하려고 추가했다. 상태를 직접 바꾸지 않고 일반 명령만 예약한다.</remarks>
    private void Command(UiStep step)
    {
        string[] parts = step.Argument.Split(',', StringSplitOptions.TrimEntries);
        // 코드와 y는 10진 또는 0x16진 표기를 모두 받는다.
        static uint Number(string text) => text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? Convert.ToUInt32(text[2..], 16) : uint.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        uint code = Number(parts[0]);
        int y = parts.Length > 1 ? unchecked((int)Number(parts[1])) : 0; // 상위 비트를 쓰는 명령(ViewMeta 등)도 그대로 넣는다. 2026-12-25 DN 2.471
        _input.PushCommand(code, 0, y);
    }

    /// <summary>text 단계: IME와 같은 검증·배치 규칙의 확정 본문을 원자적으로 큐에 넣는다. TextEntry 상태를 직접 바꾸지 않는다.</summary>
    /// <param name="step">입력할 본문을 인자로 가진 단계다.</param>
    /// <exception cref="ArgumentException">본문에 제어문자·표현 불가 문자가 있거나 공간이 부족하다.</exception>
    /// <remarks>2026-11-11 0.351에서 cpppj HEAD의 <c>text</c> 연산을 반영했다.</remarks>
    private void Text(UiStep step)
    {
        InputEvent[] events = DisplayTextInput.MakeCommittedTextEvents(step.Argument);
        if (!_input.TryPushBatch(events)) throw new ArgumentException("text 입력은 공간 부족 시 한 번에 최대 39문자");
    }

    /// <summary>key·keyup 단계: 한 글자는 WM_CHAR처럼 아래 코드로, 이름은 실제 가상 키 번호를 위로 밀어 넣는다. shift+·ctrl+ 접두는 각 수정키 비트를 더한다.</summary>
    private void Key(UiStep step)
    {
        uint release = step.Operation == "keyup" ? InputCode.Release : 0;
        if (step.Argument.Length == 1 && step.Argument[0] >= 0x20 && step.Argument[0] < 0x7f)
        {
            _input.Push(step.Argument[0] | release, 0, 0); // 가상 키 번호로 바꾸지 않는다.
            return;
        }
        uint modifiers = 0;
        string name = step.Argument;
        // Enter는 가상 키가 아니라 문자 사건(13)으로 그대로 넣는다. 원문 채팅 입력줄 열기는 문자 Enter만 소비한다.
        // 2026-12-14 R6-G5a2에서 채팅 입력줄 열림 중 UI 전달의 실제 창 확인용으로 추가했다.
        if (name is "enter" or "return") { _input.Push(13u | release, 0, 0); return; }
        // 수정키를 순서와 무관하게 읽되 중복 입력은 거부한다.
        while (name.StartsWith("shift+", StringComparison.Ordinal) || name.StartsWith("ctrl+", StringComparison.Ordinal))
        {
            bool shifted = name.StartsWith("shift+", StringComparison.Ordinal);
            uint modifier = shifted ? InputCode.Shift : InputCode.Control;
            if ((modifiers & modifier) != 0) throw new ArgumentException("중복 UI 수정키: " + step.Argument);
            modifiers |= modifier;
            name = name[(shifted ? 6 : 5)..];
        }
        // 지우기와 수정키가 붙은 글자도 cpppj 대본처럼 WM_CHAR의 아래 코드로 넣는다. 2026-12-25 DN 2.464에서 두 판본이 같은 편집 대본을 쓰도록 추가했다.
        if (name == "backspace") { _input.Push(8u | modifiers | release, 0, 0); return; }
        if (name.Length == 1 && name[0] >= 0x20 && name[0] < 0x7f) { _input.Push(name[0] | modifiers | release, 0, 0); return; }
        if (!VirtualKeys.TryGetValue(name, out uint virtualKey)) throw new ArgumentException("Unknown UI key: " + step.Argument);
        _input.Push((virtualKey << InputCode.VirtualKeyShift) | modifiers | release, 0, 0);
    }

    /// <summary>마우스 단계: 좌표는 "screen:x,y" 또는 컨트롤 라벨이다. 일반 입력 큐에만 보내고 폴링 상태를 같은 위치로 맞춘다.</summary>
    private void Pointer(UiStep step)
    {
        string operation = step.Operation;
        bool optional = operation is "click-if" or "up-if";
        if (operation == "click-if") operation = "click";
        else if (operation == "up-if") operation = "up";
        ScreenPoint point = default;
        if (operation != "outside")
        {
            if (step.Argument.StartsWith("screen:", StringComparison.Ordinal))
            {
                string[] parts = step.Argument[7..].Split(',');
                if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                    || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)
                    || x < 0 || y < 0 || x >= _screen.Width || y >= _screen.Height)
                    throw new ArgumentException("UI 화면 좌표는 현재 화면 안의 screen:x,y 여야 한다");
                point = new ScreenPoint(x, y);
            }
            else
            {
                ScreenPoint? found = _controls?.ControlPoint(step.Argument);
                // 한글·가나 라벨은 화면 컨트롤이 표시 바이트로 보관하므로 같은 변환으로 한 번 더 찾는다(검사 전용, 2026-12-24 DN 2.446 DN-ZIP-01 여섯 언어 점검).
                found ??= _controls?.ControlPoint(Netstorm.Client.Host.HostSaveFortDialog.DisplayLatin1(step.Argument));
                if (found is null && optional) return; // 결과나 게임 상태를 바꾸지 않고 없는 조작만 생략한다.
                if (found is null) throw new InvalidOperationException("UI control not found: " + step.Argument);
                point = found.Value;
            }
        }
        // down 이후 프레임에서도 같은 위치를 폴링해 누름 캡처가 실제 바탕 화면 커서 때문에 취소되지 않게 한다.
        ScriptPointer = new InputEvent(InputCode.LeftButton | (operation is "down" or "outside" ? 0u : InputCode.Release), point.X, point.Y);
        if (operation is "click" or "down" or "outside") _input.Push(InputCode.LeftButton, point.X, point.Y);
        if (operation is "click" or "up") _input.Push(InputCode.LeftButton | InputCode.Release, point.X, point.Y);
        if (operation == "right")
        {
            _input.Push(InputCode.RightButton, point.X, point.Y);
            _input.Push(InputCode.RightButton | InputCode.Release, point.X, point.Y);
        }
    }

    /// <summary>pointer 인자 "code,x,y"를 읽는다. 코드는 C++ 스트림의 setbase(0)처럼 0x 16진수·0 시작 8진수·10진수를 받는다.</summary>
    private static InputEvent ParsePointer(string argument)
    {
        string[] parts = argument.Split(',');
        if (parts.Length != 3 || !TryParseBase0(parts[0].Trim(), out uint code)
            || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
            || !int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int y))
            throw new ArgumentException("UI pointer requires code,x,y");
        return new InputEvent(code, x, y);
    }

    /// <summary>접두에 따라 진법을 고르는 부호 없는 정수 읽기(0x → 16진수, 0 → 8진수, 그 밖 → 10진수).</summary>
    private static bool TryParseBase0(string text, out uint value)
    {
        value = 0;
        if (text.Length == 0) return false;
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) return uint.TryParse(text[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
        if (text.Length > 1 && text[0] == '0')
        {
            try { value = Convert.ToUInt32(text, 8); return true; }
            catch (Exception e) when (e is FormatException or OverflowException or ArgumentException) { return false; }
        }
        return uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
