// 메타 로그인 메시지의 실제 BYTE와 단일 CRT 인자 서식을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>NativeMetaConnectedState.cpp의 지역256BYTE 실패 문구 서식을 검사한다.</summary>
public sealed class ClientMetaLoginTextTests
{
    /// <summary>현재 이유는 C 문자열로 자르고 서식의 폭·정밀도와 퍼센트를 적용한다.</summary>
    [Fact]
    public void FormatsBytesWidthPrecisionAndLiteralPercent()
    {
        Assert.Equal("denied:[ab  ] %!", ClientMetaLoginText.Format("denied:[%-4.2s] %%!", "abc\0ignored"));
        Assert.Equal("  abc", ClientMetaLoginText.Format("%5s", "abc"));
        Assert.Equal("plain", ClientMetaLoginText.Format("plain\0%s", "unused"));
        Assert.Equal("plain", ClientMetaLoginText.Format("plain", "한"));
        Assert.Equal("a", ClientMetaLoginText.Format("%.300s", "a"));
        Assert.Equal("%name", ClientMetaLoginText.Format("%s", "%name"));
    }

    /// <summary>지역 버퍼 크기, 제공되지 않은 인자와 BYTE 물리 밖 문자를 거부한다.</summary>
    [Fact]
    public void RejectsUnrepresentableSelectedBoundaries()
    {
        Assert.Equal(255, ClientMetaLoginText.Format("%s", new string('a', 255)).Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaLoginText.Format("%s", new string('a', 256)));
        Assert.Throws<ArgumentException>(() => ClientMetaLoginText.Format("%s %s", "one"));
        Assert.Throws<ArgumentException>(() => ClientMetaLoginText.Format("%d", "one"));
        Assert.Throws<ArgumentException>(() => ClientMetaLoginText.Format("%s", "한"));
    }
}
