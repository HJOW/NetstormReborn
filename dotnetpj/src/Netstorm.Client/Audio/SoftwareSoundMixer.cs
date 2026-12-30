using System.Buffers.Binary;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 SoftwareSoundMixer, Voice 형식이 있다.
namespace Netstorm.Client.Audio;

/// <summary>DirectSound 보조 버퍼의 재생·반복·음량·좌우·위치를 소프트웨어로 섞는 장치다.</summary>
/// <remarks>출력은 16비트 스테레오다. 사용법: 버퍼를 만들고 소리 장치의 콜백에서 <see cref="Mix"/>를 부른다.
/// 2026-12-27 R10-02(2.489)에서 DirectSound가 없는 운영체제용으로 추가했다.</remarks>
public sealed class SoftwareSoundMixer
{
    /// <summary>한 보조 버퍼의 표본과 재생 상태다. 표본 배열은 복제본끼리 공유한다.</summary>
    /// <remarks>필드는 믹서의 잠금 안에서만 바꾼다.</remarks>
    public sealed class Voice
    {
        /// <summary>PCM 표본이다. 음악은 같은 배열에 이어 쓴다.</summary>
        public required byte[] Data { get; init; }
        /// <summary>채널 수다(1 또는 2).</summary>
        public required int Channels { get; init; }
        /// <summary>표본 비트 수다(8 또는 16).</summary>
        public required int Bits { get; init; }
        /// <summary>초당 표본 수다.</summary>
        public required int Rate { get; init; }
        /// <summary>한 프레임의 바이트 수다.</summary>
        public int Align => Channels * Bits / 8;
        /// <summary>전체 프레임 수다.</summary>
        public int Frames => Data.Length / Align;
        /// <summary>다음에 섞을 프레임 위치다.</summary>
        internal double Position;
        /// <summary>재생 중인지와 반복 재생인지다.</summary>
        internal bool Playing, Looping;
        /// <summary>1/100 데시벨 단위의 음량과 좌우 값이다.</summary>
        internal int Volume, Pan;
    }

    /// <summary>출력의 초당 표본 수다.</summary>
    public int OutputRate { get; }
    /// <summary>게임 스레드와 소리 콜백 사이의 잠금이다.</summary>
    private readonly object _gate = new();
    /// <summary>현재 등록된 버퍼다.</summary>
    private readonly List<Voice> _voices = [];
    /// <summary>한 번에 섞는 임시 합이다. 스테레오 순서다.</summary>
    private float[] _sum = [];

    /// <summary>출력 속도를 정해 믹서를 만든다.</summary>
    /// <param name="outputRate">초당 표본 수다.</param>
    public SoftwareSoundMixer(int outputRate) { ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputRate); OutputRate = outputRate; }

    /// <summary>형식과 표본 배열로 정지 상태의 버퍼를 등록한다.</summary>
    /// <param name="format">WAVEFORMATEX 18바이트다.</param>
    /// <param name="data">빌릴 표본 배열이다.</param>
    /// <returns>버퍼다. 8·16비트 PCM 1·2채널이 아니면 null이다.</returns>
    public Voice? Create(ReadOnlySpan<byte> format, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (format.Length < 16 || BinaryPrimitives.ReadUInt16LittleEndian(format) != 1) return null;
        int channels = BinaryPrimitives.ReadUInt16LittleEndian(format[2..]), bits = BinaryPrimitives.ReadUInt16LittleEndian(format[14..]);
        uint rate = BinaryPrimitives.ReadUInt32LittleEndian(format[4..]);
        if (channels is not (1 or 2) || bits is not (8 or 16) || rate is < 100 or > 200000 || data.Length < channels * bits / 8) return null;
        var voice = new Voice { Data = data, Channels = channels, Bits = bits, Rate = (int)rate };
        lock (_gate) _voices.Add(voice);
        return voice;
    }

    /// <summary>같은 표본을 공유하고 음량·좌우를 이어받은 정지 상태의 복제본을 등록한다.</summary>
    /// <param name="source">복제할 버퍼다.</param>
    /// <returns>복제본이다.</returns>
    public Voice Duplicate(Voice source)
    {
        lock (_gate)
        {
            var copy = new Voice { Data = source.Data, Channels = source.Channels, Bits = source.Bits, Rate = source.Rate, Volume = source.Volume, Pan = source.Pan };
            _voices.Add(copy);
            return copy;
        }
    }

    /// <summary>버퍼를 멈추고 등록을 지운다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    public void Release(Voice voice) { lock (_gate) { voice.Playing = false; _voices.Remove(voice); } }
    /// <summary>현재 위치부터 재생한다. 이미 재생 중이면 반복 여부만 바꾼다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    /// <param name="loop">반복 여부다.</param>
    public void Play(Voice voice, bool loop) { lock (_gate) { voice.Playing = true; voice.Looping = loop; } }
    /// <summary>위치를 유지한 채 멈춘다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    public void Stop(Voice voice) { lock (_gate) voice.Playing = false; }
    /// <summary>재생 위치를 바이트 단위로 옮긴다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    /// <param name="bytes">버퍼 안의 바이트 위치다. 범위를 넘으면 처음이다.</param>
    public void SetPosition(Voice voice, uint bytes) { lock (_gate) voice.Position = bytes < voice.Data.Length ? bytes / (uint)voice.Align : 0; }
    /// <summary>음량을 1/100 데시벨 단위로 정한다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    /// <param name="value">-10000~0이다.</param>
    /// <returns>범위 안이면 참이다.</returns>
    public bool SetVolume(Voice voice, int value) { if (value is < -10000 or > 0) return false; lock (_gate) voice.Volume = value; return true; }
    /// <summary>좌우 값을 1/100 데시벨 단위로 정한다. 음수는 왼쪽이다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    /// <param name="value">-10000~10000이다.</param>
    /// <returns>범위 안이면 참이다.</returns>
    public bool SetPan(Voice voice, int value) { if (value is < -10000 or > 10000) return false; lock (_gate) voice.Pan = value; return true; }
    /// <summary>DirectSound 상태 비트다. 재생은 1, 반복 재생은 5다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    public uint Status(Voice voice) { lock (_gate) return voice.Playing ? voice.Looping ? 5u : 1u : 0u; }
    /// <summary>재생 위치와 안전하게 쓸 수 있는 위치를 바이트로 돌려준다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    /// <returns>재생 위치와 쓰기 위치다. 재생 중이면 쓰기 위치가 20밀리초 앞선다.</returns>
    public (uint Play, uint Write) Cursor(Voice voice)
    {
        lock (_gate)
        {
            int frame = Math.Min((int)voice.Position, voice.Frames - 1), write = voice.Playing ? (frame + voice.Rate / 50) % voice.Frames : frame;
            return ((uint)(frame * voice.Align), (uint)(write * voice.Align));
        }
    }

    /// <summary>1/100 데시벨을 배율로 바꾼다. 최솟값은 무음이다.</summary>
    /// <param name="value">0 이하의 값이다.</param>
    private static float Gain(int value) => value <= -10000 ? 0f : MathF.Pow(10f, value / 2000f);

    /// <summary>한 표본을 -1~1로 읽는다.</summary>
    /// <param name="voice">대상 버퍼다.</param>
    /// <param name="frame">프레임 번호다.</param>
    /// <param name="channel">채널 번호다.</param>
    private static float Sample(Voice voice, int frame, int channel)
    {
        int offset = frame * voice.Align + channel * voice.Bits / 8;
        return voice.Bits == 8 ? (voice.Data[offset] - 128) / 128f : BinaryPrimitives.ReadInt16LittleEndian(voice.Data.AsSpan(offset)) / 32768f;
    }

    /// <summary>재생 중인 버퍼를 모두 섞어 출력 구간을 채우고 위치를 옮긴다.</summary>
    /// <param name="output">왼쪽·오른쪽이 번갈아 놓이는 16비트 출력이다.</param>
    public void Mix(Span<short> output)
    {
        int frames = output.Length / 2;
        lock (_gate)
        {
            if (_sum.Length < frames * 2) _sum = new float[frames * 2];
            Array.Clear(_sum, 0, frames * 2);
            // 버퍼마다 출력 속도에 맞춰 두 표본 사이를 직선으로 잇는다.
            foreach (Voice voice in _voices)
            {
                if (!voice.Playing) continue;
                float volume = Gain(voice.Volume), left = volume * Gain(Math.Min(0, -voice.Pan)), right = volume * Gain(Math.Min(0, voice.Pan));
                double step = (double)voice.Rate / OutputRate; int length = voice.Frames, last = voice.Channels - 1;
                // 출력 프레임마다 음성의 현재 위치 표본을 섞고, 반복이 아니면 끝에서 재생을 멈춘다.
                for (int index = 0; index < frames; index++)
                {
                    if (voice.Position >= length)
                    {
                        if (!voice.Looping) { voice.Playing = false; voice.Position = 0; break; }
                        voice.Position %= length;
                    }
                    int frame = (int)voice.Position, next = frame + 1 < length ? frame + 1 : voice.Looping ? 0 : frame;
                    float blend = (float)(voice.Position - frame);
                    float a = Sample(voice, frame, 0), b = Sample(voice, frame, last);
                    a += (Sample(voice, next, 0) - a) * blend; b += (Sample(voice, next, last) - b) * blend;
                    _sum[index * 2] += a * left; _sum[index * 2 + 1] += b * right;
                    voice.Position += step;
                }
            }
            // 합이 범위를 넘으면 끝값으로 자른다.
            for (int index = 0; index < frames * 2; index++) output[index] = (short)Math.Clamp(_sum[index] * 32768f, -32768f, 32767f);
        }
    }
}
