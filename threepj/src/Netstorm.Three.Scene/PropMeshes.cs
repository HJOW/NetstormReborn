using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>다리와, 아직 모델을 만들지 않은 객체의 임시 모형을 만든다.</summary>
public static class PropMeshes
{
    /// <summary>다리 바닥의 두께다.</summary>
    private const float BridgeDepth = 0.22f;
    /// <summary>다리 옆 난간의 두께다.</summary>
    private const float RailWidth = 0.12f;

    /// <summary>다리 칸마다 나무 바닥을 놓고, 이어지지 않은 쪽에 어두운 난간을 세운다.</summary>
    /// <param name="map">다리와 섬 칸을 가진 지도다.</param>
    public static MeshData Bridges(SampleMap map)
    {
        var mesh = new MeshData();
        var wood = new Vector3(0.86f, 0.58f, 0.34f);
        var rail = new Vector3(0.24f, 0.17f, 0.15f);
        // 칸 하나가 상자 하나다
        foreach (var (x, y) in map.Bridges)
        {
            mesh.Box(new Vector3(x, -BridgeDepth, y), new Vector3(x + 1, 0, y + 1), wood);
            if (!map.IsWalkable(x - 1, y)) Rail(x, y, x + RailWidth, y + 1);
            if (!map.IsWalkable(x + 1, y)) Rail(x + 1 - RailWidth, y, x + 1, y + 1);
            if (!map.IsWalkable(x, y - 1)) Rail(x, y, x + 1, y + RailWidth);
            if (!map.IsWalkable(x, y + 1)) Rail(x, y + 1 - RailWidth, x + 1, y + 1);
        }
        return mesh;

        // 바닥보다 조금 높고 깊은 가장자리 보를 놓는다
        void Rail(float x0, float z0, float x1, float z1) => mesh.Box(new Vector3(x0, -BridgeDepth - 0.12f, z0), new Vector3(x1, 0.07f, z1), rail);
    }

    /// <summary>모델이 없는 타입의 임시 모형이다. 모르는 타입은 null이다. 원점은 발자국 가운데의 지면이다.</summary>
    /// <param name="type">원본 타입 이름이다.</param>
    public static MeshData? Placeholder(string type)
    {
        var mesh = new MeshData();
        switch (type)
        {
            case "geyser":
                // 둥글게 늘어선 바위 기둥과 가운데 물줄기다
                for (int i = 0; i < 9; i++)
                {
                    float angle = MathF.PI * (0.95f + i * 0.14f), height = 1.1f + Noise.Hash(i, 2) * 1.9f;
                    mesh.Lathe(new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle) * 0.8f), [(0.34f, 0), (0.28f, height * 0.6f), (0.02f, height)], 6, new Vector3(0.55f, 0.34f, 0.18f));
                }
                mesh.Lathe(Vector3.Zero, [(0.75f, 0), (0.62f, 0.25f), (0.5f, 0.2f), (0, 0.2f)], 12, new Vector3(0.62f, 0.66f, 0.78f));
                mesh.Lathe(Vector3.Zero, [(0.16f, 0.2f), (0.12f, 1.6f), (0.3f, 2.3f), (0, 2.5f)], 8, new Vector3(0.95f, 0.97f, 1f));
                return mesh;
            case "windBattery":
                // 노란 결정이 얹힌 회색 받침이다
                mesh.Lathe(Vector3.Zero, [(1.25f, 0), (1.0f, 0.35f), (0.55f, 1.2f), (0.6f, 1.35f), (0, 1.35f)], 8, new Vector3(0.58f, 0.58f, 0.66f));
                mesh.Lathe(new Vector3(0, 1.35f, 0), [(0.28f, 0), (0.42f, 0.5f), (0, 1.5f)], 6, new Vector3(0.98f, 0.88f, 0.42f));
                return mesh;
            case "sunBlocker":
                // 청록 지붕을 얹은 흰 탑이다
                mesh.Lathe(Vector3.Zero, [(1.25f, 0), (1.2f, 0.25f), (0.62f, 0.3f), (0.62f, 2.2f), (0.95f, 2.3f), (0.9f, 2.6f), (0, 3.3f)], 12, new Vector3(0.45f, 0.70f, 0.68f));
                mesh.Lathe(Vector3.Zero, [(0.70f, 0.3f), (0.70f, 2.15f)], 12, new Vector3(0.86f, 0.82f, 0.74f));
                return mesh;
            case "rainVortex":
                // 물이 고인 둥근 돌 그릇이다
                mesh.Lathe(Vector3.Zero, [(3.7f, 0), (3.6f, 0.9f), (2.9f, 1.5f), (2.3f, 1.3f), (2.2f, 0.9f)], 20, new Vector3(0.52f, 0.52f, 0.56f));
                mesh.Lathe(new Vector3(0, 0.95f, 0), [(2.3f, 0), (0, 0.02f)], 20, new Vector3(0.62f, 0.90f, 0.93f));
                // 둘레에 작은 기둥 여덟 개를 세운다
                for (int i = 0; i < 8; i++)
                {
                    float angle = MathF.Tau * i / 8;
                    mesh.Lathe(new Vector3(MathF.Cos(angle) * 3.3f, 0.6f, MathF.Sin(angle) * 3.3f), [(0.5f, 0), (0.42f, 1.3f), (0, 1.8f)], 8, new Vector3(0.74f, 0.72f, 0.68f));
                }
                return mesh;
            case "windVortex":
                // 겹친 꽃잎 벽과 뒤쪽 바늘탑이다
                mesh.Lathe(Vector3.Zero, [(3.5f, 0), (3.8f, 1.1f), (2.9f, 1.3f), (2.6f, 0.9f), (2.0f, 1.0f), (2.1f, 1.9f), (1.3f, 2.0f), (0, 2.5f)], 9, new Vector3(0.72f, 0.48f, 0.30f));
                // 왼쪽에서 오른쪽으로 점점 높아지는 탑이다
                for (int i = 0; i < 5; i++)
                {
                    mesh.Lathe(new Vector3(-2f + i * 0.85f, 1, -1.9f), [(0.32f, 0), (0.02f, 2f + i * 1.0f)], 6, new Vector3(0.66f, 0.56f, 0.46f));
                }
                return mesh;
            case "residence":
                // 낮은 집 세 채와 굴뚝이다
                mesh.Box(new Vector3(-1.5f, 0, -1.2f), new Vector3(0.3f, 0.9f, 0.1f), new Vector3(0.56f, 0.33f, 0.22f));
                mesh.Box(new Vector3(0.5f, 0, -0.9f), new Vector3(1.6f, 0.7f, 0.4f), new Vector3(0.60f, 0.38f, 0.25f));
                mesh.Lathe(new Vector3(-0.6f, 0.9f, -0.55f), [(1.15f, 0), (0, 0.8f)], 4, new Vector3(0.42f, 0.22f, 0.15f));
                mesh.Lathe(new Vector3(1.05f, 0.7f, -0.25f), [(0.9f, 0), (0, 0.6f)], 4, new Vector3(0.45f, 0.25f, 0.17f));
                mesh.Lathe(new Vector3(-1.4f, 0, 0.4f), [(0.14f, 0), (0.12f, 1.9f)], 8, new Vector3(0.35f, 0.32f, 0.32f));
                mesh.Lathe(new Vector3(0.1f, 0, 1.0f), [(0.5f, 0), (0.55f, 0.35f), (0.4f, 0.3f), (0, 0.15f)], 10, new Vector3(0.62f, 0.50f, 0.36f));
                return mesh;
            default:
                return null;
        }
    }
}
