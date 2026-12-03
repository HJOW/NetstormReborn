// 원격 메타 구역의 선택된 링 슬롯을 원본 저장 폭으로 계산한다.
namespace Netstorm.Client;

/// <summary>메타 장면의 링 슬롯 좌표 계산이다.</summary>
public static class NativeMetaScenePosition
{
    /// <summary>원본이 사용하는 두 배 원주율의 double 저장값이다.</summary>
    private const double FullCircle = 6.2831854820251465;

    /// <summary>정원과 슬롯 및 선택된 반경·중심으로 float 좌표를 만든다.</summary>
    public static (float X, float Y) Compute(int capacity, int slot, double radius, float originX, float originY)
    {
        double angle = FullCircle / capacity * slot;
        return ((float)(Math.Cos(angle) * radius + originX), (float)(Math.Sin(angle) * radius + originY));
    }
}
