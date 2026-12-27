using System.Runtime.InteropServices;

// 창이 받은 마우스 버튼 사건을 놓치지 않고 순서대로 모은다.
namespace Netstorm.Client.Host;

/// <summary>SDL 사건 감시로 버튼 누름·뗌을 발생 순서와 좌표 그대로 모으는 장치다.</summary>
/// <remarks>사용법: 창을 만든 뒤 <see cref="TryInstall"/>로 만들고 프레임마다 <see cref="TryTake"/>로 비운다. 설치하지 못하면 호출자가 상태 폴링을 쓴다.
/// MonoGame은 프레임마다 버튼 상태만 보여 주어 한 프레임보다 짧은 클릭이 사라지고, 클릭 좌표도 누른 순간이 아니라 읽은 순간의 값이었다.
/// 원본과 cpppj는 창 메시지마다 넣는다. SDL은 창을 활성화하는 첫 클릭을 스스로 삼키므로 cpppj의 activatedByClick과도 같다.
/// 2026-12-27 DN 2.483(DN-EXP-I-11·I-12)에서 추가했다.</remarks>
public sealed class SdlMouseButtons : IDisposable
{
    /// <summary>창 안의 버튼 사건 하나다.</summary>
    /// <param name="Button">누른 버튼이다.</param><param name="Down">누름이면 참이다.</param>
    /// <param name="X">창 클라이언트 X다.</param><param name="Y">창 클라이언트 Y다.</param>
    public readonly record struct Event(HostMouseButton Button, bool Down, int X, int Y);

    /// <summary>SDL_MOUSEBUTTONDOWN과 SDL_MOUSEBUTTONUP의 사건 번호다.</summary>
    private const uint ButtonDown = 0x401, ButtonUp = 0x402;

    /// <summary>SDL_EventFilter의 C ABI다. 반환값은 감시에서 쓰이지 않는다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EventFilter(nint data, nint sdlEvent);
    /// <summary>SDL_AddEventWatch와 SDL_DelEventWatch의 C ABI다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void EventWatch(EventFilter filter, nint data);

    /// <summary>아직 처리하지 않은 사건이다. SDL이 다른 스레드에서 부를 가능성에 대비해 잠그고 쓴다.</summary>
    private readonly Queue<Event> _events = new();
    /// <summary>SDL이 부르는 동안 회수되지 않게 붙잡아 두는 대리자다.</summary>
    private readonly EventFilter _filter;
    /// <summary>감시 해제 함수다. 해제한 뒤에는 null이다.</summary>
    private EventWatch? _remove;

    /// <summary>같은 SDL에 감시를 건다.</summary>
    private SdlMouseButtons(EventWatch add, EventWatch remove) { _filter = Receive; _remove = remove; add(_filter, 0); }

    /// <summary>이미 적재된 SDL2에 감시를 걸어 본다.</summary>
    /// <returns>장치다. SDL2나 두 함수를 찾지 못하면 null이다.</returns>
    public static SdlMouseButtons? TryInstall()
    {
        // 게임이 이미 적재한 같은 라이브러리를 운영체제별 이름으로 찾는다.
        foreach (string name in new[] { "SDL2.dll", "libSDL2-2.0.so.0", "libSDL2.dylib", "SDL2" })
        {
            if (!NativeLibrary.TryLoad(name, typeof(SdlMouseButtons).Assembly, null, out nint library)) continue;
            if (NativeLibrary.TryGetExport(library, "SDL_AddEventWatch", out nint add) && NativeLibrary.TryGetExport(library, "SDL_DelEventWatch", out nint remove))
                return new(Marshal.GetDelegateForFunctionPointer<EventWatch>(add), Marshal.GetDelegateForFunctionPointer<EventWatch>(remove));
        }
        return null;
    }

    /// <summary>SDL 사건 가운데 세 버튼의 누름·뗌만 모은다.</summary>
    private int Receive(nint data, nint sdlEvent)
    {
        uint type = unchecked((uint)Marshal.ReadInt32(sdlEvent));
        if (type is not (ButtonDown or ButtonUp)) return 1;
        // SDL_MouseButtonEvent: 버튼 번호 +16, 좌표 +20·+24다. 번호는 왼쪽 1, 가운데 2, 오른쪽 3이다.
        HostMouseButton? button = Marshal.ReadByte(sdlEvent, 16) switch { 1 => HostMouseButton.Left, 2 => HostMouseButton.Middle, 3 => HostMouseButton.Right, _ => null };
        if (button is { } known) lock (_events) _events.Enqueue(new(known, type == ButtonDown, Marshal.ReadInt32(sdlEvent, 20), Marshal.ReadInt32(sdlEvent, 24)));
        return 1;
    }

    /// <summary>가장 오래된 사건 하나를 꺼낸다.</summary>
    /// <param name="item">꺼낸 사건이다.</param>
    /// <returns>사건이 있었으면 참이다.</returns>
    public bool TryTake(out Event item) { lock (_events) return _events.TryDequeue(out item); }

    /// <summary>감시를 해제한다. 여러 번 불러도 된다.</summary>
    public void Dispose() { _remove?.Invoke(_filter, 0); _remove = null; }
}
