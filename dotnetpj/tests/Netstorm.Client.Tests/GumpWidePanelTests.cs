using Netstorm.Client.Display;
using Netstorm.Client.Gump;

namespace Netstorm.Tests; // 세로가 긴 화면에서 왼쪽 막대 그림을 이어 붙이는 검사다.

/// <summary>첫 타일은 원본 그대로 두고 아래로는 검은 머리 행을 뺀 본문만 반복하는지 실제 픽셀로 확인한다.
/// 근거: cpppj/tests/GumpWidePanelTests.cpp. 2026-12-28 DN 2.492에서 추가했다.</summary>
public sealed class GumpWidePanelTests
{
    /// <summary>시험 그림의 타입 번호다.</summary>
    private const uint PanelType = 92;

    /// <summary>행마다 다른 색을 준다. 머리 행은 검은색(0)이다.</summary>
    private static byte Color(int row, int header) => row < header ? (byte)0 : (byte)(row % 31 + 1);

    /// <summary>머리 행이 검거나 투명한 한 프레임짜리 그림을 만든다.</summary>
    private static ShapeDatabase Shapes(int width, int height, int header, bool transparent = false)
    {
        var raw = new List<byte>(new byte[76]);
        // 리틀 엔디언으로 머리말 칸 하나를 쓴다.
        // 원시 모양 파일 바이트의 지정 위치에 값을 리틀 엔디언으로 size바이트 쓴다.
        void Put(int offset, int value, int size = 4) { for (int i = 0; i < size; i++) raw[offset + i] = (byte)(value >> (i * 8)); }
        Put(0, 0x30312e31); Put(4, 1); Put(8, 52); Put(40, width + 1, 2); Put(42, height + 1, 2);
        Put(52, height - 1, 2); Put(54, width - 1, 2); Put(68, width - 1); Put(72, height - 1);
        // 한 행을 같은 색의 반복 또는 투명으로 적는다.
        for (int row = 0; row < height; row++) raw.AddRange(transparent && row < header ? [1, (byte)width, 0] : [(byte)(width * 2), Color(row, header), 0]);
        return new(raw.ToArray());
    }

    /// <summary>주어진 영역과 클립으로 질감을 그린 화면을 돌려준다. 그리지 않은 곳은 55다.</summary>
    private static byte[] Paint(GumpBackgroundAssets assets, int width, int height, ScreenRect clip, ScreenRect rect, uint flags = GumpBackgroundFlags.Texture)
    {
        var scene = new GumpBackgroundTestAssets.Scene(); var state = new GumpDrawState(); GumpDraw.SetGumpDrawClip(state, clip);
        byte[] pixels = Enumerable.Repeat((byte)55, width * height).ToArray(), colors = new byte[256];
        var raster = new GumpBackgroundPixelTarget(new GumpPixelTarget(pixels, width, height, state), assets, GumpBackgroundTestAssets.Maps(), colors);
        var hooks = new GumpBackgroundDrawHooks { Node = _ => scene.Node }; GumpBackgroundAssets.BindGumpBackgroundAssets(new(), hooks, assets);
        new GumpBackgroundDraw(scene.Collection, state, new(), raster.Hooks(state, hooks)).Texture(rect, flags, PanelType, 0);
        Assert.Equal(clip, state.Clip); return pixels;
    }

    /// <summary>처음 774행은 원본 방식과 같고 그 아래는 본문 749행만 되풀이한다.</summary>
    [Fact]
    public void FirstTileStaysAndOnlyBodyRepeats()
    {
        ShapeDatabase shapes = Shapes(80, 774, 25); var wide = new GumpBackgroundAssets(shapes, [new(PanelType, 0, 1, 0, 0)]); var plain = new GumpBackgroundAssets(shapes, [new(PanelType, 0, 1, 0)]);
        Assert.Equal(25, wide.RepeatBodyStart(PanelType, 0)); Assert.Equal(0, plain.RepeatBodyStart(PanelType, 0));
        var all = new ScreenRect(0, 0, 80, 1700); byte[] before = Paint(plain, 80, 1700, all, all), after = Paint(wide, 80, 1700, all, all);
        Assert.Equal(before[..(774 * 80)], after[..(774 * 80)]); Assert.Equal(0, before[774 * 80]);
        // 화면 행과 그 자리에 와야 할 그림 행이다.
        foreach ((int y, int source) in new[] { (774, 25), (798, 49), (799, 50), (1080, 331), (1522, 773), (1523, 25), (1699, 201) })
            Assert.All(after[(y * 80)..((y + 1) * 80)], color => Assert.Equal(Color(source, 25), color));
    }

    /// <summary>일부 영역만 다시 그려도 전체를 그렸을 때와 같은 자리의 행이 나오고 밖은 그대로다.</summary>
    [Fact]
    public void PartialRedrawKeepsPosition()
    {
        var assets = new GumpBackgroundAssets(Shapes(80, 774, 25), [new(PanelType, 0, 1, 0, 0)]); var region = new ScreenRect(3, 780, 77, 805);
        byte[] pixels = Paint(assets, 80, 1080, region, new(0, 26, 80, 1080), GumpBackgroundFlags.Texture | GumpBackgroundFlags.Bright);
        // 클립 안은 밝은 색 표(+10)의 본문 행이고 밖은 처음 값이다.
        for (int y = 0; y < 1080; y++)
            // 각 행의 왼쪽 80픽셀을 돌며 다시 그린 영역만 색이 바뀌었는지 확인한다.
            for (int x = 0; x < 80; x++)
                Assert.Equal(x is >= 3 and < 77 && y is >= 780 and < 805 ? Color(y - 749, 25) + 10 : 55, pixels[y * 80 + x]);
    }

    /// <summary>머리 행 수는 그림에서 세며 투명한 행은 머리로 보지 않는다.</summary>
    [Fact]
    public void HeaderIsMeasuredAndTransparentRowsAreNot()
    {
        var all = new ScreenRect(0, 0, 7, 37); var small = new GumpBackgroundAssets(Shapes(7, 13, 3), [new(PanelType, 0, 1, 0, 0)]);
        Assert.Equal(3, small.RepeatBodyStart(PanelType, 0)); byte[] pixels = Paint(small, 7, 37, all, all);
        Assert.Equal(0, pixels[0]); Assert.Equal(Color(3, 3), pixels[13 * 7]); Assert.Equal(Color(12, 3), pixels[22 * 7]);
        var clear = new GumpBackgroundAssets(Shapes(7, 13, 3, transparent: true), [new(PanelType, 0, 1, 0, 0)]);
        Assert.Equal(0, clear.RepeatBodyStart(PanelType, 0)); pixels = Paint(clear, 7, 37, all, all); Assert.Equal(55, pixels[13 * 7]); Assert.Equal(Color(3, 3), pixels[16 * 7]);
        Assert.Throws<ArgumentException>(() => new GumpBackgroundAssets(Shapes(7, 13, 3), [new(PanelType, 0, 1, 0, 1)]));
    }
}
