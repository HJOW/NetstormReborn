using System.Runtime.InteropServices;

// 원래32비트 SDK 대신 CPP와 같은 교체 가능한64비트 디코더 C ABI를 빌린다.
namespace Netstorm.Client.Host;

/// <summary>마지막 유효 프레임과 그 뒤 EOF/해제 오류를 구분한다.</summary>
public enum SmackerFrameStatus
{
    /// <summary>현재 유효 프레임 뒤 다음 프레임이 있다.</summary>
    More,
    /// <summary>현재 유효 프레임이 한 순회의 마지막이다.</summary>
    Last,
    /// <summary>한 순회 뒤 새 프레임을 해제하지 않았다.</summary>
    Done,
    /// <summary>압축 해제가 실패해 현재 출력이 유효하지 않다.</summary>
    Error,
}
/// <summary>현재 SMK의 한 트랙 PCM 규격이다.</summary>
/// <param name="Exists">실제 트랙 존재.</param><param name="Channels">채널 수.</param><param name="BitsPerSample">원래 샘플 폭.</param><param name="SampleRate">초당 샘플 수.</param>
public readonly record struct SmackerAudioInfo(bool Exists, byte Channels, byte BitsPerSample, uint SampleRate);
/// <summary>파일에서 읽은 원래 치수·프레임 간격·일곱 트랙 정보다.</summary>
public sealed record SmackerVideoInfo
{
    /// <summary>원래 팔레트 인덱스 영상 폭이다.</summary>
    public required uint Width { get; init; }
    /// <summary>원래 영상 높이다. yScale 재표본화를 적용하지 않는다.</summary>
    public required uint Height { get; init; }
    /// <summary>링을 자동 반복하지 않는 실제 한 순회 프레임 수다.</summary>
    public required uint FrameCount { get; init; }
    /// <summary>한 프레임의 실제 마이크로초 간격이다.</summary>
    public required double MicrosecondsPerFrame { get; init; }
    /// <summary>원래 헤더의 세로 확대 모드다.</summary>
    public required byte YScaleMode { get; init; }
    /// <summary>실제 일곱 트랙 규격이다.</summary>
    public required IReadOnlyList<SmackerAudioInfo> Audio { get; init; }
}
/// <summary>SmackerDecoder.cpp의 C ABI·입력/스트림/DLL 수명·현재 프레임 대여를 보존한다.</summary>
/// <remarks>C의 unsigned long은 Windows에서 4바이트, Linux에서 8바이트라 <see cref="CULong"/>으로 주고받는다. 4바이트로 고정하면 Linux에서 헤더 조회가 스택을 넘겨 써 게임이 종료됐다. 2026-12-29 DN 2.506(R10-08)에서 고쳤다.</remarks>
public sealed unsafe class WindowsSmackerDecoder : IDisposable
{
    /// <summary>스트림이 닫힐 때까지 보유하는 DLL과 직접 함수표다.</summary>
    private readonly NativeApi _api;
    /// <summary>공개 입력과 독립된 압축 원문이다.</summary>
    private readonly byte[] _encoded;
    /// <summary>디코더가 빌리는 압축 원문의 고정 주소다.</summary>
    private GCHandle _input;
    /// <summary>현재 실제 C 스트림이다.0은 반납/열기 실패다.</summary>
    private nint _stream;
    /// <summary>최초/EOF/현재 출력 유효 여부다.</summary>
    private bool _started, _finished, _valid, _disposed;
    /// <summary>초기화 완료 뒤에만 공개하는 실제 헤더다.</summary>
    private SmackerVideoInfo? _info;
    /// <summary>메타데이터 읽기로 프레임이나 시계를 진행시키지 않는다.</summary>
    public SmackerVideoInfo Info { get { RequireOpen(); return _info ?? throw new InvalidOperationException("실제 Smacker 헤더 미초기화"); } }
    /// <summary>입력과 함수표를 소유하며 생성 자체로 아직 스트림을 열지 않는다.</summary>
    private WindowsSmackerDecoder(NativeApi api, byte[] encoded) { _api = api; _encoded = encoded; }
    /// <summary>누락/잘못된 파일·누락/다른 DLL은null이다. 실제 해제 오류는 후속 Next에서 구분한다.</summary>
    public static WindowsSmackerDecoder? Open(ReadOnlySpan<byte> encoded, string? decoderDll = null)
    {
        if (encoded.Length < 4) return null;
        NativeApi? api = NativeApi.Load(Path.GetFullPath(decoderDll ?? Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "NetstormSmacker.dll" : "libNetstormSmacker.so")));
        if (api is null) return null;
        WindowsSmackerDecoder? decoder = null; bool published = false;
        try
        {
            decoder = new(api, encoded.ToArray()); decoder._input = GCHandle.Alloc(decoder._encoded, GCHandleType.Pinned);
            decoder._stream = api.Open(decoder._input.AddrOfPinnedObject(), new CULong((uint)decoder._encoded.Length));
            if (decoder._stream == 0) return null;
            CULong nativeWidth = default, nativeHeight = default, nativeCount = default; double period = 0; byte scale = 0, mask = 0;
            byte* channels = stackalloc byte[7], depths = stackalloc byte[7]; CULong* rates = stackalloc CULong[7];
            if (api.Info(decoder._stream, null, &nativeCount, &period) < 0 || api.VideoInfo(decoder._stream, &nativeWidth, &nativeHeight, &scale) < 0 || api.AudioInfo(decoder._stream, &mask, channels, depths, rates) < 0) return null;
            uint width = checked((uint)nativeWidth.Value), height = checked((uint)nativeHeight.Value), count = checked((uint)nativeCount.Value);
            if (width == 0 || height == 0 || count == 0 || !double.IsFinite(period) || period <= 0 || (ulong)width * height > int.MaxValue) return null;
            var audio = new SmackerAudioInfo[7];
            // 존재 여부와 무관하게 원래 일곱 트랙의 규격 BYTE/DWORD를 유지한다.
            for (int track = 0; track < 7; track++) audio[track] = new((mask & (1 << track)) != 0, channels[track], depths[track], checked((uint)rates[track].Value));
            decoder._info = new() { Width = width, Height = height, FrameCount = count, MicrosecondsPerFrame = period, YScaleMode = scale, Audio = Array.AsReadOnly(audio) };
            if (api.Enable(decoder._stream, 0xff) < 0) return null;
            published = true; return decoder;
        }
        finally { if (!published) { if (decoder is null) api.Dispose(); else decoder.Dispose(); } }
    }
    /// <summary>Unicode 경로의 실제 파일을 읽는다. 부재/접근 거부/잘못된 입력은 Open 실패다.</summary>
    public static WindowsSmackerDecoder? OpenFile(string path, string? decoderDll = null)
    {
        try
        {
            using var file = new FileStream(Netstorm.Assets.PortablePath.Resolve(path), FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length < 4 || file.Length > int.MaxValue) return null;
            byte[] bytes = new byte[(int)file.Length]; file.ReadExactly(bytes); return Open(bytes, decoderDll);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }
    /// <summary>현재 열린 스트림이 필요하며 반납 뒤 DLL 함수에 닿지 않는다.</summary>
    private void RequireOpen() { ObjectDisposedException.ThrowIf(_disposed, this); if (_stream == 0) throw new InvalidOperationException("실제 Smacker 스트림 없음"); }
    /// <summary>첫 Next 전의 초기 미정 영상/PCM을 프레임으로 공개하지 않는다.</summary>
    private void RequireFrame() { RequireOpen(); if (!_valid) throw new InvalidOperationException("Smacker의 해제된 실제 프레임 없음"); }
    /// <summary>실제 최초/다음 해제이며 Last의 출력은 이후 Done에도 유효하다.</summary>
    public SmackerFrameStatus Next()
    {
        RequireOpen(); if (_finished) return SmackerFrameStatus.Done;
        sbyte result = _started ? _api.Next(_stream) : _api.First(_stream);
        if (result is 1 or 2) { _started = _valid = true; if (result == 2) { _finished = true; return SmackerFrameStatus.Last; } return SmackerFrameStatus.More; }
        _finished = true; if (result == 0) return SmackerFrameStatus.Done;
        _valid = false; return SmackerFrameStatus.Error;
    }
    /// <summary>현재 실제0기반 프레임 번호다. 읽기로 해제/시각을 진행하지 않는다.</summary>
    public uint FrameIndex { get { RequireOpen(); CULong frame = default; if (_api.Info(_stream, &frame, null, null) < 0) throw new InvalidOperationException("Smacker 프레임 번호 조회 실패"); return checked((uint)frame.Value); } }
    /// <summary>다음 Next/Dispose까지 유효한 실제 원래 팔레트 인덱스다.</summary>
    public ReadOnlySpan<byte> Pixels { get { RequireFrame(); return Borrow(_api.Video(_stream), checked((int)((ulong)Info.Width * Info.Height))); } }
    /// <summary>같은 프레임의 원래 RGB768BYTE다.</summary>
    public ReadOnlySpan<byte> Palette { get { RequireFrame(); return Borrow(_api.Palette(_stream), 768); } }
    /// <summary>같은 프레임의 원래 PCM이며 없는 트랙은 빈 청크다.</summary>
    public ReadOnlySpan<byte> Audio(uint track)
    {
        RequireFrame(); if (track >= 7) throw new ArgumentOutOfRangeException(nameof(track));
        if (!Info.Audio[(int)track].Exists) return [];
        return Borrow(_api.Audio(_stream, (byte)track), checked((int)_api.AudioSize(_stream, (byte)track).Value));
    }
    /// <summary>상류 DLL의 현재 주소를 복사 없이 빌리되 비영 길이의NULL은 거부한다.</summary>
    private static ReadOnlySpan<byte> Borrow(nint pointer, int length) => pointer == 0 && length != 0 ? throw new InvalidOperationException("Smacker의 실제 출력 포인터 누락") : new((void*)pointer, length);
    /// <summary>유실된 소비자도 스트림→입력→DLL 순서로 반납한다.</summary>
    ~WindowsSmackerDecoder() => Release();
    /// <summary>멱등 반납 뒤 대여 span은 사용하지 않는다. 다른 스트림의 DLL 참조는 유지된다.</summary>
    public void Dispose() { Release(); GC.SuppressFinalize(this); }
    /// <summary>같은 함수표가 살아 있을 때만 현재 C 스트림을 닫는다.</summary>
    private void Release()
    {
        if (_disposed) return; _disposed = true;
        if (_stream != 0) { _api.Close(_stream); _stream = 0; }
        if (_input.IsAllocated) _input.Free(); _api.Dispose();
    }
    /// <summary>실행 중인 OS의 C unsigned long 폭(CULong)과 char8/cdecl 포인터 폭을 그대로 선언한다.</summary>
    private sealed class NativeApi : IDisposable
    {
        /// <summary>이 함수표만 소유하는 명시 DLL 참조다.</summary>
        private nint _module;
        /// <summary>메모리 입력의 C 생성자다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate nint OpenCall(nint input, CULong length);
        /// <summary>현재 C 스트림 반납이다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void CloseCall(nint stream);
        /// <summary>NULL도 가능한 프레임/수/간격의 실제 출력 포인터다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate sbyte InfoCall(nint stream, CULong* frame, CULong* count, double* period);
        /// <summary>실제 폭/높이/세로 모드 출력이다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate sbyte VideoInfoCall(nint stream, CULong* width, CULong* height, byte* scale);
        /// <summary>실제 일곱 PCM 규격 출력이다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate sbyte AudioInfoCall(nint stream, byte* mask, byte* channels, byte* depths, CULong* rates);
        /// <summary>현재 영상/트랙의 활성화 마스크다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate sbyte EnableCall(nint stream, byte mask);
        /// <summary>실제 최초/다음 해제의 char 상태다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate sbyte FrameCall(nint stream);
        /// <summary>현재 DLL 소유 영상/팔레트 포인터다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate nint BufferCall(nint stream);
        /// <summary>현재 트랙 PCM 포인터다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate nint AudioCall(nint stream, byte track);
        /// <summary>현재 트랙 PCM의 바이트 길이다.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate CULong AudioSizeCall(nint stream, byte track);
        /// <summary>입력 생성/반납 함수다.</summary>
        public readonly OpenCall Open; public readonly CloseCall Close;
        /// <summary>전체/영상/오디오의 실제 메타데이터 함수다.</summary>
        public readonly InfoCall Info; public readonly VideoInfoCall VideoInfo; public readonly AudioInfoCall AudioInfo;
        /// <summary>활성화/최초/다음 프레임 함수다.</summary>
        public readonly EnableCall Enable; public readonly FrameCall First, Next;
        /// <summary>현재 영상/팔레트/PCM 버퍼와 크기다.</summary>
        public readonly BufferCall Video, Palette; public readonly AudioCall Audio; public readonly AudioSizeCall AudioSize;
        /// <summary>선택 DLL의 같은 실제 C export를 선언한 형식으로 빌린다.</summary>
        private T Get<T>(string name) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_module, name));
        /// <summary>전체 export를 확인한 함수표다. 부분 생성 실패는 Load가 같은 DLL을 반납한다.</summary>
        private NativeApi(nint module)
        {
            _module = module; Open = Get<OpenCall>("smk_open_memory"); Close = Get<CloseCall>("smk_close");
            Info = Get<InfoCall>("smk_info_all"); VideoInfo = Get<VideoInfoCall>("smk_info_video"); AudioInfo = Get<AudioInfoCall>("smk_info_audio"); Enable = Get<EnableCall>("smk_enable_all");
            First = Get<FrameCall>("smk_first"); Next = Get<FrameCall>("smk_next"); Video = Get<BufferCall>("smk_get_video"); Palette = Get<BufferCall>("smk_get_palette"); Audio = Get<AudioCall>("smk_get_audio"); AudioSize = Get<AudioSizeCall>("smk_get_audio_size");
        }
        /// <summary>절대 경로만 열고 DLL/필수 export 부재는 정상 Open 실패로 구별한다.</summary>
        public static NativeApi? Load(string path)
        {
            if (!NativeLibrary.TryLoad(path, out nint module)) return null;
            try { return new(module); } catch (EntryPointNotFoundException) { NativeLibrary.Free(module); return null; }
            catch { NativeLibrary.Free(module); throw; }
        }
        /// <summary>현재 스트림이 반납된 뒤에만 같은 DLL 참조를 해제한다.</summary>
        public void Dispose() { if (_module == 0) return; NativeLibrary.Free(_module); _module = 0; }
    }
}
