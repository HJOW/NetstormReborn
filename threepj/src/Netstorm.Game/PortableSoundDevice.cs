using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Audio;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 PortableSoundDevice, PortableMusicFileStore, PortableMusicRuntime 등 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>DirectSound가 없는 운영체제에서 같은 버퍼 번호·반환값 계약을 소프트웨어 믹서와 SDL 출력으로 제공한다.</summary>
/// <remarks>2026-12-27 R10-02(2.489)에서 추가했다. 호출 순서와 목록 초기화는 <c>WindowsSoundDevice</c>와 같다.</remarks>
public sealed class PortableSoundDevice : IMissionSoundDevice
{
    /// <summary>믹서와 장치의 초당 표본 수다.</summary>
    private const int OutputRate = 44100;
    /// <summary>잘못된 인자·장치 없음·지원하지 않는 형식의 HRESULT다.</summary>
    private const int InvalidParameter = unchecked((int)0x80070057), NoDriver = unchecked((int)0x88780078), BadFormat = unchecked((int)0x88780064);
    /// <summary>번호표와 장치 상태의 잠금이다. 소리 콜백은 이 잠금을 잡지 않는다.</summary>
    private readonly object _gate = new();
    /// <summary>효과음 이름 목록이다.</summary>
    private readonly SoundList _list;
    /// <summary>공유 음향 상태다.</summary>
    private readonly SoundState _state;
    /// <summary>파일 패턴을 실제 경로로 바꾼다.</summary>
    private readonly Func<string, bool, string?> _resolver;
    /// <summary>언어 폴더와 효과음 폴더 이름이다.</summary>
    private readonly string _language, _directory;
    /// <summary>형식 진단이다.</summary>
    private readonly Action<string, int>? _report;
    /// <summary>모든 버퍼를 섞는 믹서다.</summary>
    private readonly SoftwareSoundMixer _mixer = new(OutputRate);
    /// <summary>번호로 찾는 버퍼다.</summary>
    private readonly Dictionary<uint, SoftwareSoundMixer.Voice> _buffers = [];
    /// <summary>열린 출력 장치다.</summary>
    private SdlAudioOutput? _output;
    /// <summary>다음 버퍼 번호다.</summary>
    private uint _next = 1;

    /// <inheritdoc/>
    public string LastInitializationFailure { get; private set; } = "";

    /// <summary>목록과 상태를 빌려 닫힌 장치를 만든다.</summary>
    /// <param name="list">효과음 목록이다.</param>
    /// <param name="state">음향 상태다.</param>
    /// <param name="resolver">파일 찾기다.</param>
    /// <param name="language">현재 언어 폴더다.</param>
    /// <param name="directory">효과음 폴더다.</param>
    /// <param name="report">진단이다.</param>
    public PortableSoundDevice(SoundList list, SoundState state, Func<string, bool, string?> resolver, string language = "english", string directory = "sound", Action<string, int>? report = null)
    {
        ArgumentNullException.ThrowIfNull(list); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(resolver);
        _list = list; _state = state; _resolver = resolver; _language = language; _directory = directory; _report = report;
    }

    /// <inheritdoc/>
    public bool Initialize(nint window, int quality = 3)
    {
        lock (_gate)
        {
            _list.Initialize(); if (_state.Initialized) return false;
            _output = SdlAudioOutput.Open(OutputRate, 2, 16, _mixer, out string failure);
            LastInitializationFailure = failure;
            if (_output is null) { Shutdown(); _state.Enabled = false; return false; }
            _state.Device = _state.Initialized = true;
            return true;
        }
    }

    /// <summary>버퍼에 새 번호를 준다.</summary>
    /// <param name="voice">등록할 버퍼다.</param>
    private uint Add(SoftwareSoundMixer.Voice voice)
    {
        if (_next == SoundConstants.SilentBuffer) { _mixer.Release(voice); throw new InvalidOperationException("소리 버퍼 토큰이 소진됐습니다"); }
        uint token = _next; _next = unchecked(_next + 1); _buffers.Add(token, voice); return token;
    }
    /// <summary>번호의 버퍼를 찾는다.</summary>
    /// <param name="token">버퍼 번호다.</param>
    private SoftwareSoundMixer.Voice Get(uint token) => _buffers.TryGetValue(token, out var voice) ? voice : throw new ArgumentOutOfRangeException(nameof(token), "알 수 없는 소리 장치 버퍼입니다");

    /// <summary>효과음 이름을 찾아 버퍼로 읽는다.</summary>
    /// <param name="name">효과음 파일 이름이다.</param>
    private SoundLoad Load(string name)
    {
        if (_output is null) return new SoundLoad(0, 0);
        if (WindowsSoundFiles.Find(name, _directory, _language, _resolver) is not { } path) return new SoundLoad(SoundConstants.SilentBuffer, 0);
        int attenuation = WindowsSoundFiles.Attenuation(path);
        return WindowsSoundFiles.ReadWave(path, _list.Edition, _report) is { } wave && _mixer.Create(wave.Format, wave.Samples) is { } voice
            ? new SoundLoad(Add(voice), attenuation) : new SoundLoad(SoundConstants.SilentBuffer, attenuation);
    }

    /// <inheritdoc/>
    public SoundDeviceHooks Hooks() => new()
    {
        Status = token => { lock (_gate) return _mixer.Status(Get(token)); },
        Play = (token, flags) => { lock (_gate) _mixer.Play(Get(token), (flags & 1) != 0); },
        SetPosition = (token, position) => { lock (_gate) _mixer.SetPosition(Get(token), position); },
        SetVolume = (token, volume) => { lock (_gate) return _mixer.SetVolume(Get(token), volume) ? 0 : InvalidParameter; },
        SetPan = (token, pan) => { lock (_gate) return _mixer.SetPan(Get(token), pan) ? 0 : InvalidParameter; },
        Stop = token => { lock (_gate) _mixer.Stop(Get(token)); },
        Duplicate = Duplicate,
        Load = name => { lock (_gate) return Load(name); },
    };

    /// <summary>같은 표본의 복제 버퍼를 만든다.</summary>
    /// <param name="token">원래 번호다.</param>
    /// <param name="copy">새 번호다. 실패하면 그대로 둔다.</param>
    private int Duplicate(uint token, ref uint copy)
    {
        lock (_gate)
        {
            if (_output is null || token == 0 || token == SoundConstants.SilentBuffer) return InvalidParameter;
            copy = Add(_mixer.Duplicate(Get(token))); return 0;
        }
    }

    /// <inheritdoc/>
    public MusicChannelHooks BindMusicBuffers(MusicChannelHooks files)
    {
        ArgumentNullException.ThrowIfNull(files); MusicChannelHooks result = files.Copy();
        result.SetVolume = (token, volume) => { lock (_gate) return _mixer.SetVolume(Get(token), volume) ? 0 : InvalidParameter; };
        result.Stop = token => { lock (_gate) _mixer.Stop(Get(token)); };
        result.Release = token => { lock (_gate) { _mixer.Release(Get(token)); _buffers.Remove(token); return 0; } };
        result.Report ??= _report;
        return result;
    }

    /// <inheritdoc/>
    public MusicBufferHooks MusicBuffers() => new()
    {
        Create = CreateMusicBuffer,
        Status = (uint token, out uint status) => { lock (_gate) { status = _mixer.Status(Get(token)); return 0; } },
        Restore = token => { lock (_gate) { _ = Get(token); return 0; } },
        Cursor = (uint token, out uint play, out uint write) => { lock (_gate) { (play, write) = _mixer.Cursor(Get(token)); return 0; } },
        Lock = LockMusicBuffer,
        Unlock = (token, regions) => { lock (_gate) { _ = Get(token); return 0; } },
        Play = (token, flags) => { lock (_gate) { _mixer.Play(Get(token), (flags & 1) != 0); return 0; } },
    };

    /// <summary>무음으로 채운 음악 고리 버퍼를 만든다.</summary>
    /// <param name="format">WAVEFORMATEX 18바이트다.</param>
    /// <param name="flags">DirectSound 표지다. 소프트웨어 버퍼에는 쓰지 않는다.</param>
    /// <param name="bytes">버퍼 크기다.</param>
    /// <param name="token">새 번호다. 실패하면 그대로 둔다.</param>
    private int CreateMusicBuffer(ReadOnlySpan<byte> format, uint flags, uint bytes, ref uint token)
    {
        _ = flags;
        lock (_gate)
        {
            if (_output is null) return NoDriver;
            if (format.Length != 18) throw new ArgumentException("음악 형식은 WAVEFORMATEX18BYTE여야 합니다", nameof(format));
            byte[] data = new byte[checked((int)bytes)];
            if (BinaryPrimitives.ReadUInt16LittleEndian(format[14..]) == 8) Array.Fill(data, (byte)128);
            if (_mixer.Create(format, data) is not { } voice) return BadFormat;
            token = Add(voice); return 0;
        }
    }

    /// <summary>고리 버퍼의 쓰기 구간을 최대 두 조각으로 빌려준다.</summary>
    /// <param name="token">버퍼 번호다.</param>
    /// <param name="offset">시작 바이트다.</param>
    /// <param name="count">바이트 수다.</param>
    /// <param name="regions">빌린 구간이다.</param>
    private int LockMusicBuffer(uint token, uint offset, uint count, ref MusicBufferRegions regions)
    {
        lock (_gate)
        {
            byte[] data = Get(token).Data;
            if (offset >= data.Length || count == 0 || count > data.Length) return InvalidParameter;
            int first = (int)Math.Min(count, (uint)data.Length - offset);
            regions = new(data.AsSpan((int)offset, first), data.AsSpan(0, (int)count - first)); return 0;
        }
    }

    /// <inheritdoc/>
    public void Shutdown()
    {
        lock (_gate)
        {
            // 소리 스레드를 먼저 끝낸 뒤 버퍼를 지운다.
            _output?.Dispose(); _output = null;
            // 남아 있는 음성 버퍼를 믹서에서 모두 반납한다.
            foreach (var voice in _buffers.Values) _mixer.Release(voice);
            _buffers.Clear();
            // 목록의 이름·음량·감쇠는 두고 버퍼 번호만 지운다.
            for (uint offset = 0; offset + SoundConstants.HeaderBytes < SoundConstants.ListBytes;)
            {
                uint handle = SoundConstants.ListBase + offset; int length = _list.NameBytes(handle).Length; if (length == 0) break;
                _list.SetField(handle, SoundField.Buffer, 0); offset += SoundConstants.HeaderBytes + (uint)length + 1;
            }
            _state.Initialized = _state.Device = false; _state.Playing = 0;
        }
    }
    /// <summary>장치를 반납한다.</summary>
    public void Dispose() => Shutdown();
}

/// <summary>Winmm이 없는 운영체제에서 음악 WAVE 파일의 열린 위치와 수명을 유지한다.</summary>
/// <remarks>2026-12-27 R10-02(2.489)에서 추가했다. 반환값 계약은 <c>WindowsMusicFileStore</c>와 같다.</remarks>
public sealed class PortableMusicFileStore : IMusicFileStore
{
    /// <summary>worker와 게임 스레드의 잠금이다.</summary>
    private readonly object _gate = new();
    /// <summary>번호로 찾는 열린 파일이다.</summary>
    private readonly Dictionary<uint, FileStream> _files = [];
    /// <summary>형식 진단이다.</summary>
    private readonly Action<string, int>? _report;
    /// <summary>다음 파일 번호다.</summary>
    private uint _nextToken = 1;
    /// <summary>반납 여부다.</summary>
    private bool _disposed;

    /// <summary>빈 저장소를 만든다.</summary>
    /// <param name="report">형식 진단이다.</param>
    public PortableMusicFileStore(Action<string, int>? report = null) { _report = report; }

    /// <summary>파일을 열고 형식과 표본 구간을 읽는다.</summary>
    /// <param name="path">실제 경로다.</param>
    /// <param name="header">채울 머리다. 연 파일은 실패해도 번호가 남을 수 있다.</param>
    /// <returns>재생할 수 있는 WAVE면 참이다.</returns>
    public bool Open(string path, MusicFileHeader header)
    {
        ArgumentNullException.ThrowIfNull(path); ArgumentNullException.ThrowIfNull(header);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this); header.File = 0; FileStream? stream = null;
            try
            {
                stream = new FileStream(PortablePath.Resolve(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                uint token = _nextToken; _nextToken = checked(_nextToken + 1); header.File = token;
                if (RiffWaveHeader.Read(stream, _report) is not { } wave) { stream.Dispose(); return false; }
                _files.Add(token, stream);
                wave.Format.CopyTo(header.Format.AsSpan()); header.Length = wave.DataBytes; header.DataOffset = wave.DataOffset;
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { stream?.Dispose(); return false; }
        }
    }

    /// <summary>파일 위치를 옮긴다.</summary>
    /// <param name="token">파일 번호다.</param>
    /// <param name="absolute">처음부터의 바이트 위치다.</param>
    /// <returns>새 위치 또는 -1이다.</returns>
    public int Seek(uint token, uint absolute)
    {
        lock (_gate) { if (absolute > int.MaxValue || !_files.TryGetValue(token, out var file)) return -1; file.Position = absolute; return (int)absolute; }
    }

    /// <summary>현재 위치부터 읽는다. 읽지 못한 자리는 건드리지 않는다.</summary>
    /// <param name="token">파일 번호다.</param>
    /// <param name="target">받을 구간이다.</param>
    /// <returns>읽은 바이트 수 또는 -1이다.</returns>
    public int Read(uint token, Span<byte> target)
    {
        lock (_gate)
        {
            if (!_files.TryGetValue(token, out var file)) return -1;
            try { return file.ReadAtLeast(target, target.Length, false); } catch (IOException) { return -1; }
        }
    }

    /// <summary>한 파일을 닫는다.</summary>
    /// <param name="token">파일 번호다.</param>
    public void Close(uint token) { lock (_gate) if (_files.Remove(token, out var file)) file.Dispose(); }

    /// <inheritdoc/>
    public MusicChannelHooks FileHooks(MusicChannelHooks? hooks = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); MusicChannelHooks result = hooks?.Copy() ?? new();
        result.Seek = Seek; result.Read = Read; result.Close = Close; return result;
    }

    /// <inheritdoc/>
    public MusicOpenHooks OpenHooks(Func<string, bool, string?> resolver, Action<string>? fallback = null)
    {
        ArgumentNullException.ThrowIfNull(resolver); ObjectDisposedException.ThrowIf(_disposed, this);
        return new() { Find = pattern => resolver(pattern, false), Open = Open, Fallback = fallback };
    }

    /// <summary>열린 파일을 모두 닫는다.</summary>
    public void Dispose()
    {
        // 열린 음악 파일을 모두 닫고 장치를 폐기 상태로 만든다.
        lock (_gate) { if (_disposed) return; _disposed = true; foreach (var file in _files.Values) file.Dispose(); _files.Clear(); }
    }
}

/// <summary>Win32 이벤트·스레드 대신 .NET의 이벤트·스레드로 음악 worker를 돌린다.</summary>
/// <remarks>2026-12-27 R10-02(2.489)에서 추가했다. 강제 종료는 Windows 장치와 같이 협조 종료로 바꾼다.</remarks>
public static class PortableMusicRuntime
{
    /// <summary>한 worker의 종료 이벤트와 스레드를 가진다.</summary>
    private sealed class Owner
    {
        /// <summary>종료 이벤트와 스레드의 고정 번호다.</summary>
        private const nint EventHandle = 1, ThreadHandle = 2;
        /// <summary>종료를 알리는 이벤트다.</summary>
        private ManualResetEvent? _event;
        /// <summary>실행 중인 worker다.</summary>
        private Thread? _thread;
        /// <summary>종료 요청 여부다.</summary>
        private volatile bool _stopping;

        /// <summary>꺼진 이벤트를 만든다.</summary>
        public nint CreateEvent() { _stopping = false; _event = new(false); return EventHandle; }
        /// <summary>worker를 시작한다.</summary>
        /// <param name="callback">worker 본체다. 예외는 worker만 끝낸다.</param>
        /// <param name="threadId">스레드 번호다.</param>
        public nint CreateThread(Func<uint> callback, ref uint threadId)
        {
            var thread = new Thread(() => { try { _ = callback(); } catch (Exception) { /* worker만 끝내고 게임은 계속한다. */ } }) { IsBackground = true, Name = "Netstorm music" };
            thread.Start(); threadId = unchecked((uint)thread.ManagedThreadId); _thread = thread; return ThreadHandle;
        }
        /// <summary>이벤트 또는 스레드를 기다린다.</summary>
        /// <param name="handle">대상 번호다.</param>
        /// <param name="milliseconds">최대 시간이다. 최댓값은 무한이다.</param>
        /// <returns>끝나면 0, 시간이 지나면 0x102, 잘못된 번호는 최댓값이다.</returns>
        public uint Wait(nint handle, uint milliseconds)
        {
            int limit = milliseconds > int.MaxValue ? Timeout.Infinite : (int)milliseconds;
            if (handle == EventHandle && _event is { } signal) return _stopping || signal.WaitOne(limit) || _stopping ? 0u : MusicRuntime.WaitTimeout;
            if (handle == ThreadHandle && _thread is { } thread) return thread.Join(limit) ? 0u : MusicRuntime.WaitTimeout;
            return uint.MaxValue;
        }
        /// <summary>이벤트를 켠다.</summary>
        /// <param name="handle">이벤트 번호다.</param>
        public bool Signal(nint handle) => handle == EventHandle && _event is { } signal && signal.Set();
        /// <summary>worker에 종료를 요청한다.</summary>
        /// <param name="thread">스레드 번호다.</param>
        public void RequestStop(nint thread) { _ = thread; _stopping = true; _ = _event?.Set(); }
        /// <summary>스레드는 합류한 뒤, 이벤트는 바로 반납한다.</summary>
        /// <param name="handle">대상 번호다.</param>
        public void Close(nint handle)
        {
            if (handle == ThreadHandle) { RequestStop(handle); _thread?.Join(); _thread = null; }
            else if (handle == EventHandle) { _event?.Dispose(); _event = null; }
        }
    }

    /// <summary>한 음악 Runtime에 쓸 훅을 만든다.</summary>
    /// <param name="log">기록이다.</param>
    /// <param name="report">진단이다.</param>
    public static MusicRuntimeHooks CreateHooks(Action<uint, string>? log = null, Action<string, int>? report = null)
    {
        var owner = new Owner();
        return new() { CreateEvent = owner.CreateEvent, CreateThread = owner.CreateThread, Wait = owner.Wait, Signal = owner.Signal, Terminate = owner.RequestStop, Close = owner.Close, Log = log, Report = report };
    }
}

/// <summary>waveOut이 없는 운영체제에서 영상의 트랙별 PCM을 SDL 대기열로 재생한다.</summary>
/// <remarks>2026-12-27 R10-08(2.489)에서 추가했다.</remarks>
public sealed class PortableMoviePcmOutput : IMoviePcmOutput
{
    /// <summary>한 트랙의 장치와 진행량이다.</summary>
    private sealed class Track
    {
        /// <summary>열린 장치다.</summary>
        public SdlAudioOutput? Output;
        /// <summary>열기·제출에 실패했는지다.</summary>
        public bool Failed;
        /// <summary>넣은 바이트 수와 초당 바이트 수다.</summary>
        public ulong Submitted, BytesPerSecond;
        /// <summary>첫 표본의 영상 시각이다.</summary>
        public double Origin;
    }
    /// <summary>소리를 낼지와 무음으로 낼지다.</summary>
    private readonly bool _enabled, _mute;
    /// <summary>일곱 트랙이다.</summary>
    private readonly Track[] _tracks = [.. Enumerable.Range(0, 7).Select(_ => new Track())];
    /// <inheritdoc/>
    public ulong SubmittedBytes { get; private set; }
    /// <inheritdoc/>
    public bool Ready => _tracks.Any(track => track.Output is not null && !track.Failed);
    /// <inheritdoc/>
    public int PendingBlocks => _tracks.Count(track => track.Output?.Pending > 0);
    /// <summary>출력을 만든다. 장치는 첫 사용 때 연다.</summary>
    /// <param name="enabled">소리를 낼지다.</param>
    /// <param name="mute">무음으로 낼지다.</param>
    public PortableMoviePcmOutput(bool enabled, bool mute = false) { _enabled = enabled; _mute = mute; }

    /// <summary>한 트랙의 장치를 한 번만 연다.</summary>
    private void Open(Track track, SmackerAudioInfo format)
    {
        if (!_enabled || !format.Exists || track.Output is not null || track.Failed) return;
        track.BytesPerSecond = (ulong)format.SampleRate * format.Channels * format.BitsPerSample / 8;
        track.Output = SdlAudioOutput.Open((int)format.SampleRate, format.Channels, format.BitsPerSample, null, out string failure);
        if (track.Output is null) { track.Failed = true; ErrorLog.Note("영상 PCM 장치 열기 실패: " + failure); }
    }
    /// <inheritdoc/>
    public void Prepare(IReadOnlyList<SmackerAudioInfo> formats)
    {
        if (formats.Count != 7) throw new ArgumentException("원래 PCM 일곱 트랙 필요", nameof(formats));
        // 파일에 있는 트랙만 연다.
        for (int index = 0; index < 7; index++) Open(_tracks[index], formats[index]);
    }
    /// <inheritdoc/>
    public void Submit(uint index, SmackerAudioInfo format, ReadOnlySpan<byte> pcm, double mediaSeconds)
    {
        if (index >= 7) throw new ArgumentOutOfRangeException(nameof(index));
        Track track = _tracks[index]; if (!_enabled || pcm.IsEmpty || !format.Exists) return;
        Open(track, format); if (track.Output is null || track.Failed) return;
        byte[]? silent = null; if (_mute) { silent = new byte[pcm.Length]; if (format.BitsPerSample == 8) Array.Fill(silent, (byte)128); }
        if (!track.Output.Queue(silent ?? pcm)) { track.Failed = true; ErrorLog.Note("영상 PCM 제출 실패: " + SdlLibrary.Error); return; }
        if (track.Submitted == 0) track.Origin = mediaSeconds;
        track.Submitted += (uint)pcm.Length; SubmittedBytes += (uint)pcm.Length;
    }
    /// <inheritdoc/>
    public double? ElapsedSeconds()
    {
        // 표본을 넣은 첫 트랙의 진행량을 쓴다.
        foreach (Track track in _tracks)
            if (track.Output is not null && !track.Failed && track.Submitted != 0 && track.BytesPerSecond != 0)
                return track.Origin + (double)(track.Submitted - Math.Min(track.Submitted, track.Output.Pending)) / track.BytesPerSecond;
        return null;
    }
    /// <inheritdoc/>
    public void Stop() { foreach (Track track in _tracks) { track.Output?.Dispose(); track.Output = null; } }
    /// <summary>모든 장치를 닫는다.</summary>
    public void Dispose() => Stop();
}
