using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>지면·바위·구름 그림을 계산으로 만든다. 가장자리가 이어져 반복해 깔 수 있다.</summary>
public static class GroundTexture
{
    /// <summary>그림 한 변의 픽셀 수다.</summary>
    public const int Size = 512;

    /// <summary>원소별 지면의 어두운 색과 밝은 색이다. 원본 화면의 눈밭·풀밭 색을 따랐다.</summary>
    private static readonly Dictionary<string, (Vector3 Dark, Vector3 Light)> Colors = new()
    {
        ["rain"] = (new(0.44f, 0.46f, 0.58f), new(0.68f, 0.70f, 0.80f)),
        ["wind"] = (new(0.25f, 0.36f, 0.13f), new(0.47f, 0.60f, 0.25f)),
        ["sun"] = (new(0.62f, 0.48f, 0.26f), new(0.88f, 0.76f, 0.48f)),
        ["thunder"] = (new(0.24f, 0.20f, 0.24f), new(0.48f, 0.40f, 0.44f)),
        [SampleMap.SupportTheme] = (new(0.42f, 0.34f, 0.22f), new(0.66f, 0.58f, 0.38f)),
        ["cliff"] = (new(0.50f, 0.46f, 0.42f), new(1f, 0.96f, 0.90f)),
        ["cloud"] = (new(0.30f, 0.29f, 0.37f), new(0.60f, 0.59f, 0.70f)),
        ["water"] = (new(0.42f, 0.72f, 0.76f), new(0.78f, 0.96f, 0.96f)),
    };

    /// <summary>이름에 맞는 그림을 RGBA 바이트로 만든다.</summary>
    /// <param name="theme">원소 이름, 또는 cliff(바위)·cloud(구름)·water(물)다. 모르는 이름은 sun으로 본다.</param>
    public static byte[] Create(string theme)
    {
        var (dark, light) = Colors.TryGetValue(theme, out var found) ? found : Colors["sun"];
        bool soft = theme is "cloud" or "water";
        int seed = theme.Length * 31 + theme[0], octaves = soft ? 4 : 6, period = soft ? 4 : 8;
        var pixels = new byte[Size * Size * 4];
        // 줄마다 독립이라 여러 줄을 함께 계산한다
        Parallel.For(0, Size, y =>
        {
            // 한 줄의 픽셀을 왼쪽부터 채운다
            for (int x = 0; x < Size; x++)
            {
                float value = Noise.Fractal(x * (float)period / Size, y * (float)period / Size, octaves, seed, period);
                // 지면에는 알갱이를 더해 가까이 봐도 밋밋하지 않게 한다
                if (!soft) value = value * 0.75f + Noise.Hash(x / 2, y / 2, seed) * 0.25f;
                Vector3 color = Vector3.Lerp(dark, light, Math.Clamp((value - 0.5f) * 1.8f + 0.5f, 0, 1)) * 255;
                int at = (y * Size + x) * 4;
                pixels[at] = (byte)color.X;
                pixels[at + 1] = (byte)color.Y;
                pixels[at + 2] = (byte)color.Z;
                pixels[at + 3] = 255;
            }
        });
        return pixels;
    }
}
