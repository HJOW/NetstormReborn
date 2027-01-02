using Netstorm.Core.Original;
using Netstorm.Client.Input;

// 창과 단추 같은 화면 요소의 네임스페이스다. 이 파일에는 TextClipboard 형식이 있다.
namespace Netstorm.Client.Gump;

/// <summary>글자 입력칸과 운영체제 클립보드 사이의 변환이다.</summary>
/// <remarks>
/// 사용법: 운영체제의 읽기·쓰기를 넘겨 만들고 <see cref="Read"/>·<see cref="Write"/>를 <c>HostTextEntry</c>에 준다.
/// cpppj client/TextClipboard.cpp의 Unicode 경로와 같다. 원문의 CF_TEXT 경로는 두지 않는다 — Windows가 두 형식을 서로 바꿔 주고,
/// SDL은 Unicode만 다룬다. 다른 프로그램이 클립보드를 쥐고 있을 때 cpppj는 예외를 던지지만 여기서는 빈 입력으로 본다.
/// 2026-12-25 DN 2.460에서 추가했다. 그 전에는 장치가 없어 입력칸의 Shift+Insert·Ctrl+Insert·Shift+Delete가 게임을 끝냈다.
/// </remarks>
/// <param name="read">현재 클립보드 글이다. 글이 없거나 읽지 못하면 null이다.</param>
/// <param name="write">클립보드에 넣을 글을 받는다.</param>
public sealed class TextClipboard(Func<string?> read, Action<string> write)
{
    /// <summary>클립보드 글을 글꼴 바이트로 바꿔 NUL로 끝나게 채운다.</summary>
    /// <param name="output">받을 칸이다. 마지막 한 바이트는 NUL 자리다.</param>
    /// <remarks>표현할 수 없는 문자나 제어문자가 하나라도 있으면 일부만 붙이지 않고 빈 입력으로 둔다.</remarks>
    public void Read(Span<byte> output)
    {
        if (output.IsEmpty) throw new ArgumentException("클립보드를 받을 칸이 없다", nameof(output));
        output.Clear();
        if (read() is not { } text) return;
        // 외부 U+001F를 내부 확장 토큰의 선두로 해석하지 않도록 탭·줄바꿈 말고는 제어문자를 거부한다.
        foreach (char scalar in text)
            if ((scalar < 0x20 && scalar is not ('\t' or '\n' or '\r')) || scalar == 0x7f) return;
        byte[] bytes;
        try { bytes = ExtendedText.EncodeDisplayText(text); }
        catch (ArgumentException) { return; }
        DisplayTextInput.FilterDisplayText(bytes, default, output.Length - 1).CopyTo(output);
    }

    /// <summary>선택한 본문을 유니코드로 바꿔 클립보드에 넣는다.</summary>
    /// <param name="input">글꼴 바이트 본문이다. NUL은 없다.</param>
    public void Write(ReadOnlySpan<byte> input) => write(DisplayTextInput.DisplayTextToUtf16(input));
}
