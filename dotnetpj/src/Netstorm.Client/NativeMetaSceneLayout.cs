using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 원격 메타 구역의 두 링 정원·반경·중심을 원본 저장 폭으로 계산한다.
namespace Netstorm.Client;

/// <summary>현재 호출에서 선택한 두 링과 중심이다.</summary>
/// <param name="FirstCount">첫 링의 현재 정원이다.</param>
/// <param name="SecondCount">둘째 링의 현재 정원이다.</param>
/// <param name="FirstRadius">첫 링의 선택된 반경이다.</param>
/// <param name="SecondRadius">둘째 링의 선택된 반경이다.</param>
/// <param name="OriginX">원본 float로 저장된 가로 중심이다.</param>
/// <param name="OriginY">원본 float로 저장된 세로 중심이다.</param>
public readonly record struct MetaSceneRings(int FirstCount, int SecondCount, double FirstRadius, double SecondRadius, float OriginX, float OriginY);

/// <summary>0047dd60의 원격 구역 배치 계산이다.</summary>
public static class NativeMetaSceneLayout
{
    /// <summary>원본 double PI 상수다.</summary>
    private const double Pi = 3.1415927410125732;
    /// <summary>원본 float 역수 상수다.</summary>
    private const float Inverse22 = 0.04545454680919647f;
    /// <summary>지정 반경의 원본 FTOL 정원을 계산한다.</summary>
    private static int Capacity(int extent, double radius) => RawCameraView.FtolLow(Pi / Math.Asin(extent / radius));
    /// <summary>현재 모드의 두 링 정원과 선택 반경·화면 중심을 계산한다.</summary>
    public static MetaSceneRings Compute(ChallengeGeometry geometry, uint mode, uint screenFlags, int targetX, int targetY, int width, int height, int extent, int remaining)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        int first, second;
        double firstRadius, secondRadius;
        float x, y;
        if (mode != 0)
        {
            x = geometry.OriginX;
            y = geometry.OriginY;
            bool wide = (screenFlags & 0x10) != 0;
            double r1 = geometry.FirstRadius, r2 = geometry.SecondRadius;
            int cap = Capacity(extent, r1);
            first = cap < remaining ? cap : remaining;
            remaining = unchecked(remaining - first);
            firstRadius = wide ? r1 * 60.0f * Inverse22 : r1;
            cap = Capacity(extent, r2);
            second = cap < remaining ? cap : remaining;
            secondRadius = wide ? r2 * 60.0f * Inverse22 : r2;
        }
        else
        {
            x = (float)((double)unchecked(targetX + width) * 0.03125f);
            y = (float)((double)unchecked(targetY + height) * Inverse22);
            int cap = RawCameraView.FtolLow(Pi / Math.Asin(extent * (1.0 / 22.0)));
            first = cap < remaining ? cap : remaining;
            remaining = unchecked(remaining - first);
            second = cap < remaining ? cap : remaining;
            firstRadius = secondRadius = (screenFlags & 0x10) != 0 ? 60.0 : 22.0;
        }
        return new(first, second, firstRadius, secondRadius, x, y);
    }
}
