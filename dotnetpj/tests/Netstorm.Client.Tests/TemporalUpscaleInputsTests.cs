using System.Runtime.InteropServices;
using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 TemporalUpscaleInputsTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>FSR 3.1에 줄 움직임·깊이·반응 마스크를 정지·카메라·유닛 장면으로 확인한다.</summary>
/// <remarks>2026-12-27 DN-FSR31-2(2.490)에서 추가했다.</remarks>
public sealed class TemporalUpscaleInputsTests
{
    /// <summary>시간 업스케일 입력 시험에 쓰는 화면 크기(픽셀)다.</summary>
    private const int Width = 64, Height = 48;

    /// <summary>월드의 한 점에 고유한 색을 준다.</summary>
    private static uint World(int x, int y) => 0xff000000u | (uint)((x * 7919 ^ y * 104729) & 0xffffff);

    /// <summary>카메라 위치의 월드에 고정 표시와 유닛 하나를 얹은 화면을 만든다.</summary>
    private static byte[] Frame(int cameraX, int cameraY, int unitX = -100, bool panel = false)
    {
        var result = new uint[Width * Height];
        // 월드, 유닛, 고정 표시 순서로 덮는다.
        for (int y = 0; y < Height; y++)
            // 한 행의 픽셀마다 월드, 유닛, 고정 표시 색을 덮어 쓴다.
            for (int x = 0; x < Width; x++)
            {
                uint color = World(x + cameraX, y + cameraY);
                int ux = x + cameraX - unitX, uy = y + cameraY - 16;
                if (ux is >= 0 and < 16 && uy is >= 0 and < 16) color = 0xffff0000u | (uint)(ux * 16 + uy);
                if (panel && y < 8) color = 0xff00ff00u | (uint)(x << 16);
                result[y * Width + x] = color;
            }
        return MemoryMarshal.AsBytes(result.AsSpan()).ToArray();
    }

    /// <summary>첫 화면과 크기 변경은 누적을 버리고, 같은 화면은 움직임 없이 모두 누적한다.</summary>
    [Fact]
    public void FirstFrameResetsAndStillFrameAccumulates()
    {
        var inputs = new TemporalUpscaleInputs();
        inputs.Build(Frame(100, 100), Width, Height, 100, 100);
        Assert.True(inputs.Reset);
        inputs.Build(Frame(100, 100), Width, Height, 100, 100);
        Assert.False(inputs.Reset); Assert.Equal(0, inputs.UnmatchedPixels);
        Assert.All(inputs.Motion, value => Assert.Equal((Half)0, value)); Assert.All(inputs.Reactive, value => Assert.Equal(0, value));
        inputs.Build(new byte[32 * 32 * 4], 32, 32, 100, 100);
        Assert.True(inputs.Reset);
    }

    /// <summary>카메라가 움직이면 월드는 그만큼 이전 자리를 가리키고 고정 표시는 제자리에 남는다. 새로 드러난 가장자리만 누적하지 않는다.</summary>
    [Fact]
    public void CameraMovesWorldButNotPanel()
    {
        var inputs = new TemporalUpscaleInputs();
        inputs.Build(Frame(100, 100, panel: true), Width, Height, 100, 100);
        inputs.Build(Frame(110, 97, panel: true), Width, Height, 110, 97);
        int world = 30 * Width + 20, panel = 4 * Width + 20, edge = 30 * Width + Width - 1;
        Assert.Equal(((Half)10, (Half)(-3)), (inputs.Motion[world * 2], inputs.Motion[world * 2 + 1]));
        Assert.Equal(((Half)0, (Half)0), (inputs.Motion[panel * 2], inputs.Motion[panel * 2 + 1]));
        Assert.True(inputs.Depth[panel] < inputs.Depth[world]);
        Assert.Equal(0, inputs.Reactive[world]); Assert.Equal(0, inputs.Reactive[panel]); Assert.Equal(255, inputs.Reactive[edge]);
        Assert.False(inputs.Reset);
    }

    /// <summary>유닛만 움직이면 유닛은 자기 이동을, 유닛이 비킨 자리는 누적하지 않음을 받는다.</summary>
    [Fact]
    public void UnitGetsOwnMotionAndUncoveredGroundReacts()
    {
        var inputs = new TemporalUpscaleInputs();
        inputs.Build(Frame(0, 0, 16), Width, Height, 0, 0);
        inputs.Build(Frame(0, 0, 19), Width, Height, 0, 0);
        int unit = 24 * Width + 28, uncovered = 24 * Width + 17;
        Assert.Equal(((Half)(-3), (Half)0), (inputs.Motion[unit * 2], inputs.Motion[unit * 2 + 1])); Assert.Equal(0, inputs.Reactive[unit]);
        Assert.Equal(255, inputs.Reactive[uncovered]);
    }

    /// <summary>장면이 통째로 바뀌거나 카메라가 화면보다 멀리 뛰면 누적을 버린다. 크기가 틀린 입력은 거부한다.</summary>
    [Fact]
    public void SceneChangeAndJumpReset()
    {
        var inputs = new TemporalUpscaleInputs();
        inputs.Build(Frame(0, 0), Width, Height, 0, 0);
        inputs.Build(Frame(5000, 900), Width, Height, 0, 0); Assert.True(inputs.Reset);
        inputs.Build(Frame(5000, 900), Width, Height, 0, 0); Assert.False(inputs.Reset);
        inputs.Build(Frame(9000, 900), Width, Height, 4000, 0); Assert.True(inputs.Reset);
        Assert.Throws<ArgumentException>(() => inputs.Build(new byte[8], Width, Height, 0, 0));
    }
}
