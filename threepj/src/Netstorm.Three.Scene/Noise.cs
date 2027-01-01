// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>같은 입력에 늘 같은 값을 주는 잡음 함수다. 지형 굴곡과 지면 그림에 쓴다.</summary>
public static class Noise
{
    /// <summary>정수 좌표에서 0~1 사이의 고정 난수를 만든다.</summary>
    /// <param name="x">가로 번호다.</param>
    /// <param name="y">세로 번호다.</param>
    /// <param name="seed">모양을 바꾸는 번호다.</param>
    public static float Hash(int x, int y, int seed = 0)
    {
        uint value = unchecked((uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u);
        value = unchecked((value ^ (value >> 13)) * 1274126177u);
        return ((value ^ (value >> 16)) & 0xffffff) / (float)0xffffff;
    }

    /// <summary>이웃 난수를 부드럽게 이은 0~1 값이다. period를 주면 그 간격으로 이음새 없이 반복한다.</summary>
    /// <param name="x">가로 좌표다.</param>
    /// <param name="y">세로 좌표다.</param>
    /// <param name="seed">모양을 바꾸는 번호다.</param>
    /// <param name="period">반복 간격이다. 0이면 반복하지 않는다.</param>
    public static float Smooth(float x, float y, int seed = 0, int period = 0)
    {
        int left = (int)MathF.Floor(x), top = (int)MathF.Floor(y);
        float u = x - left, v = y - top;
        u = u * u * (3 - 2 * u);
        v = v * v * (3 - 2 * v);
        return float.Lerp(float.Lerp(At(left, top), At(left + 1, top), u), float.Lerp(At(left, top + 1), At(left + 1, top + 1), u), v);

        // 반복 간격 안으로 접은 격자점의 난수다
        float At(int px, int py) => period > 0 ? Hash((px % period + period) % period, (py % period + period) % period, seed) : Hash(px, py, seed);
    }

    /// <summary>크기를 절반씩 줄인 잡음을 겹친 0~1 값이다.</summary>
    /// <param name="x">가로 좌표다.</param>
    /// <param name="y">세로 좌표다.</param>
    /// <param name="octaves">겹치는 횟수다.</param>
    /// <param name="seed">모양을 바꾸는 번호다.</param>
    /// <param name="period">첫 겹의 반복 간격이다. 0이면 반복하지 않는다.</param>
    public static float Fractal(float x, float y, int octaves, int seed = 0, int period = 0)
    {
        float sum = 0, weight = 0.5f, total = 0;
        // 겹마다 간격은 절반, 세기도 절반으로 줄인다
        for (int i = 0; i < octaves; i++)
        {
            sum += Smooth(x, y, seed + i, period) * weight;
            total += weight;
            weight /= 2;
            x *= 2;
            y *= 2;
            period *= 2;
        }
        return sum / total;
    }
}
