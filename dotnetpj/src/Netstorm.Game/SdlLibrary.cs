using System.Runtime.InteropServices;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 SdlLibrary, WindowAction, Pointer 등 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>MonoGame DesktopGL이 이미 쓰는 SDL2에서 함수를 빌린다. 운영체제별 파일 이름 차이를 한곳에 둔다.</summary>
/// <remarks>2026-12-27 R10-10(2.489)에서 Linux용 창·소리 장치가 함께 쓰도록 추가했다. 적재한 핸들은 프로세스가 끝날 때까지 둔다.</remarks>
public static class SdlLibrary
{
    /// <summary>SDL이 돌려주는 X11 창 종류 번호다.</summary>
    public const int X11 = 2;
    /// <summary>처음 쓸 때 한 번 적재한 핸들이다.</summary>
    private static readonly Lazy<nint> Loaded = new(Load);

    /// <summary>MonoGame과 같은 파일을 먼저 찾고 없으면 시스템에서 찾는다.</summary>
    /// <returns>적재한 핸들이다.</returns>
    public static nint Load()
    {
        (string system, string name) = OperatingSystem.IsWindows() ? ("win", "SDL2.dll") : OperatingSystem.IsMacOS() ? ("osx", "libSDL2-2.0.0.dylib") : ("linux", "libSDL2-2.0.so.0");
        string architecture = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        string bundled = Path.Combine(AppContext.BaseDirectory, "runtimes", system + "-" + architecture, "native", name), beside = Path.Combine(AppContext.BaseDirectory, name);
        return File.Exists(bundled) ? NativeLibrary.Load(bundled) : File.Exists(beside) ? NativeLibrary.Load(beside)
            : NativeLibrary.Load(name, typeof(Microsoft.Xna.Framework.Game).Assembly, null);
    }

    /// <summary>이름으로 함수를 빌린다.</summary>
    /// <typeparam name="T">cdecl 대리자 형식이다.</typeparam>
    /// <param name="name">SDL 함수 이름이다.</param>
    public static T Function<T>(string name) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(Loaded.Value, name));

    /// <summary>창 하나를 받는 함수 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void WindowAction(nint window);
    /// <summary>창 또는 문자열 주소를 돌려주는 함수 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint Pointer();
    /// <summary>두 정수를 읽는 창 함수 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void ReadPair(nint window, out int first, out int second);
    /// <summary>두 정수를 쓰는 창 함수 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void WritePair(nint window, int first, int second);
    /// <summary>창 테두리 네 변을 읽는 함수 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ReadBorders(nint window, out int top, out int left, out int bottom, out int right);
    /// <summary>SDL_SysWMinfo를 채우는 함수 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int WindowInformation(nint window, byte[] information);
    /// <summary>SDL 버전 3바이트를 채우는 함수 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void ReadVersion(byte[] version);

    /// <summary>마지막 SDL 오류 문장이다.</summary>
    public static string Error => Marshal.PtrToStringUTF8(Function<Pointer>("SDL_GetError")()) ?? "";
    /// <summary>이 창이 키보드 입력을 받는지 본다.</summary>
    /// <param name="window">SDL 창이다.</param>
    public static bool HasFocus(nint window) => Function<Pointer>("SDL_GetKeyboardFocus")() == window;
    /// <summary>창을 앞으로 올리고 입력을 받게 한다.</summary>
    /// <param name="window">SDL 창이다.</param>
    public static void Raise(nint window) => Function<WindowAction>("SDL_RaiseWindow")(window);

    /// <summary>숨은 창을 보인다.</summary>
    /// <param name="window">SDL 창이다.</param>
    public static void Show(nint window) => Function<WindowAction>("SDL_ShowWindow")(window);

    /// <summary>창의 테두리 포함 사각형과 안쪽 크기를 읽는다.</summary>
    /// <param name="window">SDL 창이다.</param>
    /// <returns>바깥 왼쪽·위·오른쪽·아래와 안쪽 폭·높이다. 테두리를 모르면 0으로 본다.</returns>
    public static (int Left, int Top, int Right, int Bottom, int Width, int Height) Bounds(nint window)
    {
        Function<ReadPair>("SDL_GetWindowPosition")(window, out int x, out int y); Function<ReadPair>("SDL_GetWindowSize")(window, out int width, out int height);
        if (Function<ReadBorders>("SDL_GetWindowBordersSize")(window, out int top, out int left, out int bottom, out int right) != 0) top = left = bottom = right = 0;
        return (x - left, y - top, x + width + right, y + height + bottom, width, height);
    }

    /// <summary>테두리 포함 사각형으로 창을 옮긴다.</summary>
    /// <param name="window">SDL 창이다.</param>
    /// <param name="x">바깥 왼쪽이다.</param>
    /// <param name="y">바깥 위쪽이다.</param>
    /// <param name="width">바깥 폭이다.</param>
    /// <param name="height">바깥 높이다.</param>
    public static void Move(nint window, int x, int y, int width, int height)
    {
        var now = Bounds(window); int frameWidth = now.Right - now.Left - now.Width, frameHeight = now.Bottom - now.Top - now.Height;
        Function<ReadPair>("SDL_GetWindowPosition")(window, out int innerX, out int innerY);
        Function<WritePair>("SDL_SetWindowSize")(window, Math.Max(1, width - frameWidth), Math.Max(1, height - frameHeight));
        Function<WritePair>("SDL_SetWindowPosition")(window, x + innerX - now.Left, y + innerY - now.Top);
    }

    /// <summary>창의 표시 서버 종류와 두 핸들을 읽는다.</summary>
    /// <param name="window">SDL 창이다.</param>
    /// <returns>종류 번호와 디스플레이·창 핸들이다. 읽지 못하면 종류가 0이다.</returns>
    public static (int Kind, nint Display, nint Window) NativeWindow(nint window)
    {
        byte[] version = new byte[3], information = new byte[256]; Function<ReadVersion>("SDL_GetVersion")(version); version.CopyTo(information, 0);
        if (Function<WindowInformation>("SDL_GetWindowWMInfo")(window, information) == 0) return default;
        return (BitConverter.ToInt32(information, 4), (nint)BitConverter.ToInt64(information, 8), (nint)BitConverter.ToInt64(information, 16));
    }
}

/// <summary>SDL 소리 장치 하나다. 믹서 콜백 또는 직접 넣는 대기열 가운데 하나로 쓴다.</summary>
/// <remarks>2026-12-27 R10-02(2.489)에서 추가했다. 장치가 없으면 <see cref="Open"/>이 null을 돌려준다.</remarks>
public sealed class SdlAudioOutput : IDisposable
{
    /// <summary>64비트 SDL_AudioSpec의 배치다.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    private struct AudioSpec
    {
        /// <summary>초당 표본 수다.</summary>
        [FieldOffset(0)] public int Rate;
        /// <summary>표본 형식 번호다. 8비트 0x0008, 16비트 0x8010이다.</summary>
        [FieldOffset(4)] public ushort Format;
        /// <summary>채널 수다.</summary>
        [FieldOffset(6)] public byte Channels;
        /// <summary>한 번에 요청하는 프레임 수다.</summary>
        [FieldOffset(8)] public ushort Samples;
        /// <summary>콜백 주소다. 0이면 대기열 방식이다.</summary>
        [FieldOffset(16)] public nint Callback;
    }
    /// <summary>소리 콜백 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void AudioCallback(nint user, nint stream, int bytes);
    /// <summary>하위 장치 시작 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int InitSubSystem(uint flags);
    /// <summary>하위 장치 종료 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void QuitSubSystem(uint flags);
    /// <summary>장치 열기 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate uint OpenDevice(nint name, int capture, ref AudioSpec desired, out AudioSpec obtained, int changes);
    /// <summary>장치 번호만 받는 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void DeviceAction(uint device);
    /// <summary>재생·멈춤 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void PauseDevice(uint device, int paused);
    /// <summary>대기열 추가 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private unsafe delegate int QueueAudio(uint device, byte* data, uint bytes);
    /// <summary>대기열 크기 형식이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate uint QueuedBytes(uint device);

    /// <summary>소리 하위 장치 표지다.</summary>
    private const uint AudioSubSystem = 0x10;
    /// <summary>열린 장치 번호다. 0이면 닫혔다.</summary>
    private uint _device;
    /// <summary>장치가 부르는 동안 회수되지 않게 붙잡는 콜백이다.</summary>
    private readonly AudioCallback? _callback;

    /// <summary>콜백을 보관한다.</summary>
    private SdlAudioOutput(AudioCallback? callback) { _callback = callback; }

    /// <summary>기본 출력 장치를 열고 바로 재생을 시작한다.</summary>
    /// <param name="rate">초당 표본 수다.</param>
    /// <param name="channels">채널 수다.</param>
    /// <param name="bits">8 또는 16이다.</param>
    /// <param name="mixer">콜백으로 채울 믹서다. null이면 <see cref="Queue"/>로 넣는다. 믹서는 16비트 스테레오만 된다.</param>
    /// <param name="failure">실패 원인이다. 성공하면 비어 있다.</param>
    /// <returns>연 장치 또는 null이다.</returns>
    public static SdlAudioOutput? Open(int rate, int channels, int bits, Audio.SoftwareSoundMixer? mixer, out string failure)
    {
        failure = "";
        if (SdlLibrary.Function<InitSubSystem>("SDL_InitSubSystem")(AudioSubSystem) != 0) { failure = "SDL 소리 초기화: " + SdlLibrary.Error; return null; }
        AudioCallback? callback = mixer is null ? null : (_, stream, bytes) => Fill(mixer, stream, bytes);
        var output = new SdlAudioOutput(callback);
        var desired = new AudioSpec { Rate = rate, Format = bits == 8 ? (ushort)0x0008 : (ushort)0x8010, Channels = checked((byte)channels), Samples = 1024,
            Callback = callback is null ? 0 : Marshal.GetFunctionPointerForDelegate(callback) };
        output._device = SdlLibrary.Function<OpenDevice>("SDL_OpenAudioDevice")(0, 0, ref desired, out _, 0);
        if (output._device == 0)
        {
            failure = "SDL 소리 장치 열기: " + SdlLibrary.Error;
            SdlLibrary.Function<QuitSubSystem>("SDL_QuitSubSystem")(AudioSubSystem);
            return null;
        }
        SdlLibrary.Function<PauseDevice>("SDL_PauseAudioDevice")(output._device, 0);
        return output;
    }

    /// <summary>소리 스레드에서 믹서 출력을 채운다. 예외는 네이티브로 넘기지 않고 무음으로 바꾼다.</summary>
    private static unsafe void Fill(Audio.SoftwareSoundMixer mixer, nint stream, int bytes)
    {
        var output = new Span<short>((void*)stream, bytes / 2);
        try { mixer.Mix(output); }
        catch (Exception) { output.Clear(); }
    }

    /// <summary>대기열 뒤에 PCM을 넣는다.</summary>
    /// <param name="pcm">장치 형식과 같은 표본이다.</param>
    /// <returns>성공하면 참이다.</returns>
    public unsafe bool Queue(ReadOnlySpan<byte> pcm) { fixed (byte* data = pcm) return SdlLibrary.Function<QueueAudio>("SDL_QueueAudio")(_device, data, (uint)pcm.Length) == 0; }
    /// <summary>아직 장치로 넘어가지 않은 바이트 수다.</summary>
    public uint Pending => _device == 0 ? 0 : SdlLibrary.Function<QueuedBytes>("SDL_GetQueuedAudioSize")(_device);
    /// <summary>콜백이 끝나기를 기다려 장치를 닫는다.</summary>
    public void Dispose()
    {
        if (_device == 0) return;
        SdlLibrary.Function<DeviceAction>("SDL_CloseAudioDevice")(_device); _device = 0;
        SdlLibrary.Function<QuitSubSystem>("SDL_QuitSubSystem")(AudioSubSystem);
        GC.KeepAlive(_callback);
    }
}
