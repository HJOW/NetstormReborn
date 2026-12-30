using Netstorm.Client.Display;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 FrameInterpolationTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>표시 전용 중간 그림의 색·위치·장면 수명을 검사한다.</summary>
/// <remarks>cpppj tests/FrameInterpolationTests.cpp의 입력과 기대값을 그대로 옮겼다. 커서 덧씌우기 사례는 DN이 운영체제 커서를 써서 제외한다. 2026-12-19 2.317에서 추가했다.</remarks>
public sealed class FrameInterpolationTests
{
    /// <summary>인덱스1·2만 색이 다르고 나머지는 회색인 팔레트다.</summary>
    private static uint[] Palette()
    {
        var palette = new uint[256];
        // 채널이 같은 회색을 만든다.
        for (int index = 0; index < palette.Length; index++) palette[index] = (uint)index * 0x010101u;
        palette[1] = 0x00ff0000u; palette[2] = 0x000000ffu;
        return palette;
    }

    /// <summary>색 번호 화면을 그 시각의 팔레트로 풀어 넣는다.</summary>
    private static void Push(FrameInterpolation frames, byte[] source, int pitch, int width, int height, uint[] palette)
    {
        var colors = new uint[width * height];
        // 줄 여백을 뺀 화면만 색으로 바꾼다.
        for (int y = 0; y < height; y++)
        {
            // 한 줄의 픽셀이다.
            for (int x = 0; x < width; x++) colors[y * width + x] = palette[source[y * pitch + x]] | 0xff000000u;
        }
        frames.Push(source, pitch, width, height, colors);
    }

    /// <summary>첫 그림과 정지 그림은 원본 그대로이며 입력을 바꾸지 않는다.</summary>
    [Fact]
    public void FirstAndStillFramesAreUnchanged()
    {
        var frames = new FrameInterpolation(); var palette = Palette(); byte[] source = [1, 2, 99, 99, 2, 1, 88, 88];
        Push(frames, source, 4, 2, 2, palette);
        Assert.False(frames.HasHistory); Assert.Equal((2, 2), (frames.Width, frames.Height));
        Assert.Equal(0xffff0000u, frames.Current[0]); Assert.Equal(0xff0000ffu, frames.Current[1]);
        Assert.Equal(frames.Current, frames.Midpoint);
        Push(frames, source, 4, 2, 2, palette);
        Assert.True(frames.HasHistory); Assert.Equal(frames.Current, frames.Midpoint);
        Assert.Equal(new byte[] { 1, 2, 99, 99, 2, 1, 88, 88 }, source);
    }

    /// <summary>팔레트 변화와 그림 변화는 색의 중간값을 만든다.</summary>
    [Fact]
    public void PaletteAndShapeChangesBlendColors()
    {
        var frames = new FrameInterpolation(); var palette = Palette(); var source = Enumerable.Repeat((byte)1, 256).ToArray();
        Push(frames, source, 16, 16, 16, palette); palette[1] = 0x000000ffu; Push(frames, source, 16, 16, 16, palette);
        Assert.Equal(0xff0000ffu, frames.Current[100]); Assert.Equal(0xff7f007fu, frames.Midpoint[100]);
        Push(frames, Enumerable.Repeat((byte)255, 256).ToArray(), 16, 16, 16, palette);
        Assert.Equal(0xffffffffu, frames.Current[100]); Assert.Equal(0xff7f7fffu, frames.Midpoint[100]);
    }

    /// <summary>팔레트 순환은 위치를 바꾸지 않는다.</summary>
    [Fact]
    public void PaletteCycleKeepsGeometry()
    {
        var frames = new FrameInterpolation(); var before = Palette(); var after = Palette(); var source = new byte[35 * 19];
        // 여러 색 번호의 정지 윤곽이다.
        for (int index = 0; index < source.Length; index++) source[index] = (byte)(3 + index % 200);
        // 팔레트를 한 칸 옮긴다.
        for (int index = 3; index < 203; index++) after[index] = before[index + 1];
        Push(frames, source, 35, 35, 19, before); Push(frames, source, 35, 35, 19, after);
        // 모든 위치에서 두 색의 평균이어야 한다.
        for (int index = 0; index < source.Length; index++)
        {
            uint first = before[source[index]], second = after[source[index]];
            uint expected = (((first & 0x00fefefeu) >> 1) + ((second & 0x00fefefeu) >> 1) + (first & second & 0x00010101u)) | 0xff000000u;
            Assert.Equal(expected, frames.Midpoint[index]);
        }
    }

    /// <summary>움직인 그림은 중간 위치에 놓인다.</summary>
    [Fact]
    public void MovingSpriteHasMiddlePosition()
    {
        var frames = new FrameInterpolation(); var palette = Palette(); byte[] first = new byte[32 * 24], second = new byte[32 * 24];
        // 8×8 그림을 정확히 4픽셀 옮긴다.
        for (int y = 8; y < 16; y++)
        {
            // 그림의 여덟 열이다.
            for (int x = 8; x < 16; x++) { first[y * 32 + x] = 1; second[y * 32 + x + 4] = 1; }
        }
        Push(frames, first, 32, 32, 24, palette); Push(frames, second, 32, 32, 24, palette);
        Assert.Equal(0xff000000u, frames.Midpoint[12 * 32 + 8]);
        Assert.Equal(0xffff0000u, frames.Midpoint[12 * 32 + 10]); Assert.Equal(0xffff0000u, frames.Midpoint[12 * 32 + 17]);
        Assert.Equal(0xff000000u, frames.Midpoint[12 * 32 + 19]); Assert.Equal(0xffff0000u, frames.Current[12 * 32 + 19]);
    }

    /// <summary>화면 전체 이동도 중간 위치를 만든다.</summary>
    [Fact]
    public void FullFrameTranslation()
    {
        var frames = new FrameInterpolation(); var palette = Palette(); byte[] first = new byte[32 * 16], second = new byte[32 * 16];
        // 모든 행을 2픽셀 옮긴 단조 회색이다.
        for (int y = 0; y < 16; y++)
        {
            // 한 행의 기울기다.
            for (int x = 0; x < 32; x++) { first[y * 32 + x] = (byte)(20 + x * 5); second[y * 32 + x] = (byte)(20 + Math.Max(x - 2, 0) * 5); }
        }
        Push(frames, first, 32, 32, 16, palette); Push(frames, second, 32, 32, 16, palette);
        Assert.Equal(0xff000000u | 95u * 0x010101u, frames.Midpoint[8 * 32 + 16]);
        Assert.Equal(0xff000000u | 90u * 0x010101u, frames.Current[8 * 32 + 16]);
    }

    /// <summary>잘못된 입력은 이력을 바꾸지 않고, 초기화·크기 변경은 이전 장면을 버린다.</summary>
    [Fact]
    public void ResetResizeAndInvalidInput()
    {
        var frames = new FrameInterpolation(); var palette = Palette(); var source = Enumerable.Repeat((byte)1, 64).ToArray();
        Push(frames, source, 8, 8, 8, palette); Push(frames, source, 8, 8, 8, palette);
        Assert.Throws<ArgumentException>(() => frames.Push(source, 7, 8, 8, new uint[64]));
        Assert.True(frames.HasHistory); Assert.Equal(8, frames.Width); Assert.Equal(0xffff0000u, frames.Current[0]);
        frames.Reset(); Assert.False(frames.HasHistory); Assert.Equal(0, frames.Width); Assert.Empty(frames.Midpoint);
        Push(frames, source, 8, 8, 8, palette); Assert.False(frames.HasHistory);
        Push(frames, Enumerable.Repeat((byte)2, 16).ToArray(), 4, 4, 4, palette);
        Assert.False(frames.HasHistory); Assert.Equal(4, frames.Width);
        Assert.Equal(0xff0000ffu, frames.Current[0]); Assert.Equal(0xff0000ffu, frames.Midpoint[0]);
    }

    /// <summary>홀수 이동과 8의 배수가 아닌 화면도 처리한다.</summary>
    [Fact]
    public void OddMotionAndPartialBlocks()
    {
        var frames = new FrameInterpolation(); var palette = Palette(); byte[] first = new byte[35 * 19], second = new byte[35 * 19];
        // 회색 기울기를 한 픽셀 옮긴다.
        for (int y = 0; y < 19; y++)
        {
            // 한 행의 기울기다.
            for (int x = 0; x < 35; x++) { first[y * 35 + x] = (byte)(20 + x * 4); second[y * 35 + x] = (byte)(20 + Math.Max(x - 1, 0) * 4); }
        }
        Push(frames, first, 35, 35, 19, palette); Push(frames, second, 35, 35, 19, palette);
        Assert.Equal(0xff000000u | 82u * 0x010101u, frames.Midpoint[9 * 35 + 16]);
        Push(frames, first, 35, 35, 19, palette);
        Assert.Equal(0xff000000u | 82u * 0x010101u, frames.Midpoint[9 * 35 + 16]);
        Assert.Equal(35 * 19, frames.Current.Length); Assert.NotEqual(0u, frames.Midpoint[^1]);
    }

    /// <summary>옛 숫자 값과 명령은 향상으로 읽지 않는다.</summary>
    [Fact]
    public void OnlyExactValuesSelectEnhanced()
    {
        Assert.Equal(1, FrameQualityOption.Parse("1"));
        // 기본으로 남아야 하는 값들이다.
        foreach (string? value in new[] { null, "", "0", "2", "75", "1.5", "1bad" }) Assert.Equal(0, FrameQualityOption.Parse(value));
        Assert.Equal(1, FrameQualityOption.ParseTarget("Patch1101.SetFrameQuality(1)"));
        Assert.Equal(0, FrameQualityOption.ParseTarget("patch1101.setframequality(0)"));
        // 명령으로 인정하지 않는 대상이다.
        foreach (string target in new[] { "Patch1101.SetFrameRate(60)", "Patch1101.SetFrameQuality(2)", "Patch1101.SetFrameQuality(01)", "Patch1101.SetFrameQuality(1) " })
            Assert.Null(FrameQualityOption.ParseTarget(target));
    }
}
