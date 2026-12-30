using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 TextClipboardTests 형식이 있다.
namespace Netstorm.Tests;

/// <summary>입력칸 클립보드의 글 변환을 검사한다.</summary>
/// <remarks>cpppj tests/DisplayTextInputTests.cpp의 KoreanInput_UnicodeClipboardBoundary와 같은 입력이다. 2026-12-25 DN 2.460에서 추가했다.</remarks>
public sealed class TextClipboardTests
{
    /// <summary>읽은 글을 NUL 앞까지 돌려준다.</summary>
    private static byte[] Read(string? text, int size)
    {
        byte[] output = Enumerable.Repeat((byte)'x', size).ToArray(); new TextClipboard(() => text, _ => { }).Read(output);
        int end = Array.IndexOf(output, (byte)0); Assert.True(end >= 0); return output[..end];
    }

    /// <summary>한글은 글자 단위로 잘리고, 쓸 때는 유니코드로 돌아간다.</summary>
    [Fact]
    public void KoreanRoundTripKeepsWholeCharacters()
    {
        Assert.Equal(ExtendedText.EncodeDisplayText("한"), Read("한글", 8));
        string? written = null; new TextClipboard(() => null, text => written = text).Write(ExtendedText.EncodeDisplayText("한글 A"));
        Assert.Equal("한글 A", written);
    }

    /// <summary>표현할 수 없는 글과 제어문자는 일부만 붙이지 않는다. 글이 없으면 빈 입력이다.</summary>
    [Theory]
    [InlineData("A😀", "")]
    [InlineData("A\u001fB", "")]
    [InlineData("A\u007f", "")]
    [InlineData(null, "")]
    [InlineData("a\tb", "a\tb")]
    public void RejectsWholeTextWhenUnsupported(string? text, string expected) => Assert.Equal(System.Text.Encoding.ASCII.GetBytes(expected), Read(text, 20));
}
