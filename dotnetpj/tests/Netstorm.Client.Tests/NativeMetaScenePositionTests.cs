using Netstorm.Client;
using Netstorm.Tests;

// 원본 식을 추출한 cpppj 슬롯 좌표 관측을 비트 단위로 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 구역 링 슬롯 좌표 검사다.</summary>
public sealed class NativeMetaScenePositionTests
{
    /// <summary>정원·슬롯·반경·중심의 504개 cpppj 관측을 비교한다.</summary>
    [Fact]
    public void MatchesCppPositionObservations()
    {
        string[][] rows = X86Fixture.ReadFile("native-meta-scene-position-cpp.tsv");
        Assert.Equal(504, rows.Length);
        int[] capacities = [-1, 0, 1, 2, 3, 39, 50], slots = [-1, 0, 1, 2, 7, 50];
        double[] radii = [-22, 0, 22, 60];
        float[] origins = [-1000000f, 0f, 1000000f];
        int index = 0;
        // 각 정원에 대해 원본이 계산할 슬롯을 순회한다.
        foreach (int capacity in capacities)
        // 각 슬롯에 현재 반경을 선택한다.
        foreach (int slot in slots)
        // 각 반경에 현재 중심 좌표를 선택한다.
        foreach (double radius in radii)
        // 각 중심별 float 저장 비트를 원본 관측과 비교한다.
        foreach (float origin in origins)
        {
            var point = NativeMetaScenePosition.Compute(capacity, slot, radius, origin, -origin);
            string actual = $"P{index}\t{BitConverter.SingleToUInt32Bits(point.X)},{BitConverter.SingleToUInt32Bits(point.Y)}";
            Assert.Equal(string.Join('\t', rows[index]), actual);
            index++;
        }
    }
}
