using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// DrawWater 일반 명령의 원문 이름표를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/DrawWater.cpp의 이름표를 검사한다.</summary>
public sealed class DrawWaterCommandInputTests
{
    /// <summary>실제 원문 이름표의 ASCII 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("drawwater", 0x0200001au)]
    [InlineData("DrawWater", 0x0200001au)]
    [InlineData("DRAWWATER", 0x0200001au)]
    [InlineData("drawwater\0extra", 0x0200001au)]
    [InlineData("draw", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, DrawWaterCommandInput.DrawWaterScriptCode(name));
    }

    /// <summary>다른 명령은 false로 돌린다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        uint enabled = 3, redraw = 5;
        Assert.False(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x020000b7u, 0, 0), ref enabled, ref redraw));
        Assert.Equal(3u, enabled);
        Assert.Equal(5u, redraw);
    }

    /// <summary>뗌은 소비만 하고 뒤집지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutToggling()
    {
        uint enabled = 0, redraw = 0;
        Assert.True(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x0200001au | InputCode.Release, 0, 0), ref enabled, ref redraw));
        Assert.Equal(0u, enabled);
        Assert.Equal(0u, redraw);
    }

    /// <summary>현재 비영 전체 DWORD를 0으로 만들고 redraw를 먼저 쓴다.</summary>
    /// <param name="initial">시작 flag 값이다.</param>
    /// <param name="expected">뒤집힌 flag 값이다.</param>
    [Theory]
    [InlineData(0u, 1u)]
    [InlineData(1u, 0u)]
    [InlineData(7u, 0u)]
    public void PressTogglesAndMarksRedraw(uint initial, uint expected)
    {
        uint enabled = initial, redraw = 0;
        Assert.True(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x0200001au, 0, 0), ref enabled, ref redraw));
        Assert.Equal(expected, enabled);
        Assert.Equal(1u, redraw);
    }

    /// <summary>같은 Renderer view·화면 크기로 가시영역을 계산한다.</summary>
    private static RawCameraViewState View(float x, float y, int cellX, int cellY)
    {
        var view = new RawCameraViewState();
        view.WorldBits[0] = BitConverter.SingleToUInt32Bits(x);
        view.WorldBits[1] = BitConverter.SingleToUInt32Bits(y);
        view.CellPixels[0] = cellX;
        view.CellPixels[1] = cellY;
        return view;
    }

    /// <summary>ftol 원점과 signed 나눗셈 몫을 더한다.</summary>
    [Fact]
    public void VisibleAreaAddsQuotients()
    {
        ScreenRect area = DrawWaterCommandInput.DrawWaterVisibleArea(View(10, 20, 16, 11), 640, 480);
        Assert.Equal(new ScreenRect(10, 20, 50, 63), area);
    }

    /// <summary>원문 IDIV 0 분모·최소값/-1을 거부한다.</summary>
    [Fact]
    public void VisibleAreaRejectsBadDivisor()
    {
        Assert.Throws<DivideByZeroException>(() => DrawWaterCommandInput.DrawWaterVisibleArea(View(0, 0, 0, 11), 640, 480));
        Assert.Throws<DivideByZeroException>(() => DrawWaterCommandInput.DrawWaterVisibleArea(View(0, 0, 16, -1), 640, int.MinValue));
    }

    /// <summary>네 변을 같은 절삭 규칙으로 바꾼다.</summary>
    [Fact]
    public void FinderAreaSnapsFourSides()
    {
        SquidSearchArea area = DrawWaterCommandInput.DrawWaterFinderArea(new ScreenRect(10, 20, 50, 63));
        Assert.Equal(new SquidSearchArea(10, 20, 50, 63), area);
    }

    /// <summary>먼저 줄이고 기록하는 세 겹 반복이다.</summary>
    [Fact]
    public void MarkerRectanglesShrinkThrice()
    {
        ScreenRect[] rectangles = DrawWaterCommandInput.PathMarkerRectangles((100, 200), (16, 11));
        Assert.Equal([new ScreenRect(85, 190, 99, 199), new ScreenRect(86, 191, 98, 198), new ScreenRect(87, 192, 97, 197)], rectangles);
    }

    /// <summary>감김은 부호 없는 DWORD 연산으로 보존한다.</summary>
    [Fact]
    public void MarkerRectanglesWrapBelowZero()
    {
        ScreenRect[] rectangles = DrawWaterCommandInput.PathMarkerRectangles((0, 0), (16, 11));
        Assert.Equal(new ScreenRect(-15, -10, -1, -1), rectangles[0]);
    }

    /// <summary>네 변을 같은 색 하위 바이트로 그린다.</summary>
    [Fact]
    public void RectangleDrawsFourSides()
    {
        var pixels = new byte[64];
        DrawWaterCommandInput.DrawWaterRectangle(pixels, 8, 8, new ScreenRect(0, 0, 8, 8), new ScreenRect(2, 2, 4, 4), 0x12345678u);
        Assert.Equal(0x78, pixels[2 + 2 * 8]);
        Assert.Equal(0x78, pixels[3 + 2 * 8]);
        Assert.Equal(0x78, pixels[2 + 3 * 8]);
        Assert.Equal(0x78, pixels[3 + 3 * 8]);
        Assert.Equal(0, pixels[0]);
        Assert.Equal(0, pixels[4 + 4 * 8]);
    }
}
