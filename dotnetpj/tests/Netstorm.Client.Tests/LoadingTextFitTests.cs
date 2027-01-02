using Netstorm.Client.Display;
using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 LoadingTextFitTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>화면 배율이 커져도 시작 로딩 화면의 글자가 화면 안에 들어가는지와, 배율 선언이 Windows에만 있는지 확인한다.</summary>
/// <remarks>2027-01-03 DN-DPI-1(2.531)에서 추가했다.</remarks>
public sealed class LoadingTextFitTests
{
    /// <summary>배율 100%의 가장 긴 문구(일본어 11자)는 가장 좁은 화면에서도 크기가 바뀌지 않는다.</summary>
    [Fact]
    public void FullScaleTextIsUnchanged() => Assert.Equal(27, LoadingTextFit.Height(27, 297, LoadingTextFit.TextLimit(640, 10)));

    /// <summary>어느 배율과 화면 폭에서도 오른쪽 문구와 왼쪽 NVIDIA 표기가 겹치지 않고 화면 안에 있다.</summary>
    /// <param name="dpi">Windows 화면 배율의 DPI다.</param>
    /// <param name="ratio">글자 높이에 대한 문구 폭의 비율이다. 11은 일본어, 7.7은 Arial로 쓴 프랑스어의 가장 긴 문구다.</param>
    [Theory]
    [InlineData(96, 11.0)]
    [InlineData(120, 11.0)]
    [InlineData(144, 11.0)]
    [InlineData(192, 11.0)]
    [InlineData(336, 11.0)]
    [InlineData(96, 7.7)]
    [InlineData(144, 7.7)]
    [InlineData(336, 7.7)]
    public void LinesStayInsideWithoutOverlap(int dpi, double ratio)
    {
        const int margin = 10;
        int height = (int)Math.Round(20 * dpi / 72.0);
        // 지원하는 논리 화면 폭을 모두 본다.
        foreach (int screen in new[] { 640, 800, 1024, 1280 })
        {
            // NVIDIA 표기의 폭은 Arial 높이의 23.84배다.
            int text = LoadingTextFit.Height(height, (int)(height * ratio), LoadingTextFit.TextLimit(screen, margin));
            int left = screen - margin - (int)(text * ratio);
            int notice = LoadingTextFit.Height(height / 2, (int)(height / 2 * 23.84), left - 2 * margin);
            Assert.True(left >= screen / 2, $"{screen} 화면의 문구 왼쪽 {left}");
            Assert.True(margin + notice * 23.84 <= left - margin + 1, $"{screen} 화면의 표기 높이 {notice}");
            Assert.True(notice >= 13, $"{screen} 화면의 표기 높이 {notice}");
        }
    }

    /// <summary>Linux에서는 화면 배율 선언이 아무 일도 하지 않는다. Windows에서는 시험 프로세스의 배율이 바뀌므로 부르지 않는다.</summary>
    [Fact]
    public void DeclarationDoesNothingOutsideWindows()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows에서는 실제 실행으로 확인한다");
        Assert.Null(WindowsDisplayScaling.Declare());
    }
}
