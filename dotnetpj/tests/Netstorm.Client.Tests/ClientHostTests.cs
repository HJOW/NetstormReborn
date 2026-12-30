using Netstorm.Client.Automation;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientHostTests 형식이 있다.
namespace Netstorm.Tests;

/// <summary>
/// MonoGame 호스트의 순수 부분(인자·변환·입력 대응·정수 맞춤·프레임 골격)을 검사한다. 창·장치는 열지 않는다.
/// 근거: cpppj/src/app/main.cpp 의 --run 진입과 Screen.cpp·InputEvent.cpp 의 호스트 몫. (R1-2a, 2026-10-28)
/// </summary>
public sealed class ClientHostTests
{
    /// <summary>기본 인자는 창 모드 1024×768·원본 논리 75프레임·무제한이다(2026-12-19 2.317에서 40에서 바꿨다).</summary>
    [Fact]
    public void DefaultsAreWindowed1024x768()
    {
        HostOptions options = HostOptions.Parse([]);
        Assert.False(options.Fullscreen);
        Assert.Equal(1024, options.Width);
        Assert.Equal(768, options.Height);
        Assert.Equal(75, options.FramesPerSecond);
        Assert.Equal(0ul, options.Frames);
        Assert.Null(options.UiScriptPath);
        Assert.Null(options.UiReportPath);
        Assert.Empty(options.Settings);
    }

    /// <summary>전체 인자를 해석하고 --set 을 같은 이름에 반영한다.</summary>
    [Fact]
    public void ParsesAllFlagsAndSettings()
    {
        HostOptions options = HostOptions.Parse([
            "--fullscreen", "--width", "800", "--height", "600", "--fps", "30",
            "--frames", "34", "--ui-script", "main-menu.tsv", "--ui-report", "states.tsv",
            "--set", "SCREENW=640;SCREENH=480;maxFPS=20;tellTips=0",
        ]);
        Assert.True(options.Fullscreen);
        // 직접 인자보다 --set 이 뒤에 있으므로 --set 값이 이긴다
        Assert.Equal(640, options.Width);
        Assert.Equal(480, options.Height);
        Assert.Equal(30, options.FramesPerSecond); // --set maxFPS는 값만 검사하고 검사용 --fps가 남는다.
        Assert.Equal(34ul, options.Frames);
        Assert.Equal("main-menu.tsv", options.UiScriptPath);
        Assert.Equal("states.tsv", options.UiReportPath);
        Assert.Equal("0", options.Settings["tellTips"]);
    }

    /// <summary>--set 조각은 뒤에 나온 값이 이기고 빈 조각은 건너뛴다.</summary>
    [Fact]
    public void SettingsLaterValueWins()
    {
        HostOptions options = HostOptions.Parse(["--set", ";SCREENW=800;;SCREENW=640;"]);
        Assert.Equal(640, options.Width);
    }

    /// <summary>모르는 인자·빠진 값·범위 밖 숫자는 거부한다. 미션 이름은 적재 때 검증하므로 파서에서 받지 않는다.</summary>
    [Fact]
    public void RejectsBadArguments()
    {
        Assert.Equal("x", HostOptions.Parse(["--mission", "x"]).Mission);
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--width"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--width", "0"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--fps", "-1"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--set", "SCREENW"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--set", "maxFPS=0"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--fixed-frame-ms"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--fixed-frame-ms", "0"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--fixed-frame-ms", "60001"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--fixed-unix-seconds", "-1"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--fixed-unix-seconds", "5"]));
    }

    /// <summary>고정 시각 인자는 기본 꺼짐이며 --fixed-frame-ms 와 함께 쓸 때만 받는다.</summary>
    [Fact]
    public void ParsesFixedFrameOptions()
    {
        HostOptions defaults = HostOptions.Parse([]);
        Assert.Equal(0u, defaults.FixedFrameMs);
        Assert.Null(defaults.FixedUnixSeconds);
        HostOptions options = HostOptions.Parse(["--fixed-frame-ms", "25", "--fixed-unix-seconds", "946684900"]);
        Assert.Equal(25u, options.FixedFrameMs);
        Assert.Equal(946684900, options.FixedUnixSeconds);
    }

    /// <summary>시험 전용 상대 접속 포트 인자는 1~65535만 받고 기본은 null이다.</summary>
    /// <remarks>2026-12-22 2.384 DN-MP-05-01에서 한 PC 두 참가자 시험용으로 추가했다.</remarks>
    [Fact]
    public void ParsesTestPeerPortWithinRange()
    {
        Assert.Null(HostOptions.Parse([]).TestPeerPort);
        Assert.Equal(1, HostOptions.Parse(["--test-peer-port", "1"]).TestPeerPort);
        Assert.Equal(65535, HostOptions.Parse(["--test-peer-port", "65535"]).TestPeerPort);
        // 범위 밖·숫자가 아닌 값·값 누락은 인자 오류다.
        foreach (string[] bad in new[] { new[] { "--test-peer-port", "0" }, new[] { "--test-peer-port", "65536" }, new[] { "--test-peer-port", "x" }, new[] { "--test-peer-port" } })
            Assert.Throws<ArgumentException>(() => HostOptions.Parse(bad));
    }

    /// <summary>시험 전용 시작 Storm Power 인자는 0~10000000만 받고 기본은 null이다.</summary>
    /// <remarks>2026-12-22 2.365 DN-COST-1에서 생산 비용 경계 시험의 시작 잔액 지정용으로 추가했다.</remarks>
    [Fact]
    public void ParsesTestStartSpWithinRange()
    {
        Assert.Null(HostOptions.Parse([]).TestStartSp);
        Assert.Equal(0, HostOptions.Parse(["--test-start-sp", "0"]).TestStartSp);
        Assert.Equal(199, HostOptions.Parse(["--test-start-sp", "199"]).TestStartSp);
        Assert.Equal(10000000, HostOptions.Parse(["--test-start-sp", "10000000"]).TestStartSp);
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--test-start-sp"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--test-start-sp", "-1"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--test-start-sp", "10000001"]));
        Assert.Throws<ArgumentException>(() => HostOptions.Parse(["--test-start-sp", "abc"]));
    }

    /// <summary>기본 시각 공급원은 OS 시계를 읽고 전진 호출은 아무것도 하지 않는다.</summary>
    [Fact]
    public void TimeSourceDefaultsToOperatingSystemClock()
    {
        var clock = new HostTimeSource();
        Assert.False(clock.FixedEnabled);
        long before = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        clock.Advance();
        int seconds = clock.UnixSeconds;
        long after = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        Assert.InRange(seconds, before, after);
    }

    /// <summary>고정 모드는 원점에서 시작해 프레임마다 같은 밀리초씩 전진하고 유닉스 초는 경과 초 내림을 따른다.</summary>
    [Fact]
    public void FixedTimeSourceAdvancesOnlyPerFrame()
    {
        var clock = new HostTimeSource();
        clock.EnableFixed(new HostFixedTime(25, 4294967000u, 946684800));
        Assert.True(clock.FixedEnabled);
        Assert.Equal(4294967000u, clock.Milliseconds);
        Assert.Equal(4294967000u, clock.Milliseconds);
        Assert.Equal(946684800, clock.UnixSeconds);
        // 40프레임(1000ms) 전진 뒤 값과 unsigned 32비트 감김을 확인한다
        for (int frame = 0; frame < 40; frame++) clock.Advance();
        Assert.Equal(unchecked((uint)(4294967000ul + 1000ul)), clock.Milliseconds);
        Assert.Equal(946684801, clock.UnixSeconds);
        Assert.Throws<InvalidOperationException>(() => clock.EnableFixed(new HostFixedTime(25)));
        var fresh = new HostTimeSource();
        Assert.Throws<ArgumentException>(() => fresh.EnableFixed(new HostFixedTime(0)));
        Assert.Throws<ArgumentException>(() => fresh.EnableFixed(new HostFixedTime(60001)));
        Assert.Throws<ArgumentException>(() => fresh.EnableFixed(new HostFixedTime(25, 0, -1)));
        Assert.False(fresh.FixedEnabled);
    }

    /// <summary>프레임 골격은 연결된 시각 공급원을 프레임마다 한 번씩 전진시킨다.</summary>
    [Fact]
    public void FrameDriverAdvancesFixedClock()
    {
        var screen = new Screen(64, 48); var input = new InputQueue();
        var clock = new HostTimeSource();
        clock.EnableFixed(new HostFixedTime(25));
        var driver = new HostFrameDriver(screen, input, null, clock);
        driver.BeginFrame(); driver.BeginFrame();
        Assert.Equal(HostTimeSource.DefaultOriginMilliseconds + 50u, clock.Milliseconds);
        Assert.Equal(1000.05, clock.NowSeconds, 9);
        driver.Finish();
    }

    /// <summary>인덱스 사각형을 현재 팔레트의 RGBA로 푼다. 행 간격을 넘어 읽지 않는다.</summary>
    [Fact]
    public void ConvertsIndexRectToRgba()
    {
        var screen = new Screen(4, 2);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        // 행 간격 4: 두 번째 행 첫 칸만 5번 색으로 둔다
        byte[] pixels = screen.Lock();
        pixels[4] = 5;
        screen.Unlock();
        var colors = new ScreenColor[256];
        colors[5] = new ScreenColor(Blue: 11, Green: 22, Red: 33, Reserved: 0);
        screen.SetPalette(0, 256, colors, apply: true);
        byte[] rgba = ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(0, 0, 4, 2));
        // 0번은 검정·불투명, 5번 자리는 팔레트 색이다
        Assert.Equal(new byte[] { 0, 0, 0, 255 }, rgba[0..4]);
        Assert.Equal(new byte[] { 33, 22, 11, 255 }, rgba[16..20]);
        // 화면 밖·빈 사각형은 거부한다
        Assert.Throws<ArgumentOutOfRangeException>(() => ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(0, 0, 5, 2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(1, 1, 1, 1)));
        // 재사용 버퍼 경로도 같은 결과를 채우고 길이가 다르면 거부한다. 2026-12-22 DN-GFX-2
        byte[] reused = new byte[rgba.Length];
        ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(0, 0, 4, 2), reused);
        Assert.Equal(rgba, reused);
        Assert.Throws<ArgumentException>(() => ScreenTextureConverter.ConvertToRgba(screen, new ScreenRect(0, 0, 4, 2), new byte[3]));
    }

    /// <summary>키·글자·버튼 코드를 UiScript key 단계와 같은 규칙으로 만든다.</summary>
    [Fact]
    public void MapsKeysAndButtons()
    {
        // A(0x41) 누름은 가상 키를 위로 민 값이다
        Assert.Equal(0x41u << 16, HostInputMapper.KeyCode(0x41, released: false, shift: false, control: false, alt: false));
        // 뗌·수식키는 비트를 더한다
        Assert.Equal((0x1Bu << 16) | InputCode.Release | InputCode.Control, HostInputMapper.KeyCode(0x1B, released: true, shift: false, control: true, alt: false));
        // 글자는 아래 코드에 그대로 둔다
        Assert.Equal((uint)'a', HostInputMapper.CharCode('a'));
        // Shift+1 화면 저장·Shift+N 선택 추가처럼 글자에도 눌린 수정키를 싣는다(cpppj WM_CHAR 경로, 2.389)
        Assert.Equal('!' | InputCode.Shift, HostInputMapper.CharCode('!', shift: true, control: false, alt: false));
        Assert.Equal('a' | InputCode.Alt, HostInputMapper.CharCode('a', shift: false, control: false, alt: true));
        // 버튼 세 종류와 뗌 비트다
        Assert.Equal(InputCode.LeftButton, HostInputMapper.ButtonCode(HostMouseButton.Left, released: false));
        Assert.Equal(InputCode.RightButton | InputCode.Release, HostInputMapper.ButtonCode(HostMouseButton.Right, released: true));
        Assert.Equal(InputCode.MiddleButton, HostInputMapper.ButtonCode(HostMouseButton.Middle, released: false));
        // 전환 키와 범위 밖 번호는 거부한다
        Assert.Throws<ArgumentException>(() => HostInputMapper.KeyCode(0x7A, released: false, shift: false, control: false, alt: false));
        Assert.Throws<ArgumentOutOfRangeException>(() => HostInputMapper.KeyCode(256, released: false, shift: false, control: false, alt: false));
    }

    /// <summary>스크립트 포인터는 지원한 조회만 덮고, 다른 버튼과 수정 키는 뗌 상태로 보고한다.</summary>
    [Fact]
    public void ScriptPointerOverridesOnlyCppPollCodes()
    {
        var pointer = new InputEvent(InputCode.LeftButton | InputCode.Outside, 12, 34);
        Assert.Equal(pointer, HostInputMapper.ScriptPoll(InputCode.LeftButton, pointer));
        Assert.Equal(new InputEvent(InputCode.RightButton | InputCode.Release | InputCode.Outside, 12, 34),
            HostInputMapper.ScriptPoll(InputCode.RightButton, pointer));
        Assert.Equal(new InputEvent(0xffff | InputCode.Release | InputCode.Outside, 12, 34),
            HostInputMapper.ScriptPoll(0xffff, pointer));
        Assert.Null(HostInputMapper.ScriptPoll(0x41u << 16, pointer));
        Assert.Null(HostInputMapper.ScriptPoll(InputCode.LeftButton, null));
    }

    /// <summary>물리 폴링의 눌림 이력·비활성·출력 경계와 논리 좌표를 확인한다.</summary>
    [Fact]
    public void PhysicalPollMapsStateAndClampsCoordinates()
    {
        var rect = new ScreenRect(100, 50, 1380, 1010);
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.PressedSince, 320, 240),
            HostInputMapper.PhysicalPoll(InputCode.LeftButton, true, true, true, new ScreenPoint(740, 530), rect, 640, 480));
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Release | InputCode.Outside, 0, 480),
            HostInputMapper.PhysicalPoll(InputCode.LeftButton, false, false, true, new ScreenPoint(0, 1200), rect, 640, 480));
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Outside, 640, 480),
            HostInputMapper.PhysicalPoll(InputCode.LeftButton, true, false, false, new ScreenPoint(1380, 1010), rect, 640, 480));
        Assert.Equal(new InputEvent(InputCode.LeftButton, 640, 480),
            HostInputMapper.PhysicalPoll(InputCode.LeftButton, true, false, true, new ScreenPoint(1380, 1010), rect, 640, 480));
    }

    /// <summary>전체화면 커서 제한은 창 안에 있으면 두지 않고 밖이면 가장자리로 모은다.</summary>
    [Fact]
    public void ConfinesCursorOnlyOutside()
    {
        Assert.Null(HostInputMapper.ConfinePoint(10, 20, 100, 100));
        Assert.Equal(new ScreenPoint(99, 50), HostInputMapper.ConfinePoint(150, 50, 100, 100));
        Assert.Equal(new ScreenPoint(0, 0), HostInputMapper.ConfinePoint(-5, -5, 100, 100));
    }

    /// <summary>정수 맞춤은 비율을 지키는 가장 큰 정수 배율로 가운데 둔다.</summary>
    [Fact]
    public void IntegerFitKeepsAspect()
    {
        // 1024×768 을 1920×1080 에 올리면 배율 1(1080/768=1.4→1)로 가운데 둔다
        Assert.Equal(new ScreenRect(448, 156, 1472, 924), HostPresentation.IntegerFitRect(1024, 768, 1920, 1080));
        // 640×480 을 1920×1080 에 올리면 배율 2다
        Assert.Equal(new ScreenRect(320, 60, 1600, 1020), HostPresentation.IntegerFitRect(640, 480, 1920, 1080));
        // 1:1 이면 그대로다
        Assert.Equal(new ScreenRect(0, 0, 1024, 768), HostPresentation.IntegerFitRect(1024, 768, 1024, 768));
        Assert.Throws<ArgumentException>(() => HostPresentation.IntegerFitRect(0, 768, 1920, 1080));
    }

    /// <summary>프레임 골격은 번호를 올리고 스크립트 입력·관측을 같은 번호에 맞춘다.</summary>
    [Fact]
    public void FrameDriverStepsScriptInOrder()
    {
        var screen = new Screen(64, 48);
        var input = new InputQueue();
        var saved = new List<string>();
        var runner = new UiScriptRunner(
            UiScript.Parse(["1\tesc", "2\tsnapshot\tframe2.bmp"]), input, screen, null, saved.Add);
        var driver = new HostFrameDriver(screen, input, runner);
        Assert.False(driver.ShouldExit(2));
        driver.BeginFrame();
        Assert.Equal(1ul, driver.Frame);
        // esc 단계가 큐에 들어갔다
        Assert.False(input.Empty);
        driver.EndFrame();
        driver.BeginFrame();
        Assert.Equal(2ul, driver.Frame);
        driver.EndFrame();
        // snapshot 단계가 저장됐다
        Assert.Equal(["frame2.bmp"], saved);
        Assert.True(driver.ShouldExit(2));
        driver.Finish();
    }

    /// <summary>프레임 입력으로 지정된 포인터를 폴링이 같은 값으로 읽는다.</summary>
    [Fact]
    public void FrameDriverExposesCurrentScriptPointer()
    {
        var screen = new Screen(64, 48); var input = new InputQueue();
        var runner = new UiScriptRunner(UiScript.Parse(["1\tpointer\t0x10000,12,34"]), input, screen);
        var driver = new HostFrameDriver(screen, input, runner);
        Assert.Null(driver.ScriptPointer);
        driver.BeginFrame();
        Assert.Equal(new InputEvent(InputCode.LeftButton, 12, 34), HostInputMapper.ScriptPoll(InputCode.LeftButton, driver.ScriptPointer));
        driver.EndFrame(); driver.Finish();
    }

    /// <summary>스크립트가 없으면 제한 없이 돌고 마무리는 비어 있다.</summary>
    [Fact]
    public void FrameDriverRunsWithoutScript()
    {
        var driver = new HostFrameDriver(new Screen(64, 48), new InputQueue());
        driver.BeginFrame();
        driver.EndFrame();
        Assert.False(driver.ShouldExit(0));
        driver.Finish();
        Assert.Empty(driver.SkippedObservations);
    }

    /// <summary>따라잡기 Update 뒤 Draw가 한 번만 돌아도 중간 프레임 관측을 건너뛰지 않는다.</summary>
    [Fact]
    public void FrameDriverDrainsSkippedFrames()
    {
        var screen = new Screen(64, 48);
        var input = new InputQueue();
        var saved = new List<string>();
        var runner = new UiScriptRunner(
            UiScript.Parse(["1\tsnapshot\tframe1.bmp", "3\tsnapshot\tframe3.bmp"]), input, screen, null, saved.Add);
        var driver = new HostFrameDriver(screen, input, runner);
        // Update 3번·Draw 1번을 흉내낸다
        driver.BeginFrame();
        driver.BeginFrame();
        driver.BeginFrame();
        Assert.Equal(3ul, driver.Frame);
        driver.EndFrame();
        Assert.Equal(["frame1.bmp", "frame3.bmp"], saved);
        Assert.True(runner.Finished);
        driver.Finish();
    }

    /// <summary>Draw가 밀려 이전 캡처가 대기해도 다음 Update의 실제 입력을 놓치지 않는다.</summary>
    [Fact]
    public void FrameDriverProcessesInputWhilePriorSnapshotAwaitsDraw()
    {
        var screen = new Screen(64, 48); var input = new InputQueue(); var saved = new List<string>();
        var runner = new UiScriptRunner(UiScript.Parse(["1\tsnapshot\tfirst.bmp", "2\tclick\tscreen:7,9"]), input, screen, null, saved.Add);
        var driver = new HostFrameDriver(screen, input, runner);
        driver.BeginFrame(); driver.BeginFrame();
        Assert.Equal(new InputEvent(InputCode.LeftButton, 7, 9), input.Pop(false));
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Release, 7, 9), input.Pop(false));
        driver.EndFrame(); Assert.Equal(["first.bmp"], saved); driver.Finish();
    }

    /// <summary>창 밖이나 비활성 상태에서 시작한 누름은 누르고 있는 동안 창 안으로 들어와도 받지 않고, 받은 누름은 밖으로 끌어도 유지한다.
    /// 다른 프로그램을 누른 것이 채팅 구분선을 끌어내던 결함을 고치며 2026-12-20 2.331에 추가했다.</summary>
    [Fact]
    public void ButtonPressStartsOnlyInsideActiveWindow()
    {
        // 창 밖에서 시작한 누름은 계속 눌러도 거절한다.
        Assert.False(HostInputMapper.AcceptButton(down: true, wasDown: false, wasAccepted: false, canStart: false));
        Assert.False(HostInputMapper.AcceptButton(down: true, wasDown: true, wasAccepted: false, canStart: true));
        // 창 안에서 시작한 누름은 밖으로 나가도 뗄 때까지 유지한다.
        Assert.True(HostInputMapper.AcceptButton(down: true, wasDown: false, wasAccepted: false, canStart: true));
        Assert.True(HostInputMapper.AcceptButton(down: true, wasDown: true, wasAccepted: true, canStart: false));
        Assert.False(HostInputMapper.AcceptButton(down: false, wasDown: true, wasAccepted: true, canStart: true));
    }
}
