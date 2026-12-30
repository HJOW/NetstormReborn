using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 독립 CPU 관측의 전체 상태/팔레트/trace와 실제 제품 부모를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>인트로·SDK시계·재생·화면 수명의 예외 접두와 현재값 재조회를 검사한다.</summary>
public sealed class MovieContractTests
{
    /// <summary>특정 실제 장치 진입 직전 중단을 나타내는 검사 신호다.</summary>
    private sealed class Stop : Exception;
    /// <summary>원문 DWORD 문자열을 읽는다.</summary>
    private static uint U(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>사각형을 원문 네 signed 값으로 표현한다.</summary>
    private static string Rect(ScreenRect rect) => $"{rect.Left},{rect.Top},{rect.Right},{rect.Bottom}";
    /// <summary>256색의 예약BYTE까지 실제 BGR0 순서로 직렬화한다.</summary>
    private static string Palette(ScreenColor[] colors)
    {
        byte[] bytes = new byte[colors.Length * 4];
        // 실제 색별 네 BYTE를 빠짐없이 비교한다.
        for (int index = 0; index < colors.Length; index++) { var color = colors[index]; bytes[index * 4] = color.Blue; bytes[index * 4 + 1] = color.Green; bytes[index * 4 + 2] = color.Red; bytes[index * 4 + 3] = color.Reserved; }
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
    /// <summary>SDK 원본14입력의 기한/ready/DWORD 감김과 선택 시계 순서를 모두 비교한다.</summary>
    [Fact]
    public void TimerMatchesAll14SdkObservations()
    {
        int count = 0;
        // 독립 SDK 입력마다 새 상태를 사용한다.
        foreach (string[] row in X86Fixture.Read("movie-timer"))
        {
            var state = new MovieTimerState { Fast = U(row[0]), Ready = U(row[1]), Due = U(row[2]), Interval = U(row[3]) }; var trace = new List<string>();
            bool wait = MovieTimer.Wait(state, new() { Milliseconds = () => { trace.Add("time"); return U(row[4]); }, Yield = () => trace.Add("yield") });
            Assert.Equal(U(row[5]) != 0, wait); Assert.Equal(U(row[6]), state.Ready); Assert.Equal(U(row[7]), state.Due); Assert.Equal(row[8], trace.Count == 0 ? "-" : string.Join(';', trace)); count++;
        }
        Assert.Equal(14, count);
    }
    /// <summary>원문59입력의 전체1024BYTE 팔레트/dirty/옵션/부분효과와 순서를 비교한다.</summary>
    [Fact]
    public void PlaybackMatchesAll59NativeObservations()
    {
        int count = 0;
        // 원본 기대값을 계산해 덮지 않고 현재 입력/장치 효과만 공급한다.
        foreach (string[] f in X86Fixture.Read("movie-playback"))
        {
            var state = new MoviePlaybackState { AutoKill = U(f[2]), Freeze = U(f[3]), Image = new(10, 20, 0, 0) }; Array.Fill(state.Palette, new ScreenColor(0xa5, 0xa5, 0xa5, 0xa5));
            var dirty = new UIntBox { Value = 7 }; var trace = new List<string>(); string status = "normal", result = "-"; uint rectIndex = 0; int endIndex = 0;
            // 실제 장치 직전의 중단 뒤에는 앞선 쓰기와 trace를 보존한다.
            void Event(string value) { trace.Add(value); if (f[10] == value) { status = "stop"; throw new Stop(); } }
            byte[] rgb = Enumerable.Range(0, 768).Select(index => unchecked((byte)(index * 37 + 11))).ToArray();
            var hooks = new MoviePlaybackHooks
            {
                AtEnd = () => { string value = f[endIndex++ == 0 ? 4 : 5]; Event("atEnd:" + value); return value != "0"; },
                Wait = () => { Event("wait:" + f[6]); return f[6] != "0"; }, PaletteChanged = () => f[7] != "0", Palette = () => rgb,
                PaletteLog = () => Event("palette"), InvalidOption = option => Event("invalid:" + option), DoFrame = () => Event("decode"), Origin = () => { Event("origin"); return new(-3, 7); },
                NextRect = () => { uint index = rectIndex++; Event("rect:" + index); return index >= U(f[8]) ? null : index == 0 ? new(1, 2, 4, 6) : new(-5, 8, 4, 18); },
                Invalidate = (rect, flags) => { Assert.Equal(1u, dirty.Value); Assert.Equal(4u, flags); Event($"dirty:{rect.Left},{rect.Top},{rect.Right - rect.Left},{rect.Bottom - rect.Top}"); },
                NextFrame = () => Event("next"), End = () => { Event("end"); if (f[9] != "0") state.AutoKill = state.AutoKill != 0 ? 0u : 1; }, Kill = () => Event("kill"),
            };
            try { uint arg = U(f[1]); if (f[0] == "input") result = MoviePlayback.Handle(state, arg, hooks).ToString(CultureInfo.InvariantCulture); else if (f[0] == "idle") MoviePlayback.Idle(state, dirty, hooks); else if (f[0] == "palette") MoviePlayback.UpdatePalette(state, rgb, hooks); else MoviePlayback.SetOption(state, arg, 1, hooks); } catch (Stop) { }
            Assert.Equal(f[11], status); Assert.Equal(f[12], result); Assert.Equal(f[13], $"{state.AutoKill},{state.Freeze},{state.PalettePending}"); Assert.Equal(U(f[14]), dirty.Value); Assert.Equal(f[15], Palette(state.Palette)); Assert.Equal(f[16], trace.Count == 0 ? "-" : string.Join(';', trace)); count++;
        }
        Assert.Equal(59, count);
    }
    /// <summary>원문59사례의 float 중앙 배치·같은 저장 팔레트·clip·두 정지와 부분효과를 비교한다.</summary>
    [Fact]
    public void LifecycleMatchesAll59NativeObservations()
    {
        int count = 0; ScreenRect[] clips = [new(0, 0, 1024, 768), new(12, 30, 20, 40), new(-1000, -1000, 2000, 2000), new(0, 0, 0, 0)];
        // 각 CPU 입력은 실제 장치 경계의 쓰기/재조회를 별도로 관측한다.
        foreach (string[] f in X86Fixture.Read("movie-lifecycle"))
        {
            var state = new MovieLifecycleState(); state.Playback.Freeze = U(f[5]); state.Playback.PalettePending = U(f[6]); state.Playback.Image = new(11, 22, 33, 44); Array.Fill(state.Playback.Palette, new ScreenColor(0x5a, 0x5a, 0x5a, 0x5a)); Array.Fill(state.SavedPalette, new ScreenColor(0xa5, 0xa5, 0xa5, 0xa5));
            float width = float.Parse(f[1], CultureInfo.InvariantCulture), height = float.Parse(f[2], CultureInfo.InvariantCulture); var size = new ScreenPoint(int.Parse(f[3], CultureInfo.InvariantCulture), int.Parse(f[4], CultureInfo.InvariantCulture)); var bounds = new ScreenRect(-5, 7, (int)width - 5, (int)height + 7);
            var trace = new List<string>(); string status = "normal", applied = "-";
            // 선택한 장치 진입 직전만 중단하고 이전 팔레트/사각형은 유지한다.
            void Event(string value) { trace.Add(value); if (f[11] == value) { status = "stop"; throw new Stop(); } }
            var hooks = new MovieLifecycleHooks
            {
                IsOpen = () => true, HasBuffer = () => f[7] != "0", SoundEnabled = () => f[8] != "0", Assertion = value => Event("assert:" + value), VideoSize = () => size, WindowSize = () => (width, height), Clip = () => clips[U(f[9])],
                CapturePalette = colors =>
                {
                    Event("capture");
                    // 독립 CPU 입력과 같은1024BYTE 순열을 예약BYTE까지 같은 배열에 작성한다.
                    for (int i = 0; i < colors.Length; i++) colors[i] = new(unchecked((byte)(i * 4 * 19 + 2)), unchecked((byte)((i * 4 + 1) * 19 + 2)), unchecked((byte)((i * 4 + 2) * 19 + 2)), unchecked((byte)((i * 4 + 3) * 19 + 2)));
                },
                ShutdownSound = () => Event("shutdown"), MuteSound = () => Event("mute"), BindBuffer = () => Event("bind"), UnmuteSound = () => Event("unmute"), RefreshCursor = () => Event("refresh"),
                Bounds = () => { Event("bounds"); return bounds; }, Clear = (rect, color) => Event("clear:" + Rect(rect) + ',' + color), Fill = (rect, color) => Event("fill:" + Rect(rect) + ',' + color), ApplyPalette = colors => { Event("apply"); applied = Palette(colors); }, RestoreSound = quality => Event("sound:" + quality), Black = () => 9,
                Idle = enabled => { Event("idle:" + (enabled ? 1 : 0)); if (enabled && f[10] != "0") state.Playback.Freeze = state.Playback.Freeze != 0 ? 0u : 1; }, Redraw = erase => { Event("redraw:" + (erase ? 1 : 0)); if (f[10] != "0") state.Playback.Freeze = state.Playback.Freeze != 0 ? 0u : 1; },
                PauseUpdates = enabled => Event("updates:" + (enabled ? 1 : 0)), PauseGame = enabled => Event("pause:" + (enabled ? 1 : 0)), ShowCursor = enabled => Event("cursor:" + (enabled ? 1 : 0)), Blit = (position, dims) => Event($"blit:{position.X},{position.Y},{dims.X},{dims.Y}"),
            };
            try { if (f[0] == "begin") MovieLifecycle.Begin(state, hooks); else if (f[0] == "end") MovieLifecycle.End(state, hooks); else MovieLifecycle.Draw(state, hooks); } catch (Stop) { }
            Assert.Equal(f[12], status); Assert.Equal(f[13], Rect(state.Playback.Image)); Assert.Equal(U(f[14]), state.Playback.Freeze); Assert.Equal(U(f[15]), state.Playback.PalettePending); Assert.Equal(f[16], Palette(state.SavedPalette)); Assert.Equal(f[17], applied); Assert.Equal(f[18], trace.Count == 0 ? "-" : string.Join(';', trace)); count++;
        }
        Assert.Equal(59, count);
    }
    /// <summary>원본17입력의 다섯144BYTE·현재 모드·pending 꼬리·공통 확정·중단을 전부 비교한다.</summary>
    [Fact]
    public void IntroMatchesAll17NativeStateObservations()
    {
        int count = 0;
        // 필드별 요약 대신 다섯 전체 블록과 이름16BYTE를 그대로 비교한다.
        foreach (string[] f in X86Fixture.Read("native-intro-state"))
        {
            byte[][] blocks = Enumerable.Range(0, 5).Select(_ => new byte[144]).ToArray();
            // 각 블록의 모든 DWORD에 서로 다른 실제 최초 값을 넣는다.
            // 다섯 상태 블록의 모든 DWORD를 블록과 위치마다 다른 값으로 채운다.
            for (int index = 0; index < 5; index++) for (int word = 0; word < 36; word++) BinaryPrimitives.WriteUInt32LittleEndian(blocks[index].AsSpan(word * 4), (uint)(index * 1000 + word));
            var storage = new LocalMissionStateStorage { Old = blocks[0], Phase = blocks[1], Immediate = blocks[2], Current = blocks[3], Next = blocks[4] }; BinaryPrimitives.WriteUInt32LittleEndian(blocks[3], U(f[0])); BinaryPrimitives.WriteUInt32LittleEndian(blocks[3].AsSpan(140), U(f[1]));
            byte[] pending = Enumerable.Repeat((byte)0xa5, 16).ToArray(); "Next\0"u8.CopyTo(pending); bool fort = false, server = false, boss = false; var trace = new List<string>(); string status = "normal";
            // CPU에서 선택한 실제 효과 직전의 중단 접두다.
            void Event(string value) { trace.Add(value); if (f[5] == value) { status = "stop"; throw new Stop(); } }
            RawLocalMissionState? parent = null;
            var intro = new NativeIntroStateHooks { Cleanup = () => Event("cleanup"), HideChatInput = () => Event("input"), HideChat = () => Event("hide"), Core = () => Event("core"), Renderer = () => Event("renderer"), Hud = () => Event("hud"), MoviePath = () => { Event("path"); return f[2] == "1" ? "MOVIE/missing.smk" : ""; }, MarkIntro = () => Event("mark"), OpenMovie = path => { Assert.Equal("MOVIE/missing.smk", path); Event("open"); }, MovieActive = () => f[3] != "0", Request = value => parent!.Request(value) };
            var globals = new NativeIntroStateGlobals { State = storage, PendingName = pending, SetFort = value => fort = value, SetServer = value => server = value, SetBoss = value => boss = value };
            parent = new(OriginalEdition.Patch1078, storage, new() { MenuWindow = new(storage.Immediate.Slice(132, 4)) }, new() { LogState = value => { trace.Add("state:" + value); if (value == 3) { status = "menu"; throw new Stop(); } }, ParentState = value => { if (value == 41) Event("pending"); return NativeIntroState.Install(globals, intro); } });
            try { parent.Run(); } catch (Stop) { }
            Assert.Equal(f[6], status); Assert.Equal(f[7], string.Join(':', blocks.Select(block => Convert.ToHexString(block).ToLowerInvariant()))); Assert.Equal(f[8], $"{(fort ? 1 : 0)},{(server ? 1 : 0)},{(boss ? 1 : 0)}"); Assert.Equal(f[9], Convert.ToHexString(pending).ToLowerInvariant()); Assert.Equal(f[10], string.Join(';', trace)); count++;
        }
        Assert.Equal(17, count);
    }
    /// <summary>원문 입력이 선택하지 않은 장치를 요구하지 않고 옵션을 DWORD0/1로 쓴다.</summary>
    [Fact]
    public void UnhandledInputAndOptionsNeedNoUnselectedDevice()
    {
        var state = new MoviePlaybackState(); var hooks = new MoviePlaybackHooks(); Assert.Equal(0u, MoviePlayback.Handle(state, 65, hooks)); MoviePlayback.SetOption(state, 1, uint.MaxValue, hooks); MoviePlayback.SetOption(state, 2, 0, hooks); Assert.Equal(1u, state.AutoKill); Assert.Equal(0u, state.Freeze);
        Assert.Throws<InvalidOperationException>(() => MoviePlayback.SetOption(state, 3, 1, hooks));
    }
    /// <summary>원문 Screen 팔레트 장치의0/255 수정이 같은 저장/영상 배열에 남는다.</summary>
    [Fact]
    public void LifecyclePaletteDeviceBorrowsTheActualArrays()
    {
        var state = new MovieLifecycleState(); state.Playback.Image = new(0, 0, 1, 1); state.Playback.PalettePending = 1; bool saved = true;
        var hooks = new MovieLifecycleHooks
        {
            Bounds = () => new(0, 0, 1, 1), Clip = () => new(0, 0, 1, 1), IsOpen = () => true, HasBuffer = () => false, SoundEnabled = () => false,
            Clear = (_, _) => { }, UnmuteSound = () => { }, Idle = _ => { }, Redraw = _ => { }, RefreshCursor = () => { },
            ApplyPalette = colors => { Assert.Same(saved ? state.SavedPalette : state.Playback.Palette, colors); colors[0] = new(1, 2, 3, 4); colors[255] = new(5, 6, 7, 8); },
        };
        MovieLifecycle.End(state, hooks); Assert.Equal(new ScreenColor(1, 2, 3, 4), state.SavedPalette[0]); Assert.Equal(new ScreenColor(5, 6, 7, 8), state.SavedPalette[255]);
        saved = false; MovieLifecycle.Draw(state, hooks); Assert.Equal(new ScreenColor(1, 2, 3, 4), state.Playback.Palette[0]); Assert.Equal(new ScreenColor(5, 6, 7, 8), state.Playback.Palette[255]); Assert.Equal(0u, state.Playback.PalettePending);
    }
    /// <summary>State42는 요청 뒤에만 같은 immediate+8c를 지우고 팔레트 정상 복귀 뒤에만 커서를 보인다.</summary>
    [Theory]
    [InlineData("-")]
    [InlineData("splash")]
    [InlineData("request")]
    [InlineData("palette")]
    public void Intro42PreservesSelectedFailurePrefix(string stop)
    {
        var local = new ClientLocalStateGlobals(new(), new()); BinaryPrimitives.WriteUInt32LittleEndian(local.State.Current.Span, 42); local.State.Immediate.Span.Fill(0xa5); var trace = new List<string>();
        // callback의 실제 진입 직전 중단으로 원문 앞선 쓰기만 확인한다.
        void Event(string value) { trace.Add(value); if (stop == value) throw new Stop(); }
        var globals = new NativeIntroStateGlobals { State = local.State, PendingName = new byte[16], SetFort = _ => throw new Exception("미선택 Fort"), SetServer = _ => throw new Exception("미선택 Server"), SetBoss = _ => throw new Exception("미선택 Boss") };
        var hooks = new NativeIntroStateHooks { TitleCursor = show => Event(show ? "show" : "hide"), TitleSplash = () => Event("splash"), Request = value => { Assert.Equal(41u, value); Event("request"); }, RestoreTitlePalette = () => Event("palette") };
        if (stop == "-") Assert.Equal(LocalMissionParentResult.Commit, NativeIntroState.Install(globals, hooks)); else Assert.Throws<Stop>(() => NativeIntroState.Install(globals, hooks));
        string[] complete = ["hide", "splash", "request", "palette", "show"]; Assert.Equal(complete.Take(stop == "-" ? 5 : Array.IndexOf(complete, stop) + 1), trace);
        Assert.Equal(stop is "-" or "palette" ? 0u : 0xa5a5a5a5u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Immediate.Span[140..])); Assert.All(local.State.Immediate[..140].ToArray(), value => Assert.Equal((byte)0xa5, value));
    }
}
