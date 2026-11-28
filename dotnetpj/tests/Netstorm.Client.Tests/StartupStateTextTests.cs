using System.Globalization;

// 원문 CRT의 고정 두 인자와 실제 번역 BYTE 문자열의 출력 계약을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>질문의 float 승격·서식 인자·NUL·지역 출력 범위를 검사한다.</summary>
public sealed class StartupStateTextTests
{
    /// <summary>실제 원문 두 sprintf 결과와 인자 속 %의 비해석을 확인한다.</summary>
    [Fact]
    public void NativeQuestionUsesPromotedMinutesAndLiteralTranslatedLabels()
    {
        string buttons = StartupStateText.FormatButtons("$Button=%s,StateReconnect,0 $Button=%s,DelStateFile,0 ", "Yes%s\0ignored", "No");
        Assert.Equal("$Button=Yes%s,StateReconnect,0 $Button=No,DelStateFile,0 ", buttons);
        Assert.Equal("A battle was started 1.2 minutes ago, but was not cleanly exited.  Attempt to reconnect?" + buttons,
            StartupStateText.FormatWarning("A battle was started %2.1f minutes ago, but was not cleanly exited.  Attempt to reconnect?%s", (double)(float)1.249999, buttons));
    }
    /// <summary>번역이 쓸 수 있는 상수 폭·flags·정밀도와 NUL 앞 서식을 검사한다.</summary>
    [Theory]
    [InlineData("%+07.1f|%-5.3s", 1.25, "abcdef", "+0001.2|abc  ")]
    [InlineData("%#.0f%% %s\0%s", 2.0, "x", "2.% x")]
    [InlineData("% 06.1f%s", 2.0, "!", " 002.0!")]
    public void ConstantCrtFormattingUsesInvariantByteText(string pattern, double value, string text, string expected)
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Assert.Equal(expected, StartupStateText.FormatWarning(pattern, value, text)); }
        finally { CultureInfo.CurrentCulture = original; }
    }
    /// <summary>없는 동적 인자나 초과 출력으로 원문 스택을 흉내 내지 않고 선택된 계약 위반을 드러낸다.</summary>
    [Theory]
    [InlineData("%s%s")]
    [InlineData("%*f%s")]
    [InlineData("%f")]
    [InlineData("%f%s%s")]
    [InlineData("%8192f%s")]
    public void MissingOrUnsupportedArgumentsFail(string pattern) => Assert.Throws<ArgumentException>(() => StartupStateText.FormatWarning(pattern, 1, "x"));
    /// <summary>256BYTE 지역 버튼 출력은 NUL 공간을 포함하므로255BYTE까지 허용한다.</summary>
    [Fact]
    public void ButtonOutputReservesTerminator()
    {
        Assert.Equal(255, StartupStateText.FormatButtons("%s%s", new string('x', 254), "y").Length);
        Assert.Throws<ArgumentException>(() => StartupStateText.FormatButtons("%s%s", new string('x', 255), "y"));
    }
}
