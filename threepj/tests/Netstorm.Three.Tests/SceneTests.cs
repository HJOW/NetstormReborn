using System.Diagnostics;
using System.Numerics;
using Netstorm.Three.Scene;

// threepj의 창 없는 시험을 담는 네임스페이스다. 2027-01-02 threepj 샘플에서 추가했다.
namespace Netstorm.Three.Tests;

/// <summary>1-1 지도·지형·카메라·길 찾기·모델을 실제 저장소 자료로 확인한다.</summary>
public sealed class SceneTests
{
    /// <summary>저장소의 최상위 폴더다.</summary>
    private static readonly string Root = FindRoot();
    /// <summary>모든 시험이 함께 읽는 1-1 지도다.</summary>
    private static readonly SampleMap Map = SampleMap.Load(Path.Combine(Root, "assets", "game-data"));

    /// <summary>실행 폴더에서 위로 올라가며 AGENTS.md가 있는 폴더를 찾는다.</summary>
    private static string FindRoot()
    {
        string folder = AppContext.BaseDirectory;
        // 찾을 때까지 한 단계씩 올라간다
        while (!File.Exists(Path.Combine(folder, "AGENTS.md"))) folder = Path.GetDirectoryName(folder) ?? throw new DirectoryNotFoundException("저장소를 찾지 못했다");
        return folder;
    }

    /// <summary>모델 파일 경로다.</summary>
    /// <param name="name">확장자를 뺀 이름이다.</param>
    private static string Model(string name) => Path.Combine(Root, "threepj", "assets", "models", name + ".glb");

    /// <summary>지도에서 읽은 지면과 객체 수가 원본 파일과 같다.</summary>
    [Fact]
    public void Map_MatchesOriginalCounts()
    {
        Assert.Equal(1505 + 13 * 9, Map.Land.Count);
        Assert.Equal(15, Map.Bridges.Count);
        var counts = Map.Objects.Where(item => !item.Extra).GroupBy(item => item.Type).ToDictionary(group => group.Key, group => group.Count());
        Assert.Equal((9, 2, 14, 8), (counts["sunArcher"], counts["priest"], counts["geyser"], counts["sunBlocker"]));
    }

    /// <summary>시범으로 더한 다섯 객체는 플레이어 섬 위에 완전히 올라가고 다른 객체와 겹치지 않는다.</summary>
    [Fact]
    public void Extras_StandOnPlayerIslandWithoutOverlap()
    {
        var extras = Map.Objects.Where(item => item.Extra).ToList();
        Assert.Equal(5, extras.Count);
        // 더한 객체마다 발자국을 확인한다
        foreach (SceneObject item in extras)
        {
            // 발자국의 모든 칸이 플레이어 섬(지역 0)이어야 한다
            for (int i = 0; i < item.FootX * item.FootY; i++)
            {
                var cell = ((int)(item.Center.X - item.FootX / 2f) + i % item.FootX, (int)(item.Center.Z - item.FootY / 2f) + i / item.FootX);
                Assert.True(Map.Land.TryGetValue(cell, out LandCell land) && land.Region == 0, $"{item.Type} {cell}");
            }
            Assert.DoesNotContain(Map.Objects, other => other != item && MathF.Abs(other.Center.X - item.Center.X) < (other.FootX + item.FootX) / 2f && MathF.Abs(other.Center.Z - item.Center.Z) < (other.FootY + item.FootY) / 2f);
        }
    }

    /// <summary>섬 윗면은 평평하게 위를 보고, 바위는 물가에서 틈 없이 이어진다.</summary>
    [Fact]
    public void Island_IsClosedAndFacesOutward()
    {
        IslandMesh island = IslandMesh.Build(Map.Land);
        Assert.Equal(["rain", "rock", "wind"], island.Tops.Keys.Order());
        // 윗면 정점은 모두 높이 0이고, 삼각형은 위에서 볼 때 시계 방향이다
        foreach (MeshData top in island.Tops.Values)
        {
            Assert.All(top.Vertices, vertex => Assert.Equal(0, vertex.Position.Y));
            Assert.All(top.Indices.Chunk(3), corner => Assert.True(Normal(top, corner).Y > 0));
        }
        var sides = new Dictionary<(Vector3, Vector3), int>();
        // 윗면과 바위를 합치면 모든 변을 두 면이 나눠 가져야 한다
        foreach (MeshData mesh in island.Tops.Values.Append(island.Rock))
        {
            Assert.All(mesh.Vertices, vertex => Assert.True(float.IsFinite(vertex.Position.LengthSquared()) && MathF.Abs(vertex.Normal.Length() - 1) < 0.001f));
            // 삼각형의 세 변을 방향 없이 센다
            foreach (int[] corner in mesh.Indices.Chunk(3))
            {
                // 변마다 두 끝점을 같은 순서로 맞춘다
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = mesh.Vertices[corner[i]].Position, b = mesh.Vertices[corner[(i + 1) % 3]].Position;
                    var key = (a.X, a.Y, a.Z).CompareTo((b.X, b.Y, b.Z)) < 0 ? (a, b) : (b, a);
                    sides[key] = sides.GetValueOrDefault(key) + 1;
                }
            }
        }
        Assert.All(sides, side => Assert.True(side.Value % 2 == 0, $"{side.Key} {side.Value}"));

        // 시계 방향을 앞면으로 본 면 방향이다
        static Vector3 Normal(MeshData mesh, int[] corner) => Vector3.Cross(mesh.Vertices[corner[2]].Position - mesh.Vertices[corner[0]].Position, mesh.Vertices[corner[1]].Position - mesh.Vertices[corner[0]].Position);
    }

    /// <summary>휠 단추 회전은 바라보는 점을 지키고, 휠은 높이만 바꾸며, 둘 다 한계를 넘지 않는다.</summary>
    [Fact]
    public void Camera_TurnsAroundFocusAndChangesHeight()
    {
        var camera = new CameraRig(new Vector3(112, 0, 114), Vector2.Zero, new Vector2(255));
        float height = camera.Height;
        camera.Turn(1.2f, 0.2f);
        Assert.Equal(height, camera.Height);
        Vector3 hit = CameraRig.HitGround(camera.Ray(0, 0, 16 / 9f))!.Value;
        Assert.True(Vector3.Distance(hit, camera.Focus) < 0.01f);
        camera.Lift(1);
        Assert.True(camera.Height < height);
        Assert.Equal(new Vector3(112, 0, 114), camera.Focus);
        camera.Lift(-100);
        camera.Turn(0, 10);
        Assert.Equal((CameraRig.MaxHeight, CameraRig.MaxPitch), (camera.Height, camera.Pitch));
        camera.Lift(100);
        camera.Turn(0, -10);
        Assert.Equal((CameraRig.MinHeight, CameraRig.MinPitch), (camera.Height, camera.Pitch));
        // 카메라를 돌린 뒤에도 앞으로 가기는 화면 위쪽으로 간다
        Vector3 before = camera.Focus;
        camera.Move(0, 5);
        Assert.True(Vector3.Distance(camera.Focus - before, camera.Forward * 5) < 0.001f);
    }

    /// <summary>처음 각도에서는 지면 한 칸이 원본의 16×11 비율로 보인다.</summary>
    [Fact]
    public void Camera_StartsWithOriginalCellRatio()
    {
        var camera = new CameraRig(new Vector3(100, 0, 100), Vector2.Zero, new Vector2(255));
        Matrix4x4 matrix = camera.View * camera.Projection(1);
        float width = Screen(new(100.5f, 0, 100)).X - Screen(new(99.5f, 0, 100)).X, depth = Screen(new(100, 0, 99.5f)).Y - Screen(new(100, 0, 100.5f)).Y;
        Assert.Equal(11 / 16f, depth / width, 0.01f);

        // 지면의 점을 화면 좌표로 옮긴다
        Vector2 Screen(Vector3 point)
        {
            Vector4 clip = Vector4.Transform(new Vector4(point, 1), matrix);
            return new Vector2(clip.X, clip.Y) / clip.W;
        }
    }

    /// <summary>시선은 상자에 닿는 거리를 돌려주고, 빗나가면 null이다.</summary>
    [Fact]
    public void Ray_HitsBoxOnlyWhenCrossing()
    {
        var down = (new Vector3(0.5f, 10, 0.5f), Vector3.Normalize(new Vector3(0.001f, -1, 0.001f)));
        Assert.Equal(8, CameraRig.HitBox(down, Vector3.Zero, new Vector3(1, 2, 1))!.Value, 0.01f);
        Assert.Null(CameraRig.HitBox(down, new Vector3(3, 0, 3), new Vector3(4, 2, 4)));
    }

    /// <summary>적 사제는 다리를 지나 받침 섬까지 갈 수 있고, 끊긴 섬으로는 갈 수 없다.</summary>
    [Fact]
    public void Path_UsesBridgesAndRejectsSeparateIslands()
    {
        Vector3 enemy = Map.Objects.First(item => item.Type == "priest" && item.Owner == 2).Center, player = Map.Objects.First(item => item.Type == "priest" && item.Owner == 1).Center;
        var path = WalkPath.Find(Map.IsWalkable, enemy, new Vector3(134.5f, 0, 137.5f));
        Assert.NotEmpty(path);
        Assert.Contains(path, point => Map.Bridges.Contains(((int)point.X, (int)point.Z)));
        Vector3 last = enemy;
        // 모든 걸음이 지날 수 있는 이웃 칸이어야 한다
        foreach (Vector3 point in path)
        {
            Assert.True(Map.IsWalkable((int)point.X, (int)point.Z));
            Assert.True(Vector3.Distance(last, point) < 2.2f);
            last = point;
        }
        Assert.Empty(WalkPath.Find(Map.IsWalkable, player, enemy));
        Assert.Empty(WalkPath.Find(Map.IsWalkable, player, new Vector3(1, 0, 1)));
    }

    /// <summary>요청한 일곱 종의 모델이 모두 읽히고 삼각형 예산 안에 있다.</summary>
    /// <param name="name">모델 파일 이름이다.</param>
    [Theory]
    [InlineData("sunArcher-base")]
    [InlineData("sunArcher-arm")]
    [InlineData("thunderCannon")]
    [InlineData("rainBlocker")]
    [InlineData("thunderVortex")]
    [InlineData("rainFactory")]
    [InlineData("dais")]
    public void Model_LoadsWithinBudget(string name)
    {
        GlbModel model = GlbModel.Load(Model(name));
        Assert.InRange(model.Mesh.Indices.Count / 3, 1000, 17000);
        Assert.NotEmpty(model.Image);
        Assert.Equal(0, model.BoneCount);
        // 앞면이 바깥을 향해야 한다: 시계 방향 면과 저장된 방향이 대부분 같은 쪽이다
        int same = model.Mesh.Indices.Chunk(3).Count(corner => Vector3.Dot(Vector3.Cross(
            model.Mesh.Vertices[corner[2]].Position - model.Mesh.Vertices[corner[0]].Position,
            model.Mesh.Vertices[corner[1]].Position - model.Mesh.Vertices[corner[0]].Position), model.Mesh.Vertices[corner[0]].Normal) >= 0);
        Assert.True(same > model.Mesh.Indices.Count / 3 * 0.95);
    }

    /// <summary>사제의 두 동작은 같은 메시를 쓰고, 시간에 따라 자세가 바뀌며, 키가 크게 달라지지 않는다.</summary>
    [Fact]
    public void Priest_PosesMoveOverTime()
    {
        GlbModel idle = GlbModel.Load(Model("priest-idle")), walk = GlbModel.Load(Model("priest-walk"));
        Assert.Equal(idle.Mesh.Vertices.Count, walk.Mesh.Vertices.Count);
        Assert.Equal((28, 28), (idle.BoneCount, walk.BoneCount));
        Assert.All(idle.Skin, skin => Assert.Equal(1, Vector4.Dot(skin.Weights, Vector4.One), 0.01f));
        MeshVertex[] first = new MeshVertex[walk.Mesh.Vertices.Count], second = new MeshVertex[first.Length];
        walk.Pose(0, first);
        walk.Pose(walk.Duration / 2, second);
        Assert.Contains(first.Zip(second), pair => Vector3.Distance(pair.First.Position, pair.Second.Position) > 0.1f);
        float height = second.Max(v => v.Position.Y) - second.Min(v => v.Position.Y), rest = walk.Max.Y - walk.Min.Y;
        Assert.InRange(height / rest, 0.85f, 1.1f);
        walk.Pose(walk.Duration, second);
        Assert.All(first.Zip(second), pair => Assert.True(Vector3.Distance(pair.First.Position, pair.Second.Position) < 0.001f));
        var watch = Stopwatch.StartNew();
        // 한 자세에 드는 시간을 여러 번 재어 평균한다
        for (int i = 0; i < 60; i++) walk.Pose(i / 60f, second);
        TestContext.Current.SendDiagnosticMessage($"자세 한 번 {watch.Elapsed.TotalMilliseconds / 60:F2}ms, 정점 {second.Length}");
        Console.WriteLine($"POSE {watch.Elapsed.TotalMilliseconds / 60:F2}ms 정점 {second.Length}");
    }

    /// <summary>지면 그림의 잡음은 반복 간격에서 이음새가 없다.</summary>
    [Fact]
    public void Noise_RepeatsWithoutSeam()
    {
        // 가장자리를 따라 여러 점에서 양쪽 값을 비교한다
        for (float t = 0; t < 8; t += 0.37f)
        {
            Assert.Equal(Noise.Fractal(0, t, 5, 7, 8), Noise.Fractal(8, t, 5, 7, 8), 0.0001f);
            Assert.Equal(Noise.Fractal(t, 0, 5, 7, 8), Noise.Fractal(t, 8, 5, 7, 8), 0.0001f);
        }
    }
}
