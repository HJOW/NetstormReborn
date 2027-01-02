using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>간헐천에서 솟는 물을 만든다. 모양이 계속 바뀌는 부분이라 모델 대신 계산으로 만든다(2027-01-02 추가).</summary>
public static class WaterMeshes
{
    /// <summary>간헐천 물줄기 한 바퀴의 장 수다. 원본 물줄기 그림도 17장을 되풀이한다.</summary>
    public const int SprayFrames = 16;
    /// <summary>물방울 수다.</summary>
    private const int Drops = 280;
    /// <summary>물줄기 밑과 꼭대기의 높이(칸)다.</summary>
    private const float SprayBottom = 0.5f, SprayTop = 4.1f;

    /// <summary>솟는 물방울 한 장이다. 마지막 장 다음에 첫 장이 이어진다.</summary>
    /// <param name="frame">0부터 <see cref="SprayFrames"/> - 1까지의 장 번호다.</param>
    public static MeshData Spray(int frame)
    {
        var mesh = new MeshData();
        // 물방울마다 출발 시각과 방향이 다르다
        for (int i = 0; i < Drops; i++)
        {
            float life = (frame / (float)SprayFrames + Noise.Hash(i, 1)) % 1, angle = MathF.Tau * Noise.Hash(i, 2);
            // 위로 갈수록 느려지고 옆으로 퍼진다
            float height = float.Lerp(SprayBottom, SprayTop, 1 - (1 - life) * (1 - life)) - Noise.Hash(i, 3) * 0.5f * life;
            float spread = Noise.Hash(i, 4) * (0.12f + 0.30f * life * life), size = (0.028f + 0.034f * Noise.Hash(i, 5)) * (1.15f - 0.6f * life);
            Drop(mesh, new Vector3(MathF.Cos(angle) * spread, height, MathF.Sin(angle) * spread), size, Vector3.Lerp(new(0.78f, 0.85f, 0.94f), Vector3.One, Noise.Hash(i, 6)));
        }
        return mesh;
    }

    /// <summary>팔면체 물방울 하나를 더한다.</summary>
    /// <param name="mesh">더할 메시다.</param>
    /// <param name="center">가운데다.</param>
    /// <param name="size">반지름이다. 세로로는 조금 길다.</param>
    /// <param name="color">색이다.</param>
    private static void Drop(MeshData mesh, Vector3 center, float size, Vector3 color)
    {
        int start = mesh.Vertices.Count;
        ReadOnlySpan<Vector3> corners = [Vector3.UnitY, -Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitX, -Vector3.UnitZ];
        // 위·아래와 둘레의 네 점이다
        foreach (Vector3 corner in corners) mesh.Vertices.Add(new MeshVertex(center + corner * new Vector3(size, size * 1.6f, size), corner, Vector2.Zero, color));
        // 둘레를 돌며 위아래 삼각형을 채운다
        for (int i = 0; i < 4; i++)
        {
            int a = 2 + i, b = 2 + (i + 1) % 4;
            Vector3 side = corners[a] + corners[b];
            mesh.Triangle(start, start + a, start + b, side + Vector3.UnitY);
            mesh.Triangle(start + 1, start + a, start + b, side - Vector3.UnitY);
        }
    }
}
