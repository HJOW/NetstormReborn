using System.Runtime.InteropServices;

// 원래 PCM 표본·채널·속도를 바꾸지 않고 별도 waveOut 장치에 제출한다.
namespace Netstorm.Client.Host;

/// <summary>MoviePcmOutput.cpp의 고정 WAVEHDR/청크·일곱 장치·실제 재생 커서 수명이다.</summary>
public sealed unsafe class WindowsMoviePcmOutput : IMoviePcmOutput
{
    /// <summary>원래 PCM의 한 비동기 청크와 OS가 보유하는 고정 헤더다.</summary>
    private sealed class Block : IDisposable
    {
        /// <summary>OS가 참조하는 PCM/헤더 주소다.</summary>
        public nint Bytes, Header;
        /// <summary>실제 헤더가 가리키는 복사 사본을 만들며 검사 음소거도 사본에만 적용한다.</summary>
        public Block(ReadOnlySpan<byte> pcm, bool mute, byte bits)
        {
            try
            {
                Bytes = Marshal.AllocHGlobal(pcm.Length); Header = Marshal.AllocHGlobal(sizeof(WaveHeader));
                var bytes = new Span<byte>((void*)Bytes, pcm.Length); pcm.CopyTo(bytes); if (mute) bytes.Fill(bits == 8 ? (byte)128 : (byte)0);
                *(WaveHeader*)Header = new() { Data = Bytes, Length = (uint)pcm.Length };
            }
            catch { Dispose(); throw; }
        }
        /// <summary>네이티브 장치가 현재 갱신한 flags다.</summary>
        public uint Flags => ((WaveHeader*)Header)->Flags;
        /// <summary>Reset/Unprepare 뒤에만 고정 헤더와 PCM을 반납한다.</summary>
        public void Dispose() { if (Header != 0) { Marshal.FreeHGlobal(Header); Header = 0; } if (Bytes != 0) { Marshal.FreeHGlobal(Bytes); Bytes = 0; } }
    }
    /// <summary>한 원래 트랙의 실제 장치·실패·첫 제출 시각과 소유 청크다.</summary>
    private sealed class Track
    {
        /// <summary>현재 열린 HWAVEOUT다.</summary>
        public nint Device;
        /// <summary>실패한 장치를 재시도/시계 성공으로 세지 않는다.</summary>
        public bool Failed, Submitted;
        /// <summary>장치 표본0에 대응하는 실제 영상 시각이다.</summary>
        public double MediaOrigin;
        /// <summary>원래 표본/바이트 속도다.</summary>
        public uint Rate, BytesPerSecond;
        /// <summary>OS가 보유 중인 고정 헤더/청크의 제출 순서다.</summary>
        public readonly Queue<Block> Blocks = new();
    }
    /// <summary>생성 시 선택한 PCM 허용/사본 음소거다.</summary>
    private readonly bool _enabled, _mute;
    /// <summary>원래 일곱 트랙과 최종 반납 여부다.</summary>
    private readonly Track[] _tracks = Enumerable.Range(0, 7).Select(_ => new Track()).ToArray();
    /// <summary>현재 소유자 반납 여부다.</summary>
    private bool _disposed;
    /// <summary>실제 waveOutWrite가 수락한 누적BYTE다.</summary>
    public ulong SubmittedBytes { get; private set; }
    /// <summary>실패하지 않은 실제 열린 장치가 하나 이상 있어야true다.</summary>
    public bool Ready => _tracks.Any(track => track.Device != 0 && !track.Failed);
    /// <summary>OS가 아직 보유 중인 청크 수다. 조회로 반납을 앞당기지 않는다.</summary>
    public int PendingBlocks => _tracks.Sum(track => track.Blocks.Count);
    /// <summary>생성만으로 장치를 열지 않는다.</summary>
    public WindowsMoviePcmOutput(bool enabled, bool mute = false) { _enabled = enabled; _mute = mute; }
    /// <summary>유실된 소유자도 OS의 청크 반환을 먼저 요구한다.</summary>
    ~WindowsMoviePcmOutput() => Stop();
    /// <summary>현재 실제 MMRESULT를 원인과 함께 같은 게임 로그에 남긴다.</summary>
    private static void Log(string action, uint result) => ErrorLog.Note($"영상 PCM {action} 실패: {result}");
    /// <summary>원래 규격으로 공유 장치를 열며 실패한 트랙은 반복 열지 않는다.</summary>
    private void Open(Track track, SmackerAudioInfo format)
    {
        if (!_enabled || !format.Exists || track.Device != 0 || track.Failed) return;
        var wave = new WaveFormat { Tag = 1, Channels = format.Channels, Rate = format.SampleRate, Bits = format.BitsPerSample, Align = unchecked((ushort)(format.Channels * format.BitsPerSample / 8)) }; wave.BytesPerSecond = unchecked(wave.Rate * wave.Align);
        uint result = WaveOutOpen(out nint handle, uint.MaxValue, ref wave, 0, 0, 0);
        if (result != 0) { track.Failed = true; Log("장치 열기", result); return; }
        track.Device = handle; track.Rate = wave.Rate; track.BytesPerSecond = wave.BytesPerSecond;
    }
    /// <summary>시작 전 존재하는 일곱 실제 트랙을 순서대로 준비한다.</summary>
    public void Prepare(IReadOnlyList<SmackerAudioInfo> formats)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); if (formats.Count != 7) throw new ArgumentException("원래 PCM 일곱 트랙 필요", nameof(formats));
        // 파일에 있는 원래 트랙만 실제 장치를 연다.
        for (int index = 0; index < 7; index++) Open(_tracks[index], formats[index]);
    }
    /// <summary>완료한 앞 청크만 같은 실제 장치가 헤더를 반환한 뒤 반납한다.</summary>
    private static void Reap(Track track)
    {
        // WHDR_DONE은 OS가 보유권을 돌려준 현재 헤더에서 읽는다.
        while (track.Blocks.TryPeek(out var block) && (block.Flags & 1) != 0)
        {
            if (WaveOutUnprepareHeader(track.Device, block.Header, (uint)sizeof(WaveHeader)) != 0) break;
            track.Blocks.Dequeue().Dispose();
        }
    }
    /// <summary>첫 수락 청크의 영상 시각을 실제 커서0과 대응시키고 원본 PCM을 비동기 제출한다.</summary>
    public void Submit(uint index, SmackerAudioInfo format, ReadOnlySpan<byte> pcm, double mediaSeconds)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); if (index >= 7) throw new ArgumentOutOfRangeException(nameof(index));
        if (!_enabled || pcm.IsEmpty || !format.Exists) return; Track track = _tracks[index]; if (track.Failed) return; Open(track, format); if (track.Device == 0) return;
        Reap(track); var block = new Block(pcm, _mute, format.BitsPerSample);
        uint result = WaveOutPrepareHeader(track.Device, block.Header, (uint)sizeof(WaveHeader));
        if (result != 0) { track.Failed = true; block.Dispose(); Log("버퍼 준비", result); return; }
        result = WaveOutWrite(track.Device, block.Header, (uint)sizeof(WaveHeader));
        if (result != 0) { WaveOutUnprepareHeader(track.Device, block.Header, (uint)sizeof(WaveHeader)); track.Failed = true; block.Dispose(); Log("제출", result); return; }
        if (!track.Submitted) { track.MediaOrigin = mediaSeconds; track.Submitted = true; } SubmittedBytes += (uint)pcm.Length; track.Blocks.Enqueue(block);
    }
    /// <summary>예상 시간이 아닌 실제 소비 표본/바이트 커서의 초다. 장치 부재/조회 실패는null이다.</summary>
    public double? ElapsedSeconds()
    {
        // 첫 제출이 성공한 실제 트랙의 현재 장치 커서를 선택한다.
        foreach (Track track in _tracks)
        {
            if (track.Device == 0 || track.Failed || !track.Submitted) continue;
            var position = new WaveTime { Type = 2 }; if (WaveOutGetPosition(track.Device, ref position, (uint)sizeof(WaveTime)) != 0) continue;
            if (position.Type == 2 && track.Rate != 0) return track.MediaOrigin + (double)position.Value / track.Rate;
            if (position.Type == 1) return track.MediaOrigin + position.Value / 1000.0;
            if (position.Type == 4 && track.BytesPerSecond != 0) return track.MediaOrigin + (double)position.Value / track.BytesPerSecond;
        }
        return null;
    }
    /// <summary>Reset→모든 준비 헤더 반환→메모리→장치 순서로 각 트랙을 닫는다.</summary>
    public void Stop()
    {
        // 원래 일곱 장치만 닫고 다른 효과음/시스템 음량은 변경하지 않는다.
        foreach (Track track in _tracks)
        {
            if (track.Device == 0) continue; WaveOutReset(track.Device);
            // OS가 모든 청크를 돌려준 뒤 준비 헤더와 실제 고정 메모리를 반납한다.
            while (track.Blocks.TryDequeue(out var block)) { if ((block.Flags & 2) != 0) WaveOutUnprepareHeader(track.Device, block.Header, (uint)sizeof(WaveHeader)); block.Dispose(); }
            WaveOutClose(track.Device); track.Device = 0;
        }
    }
    /// <summary>현재 실제 출력만 멱등 반납한다.</summary>
    public void Dispose() { if (_disposed) return; Stop(); _disposed = true; GC.SuppressFinalize(this); }
    /// <summary>Windows WAVEFORMATEX의18BYTE PCM 규격이다.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        /// <summary>PCM 태그와 원래 채널 수다.</summary>
        public ushort Tag, Channels;
        /// <summary>표본/바이트 속도다.</summary>
        public uint Rate, BytesPerSecond;
        /// <summary>표본 정렬·폭과 확장 길이0이다.</summary>
        public ushort Align, Bits, Extra;
    }
    /// <summary>Windows WAVEHDR의 현재 포인터 폭/고정 헤더다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        /// <summary>실제 PCM 주소다.</summary>
        public nint Data;
        /// <summary>현재 청크/기록 길이다.</summary>
        public uint Length, Recorded;
        /// <summary>원문 사용자 포인터0이다.</summary>
        public nuint User;
        /// <summary>OS가 갱신하는 flags와 반복0이다.</summary>
        public uint Flags, Loops;
        /// <summary>OS의 연결/예약 포인터다.</summary>
        public nint Next; public nuint Reserved;
    }
    /// <summary>Windows MMTIME의12BYTE 공용체다.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 12)]
    private struct WaveTime
    {
        /// <summary>요청/반환 커서 형식이다.</summary>
        [FieldOffset(0)] public uint Type;
        /// <summary>표본/밀리초/바이트의 원래 DWORD다.</summary>
        [FieldOffset(4)] public uint Value;
    }
    /// <summary>공유 실제 PCM 출력 장치를 연다.</summary>
    [DllImport("winmm.dll", EntryPoint = "waveOutOpen")] private static extern uint WaveOutOpen(out nint device, uint id, ref WaveFormat format, nint callback, nint instance, uint flags);
    /// <summary>같은 고정 헤더를 OS 출력에 준비한다.</summary>
    [DllImport("winmm.dll", EntryPoint = "waveOutPrepareHeader")] private static extern uint WaveOutPrepareHeader(nint device, nint header, uint size);
    /// <summary>같은 준비 헤더를 비동기 제출한다.</summary>
    [DllImport("winmm.dll", EntryPoint = "waveOutWrite")] private static extern uint WaveOutWrite(nint device, nint header, uint size);
    /// <summary>반환된 같은 헤더의 OS 준비를 해제한다.</summary>
    [DllImport("winmm.dll", EntryPoint = "waveOutUnprepareHeader")] private static extern uint WaveOutUnprepareHeader(nint device, nint header, uint size);
    /// <summary>현재 실제 재생 커서를 조회한다.</summary>
    [DllImport("winmm.dll", EntryPoint = "waveOutGetPosition")] private static extern uint WaveOutGetPosition(nint device, ref WaveTime position, uint size);
    /// <summary>예약된 모든 청크의 반환을 요구한다.</summary>
    [DllImport("winmm.dll", EntryPoint = "waveOutReset")] private static extern uint WaveOutReset(nint device);
    /// <summary>청크 반납 뒤 같은 실제 장치를 닫는다.</summary>
    [DllImport("winmm.dll", EntryPoint = "waveOutClose")] private static extern uint WaveOutClose(nint device);
}
