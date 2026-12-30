using Netstorm.Client.Audio;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 IMissionSoundDevice, IMusicFileStore, IMoviePcmOutput 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>미션 음향이 쓰는 효과음·음악 버퍼 장치의 공통 계약이다.</summary>
/// <remarks>2026-12-27 R10-02(2.489)에서 Windows의 DirectSound 장치와 그 밖의 SDL 장치를 바꿔 쓰도록 나눴다.</remarks>
public interface IMissionSoundDevice : IDisposable
{
    /// <summary>마지막 초기화 실패 원인이다. 성공하면 비어 있다.</summary>
    string LastInitializationFailure { get; }
    /// <summary>장치를 연다. 이미 열려 있거나 실패하면 거짓이다.</summary>
    /// <param name="window">게임 창 핸들이다.</param>
    /// <param name="quality">0~3 음질이다.</param>
    bool Initialize(nint window, int quality = 3);
    /// <summary>모든 버퍼와 장치를 반납한다.</summary>
    void Shutdown();
    /// <summary>효과음 재생 훅이다.</summary>
    SoundDeviceHooks Hooks();
    /// <summary>파일 훅에 음악 버퍼 제어를 더한다.</summary>
    /// <param name="files">음악 파일 훅이다.</param>
    MusicChannelHooks BindMusicBuffers(MusicChannelHooks files);
    /// <summary>음악 버퍼 생성·갱신 훅이다.</summary>
    MusicBufferHooks MusicBuffers();
}

/// <summary>열린 음악 파일 저장소의 공통 계약이다.</summary>
/// <remarks>2026-12-27 R10-02(2.489)에서 추가했다.</remarks>
public interface IMusicFileStore : IDisposable
{
    /// <summary>읽기·이동·닫기를 연결한 훅 사본이다.</summary>
    /// <param name="hooks">바탕 훅이다.</param>
    MusicChannelHooks FileHooks(MusicChannelHooks? hooks = null);
    /// <summary>찾기·열기를 연결한 훅이다.</summary>
    /// <param name="resolver">이름 패턴을 실제 경로로 바꾸는 함수다.</param>
    /// <param name="fallback">대체 재생 알림이다.</param>
    MusicOpenHooks OpenHooks(Func<string, bool, string?> resolver, Action<string>? fallback = null);
}

/// <summary>인트로 영상의 PCM 출력 계약이다.</summary>
/// <remarks>2026-12-27 R10-08(2.489)에서 추가했다.</remarks>
public interface IMoviePcmOutput : IDisposable
{
    /// <summary>지금까지 넣은 바이트 수다.</summary>
    ulong SubmittedBytes { get; }
    /// <summary>실제 장치가 하나라도 열렸는지다.</summary>
    bool Ready { get; }
    /// <summary>아직 재생하지 않은 묶음 수다.</summary>
    int PendingBlocks { get; }
    /// <summary>파일에 있는 트랙의 장치를 미리 연다.</summary>
    /// <param name="formats">일곱 트랙의 형식이다.</param>
    void Prepare(IReadOnlyList<SmackerAudioInfo> formats);
    /// <summary>한 트랙에 PCM을 넣는다.</summary>
    /// <param name="index">트랙 번호다.</param>
    /// <param name="format">트랙 형식이다.</param>
    /// <param name="pcm">표본이다.</param>
    /// <param name="mediaSeconds">첫 표본의 영상 시각이다.</param>
    void Submit(uint index, SmackerAudioInfo format, ReadOnlySpan<byte> pcm, double mediaSeconds);
    /// <summary>장치가 재생한 영상 시각이다. 알 수 없으면 null이다.</summary>
    double? ElapsedSeconds();
    /// <summary>재생을 멈추고 장치를 닫는다.</summary>
    void Stop();
}
