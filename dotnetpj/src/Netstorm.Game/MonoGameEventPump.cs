using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;

// 동기 타이틀 동안에도 같은 MonoGame SDL 메시지 처리기를 사용한다.
namespace Netstorm.Client.Host;

/// <summary>원문의 WM_QUIT처럼 타이틀 정상 후반을 실행하지 않는 Host 종료 신호다.</summary>
internal sealed class NativeTitleQuit : Exception;

/// <summary>고정된 MonoGame 3.8.5.1의 비공개 SDL pump에만 연결하는 좁은 호환 경계다.</summary>
internal sealed class MonoGameEventPump : IDisposable
{
    /// <summary>SDL2 사건 감시의 cdecl ABI다. 원래 큐의 사건을 소비하거나 바꾸지 않는다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EventWatch(nint user, nint ev);
    /// <summary>같은 SDL2 감시 등록/해제 함수의 ABI다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void WatchRegistration(EventWatch watch, nint user);
    /// <summary>같은 실제 SDL 창 번호 조회다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint WindowId(nint window);
    /// <summary>첫 Update가 일반 Show보다 먼저 오는 경계에서 같은 SDL 창만 표시한다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ShowWindow(nint window);
    /// <summary>감시 callback보다 오래 유지하는 같은 실제 DLL 참조다.</summary>
    private readonly nint _library;
    /// <summary>살아 있는 감시 callback을 GC에서 보존한다.</summary>
    private readonly EventWatch _watch;
    /// <summary>이번 감시만 반납하는 실제 SDL 함수다.</summary>
    private readonly WatchRegistration _removeWatch;
    /// <summary>이 Game의 실제 SDL 창 번호다.</summary>
    private readonly uint _windowId;
    /// <summary>다른 스레드의 callback은 표시 대신 이 원자적 예약만 쓴다.</summary>
    private int _exposed;
    /// <summary>감시 반납의 중복 실행을 막는다.</summary>
    private bool _disposed;
    /// <summary>현재 Game의 실제 SDL 플랫폼 메시지 처리다.</summary>
    private readonly Action _pump;
    /// <summary>같은 Game의 실제 종료 예약 필드다.</summary>
    private readonly FieldInfo _shouldExit;
    /// <summary>같은 실제 Game 수명을 빌린다.</summary>
    private readonly Game _game;
    /// <summary>장치가 바뀌면 명시 실패하며 별도 SDL 큐나 Game.Tick을 만들지 않는다.</summary>
    public MonoGameEventPump(Game game)
    {
        _game = game;
        // 고정된 framework의 비공개 장치만 한 번 조회한다.
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        object platform = typeof(Game).GetField("Platform", flags)?.GetValue(game) ?? throw new InvalidOperationException("MonoGame 실제 Platform 필드 미연결");
        if (platform.GetType().FullName != "Microsoft.Xna.Framework.SdlGamePlatform") throw new PlatformNotSupportedException("동기 타이틀은 현재 DesktopGL SDL 플랫폼을 요구한다");
        MethodInfo pump = platform.GetType().GetMethod("SdlRunLoop", flags, Type.EmptyTypes) ?? throw new InvalidOperationException("MonoGame 실제 SDL pump 미연결");
        _pump = pump.CreateDelegate<Action>(platform);
        _shouldExit = typeof(Game).GetField("_shouldExit", flags) ?? throw new InvalidOperationException("MonoGame 실제 종료 예약 필드 미연결");
        _library = NativeLibrary.Load("SDL2.dll");
        try
        {
            _removeWatch = Marshal.GetDelegateForFunctionPointer<WatchRegistration>(NativeLibrary.GetExport(_library, "SDL_DelEventWatch"));
            var add = Marshal.GetDelegateForFunctionPointer<WatchRegistration>(NativeLibrary.GetExport(_library, "SDL_AddEventWatch"));
            var windowId = Marshal.GetDelegateForFunctionPointer<WindowId>(NativeLibrary.GetExport(_library, "SDL_GetWindowID"));
            _windowId = windowId(game.Window.Handle); if (_windowId == 0) throw new InvalidOperationException("타이틀 감시의 실제 SDL 창 번호 없음");
            var show = Marshal.GetDelegateForFunctionPointer<ShowWindow>(NativeLibrary.GetExport(_library, "SDL_ShowWindow"));
            _watch = Observe; add(_watch, 0); show(game.Window.Handle);
        }
        catch { NativeLibrary.Free(_library); throw; }
    }
    /// <summary>SDL_WindowEvent의 type/windowID/event 원시 필드만 읽는다. callback에서 GUI나 사용자 코드를 실행하지 않는다.</summary>
    private int Observe(nint user, nint ev)
    {
        if (Marshal.ReadInt32(ev) == 0x200 && unchecked((uint)Marshal.ReadInt32(ev, 8)) == _windowId && Marshal.ReadByte(ev, 12) == 3) Interlocked.Exchange(ref _exposed, 1);
        return 1;
    }
    /// <summary>현재 창의 실제 Exposed 사건 예약을 UI 스레드에서 한 번 소비한다.</summary>
    public bool TakeExposure() => Interlocked.Exchange(ref _exposed, 0) != 0;
    /// <summary>키/문자·마우스·크기 변경·닫기를 같은 프레임워크로 처리하고 실제 종료만 전달한다.</summary>
    public void Pump()
    {
        ObjectDisposedException.ThrowIf(_disposed, this); _pump(); if (_shouldExit.GetValue(_game) is true) throw new NativeTitleQuit();
    }
    /// <summary>이번 감시를 같은 callback/인자로 먼저 해제한 뒤 DLL 참조를 반납한다.</summary>
    public void Dispose() { if (_disposed) return; _removeWatch(_watch, 0); NativeLibrary.Free(_library); _disposed = true; }
}
