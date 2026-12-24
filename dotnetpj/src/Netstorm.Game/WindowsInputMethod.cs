using System.Runtime.InteropServices;
using System.Runtime.Versioning;

// 게임 창에 붙은 Windows 한글·일본어 입력기(IME)를 글자 입력칸이 있을 때만 쓰게 한다.
namespace Netstorm.Client.Host;

/// <summary>게임 창의 IME 문맥을 떼거나 되돌리는 imm32 경계다. 창과 문맥의 수명은 소유하지 않는다.</summary>
/// <remarks>
/// 사용법: 창을 만든 스레드에서 프레임마다 <see cref="Apply"/>를 부른다. 이미 원하는 상태면 조회만 하고 돌아온다.
/// SDL은 창이 다시 활성화될 때 자기 문맥을 붙이므로 마지막 요청이 아니라 현재 문맥을 비교한다.
/// 2026-12-25 DN 2.451에서 한글 입력 상태의 글자 단축키 불능(D-IME-1)을 고치려고 추가했다. cpppj와 의도적으로 다르다.
/// </remarks>
[SupportedOSPlatform("windows")]
public static class WindowsInputMethod
{
    /// <summary>ImmAssociateContextEx가 창의 기본 문맥을 되돌리게 하는 IACE_DEFAULT다.</summary>
    private const uint RestoreDefault = 0x0010;

    /// <summary>창에 현재 붙은 입력 문맥을 빌린다.</summary>
    [DllImport("imm32.dll")]
    private static extern nint ImmGetContext(nint window);
    /// <summary>빌린 입력 문맥을 반납한다.</summary>
    [DllImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmReleaseContext(nint window, nint context);
    /// <summary>창의 입력 문맥을 떼거나 기본값으로 되돌린다.</summary>
    [DllImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmAssociateContextEx(nint window, nint context, uint flags);

    /// <summary>창에 입력 문맥이 붙어 있는지 조회한다.</summary>
    /// <param name="window">실제 HWND다.</param>
    /// <returns>붙어 있으면 참이다.</returns>
    public static bool IsAttached(nint window)
    {
        nint context = ImmGetContext(window);
        if (context == 0) return false;
        _ = ImmReleaseContext(window, context);
        return true;
    }

    /// <summary>글자를 입력받는 동안만 IME를 붙인다.</summary>
    /// <param name="window">실제 HWND다.</param>
    /// <param name="typing">글자 입력칸이 열려 있으면 참이다.</param>
    /// <returns>상태를 바꿨으면 참이다.</returns>
    public static bool Apply(nint window, bool typing)
    {
        if (window == 0 || IsAttached(window) == typing) return false;
        return ImmAssociateContextEx(window, 0, typing ? RestoreDefault : 0);
    }
}
