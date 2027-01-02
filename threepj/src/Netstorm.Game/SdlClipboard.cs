using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 SdlClipboard, GetText, SetText 등 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>게임 창을 만든 SDL의 클립보드 글 읽기·쓰기다. Windows·리눅스·맥에서 같다.</summary>
/// <remarks>사용법: 창을 만든 뒤 UI 스레드에서 부른다. 실패는 "글 없음"이나 무동작으로 돌려준다. 2026-12-25 DN 2.460에서 추가했다.</remarks>
public static class SdlClipboard
{
    /// <summary>SDL_GetClipboardText의 ABI다. 돌려준 글은 SDL_free로 반납한다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint GetText();
    /// <summary>SDL_SetClipboardText의 ABI다. 0이 성공이다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SetText(nint utf8);
    /// <summary>SDL_free의 ABI다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void FreeText(nint text);
    /// <summary>SDL_HasClipboardText의 ABI다. 0이면 글이 없다.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int HasText();

    /// <summary>현재 클립보드 글을 읽는다.</summary>
    /// <returns>글이다. 글이 없거나 다른 프로그램이 쥐고 있으면 null이다.</returns>
    public static string? Read() => Use(library =>
    {
        if (Export<HasText>(library, "SDL_HasClipboardText")() == 0) return null;
        nint text = Export<GetText>(library, "SDL_GetClipboardText")();
        if (text == 0) return null;
        try { return Marshal.PtrToStringUTF8(text); }
        finally { Export<FreeText>(library, "SDL_free")(text); }
    });

    /// <summary>클립보드에 글을 넣는다. 다른 프로그램이 쥐고 있으면 아무것도 바꾸지 않는다.</summary>
    /// <param name="text">넣을 글이다.</param>
    public static void Write(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        nint utf8 = Marshal.StringToCoTaskMemUTF8(text);
        try { _ = Use(library => Export<SetText>(library, "SDL_SetClipboardText")(utf8) == 0 ? text : null); }
        finally { Marshal.FreeCoTaskMem(utf8); }
    }

    /// <summary>MonoGame이 적재한 같은 SDL의 참조를 잠시 빌려 일을 한다.</summary>
    /// <param name="work">적재한 SDL로 할 일이다.</param><returns>일의 결과다.</returns>
    private static string? Use(Func<nint, string?> work)
    {
        string name = OperatingSystem.IsWindows() ? "SDL2.dll" : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
        string bundled = Path.Combine(AppContext.BaseDirectory, "runtimes", RuntimeInformation.RuntimeIdentifier, "native", name);
        nint library = File.Exists(bundled) ? NativeLibrary.Load(bundled) : NativeLibrary.Load(name, typeof(Mouse).Assembly, null);
        try { return work(library); }
        finally { NativeLibrary.Free(library); }
    }

    /// <summary>SDL 함수 하나를 부를 수 있게 한다.</summary>
    /// <typeparam name="T">함수의 ABI 대리자다.</typeparam>
    /// <param name="library">적재한 SDL이다.</param><param name="name">함수 이름이다.</param><returns>부를 수 있는 함수다.</returns>
    private static T Export<T>(nint library, string name) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));
}
