using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text.Json;
using Netstorm.Assets;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 SessionStoreTests 형식이 있다.
namespace Netstorm.AnalyzeManager.Tests;

/// <summary>추적 중인 원본의 보존과 AI 입력/증거의 경계 조건을 검사한다.</summary>
public sealed class SessionStoreTests : IDisposable
{
    /// <summary>세션 저장소 시험이 파일을 만드는 고유한 임시 폴더 경로이다.</summary>
    private readonly string _root = Path.Combine(Path.GetTempPath(), "NetstormAnalyzeTests", Guid.NewGuid().ToString("N"));

    /// <summary>실행하지 않을 작은 가짜 원본과 실제 포맷의 설정 파일을 만든다.</summary>
    public SessionStoreTests()
    {
        string data = Path.Combine(_root, "originals", "d");
        Directory.CreateDirectory(data);
        File.WriteAllBytes(Path.Combine(_root, "originals", "Netstorm.exe"), [0x4d, 0x5a, 1]);
        var config = new ConfigFile("InstallDir = \"C:\\old-game\"\nInstallDir = \"C:\\duplicate\"\nstartInFullScreen = 1\nSCREENW=800\nSCREENH=600\n");
        File.WriteAllBytes(Path.Combine(data, "options.cfg"), config.Encode());
        File.WriteAllBytes(Path.Combine(data, "setup.cfg"), config.Encode());
    }

    /// <summary>복사 전 원본 설정을 보존하고 복사본만 창 모드로 바꾼다.</summary>
    [Fact]
    public async Task CopyPreservesOriginalAndRedirectsWrites()
    {
        var store = new SessionStore(_root);
        string original = Path.Combine(_root, "originals", "d", "options.cfg");
        byte[] initial = File.ReadAllBytes(original);
        AnalysisSession session = await store.CreateAsync("설정 격리", CancellationToken.None);
        ConfigFile copied = ConfigFile.Load(Path.Combine(store.SessionDirectory(session.Id), "game", "d", "options.cfg"));
        Assert.Equal(initial, File.ReadAllBytes(original));
        Assert.Equal("0", copied.Get("startInFullScreen"));
        Assert.Equal("1024", copied.Get("SCREENW"));
        Assert.Equal(Path.GetDirectoryName(store.GamePath(session)), copied.Get("InstallDir"));
        Assert.NotEmpty(session.ExeSha256);
        Assert.Equal(session.Id, store.Load(session.Id).Id);
    }

    /// <summary>최초 설치의 옵션 부재를 허용하고 원본 기본값·환영·진행 상태를 관찰용 키와 분리한다.</summary>
    [Fact]
    public async Task MissingOptionsCreatesOnlyObservationOverridesAndPreservesSource()
    {
        var store = new SessionStore(_root);
        string sourceOptions = Path.Combine(_root, "originals", "d", "options.cfg");
        string sourceSetup = Path.Combine(_root, "originals", "d", "setup.cfg");
        File.Delete(sourceOptions);
        var setup = ConfigFile.Load(sourceSetup);
        setup.Set("sound", "1");
        setup.Set("music", "1");
        setup.Set("tellTips", "1");
        File.WriteAllBytes(sourceSetup, setup.Encode());
        byte[] originalSetup = File.ReadAllBytes(sourceSetup);
        AnalysisSession session = await store.CreateAsync("최초 설치 옵션 부재", CancellationToken.None);
        string destination = Path.GetDirectoryName(store.GamePath(session))!;
        ConfigFile options = ConfigFile.Load(Path.Combine(destination, "d", "options.cfg"));
        Assert.Equal("prepared", session.Phase);
        Assert.False(File.Exists(sourceOptions));
        Assert.Equal(originalSetup, File.ReadAllBytes(sourceSetup));
        Assert.Equal(destination, options.Get("InstallDir"));
        Assert.Equal("0", options.Get("startInFullScreen"));
        Assert.Equal("1024", options.Get("SCREENW"));
        Assert.Equal("768", options.Get("SCREENH"));
        // 생성 옵션에는 화면/경로 네 키만 있어야 하며 게임 기본값과 사용자 진행 키를 강제하지 않는다.
        Assert.Equal(4, options.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Count(line => !string.IsNullOrWhiteSpace(line)));
        // 게임 기본값과 진행 관련 키가 생성 옵션에 들어가지 않았는지 키마다 확인한다.
        foreach (string key in new[] { "welcomeGiven", "DoneTheWarBegins", "soundVolume", "musicVolume", "sound", "music", "tellTips" })
            Assert.Null(options.Get(key)); // 부재 값은 원본 실행 파일과 setup에서 해석한다.
        ConfigFile copiedSetup = ConfigFile.Load(Path.Combine(destination, "d", "setup.cfg"));
        Assert.Equal("1", copiedSetup.Get("sound"));
        Assert.Equal("1", copiedSetup.Get("music"));
        Assert.Equal("1", copiedSetup.Get("tellTips"));
    }

    /// <summary>필수 setup 파일의 누락까지 빈 옵션으로 숨기지 않고 준비 실패를 기록한다.</summary>
    [Fact]
    public async Task MissingSetupStillFailsPreparation()
    {
        var store = new SessionStore(_root);
        File.Delete(Path.Combine(_root, "originals", "d", "setup.cfg"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.CreateAsync("필수 설정 누락", CancellationToken.None));
        Assert.Equal("prepare_failed", Assert.Single(store.Sessions()).Phase);
    }

    /// <summary>실제 게임 없이 종료한 복사본의 검증이 작업 맵과 설정을 보존하는지 확인한다.</summary>
    [Fact]
    public async Task PreparedRestartPreservesSavedMapAndOptions()
    {
        var store = new SessionStore(_root);
        AnalysisSession session = await store.CreateAsync("재실행 검증", CancellationToken.None);
        session.Phase = "ended";
        string game = Path.GetDirectoryName(store.GamePath(session))!;
        string map = Path.Combine(game, "d", "native-map.fort");
        File.WriteAllBytes(map, [0x46, 0x02, 3, 4]);
        byte[] options = File.ReadAllBytes(Path.Combine(game, "d", "options.cfg"));
        store.ValidateRestartCopy(session);
        Assert.Equal(new byte[] { 0x46, 0x02, 3, 4 }, File.ReadAllBytes(map));
        Assert.Equal(options, File.ReadAllBytes(Path.Combine(game, "d", "options.cfg")));
        Assert.Equal("ended", session.Phase);
    }

    /// <summary>종료 전 상태와 바뀐 코드 바이트를 각각 새 실제 실행 전에 거부한다.</summary>
    [Fact]
    public async Task PreparedRestartRejectsStateAndChangedCode()
    {
        var store = new SessionStore(_root);
        AnalysisSession session = await store.CreateAsync("재실행 거부", CancellationToken.None);
        Assert.Throws<InvalidOperationException>(() => store.ValidateRestartCopy(session));
        session.Phase = "ended";
        File.WriteAllBytes(store.GamePath(session), [0x4d, 0x5a, 2]);
        Assert.Throws<InvalidDataException>(() => store.ValidateRestartCopy(session));
    }

    /// <summary>기존 요청의 녹화 기본값과 명시 생략을 같은 CLI JSON 형식으로 읽는다.</summary>
    [Fact]
    public void AutomaticRecordingRequestKeepsDefaultAndExplicitFalse()
    {
        Assert.True(JsonSerializer.Deserialize<AnalysisRequest>("{}", SessionStore.Json)!.AutomaticRecording);
        Assert.False(JsonSerializer.Deserialize<AnalysisRequest>("{\"automaticRecording\":false}", SessionStore.Json)!.AutomaticRecording);
    }

    /// <summary>새 실행의 명시 녹화 생략을 종료 응답에서도 과거 실패와 구분하며 원시 실패 기록은 보존한다.</summary>
    [Fact]
    public async Task AutomaticRecordingSkippedEndKeepsPreviousFailureAsHistory()
    {
        var engine = new AnalysisEngine(_root);
        AnalysisSession session = await engine.Store.CreateAsync("녹화 생략 종료", CancellationToken.None);
        session.AutomaticRecordingRequested = false;
        engine.Store.Save(session);
        AutomaticRecording.SaveState(engine.Store, new AutomaticRecordingState { SessionId = session.Id,
            RunId = Guid.NewGuid().ToString("N"), Fps = 30, State = "failed", Error = "이전 실행의 장치 실패" });
        AnalysisResult result = await engine.ExecuteAsync("end_session", new() { SessionId = session.Id }, TestContext.Current.CancellationToken);
        Assert.False(result.IsError);
        JsonElement data = JsonSerializer.SerializeToElement(result.Data, SessionStore.Json);
        Assert.False(data.GetProperty("automaticRecordingRequested").GetBoolean());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("automaticRecording").ValueKind);
        Assert.Equal("이전 실행의 장치 실패", AutomaticRecording.ReadState(engine.Store, session.Id)!.Error);
    }

    /// <summary>세션 ID로 임의 경로에 접근하는 요청을 거부한다.</summary>
    [Theory]
    [InlineData("../originals")]
    [InlineData("C:\\Windows")]
    [InlineData("20260929T120000000Z-123456789abc/../..")]
    public void RejectsSessionTraversal(string id) => Assert.Throws<ArgumentException>(() => new SessionStore(_root).SessionDirectory(id));

    /// <summary>한 세션의 잠금이 다른 CLI/MCP 인스턴스에도 적용되는지 확인한다.</summary>
    [Fact]
    public void RejectsConcurrentDesktopOwners()
    {
        var first = new SessionStore(_root);
        var second = new SessionStore(_root);
        using FileStream locked = first.LockDesktop();
        Assert.Throws<IOException>(() => second.LockDesktop());
    }

    /// <summary>UTF-8 크기에 따라 파일을 나누어도 모든 이벤트와 순서가 남는다.</summary>
    [Fact]
    public async Task JournalRotatesAndContinuesAfterReload()
    {
        var store = new SessionStore(_root, 1600);
        AnalysisSession session = await store.CreateAsync("기록 분할", CancellationToken.None);
        // 실제 한글 메모를 사용해 문자 개수가 아니라 바이트 한도로 분할되는지 확인한다.
        for (int i = 0; i < 8; i++) store.Append(session, "observation", new { note = new string('한', 120), step = i });
        session = store.Load(session.Id);
        store.Append(session, "continued", new { step = 8 });
        string directory = store.SessionDirectory(session.Id);
        string[] files = Directory.GetFiles(directory, "events-*.jsonl").Order().ToArray();
        Assert.True(files.Length > 1);
        Assert.All(files, file => Assert.InRange(new FileInfo(file).Length, 1, 1600));
        int[] numbers = files.SelectMany(File.ReadAllLines).Select(line => JsonDocument.Parse(line).RootElement.GetProperty("number").GetInt32()).ToArray();
        Assert.Equal(Enumerable.Range(1, 9), numbers);
        Assert.True(File.Exists(Path.Combine(directory, "report.md")));
    }

    /// <summary>이미지 중복 제거가 관찰 시각이나 이벤트 자체를 없애지 않는지 검사한다.</summary>
    [Fact]
    public async Task DeduplicatesImagesButKeepsBothObservations()
    {
        var store = new SessionStore(_root);
        AnalysisSession session = await store.CreateAsync("중복", CancellationToken.None);
        var window = new GameWindow(1, "fixture", 0, 0, 1, 1, true);
        var frame = new CapturedFrame([1, 2, 3], [10, 20, 30], new(0, 0, 1, 1), window);
        ScreenshotEvidence first = store.StoreFrame(session, frame);
        ScreenshotEvidence second = store.StoreFrame(session, frame);
        store.Append(session, "first", new { }, first);
        store.Append(session, "second", new { }, second);
        Assert.False(first.Reused);
        Assert.True(second.Reused);
        Assert.Equal(first.Path, second.Path);
        Assert.Equal("screen", first.Method);
        // Wine 캡처 방식이 증거 기록까지 그대로 전달되는지 확인한다.
        Assert.Equal("wine-window-dc", store.StoreFrame(session, frame with { Method = "wine-window-dc" }).Method);
        Assert.Single(Directory.GetFiles(Path.Combine(store.SessionDirectory(session.Id), "screens")));
        Assert.Equal(2, store.Load(session.Id).EventCount);
    }

    /// <summary>기존 500장 경계 이후에도 같은 세션에 개별 PNG 증거를 저장한다.</summary>
    [Fact]
    public async Task KeepsMoreThanFiveHundredDistinctScreenshots()
    {
        var store = new SessionStore(_root);
        AnalysisSession session = await store.CreateAsync("연속 캡처", CancellationToken.None);
        var window = new GameWindow(1, "fixture", 0, 0, 1, 1, true);
        // 각 PNG 바이트를 다르게 해 중복 제거에 가려진 개수 제한을 확인한다.
        for (int i = 0; i < 501; i++)
        {
            var frame = new CapturedFrame(BitConverter.GetBytes(i), [0, 0, 0], new(0, 0, 1, 1), window);
            store.StoreFrame(session, frame);
        }
        Assert.Equal(501, Directory.GetFiles(Path.Combine(store.SessionDirectory(session.Id), "screens"), "*.png").Length);
    }

    /// <summary>AI가 보낸 한글 안내가 세션 파일에 남아 GUI 재실행 때 다시 읽히는지 검사한다.</summary>
    [Fact]
    public async Task GuideStepsPersistWithoutStartingGame()
    {
        var engine = new AnalysisEngine(_root);
        AnalysisSession session = await engine.Store.CreateAsync("안내", CancellationToken.None);
        AnalysisResult result = await engine.ExecuteAsync("set_guide_steps", new AnalysisRequest
        {
            SessionId = session.Id,
            Steps = "메뉴를 여세요.\n다리를 놓으세요.\n",
        }, TestContext.Current.CancellationToken);
        Assert.False(result.IsError);
        Assert.Equal("메뉴를 여세요.\n다리를 놓으세요.\n",
            File.ReadAllText(Path.Combine(engine.Store.SessionDirectory(session.Id), "guide-steps.txt")));
        Assert.Equal(1, engine.Store.Load(session.Id).EventCount);
    }

    /// <summary>영상 조각이 크기를 넘기기 전에 분리되고 재개 시 이전 AVI를 덮지 않는지 검사한다.</summary>
    [Fact]
    public void VideoSegmentsRemainPlayableAfterResume()
    {
        string directory = Path.Combine(_root, "recording-test");
        using var bitmap = new Bitmap(10, 10);
        using var jpegStream = new MemoryStream();
        bitmap.Save(jpegStream, ImageFormat.Jpeg);
        byte[] jpeg = jpegStream.ToArray();
        // 실제 녹화와 같은 RIFF 헤더·분할 경로를 작은 한도로 강제한다.
        using (var video = new GuidedVideo(directory, 10, 10, 10, 1500))
        {
            // 분할 상한을 넘기도록 같은 프레임을 네 번 써서 영상 조각이 나뉘게 한다.
            for (int i = 0; i < 4; i++) video.WriteFrame(jpeg, DateTimeOffset.UtcNow, i * 100);
        }
        string[] initial = Directory.GetFiles(directory, "video-*.avi").Order().ToArray();
        Assert.True(initial.Length > 1);
        using (var resumed = new GuidedVideo(directory, 10, 10, 10, 1500))
            resumed.WriteFrame(jpeg, DateTimeOffset.UtcNow, 500);
        string[] files = Directory.GetFiles(directory, "video-*.avi").Order().ToArray();
        Assert.Equal(initial.Length + 1, files.Length);
        // 모든 AVI가 해당 파일의 실제 길이를 헤더에 갖고 1500바이트보다 작아야 한다.
        foreach (string file in files)
        {
            byte[] bytes = File.ReadAllBytes(file);
            Assert.True(bytes.Length < 1500);
            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.Equal(bytes.Length - 8, BitConverter.ToInt32(bytes, 4));
            Assert.Contains("movi", System.Text.Encoding.ASCII.GetString(bytes));
            Assert.True(bytes.AsSpan().IndexOf(jpeg) >= 0);
            Assert.True(File.Exists(Path.ChangeExtension(file, ".frames.csv")));
        }
    }

    /// <summary>손상된 해시 이름의 PNG를 정상 증거로 재사용하지 않는지 확인한다.</summary>
    [Fact]
    public async Task RejectsCorruptedStoredImage()
    {
        var store = new SessionStore(_root);
        AnalysisSession session = await store.CreateAsync("손상 검출", CancellationToken.None);
        var window = new GameWindow(1, "fixture", 0, 0, 1, 1, true);
        var frame = new CapturedFrame([1, 2, 3], [10, 20, 30], new(0, 0, 1, 1), window);
        ScreenshotEvidence evidence = store.StoreFrame(session, frame);
        string path = Path.Combine(store.SessionDirectory(session.Id), evidence.Path);
        File.WriteAllBytes(path, [1, 2, 4]);
        Assert.Throws<InvalidDataException>(() => store.StoreFrame(session, frame));
        File.WriteAllBytes(path, [1, 2]);
        Assert.Throws<InvalidDataException>(() => store.StoreFrame(session, frame));
        Assert.Equal(new byte[] { 1, 2 }, File.ReadAllBytes(path));
    }

    /// <summary>OS가 재사용한 PID나 다른 프로그램을 게임으로 취급하지 않는다.</summary>
    [Fact]
    public async Task RejectsUnownedProcessEvenWithMatchingPidAndStartTime()
    {
        var store = new SessionStore(_root);
        AnalysisSession session = await store.CreateAsync("PID 경계", CancellationToken.None);
        using Process process = Process.GetCurrentProcess();
        session.ProcessId = process.Id;
        session.ProcessStartedUtcTicks = process.StartTime.ToUniversalTime().Ticks;
        Assert.Null(store.OwnedProcess(session));
    }

    /// <summary>영역 밖과 정수 덧셈 범위를 넘는 ROI를 캡처 전에 거부한다.</summary>
    [Theory]
    [InlineData("-1,0,10,10")]
    [InlineData("0,0,0,10")]
    [InlineData("1000,0,50,10")]
    [InlineData("2147483647,0,2147483647,10")]
    public void RejectsInvalidRegions(string region) => Assert.Throws<ArgumentException>(() =>
        CaptureRegion.Parse(region, new GameWindow(1, "fixture", 0, 0, 1024, 768, true)));

    /// <summary>색상 잡음과 실제 변화 픽셀을 구분해 ROI 조건을 판정한다.</summary>
    [Fact]
    public void ComputesChangedPixelFraction()
    {
        var window = new GameWindow(1, "fixture", 0, 0, 2, 1, true);
        var first = new CapturedFrame([], [0, 0, 0, 0, 0, 0], new(0, 0, 2, 1), window);
        var second = first with { Pixels = [23, 0, 0, 24, 0, 0] };
        Assert.Equal(0.5, first.Difference(second));
        Assert.Equal(1, first.Difference(second with { Region = new(0, 1, 2, 1) }));
    }

    /// <summary>지침에서 금지한 전체화면 전환과 지원하지 않는 키 입력을 검사한다.</summary>
    [Theory]
    [InlineData("ALT+ENTER")]
    [InlineData("F11")]
    [InlineData("WIN")]
    [InlineData("")]
    public void RejectsUnsupportedKeys(string keys) => Assert.Throws<ArgumentException>(() => WindowsGame.ParseKeys(keys));

    /// <summary>
    /// 드라이브 루트는 링크 검사에서 제외한다. Wine의 <c>Z:\</c>처럼 루트가 링크로 보고되는 환경에서도
    /// 저장소 경로를 쓸 수 있어야 하며, 일반 경로의 검사 결과는 바뀌지 않아야 한다.
    /// </summary>
    [Fact]
    public void AcceptsDriveRootAndOrdinaryPaths()
    {
        SessionStore.RejectReparse(Path.GetPathRoot(Path.GetFullPath(_root))!);
        SessionStore.RejectReparse(Path.Combine(_root, "originals", "Netstorm.exe"));
        // Wine 환경이면 리눅스 루트에 연결되어 링크로 보고되는 Z:\ 루트도 허용되는지 확인한다.
        if (Directory.Exists("Z:\\")) SessionStore.RejectReparse("Z:\\");
    }

    /// <summary>루트 예외가 있어도 중간 경로의 심볼릭 링크는 계속 거부한다.</summary>
    [Fact]
    public void RejectsLinkedParentDirectory()
    {
        string target = Path.Combine(_root, "target");
        string link = Path.Combine(_root, "link");
        Directory.CreateDirectory(target);
        try { Directory.CreateSymbolicLink(link, target); }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            // 개발자 모드가 꺼진 Windows 등 링크를 만들 수 없는 환경에서는 검사할 수 없다.
            Assert.Skip($"심볼릭 링크를 만들 수 없는 환경: {error.Message}");
        }
        // Wine처럼 오류 없이 링크 생성을 건너뛰는 환경도 검사할 수 없다.
        if (!Path.Exists(link)) Assert.Skip("심볼릭 링크 생성이 오류 없이 무시되었습니다.");
        if ((File.GetAttributes(link) & FileAttributes.ReparsePoint) == 0)
            Assert.Skip("이 환경은 심볼릭 링크를 링크 속성으로 보고하지 않습니다.");
        Assert.Throws<InvalidOperationException>(() => SessionStore.RejectReparse(Path.Combine(link, "file.bin")));
    }

    /// <summary>오류가 발생해도 자신이 만든 임시 테스트 디렉토리만 정리한다.</summary>
    public void Dispose()
    {
        string resolved = Path.GetFullPath(_root);
        string expected = Path.Combine(Path.GetTempPath(), "NetstormAnalyzeTests") + Path.DirectorySeparatorChar;
        if (!resolved.StartsWith(expected, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("테스트 경로 이탈.");
        if (Directory.Exists(resolved)) Directory.Delete(resolved, true);
    }
}
