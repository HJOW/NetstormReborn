using Netstorm.Client.Display;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 WindowPlacementTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>전체 화면에서 돌아온 창의 자리를 확인한다.</summary>
/// <remarks>2027-01-03 DN-WINPOS-1(2.532)에서 추가했다.</remarks>
public sealed class WindowPlacementTests
{
    /// <summary>배율 125%의 Windows 창 테두리다.</summary>
    private static readonly (int, int, int, int) Border = (9, 38, 9, 9);

    /// <summary>전에 있던 자리가 있으면 그대로 돌아간다. 다른 모니터(음수 좌표)도 바꾸지 않는다.</summary>
    /// <param name="x">기억한 가로 좌표다.</param><param name="y">기억한 세로 좌표다.</param>
    [Theory]
    [InlineData(960, 540)]
    [InlineData(-1800, 120)]
    public void SavedPositionIsKept(int x, int y)
        => Assert.Equal((x, y), WindowPlacement.AfterFullscreen((x, y), (1920, 1080), Border, (3840, 2160)));

    /// <summary>처음부터 전체 화면이면 테두리까지 포함해 가운데에 놓는다.</summary>
    [Fact]
    public void StartedFullscreenIsCentred()
        => Assert.Equal((960, 554), WindowPlacement.AfterFullscreen(null, (1920, 1080), Border, (3840, 2160)));

    /// <summary>화면과 같은 크기의 창도 제목 표시줄은 화면 안에 있다.</summary>
    [Fact]
    public void ScreenSizedWindowKeepsTitleBarVisible()
        => Assert.Equal((9, 38), WindowPlacement.AfterFullscreen(null, (3840, 2160), Border, (3840, 2160)));
}
