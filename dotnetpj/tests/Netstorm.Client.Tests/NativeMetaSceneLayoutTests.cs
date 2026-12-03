using Netstorm.Client;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 cpppj 배치 관측을 같은 입력과 비트로 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>원격 구역 두 링의 원본 배치 관측 검사다.</summary>
public sealed class NativeMetaSceneLayoutTests
{
    /// <summary>모드·반경·정수 경계의 768개 cpppj 관측을 비교한다.</summary>
    [Fact]
    public void MatchesCppLayoutObservations()
    {
        string[][] rows = X86Fixture.ReadFile("native-meta-scene-layout-cpp.tsv");
        Assert.Equal(768, rows.Length);
        // 각 행의 모드·반경·화면·정수 경계를 독립 재생한다.
        for (int i = 0; i < 768; i++)
        {
            int[] extents = [-15, 0, 1, 5, 22, 30], remaining = [-1, 0, 8, 50];
            float[] radii = [0, 16, 22, 60];
            int extent = extents[(i / 4) % 6], left = remaining[(i / 24) % 4];
            var geometry = new ChallengeGeometry
            {
                FirstRadius = radii[(i / 96) % 4], SecondRadius = radii[(i / 384) % 2 + 1],
                OriginX = 55.25f, OriginY = -3.5f,
            };
            uint flags = (i & 2) != 0 ? 16u : 0, mode = (i & 1) != 0 ? 1u : 0;
            int width = (i & 4) != 0 ? 640 : 1024, height = (i & 4) != 0 ? 480 : 768;
            int targetX = (i & 8) != 0 ? 2147483600 : -100, targetY = (i & 16) != 0 ? -2147483600 : 200;
            var result = NativeMetaSceneLayout.Compute(geometry, mode, flags, targetX, targetY, width, height, extent, left);
            string line = $"L{i}\t{result.FirstCount},{result.SecondCount}\t{BitConverter.DoubleToUInt64Bits(result.FirstRadius)},{BitConverter.DoubleToUInt64Bits(result.SecondRadius)}\t{BitConverter.SingleToUInt32Bits(result.OriginX)},{BitConverter.SingleToUInt32Bits(result.OriginY)}";
            Assert.Equal(string.Join('\t', rows[i]), line);
        }
    }
}
