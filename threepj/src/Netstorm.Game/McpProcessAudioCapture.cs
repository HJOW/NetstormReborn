using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using Netstorm.Client.Automation;

// 4차 MCP 녹화의 게임 소리 캡처다. Windows 10 2004(19041) 이상의 프로세스 단위 WASAPI 루프백으로 게임 프로세스 트리의 소리만 WAV로 받는다
// (cpppj platform/AudioLoopback.cpp의 ProcessAudioCapture와 같은 형식·무음 보충·통계). (2026-12-24 DN 2.426 DN-MCP-02에서 추가)
namespace Netstorm.Client.Host;

/// <summary>프로세스 루프백 캡처 하나다. 사용법은 <see cref="Start"/>로 WAV 녹음을 시작하고 <see cref="Stop"/>으로 마무리·통계를 받는다.</summary>
/// <remarks>2026-12-24 DN 2.426에서 추가했다. 캡처는 별도 MTA 스레드가 이벤트 콜백으로 패킷을 비운다.</remarks>
[SupportedOSPlatform("windows")]
public sealed class McpProcessAudioCapture : IMcpAudioCapture
{
    /// <summary>녹음 주파수(Hz)다.</summary>
    private const int SampleRate = 44100;
    /// <summary>채널 수다.</summary>
    private const short Channels = 2;
    /// <summary>표본 비트 수다.</summary>
    private const short Bits = 16;
    /// <summary>프레임 하나의 바이트 수다.</summary>
    private const int BlockAlign = Channels * Bits / 8;
    /// <summary>한 번에 채울 무음 상한(1시간)이다.</summary>
    private const long MaxSilence = (long)SampleRate * 3600;
    /// <summary>캡처 스레드다.</summary>
    private Thread? _thread;
    /// <summary>중지 신호다.</summary>
    private readonly ManualResetEvent _stop = new(false);
    /// <summary>초기화 결과 신호다.</summary>
    private readonly ManualResetEvent _ready = new(false);
    /// <summary>초기화 성공 여부다.</summary>
    private bool _started;
    /// <summary>초기화 실패 이유다.</summary>
    private string _error = "";
    /// <summary>스레드 종료 뒤 읽는 통계다.</summary>
    private long _frames, _silence, _nonZero;

    /// <summary>현재 프로세스 트리의 출력을 WAV에 녹음한다. 실패하면 false와 이유다.</summary>
    /// <param name="wavPath">출력 WAV 경로다.</param>
    /// <param name="error">실패 이유다.</param>
    public bool Start(string wavPath, out string error)
    {
        if (_thread is not null) { error = "이미 녹음 중"; return false; }
        int processId = Environment.ProcessId;
        _thread = new Thread(() => Run(processId, wavPath)) { IsBackground = true, Name = "netstorm-mcp-audio" }; _thread.SetApartmentState(ApartmentState.MTA); _thread.Start();
        bool signalled = _ready.WaitOne(15000);
        if (!signalled || !_started) { error = signalled ? _error : "오디오 캡처 준비 시간 초과"; _stop.Set(); _thread.Join(); _thread = null; return false; }
        error = ""; return true;
    }

    /// <summary>캡처를 멈추고 WAV 머리를 마무리한 뒤 통계(seconds·frames·silence_frames·non_zero_frames·sample_rate)를 돌려준다.</summary>
    public JsonObject Stop()
    {
        if (_thread is null) return [];
        _stop.Set(); _thread.Join(); _thread = null;
        return new JsonObject { ["seconds"] = (double)_frames / SampleRate, ["frames"] = _frames, ["silence_frames"] = _silence, ["non_zero_frames"] = _nonZero, ["sample_rate"] = SampleRate };
    }

    /// <summary>현재 성능 계수기를 100ns 단위로 읽는다(GetBuffer의 QPC와 같은 단위).</summary>
    private static long Qpc100ns() => (long)(Stopwatch.GetTimestamp() * (10_000_000.0 / Stopwatch.Frequency));

    /// <summary>44바이트 PCM WAV 머리를 쓴다.</summary>
    private static void WriteHeader(BinaryWriter writer, uint dataBytes)
    {
        writer.Write("RIFF"u8); writer.Write(36 + dataBytes); writer.Write("WAVEfmt "u8); writer.Write(16); writer.Write((short)1); writer.Write(Channels); writer.Write(SampleRate);
        writer.Write(SampleRate * BlockAlign); writer.Write((short)BlockAlign); writer.Write(Bits); writer.Write("data"u8); writer.Write(dataBytes);
    }

    /// <summary>캡처 스레드 본문이다. 활성화·초기화 실패는 이유를 알리고 끝낸다.</summary>
    private void Run(int processId, string path)
    {
        IAudioClient? client = null; IAudioCaptureClient? capture = null; FileStream? file = null; BinaryWriter? writer = null; var bufferEvent = new AutoResetEvent(false); nint parameters = 0, variant = 0;
        try
        {
            // AUDIOCLIENT_ACTIVATION_PARAMS(프로세스 루프백, 대상 트리 포함)와 VT_BLOB PROPVARIANT를 만든다.
            parameters = Marshal.AllocHGlobal(12); Marshal.WriteInt32(parameters, 0, 1); Marshal.WriteInt32(parameters, 4, processId); Marshal.WriteInt32(parameters, 8, 0);
            // PROPVARIANT 메모리 24바이트를 0으로 채우고 활성화 인수를 넣는다.
            variant = Marshal.AllocHGlobal(24); for (int i = 0; i < 24; i += 4) Marshal.WriteInt32(variant, i, 0); Marshal.WriteInt16(variant, 0, 65); Marshal.WriteInt32(variant, 8, 12); Marshal.WriteIntPtr(variant, 16, parameters);
            var handler = new ActivationHandler(); Guid audioClient = typeof(IAudioClient).GUID;
            int hr = ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref audioClient, variant, handler, out IActivateAudioInterfaceAsyncOperation operation);
            if (hr < 0 || !handler.Done.WaitOne(5000) || handler.Client is null) { _error = $"프로세스 루프백 활성화 실패(Windows 10 2004 이상 필요) hr=0x{(hr < 0 ? hr : handler.Result):x8}"; return; }
            GC.KeepAlive(operation); client = handler.Client;
            var format = new WaveFormat { FormatTag = 1, Channels = Channels, SamplesPerSec = SampleRate, AvgBytesPerSec = SampleRate * BlockAlign, BlockAlign = BlockAlign, BitsPerSample = Bits, Size = 0 };
            hr = client.Initialize(0, 0x20000u | 0x40000u | 0x80000000u | 0x08000000u, 0, 0, ref format, 0);
            if (hr < 0) { _error = $"오디오 클라이언트 초기화 실패 hr=0x{hr:x8}"; return; }
            if (client.SetEventHandle(bufferEvent.SafeWaitHandle.DangerousGetHandle()) < 0) { _error = "오디오 이벤트 설정 실패"; return; }
            Guid captureId = typeof(IAudioCaptureClient).GUID;
            if (client.GetService(ref captureId, out object service) < 0) { _error = "캡처 서비스 조회 실패"; return; }
            capture = (IAudioCaptureClient)service;
            file = new FileStream(path, FileMode.Create, FileAccess.ReadWrite); writer = new BinaryWriter(file); WriteHeader(writer, 0);
            if (client.Start() < 0) { _error = "오디오 캡처 시작 실패"; return; }
            long start = Qpc100ns(); _started = true; _ready.Set();
            long written = 0, silence = 0, nonZero = 0; byte[] zeros = new byte[4096 * BlockAlign];
            // 무음 프레임을 채워 시간축을 맞춘다.
            // 시간축에 맞추려고 지정한 프레임 수만큼 무음을 쓴다.
            void Pad(long frames) { frames = Math.Min(frames, MaxSilence); while (frames > 0) { int step = (int)Math.Min(frames, 4096); writer!.Write(zeros, 0, step * BlockAlign); frames -= step; written += step; silence += step; } }
            WaitHandle[] waits = [_stop, bufferEvent]; bool stop = false;
            // 중지 신호까지 패킷을 받아 쓴다.
            while (!stop)
            {
                stop = WaitHandle.WaitAny(waits, 200) == 0;
                // 쌓인 패킷을 모두 비운다.
                while (capture.GetNextPacketSize(out uint packet) >= 0 && packet != 0)
                {
                    if (capture.GetBuffer(out nint data, out uint frames, out uint flags, out ulong _, out ulong qpc) < 0) break;
                    long expected = (long)qpc > start ? ((long)qpc - start) * SampleRate / 10_000_000 : 0; // 패킷 시작이 있어야 할 프레임 번호다.
                    if (expected > written + SampleRate / 50) Pad(expected - written); // 20ms 넘는 공백은 무음으로 보충한다.
                    byte[] bytes = new byte[frames * BlockAlign];
                    if ((flags & 2) != 0) silence += frames;
                    else
                    {
                        Marshal.Copy(data, bytes, 0, bytes.Length);
                        // 프레임마다 소리가 있는지 센다.
                        for (int frame = 0; frame < frames; frame++) if (BitConverter.ToInt16(bytes, frame * 4) != 0 || BitConverter.ToInt16(bytes, frame * 4 + 2) != 0) nonZero++;
                    }
                    writer.Write(bytes); written += frames; capture.ReleaseBuffer(frames);
                }
            }
            long total = (Qpc100ns() - start) * SampleRate / 10_000_000; if (total > written) Pad(total - written); // 전체 경과에 맞춰 끝을 무음으로 채운다.
            _frames = written; _silence = silence; _nonZero = nonZero; client.Stop();
        }
        catch (Exception error) { _error = "오디오 캡처 오류: " + error.Message; }
        finally
        {
            if (writer is not null) { writer.Flush(); file!.Seek(0, SeekOrigin.Begin); WriteHeader(writer, (uint)Math.Min(_frames * BlockAlign, 0xffffffffL - 64)); writer.Dispose(); }
            if (capture is not null) Marshal.ReleaseComObject(capture); if (client is not null) Marshal.ReleaseComObject(client);
            if (parameters != 0) Marshal.FreeHGlobal(parameters); if (variant != 0) Marshal.FreeHGlobal(variant); bufferEvent.Dispose();
            if (!_started) _ready.Set();
        }
    }

    /// <summary>Mmdevapi 비동기 활성화 진입점이다.</summary>
    [DllImport("Mmdevapi.dll", ExactSpelling = true, PreserveSig = true)]
    private static extern int ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string deviceInterfacePath, ref Guid riid, nint activationParams, IActivateAudioInterfaceCompletionHandler completionHandler, out IActivateAudioInterfaceAsyncOperation operation);

    /// <summary>WAVEFORMATEX다.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    public struct WaveFormat
    {
        /// <summary>형식 태그(1=PCM)다.</summary>
        public short FormatTag;
        /// <summary>채널 수다.</summary>
        public short Channels;
        /// <summary>표본 주파수다.</summary>
        public int SamplesPerSec;
        /// <summary>초당 바이트다.</summary>
        public int AvgBytesPerSec;
        /// <summary>블록 정렬이다.</summary>
        public short BlockAlign;
        /// <summary>표본 비트다.</summary>
        public short BitsPerSample;
        /// <summary>추가 크기다.</summary>
        public short Size;
    }

    /// <summary>활성화 완료 콜백이다. .NET CCW는 자유 스레드라 IAgileObject 요구를 만족한다. COM 노출을 위해 공개 중첩 형식이다.</summary>
    [ComVisible(true)]
    public sealed class ActivationHandler : IActivateAudioInterfaceCompletionHandler
    {
        /// <summary>완료 신호다.</summary>
        public ManualResetEvent Done { get; } = new(false);
        /// <summary>활성화한 클라이언트다.</summary>
        public IAudioClient? Client { get; private set; }
        /// <summary>활성화 결과다.</summary>
        public int Result { get; private set; }
        /// <summary>활성화 결과를 받아 IAudioClient를 꺼낸다.</summary>
        public int ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation)
        {
            try { operation.GetActivateResult(out int result, out object? unknown); Result = result; if (result >= 0 && unknown is IAudioClient audio) Client = audio; }
            catch (Exception error) { Result = error.HResult; }
            finally { Done.Set(); }
            return 0;
        }
    }

    /// <summary>IActivateAudioInterfaceCompletionHandler다.</summary>
    [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IActivateAudioInterfaceCompletionHandler
    {
        /// <summary>활성화 완료 통지다.</summary>
        [PreserveSig] int ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation);
    }

    /// <summary>IActivateAudioInterfaceAsyncOperation이다.</summary>
    [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IActivateAudioInterfaceAsyncOperation
    {
        /// <summary>활성화 결과와 인터페이스다.</summary>
        void GetActivateResult(out int activateResult, [MarshalAs(UnmanagedType.IUnknown)] out object? activatedInterface);
    }

    /// <summary>IAudioClient(필요한 앞쪽 메서드 순서 그대로)다.</summary>
    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioClient
    {
        /// <summary>스트림 초기화다.</summary>
        [PreserveSig] int Initialize(int shareMode, uint streamFlags, long bufferDuration, long periodicity, ref WaveFormat format, nint sessionGuid);
        /// <summary>버퍼 크기다.</summary>
        [PreserveSig] int GetBufferSize(out uint frames);
        /// <summary>지연이다.</summary>
        [PreserveSig] int GetStreamLatency(out long latency);
        /// <summary>현재 패딩이다.</summary>
        [PreserveSig] int GetCurrentPadding(out uint padding);
        /// <summary>형식 지원 여부다.</summary>
        [PreserveSig] int IsFormatSupported(int shareMode, nint format, out nint closest);
        /// <summary>혼합 형식이다.</summary>
        [PreserveSig] int GetMixFormat(out nint format);
        /// <summary>장치 주기다.</summary>
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        /// <summary>시작이다.</summary>
        [PreserveSig] int Start();
        /// <summary>정지다.</summary>
        [PreserveSig] int Stop();
        /// <summary>재설정이다.</summary>
        [PreserveSig] int Reset();
        /// <summary>이벤트 핸들 설정이다.</summary>
        [PreserveSig] int SetEventHandle(nint eventHandle);
        /// <summary>서비스 조회다.</summary>
        [PreserveSig] int GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    /// <summary>IAudioCaptureClient다.</summary>
    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioCaptureClient
    {
        /// <summary>다음 패킷을 빌린다.</summary>
        [PreserveSig] int GetBuffer(out nint data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
        /// <summary>빌린 패킷을 반납한다.</summary>
        [PreserveSig] int ReleaseBuffer(uint frames);
        /// <summary>다음 패킷 크기다.</summary>
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }
}
