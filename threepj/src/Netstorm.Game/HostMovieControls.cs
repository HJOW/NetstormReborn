using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 실제 영상도 같은 Gump 등록/입력/idle/출력/지연 삭제 표를 사용한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Client의 실제 Screen/음향/정지/시계 장치다.</summary>
public sealed class HostMovieContext
{
    /// <summary>원문의 실제 화면·음향·두 정지 깊이 장치다.</summary>
    public required MovieLifecycleHooks Devices { get; init; }
    /// <summary>게임 정지에 영향받지 않는 현재 벽시각이다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>같은 영상 구간의 SDK 상대 tick에 사용하는 현재 밀리초다.</summary>
    public required Func<uint> Milliseconds { get; init; }
    /// <summary>공장의 전체 검정/즉시 출력이다.</summary>
    public required Action ClearAndPresent { get; init; }
    /// <summary>원문 flags4의 현재 Renderer 무효화다.</summary>
    public required Action<ScreenRect, uint> Invalidate { get; init; }
    /// <summary>같은 실제 메뉴 표시의 재합성 예약이다.</summary>
    public required Action Changed { get; init; }
    /// <summary>원래 트랙의 실제 출력 허용이다.</summary>
    public bool Audio { get; init; } = true;
    /// <summary>검사 음소거는 OS 음량 대신 제출 사본에만 적용한다.</summary>
    public bool Mute { get; init; }
}
/// <summary>현재 singleton/노드/실제 프레임·PCM·시각의 읽기 전용 관측이다.</summary>
/// <param name="Current">실제 singleton 토큰.</param><param name="Nodes">scalar 전 노드 수.</param><param name="Closed">실제 반납 누적.</param><param name="Displayed">공개한 실제 프레임 수.</param><param name="Frame">현재 준비 프레임 번호.</param><param name="BufferFrame">현재 표시 버퍼의 번호.</param><param name="PcmBytes">실제 장치 수락 BYTE.</param><param name="PcmReady">현재 열린 트랙 존재.</param><param name="Began">실제 시작 벽시각.</param><param name="Ended">실제 종료 진입 벽시각.</param>
public sealed record MovieRuntimeReport(uint Current, int Nodes, ulong Closed, ulong Displayed, uint? Frame, uint? BufferFrame, ulong PcmBytes, bool PcmReady, double Began, double Ended);
/// <summary>RawMovieControls.cpp의 실제 singleton·공통 노드·압축/PCM·원시 표면 수명이다.</summary>
public sealed class HostMovieControls : IDisposable
{
    /// <summary>모든 공통 처리기가 같은 주소로 읽는 영상 파생 노드다.</summary>
    private sealed class MovieNode : GumpCreateNode
    {
        /// <summary>원래 저장 팔레트/현재 옵션·내부 영상 사각형이다.</summary>
        public readonly MovieLifecycleState Movie = new();
        /// <summary>현재 실제 압축 스트림과 비동기 PCM 소유자다.</summary>
        public WindowsSmackerDecoder? Decoder; public IMoviePcmOutput? Pcm;
        /// <summary>실제 OpenFile이 성공한 원래 경로 인자다. 재생 판단이나 파일 선택을 바꾸지 않는 관측이다.</summary>
        public string? SourcePath;
        /// <summary>영어 대체 영상에만 붙는 번역 자막이다. 없으면 null이다. 2026-12-29 DN 2.494(DN-SUB-02)에서 추가했다.</summary>
        public IntroSubtitles? Subtitles;
        /// <summary>현재 공개 픽셀과 다음 준비 RGB다.</summary>
        public byte[] Buffer = []; public readonly byte[] Palette = new byte[768];
        /// <summary>원문의 현재 변경/시작/종료 판단이다.</summary>
        public bool PaletteChanged, RectPending, Begun, Ended;
        /// <summary>같은 영상 구간의 벽시각/밀리초 원점과 표시 수다.</summary>
        public double Epoch; public uint OriginTicks, Displayed;
        /// <summary>원래 SDK fallback 타이머다.</summary>
        public readonly MovieTimerState Timer = new();
    }
    /// <summary>실제 공통 등록/입력/표시 소유자와 현재 Client 장치다.</summary>
    private readonly GumpButtonTree _tree; private readonly HostMovieContext _context;
    /// <summary>기본 생성 전부터 소유하는 같은 실제 파생 노드다.</summary>
    private readonly Dictionary<uint, MovieNode> _nodes = [];
    /// <summary>원문의 singleton과 dirty override다.</summary>
    private uint _current; private readonly UIntBox _dirty = new();
    /// <summary>노드 반납 뒤에도 읽는 실제 누적 통계다.</summary>
    private ulong _closed, _displayed, _pcmBytes;
    /// <summary>관측 전용 실제 시작/종료 시각이다.</summary>
    private double _beganAt, _endedAt;
    /// <summary>자기 출력 등록과 최종 반납 여부다.</summary>
    private readonly uint _drawing; private bool _disposed;
    /// <summary>Kill 예약과 구별한 실제 singleton 생존이다.</summary>
    public bool Active => _current != 0;
    /// <summary>다음 공개/소멸까지 유효한 현재 원시 표시 버퍼다.</summary>
    public ReadOnlyMemory<byte> CurrentPixels => _nodes.TryGetValue(_current, out var node) ? node.Buffer : ReadOnlyMemory<byte>.Empty;
    /// <summary>현재 singleton이 실제 열기에 사용한 경로만 읽으며 파일·프레임·시계를 진행시키지 않는다.</summary>
    public string? CurrentSourcePath => _nodes.TryGetValue(_current, out var node) ? node.SourcePath : null;
    /// <summary>현재 그려진 자막 줄이다. 자막이 없는 프레임이면 비어 있다. 검사와 진단에서 읽는다. 2026-12-29 DN 2.494에서 추가했다.</summary>
    public IReadOnlyList<IntroSubtitleLine> SubtitleLines { get; private set; } = [];
    /// <summary>소리 장치가 지금까지 재생한 영상 시각이다. 장치가 없거나 영상이 없으면 null이다. 화면과 소리의 차이를 재는 관측이다. 2026-12-29 DN 2.494에서 추가했다.</summary>
    public double? AudioSeconds => _nodes.TryGetValue(_current, out var node) && node.Pcm is { Ready: true } pcm ? pcm.ElapsedSeconds() : null;
    /// <summary>같은 실제 트리에 자기 파생 가상 입력/idle/scalar/출력만 결합한다.</summary>
    public HostMovieControls(GumpButtonTree tree, HostMovieContext context)
    {
        _tree = tree ?? throw new ArgumentNullException(nameof(tree)); _context = context ?? throw new ArgumentNullException(nameof(context));
        if (tree.Create.Collection.Edition != OriginalEdition.Patch1078 || context.Now is null || context.Milliseconds is null || context.ClearAndPresent is null || context.Invalidate is null || context.Changed is null)
            throw new ArgumentException("영상의 실제10.78/시계/표시 장치 필요", nameof(context));
        var weak = new WeakReference<HostMovieControls>(this);
        // 다른 UI/반납된 소유자를 가상 분배기가 보유하지 않는다.
        HostMovieControls? Resolve(uint token) => weak.TryGetTarget(out var owner) && !owner._disposed && owner._nodes.ContainsKey(token) ? owner : null;
        var events = tree.EventHooks.Handle; var input = tree.InputHooks.Handle; var idle = tree.FrameHooks.Idle; var scalar = tree.LifetimeHooks.DeletingDestructor; var release = tree.LifetimeHooks.Release;
        tree.EventHooks.Handle = (t, c, a, b) => Resolve(t) is { } owner ? owner.Handle(t, c) : (events ?? throw new InvalidOperationException("영상 이전 사건 처리 없음"))(t, c, a, b);
        tree.InputHooks.Handle = (t, c, a, b) => Resolve(t) is { } owner ? owner.Handle(t, c) : (input ?? throw new InvalidOperationException("영상 이전 입력 처리 없음"))(t, c, a, b);
        tree.FrameHooks.Idle = t => { if (Resolve(t) is { } owner) owner.Idle(t); else (idle ?? throw new InvalidOperationException("영상 이전 idle 없음"))(t); };
        tree.LifetimeHooks.DeletingDestructor = (t, flags) => { if (Resolve(t) is { } owner) owner.DeleteScalar(t, flags); else (scalar ?? throw new InvalidOperationException("영상 이전 scalar 없음"))(t, flags); };
        tree.LifetimeHooks.Release = t => { if (weak.TryGetTarget(out var owner)) owner._nodes.Remove(t); (release ?? throw new InvalidOperationException("영상 이전 반납 없음"))(t); };
        _drawing = tree.ExternalDrawing.RegisterExternalGumps(new() { Owns = t => Resolve(t) is not null, Draw = (t, pixels, colors, _) => (Resolve(t) ?? throw new InvalidOperationException("영상 실제 출력 owner 없음")).Draw(t, pixels, colors) });
    }
    /// <summary>현재 실제 마지막 번호 비교다. 예상 경과시간을 종료로 쓰지 않는다.</summary>
    private static bool AtEnd(MovieNode node) => node.Decoder is { } decoder && decoder.FrameIndex == decoder.Info.FrameCount - 1;
    /// <summary>다음 자료를 실제 해제하되 아직 표시/PCM을 공개하지 않는다.</summary>
    private static void Prepare(MovieNode node)
    {
        node.Timer.Ready = 0; var decoder = node.Decoder ?? throw new InvalidOperationException("영상 실제 decoder 없음");
        if (decoder.Next() is not (SmackerFrameStatus.More or SmackerFrameStatus.Last)) throw new InvalidOperationException("영상 다음 프레임 해제 실패");
        node.PaletteChanged = decoder.FrameIndex == 0 || !decoder.Palette.SequenceEqual(node.Palette); decoder.Palette.CopyTo(node.Palette);
    }
    /// <summary>선택된 원문 화면/음향 장치에 같은 현재 노드의 기하·버퍼·idle을 결합한다.</summary>
    private MovieLifecycleHooks Lifecycle(uint token)
    {
        MovieNode node = _nodes[token]; var devices = _context.Devices;
        return new()
        {
            IsOpen = () => node.Decoder is not null, HasBuffer = () => node.Buffer.Length != 0, SoundEnabled = devices.SoundEnabled, Assertion = devices.Assertion,
            CapturePalette = devices.CapturePalette, ShutdownSound = devices.ShutdownSound, MuteSound = devices.MuteSound, UnmuteSound = devices.UnmuteSound, RefreshCursor = devices.RefreshCursor,
            BindBuffer = () => { node.Epoch = _context.Now(); node.OriginTicks = _context.Milliseconds(); }, VideoSize = () => new((int)node.Decoder!.Info.Width, (int)node.Decoder.Info.Height), WindowSize = () => (node.Width, node.Height),
            Idle = enabled => _tree.Lifetime.SetIdle(token, enabled), PauseUpdates = devices.PauseUpdates, PauseGame = devices.PauseGame, ShowCursor = devices.ShowCursor,
            Bounds = () => _tree.Collection.Bounds(token), Clip = devices.Clip, Clear = devices.Clear, Fill = devices.Fill, ApplyPalette = devices.ApplyPalette, RestoreSound = devices.RestoreSound, Black = devices.Black, Blit = devices.Blit,
            Redraw = erase => { _context.Changed(); devices.Redraw?.Invoke(erase); },
        };
    }
    /// <summary>동일한 종료/두 정지 복원을 한 번만 수행하고 Kill은 원문 판단에 맡긴다.</summary>
    private void End(uint token)
    {
        MovieNode node = _nodes[token]; if (!node.Begun || node.Ended) return;
        _endedAt = _context.Now(); MovieLifecycle.End(node.Movie, Lifecycle(token)); node.Ended = true; _context.Changed();
    }
    /// <summary>현재 decoder·PCM·SDK 시계와 실제 원시 dirty 목록을 원문 재생 부모에 제공한다.</summary>
    private MoviePlaybackHooks Playback(uint token)
    {
        MovieNode node = _nodes[token];
        return new()
        {
            AtEnd = () => AtEnd(node), Wait = () =>
            {
                if (node.Pcm!.Ready) { if (node.Displayed == 0) return false; if (node.Pcm.ElapsedSeconds() is { } elapsed) return elapsed < node.Decoder!.FrameIndex * node.Decoder.Info.MicrosecondsPerFrame / 1000000.0; }
                // CPP와 같이 PCM 서비스는 waveOut가 맡고 SDK 대기 callback은 기존 Client 루프 대기만 유지한다.
                return MovieTimer.Wait(node.Timer, new() { Milliseconds = () => unchecked(_context.Milliseconds() - node.OriginTicks), Yield = static () => { } });
            },
            PaletteChanged = () => node.PaletteChanged, Palette = () => node.Palette, PaletteLog = () => ErrorLog.Note("SmackerMovieGump::setNewPalette()"),
            DoFrame = () =>
            {
                var decoder = node.Decoder!; decoder.Pixels.CopyTo(node.Buffer); node.RectPending = true; node.Displayed++;
                // 실제 파일에 있는 일곱 원래 트랙만 원래 PCM으로 제출한다.
                for (uint track = 0; track < 7; track++) node.Pcm!.Submit(track, decoder.Info.Audio[(int)track], decoder.Audio(track), decoder.FrameIndex * decoder.Info.MicrosecondsPerFrame / 1000000.0);
            },
            Origin = () => _tree.Collection.Position(token), NextRect = () => { if (!node.RectPending) return null; node.RectPending = false; return new ScreenRect(0, 0, (int)node.Decoder!.Info.Width, (int)node.Decoder.Info.Height); },
            Invalidate = (rect, flags) => { _context.Invalidate(rect, flags); _context.Changed(); }, NextFrame = () => Prepare(node), End = () => End(token), Kill = () => _tree.Lifetime.Kill(token), InvalidOption = option => ErrorLog.Note("잘못된 MovieGump 옵션 " + option),
        };
    }
    /// <summary>실제 열기 실패는false이며 준비 실패는 앞선 노드를 Kill한 뒤 원래 예외를 전달한다.</summary>
    /// <param name="path">실제로 열 영상 경로다.</param>
    /// <param name="subtitles">이번 재생에만 붙일 번역 자막이다. 필요 없으면 null이다.</param>
    public bool Open(string path, IntroSubtitles? subtitles = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_current != 0) { if (!AtEnd(_nodes[_current])) return false; _tree.Lifetime.Kill(_current); _current = 0; }
        var node = new MovieNode(); uint token = _tree.AllocateNode(node); _nodes.Add(token, node); _tree.Factory.Construct(token, 0, 0, 0, 1); node.Vtable = 0x50d8d8; node.Command = 42; node.Flags |= 0x600;
        node.Decoder = WindowsSmackerDecoder.OpenFile(path); if (node.Decoder is null) { ErrorLog.Note("인트로 영상 열기 실패: " + path); _tree.Lifetime.Kill(token); return false; }
        node.SourcePath = path; node.Subtitles = subtitles; SubtitleLines = [];
        try
        {
            var info = node.Decoder.Info; node.Buffer = new byte[checked((int)((ulong)info.Width * info.Height))]; node.Pcm = OperatingSystem.IsWindows() ? new WindowsMoviePcmOutput(_context.Audio, _context.Mute) : new PortableMoviePcmOutput(_context.Audio, _context.Mute); node.Pcm.Prepare(info.Audio); node.Timer.Interval = checked((uint)Math.Round(info.MicrosecondsPerFrame / 10, MidpointRounding.AwayFromZero)); Prepare(node);
        }
        catch { node.Decoder.Dispose(); node.Decoder = null; _tree.Lifetime.Kill(token); throw; }
        _current = token; node.BaseWidth = _tree.Create.ScreenWidth; node.BaseHeight = _tree.Create.ScreenHeight; node.Width = node.BaseWidth * node.Scale; node.Height = node.BaseHeight * node.Scale;
        _tree.Input.AddDialog(token); _tree.Input.SetOverride(token, true); var playback = Playback(token); MoviePlayback.SetOption(node.Movie.Playback, 1, 1, playback); MoviePlayback.SetOption(node.Movie.Playback, 2, 1, playback);
        (_tree.TreeHooks.Attach ?? throw new InvalidOperationException("영상 실제 Attach 없음"))(token, (_tree.Create.ScreenWidth - node.BaseWidth) * .5f, (_tree.Create.ScreenHeight - node.BaseHeight) * .5f, _tree.Create.Collection.Root, 0); node.Depth = unchecked((uint)-99); _context.ClearAndPresent();
        MovieLifecycle.Begin(node.Movie, Lifecycle(token)); node.Begun = true; _beganAt = node.Epoch; _endedAt = 0; _context.Changed(); return true;
    }
    /// <summary>원문이 선택하는 입력만 종료하고 나머지는0이다.</summary>
    public uint Handle(uint token, uint input) => MoviePlayback.Handle(_nodes[token].Movie.Playback, input, Playback(token));
    /// <summary>공통 표의 같은 가상 idle에서 현재 영상만 진행한다.</summary>
    private void Idle(uint token) => MoviePlayback.Idle(_nodes[token].Movie.Playback, _dirty, Playback(token));
    /// <summary>현재 잠긴 표면/clip에 원래 해상도의 색 번호를 재표본화 없이 그린다.</summary>
    private void Draw(uint token, GumpPixelTarget pixels, GumpGlyphColorState colors)
    {
        var node = _nodes[token]; MovieLifecycleHooks original = Lifecycle(token);
        var hooks = new MovieLifecycleHooks { IsOpen = original.IsOpen, Assertion = original.Assertion, Bounds = original.Bounds, Clip = () => pixels.CurrentClip, Fill = (rect, color) => pixels.Fill(rect, color), Black = original.Black, ApplyPalette = original.ApplyPalette, HasBuffer = original.HasBuffer, VideoSize = original.VideoSize,
            Blit = (position, size) => pixels.RawBitmap(node.Buffer, size.X, 0, size, position, new(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue)) };
        MovieLifecycle.Draw(node.Movie, hooks); DrawSubtitles(token, node, pixels, colors);
    }
    /// <summary>표시 버퍼에 담긴 프레임의 대사를 영상 아래 검은 여백에 그린다.</summary>
    /// <param name="token">현재 영상 노드다.</param><param name="node">그 노드의 상태다.</param><param name="pixels">현재 잠긴 표면이다.</param><param name="colors">글자 색 치환표다.</param>
    /// <remarks>영상이 640×320이라 네 화면비 모두 여백이 남는다. 앞 자막은 위의 원래 그리기가 여백을 매번 다시 칠해 지운다. 소리 때문에 프레임을 건너뛰어도 실제로 보이는 번호로 고른다. 2026-12-29 DN 2.494(DN-SUB-02)에서 추가했다.</remarks>
    private void DrawSubtitles(uint token, MovieNode node, GumpPixelTarget pixels, GumpGlyphColorState colors)
    {
        SubtitleLines = [];
        if (node.Subtitles is not { } subtitles || node.Displayed == 0 || node.Decoder is null) return;
        ScreenRect bounds = _tree.Collection.Bounds(token);
        int height = (int)node.Decoder.Info.Height, below = bounds.Top + (bounds.Bottom - bounds.Top - height) / 2 + height;
        var margin = new ScreenRect(bounds.Left, below, bounds.Right, bounds.Bottom);
        if (subtitles.At(node.Displayed - 1) is not { } cue) return;
        BitmapFont font = _tree.Fonts.Subtitle(); GumpGlyphHooks glyphs = GumpTextDraw.MakeGumpGlyphPixelHooks(pixels, colors);
        var context = new GumpTextContext { Color = White(node.Palette) };
        SubtitleLines = IntroSubtitles.Layout(cue, margin, font);
        // 계산한 자리마다 같은 글꼴로 한 줄씩 그린다.
        foreach (IntroSubtitleLine line in SubtitleLines) GumpTextDraw.DrawBitmapGlyphText(line.Text, font, line.Position, context, glyphs, line.Text.Length);
    }
    /// <summary>현재 영상 팔레트에서 가장 밝은 색 번호를 고른다. 원본 영어 영상에서는 255번 흰색이다.</summary>
    /// <param name="palette">256색의 RGB 바이트다.</param>
    /// <returns>세 성분의 합이 가장 큰 번호다.</returns>
    private static uint White(byte[] palette)
    {
        int best = 255, light = -1;
        // 같은 밝기면 뒤 번호를 쓴다. 255번은 Windows 정적 색이라 화면에서도 언제나 흰색이다.
        for (int index = 255; index >= 0; index--)
        {
            int sum = palette[index * 3] + palette[index * 3 + 1] + palette[index * 3 + 2];
            if (sum > light) { light = sum; best = index; }
        }
        return (uint)best;
    }
    /// <summary>PCM→decoder→singleton→기본 소멸→실제 메모리를 같은 scalar 위치에서 반납한다.</summary>
    private void DeleteScalar(uint token, uint flags)
    {
        var node = _nodes[token]; _displayed += node.Displayed; _pcmBytes += node.Pcm?.SubmittedBytes ?? 0; node.Pcm?.Dispose(); node.Pcm = null; node.Decoder?.Dispose(); node.Decoder = null; node.Buffer = [];
        if (_current == token) _current = 0; _closed++; _tree.Lifetime.DestructBase(token); if ((flags & 1) != 0) (_tree.LifetimeHooks.Release ?? throw new InvalidOperationException("영상 실제 메모리 반납 없음"))(token); _context.Changed();
    }
    /// <summary>Kill 예약/실제 scalar·현재 버퍼 번호를 구별해 읽으며 재생을 진행하지 않는다.</summary>
    public MovieRuntimeReport Snapshot()
    {
        _nodes.TryGetValue(_current, out var node); return new(_current, _nodes.Count, _closed, _displayed + (node?.Displayed ?? 0), node?.Decoder?.FrameIndex, node is { Displayed: > 0 } ? node.Displayed - 1 : null, _pcmBytes + (node?.Pcm?.SubmittedBytes ?? 0), node?.Pcm?.Ready == true, _beganAt, _endedAt);
    }
    /// <summary>등록 노드의 실제 End/Kill 뒤 공통 Cleanup에서만 scalar를 실행한다.</summary>
    public void Close()
    {
        // 삭제 callback이 같은 사전을 수정하므로 현재 토큰만 먼저 보관한다.
        foreach (uint token in _nodes.Keys.ToArray()) { End(token); if ((_nodes[token].Flags & 0x10000) == 0) _tree.Lifetime.Kill(token); }
        _tree.Lifetime.Cleanup();
    }
    /// <summary>모든 실제 노드 수명 뒤 자기 외부 출력 등록만 반납한다.</summary>
    public void Dispose() { if (_disposed) return; Close(); _tree.ExternalDrawing.UnregisterExternalGumps(_drawing); _disposed = true; }
}
