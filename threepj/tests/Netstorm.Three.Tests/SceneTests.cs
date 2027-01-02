using System.Diagnostics;
using System.Numerics;
using Netstorm.Assets;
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
        // 원본 1-1의 다리 15칸에 시범 다리 7칸을 더했다
        Assert.Equal(15 + 7, Map.Bridges.Count);
        Assert.Equal(15 + 1, Map.Bridges.Values.Count(cell => cell.State == BridgeState.Normal));
        var counts = Map.Objects.Where(item => !item.Extra).GroupBy(item => item.Type).ToDictionary(group => group.Key, group => group.Count());
        Assert.Equal((9, 2, 14, 8), (counts["sunArcher"], counts["priest"], counts["geyser"], counts["sunBlocker"]));
    }

    /// <summary>시범으로 더한 열다섯 객체는 플레이어 섬 위에 완전히 올라가고 다른 객체와 겹치지 않는다.</summary>
    [Fact]
    public void Extras_StandOnPlayerIslandWithoutOverlap()
    {
        var extras = Map.Objects.Where(item => item.Extra).ToList();
        Assert.Equal(15, extras.Count);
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
        Assert.Contains(path, point => Map.Bridges.ContainsKey(((int)point.X, (int)point.Z)));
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

    /// <summary>건물 모델이 모두 읽히고 삼각형 예산 안에 있다.</summary>
    /// <param name="name">모델 파일 이름이다.</param>
    [Theory]
    [InlineData("sunArcher-base")]
    [InlineData("sunArcher-arm")]
    [InlineData("thunderCannon")]
    [InlineData("rainBlocker")]
    [InlineData("thunderVortex")]
    [InlineData("rainFactory")]
    [InlineData("dais")]
    [InlineData("rainVortex")]
    [InlineData("windVortex")]
    [InlineData("sunFactory")]
    [InlineData("windFactory")]
    [InlineData("thunderFactory")]
    [InlineData("geyser")]
    [InlineData("windBattery")]
    [InlineData("sunBlocker")]
    [InlineData("residence")]
    [InlineData("sunCannon-base")]
    [InlineData("sunCannon-barrel")]
    [InlineData("sunAviary")]
    [InlineData("sunFlyer")]
    [InlineData("sunFence")]
    [InlineData("rainBattery")]
    [InlineData("thunderBattery")]
    [InlineData("nugget")]
    public void Model_LoadsWithinBudget(string name)
    {
        GlbModel model = GlbModel.Load(Model(name));
        Assert.InRange(model.Mesh.Indices.Count / 3, 500, 17000);
        Assert.NotEmpty(model.Image);
        Assert.Equal(0, model.BoneCount);
        // 앞면이 바깥을 향해야 한다: 시계 방향 면과 저장된 방향이 대부분 같은 쪽이다.
        // 썬더 워크샾은 겹겹이 쌓인 나뭇잎의 접힌 면 때문에 91%다. 건물 면은 모두 맞다
        int same = model.Mesh.Indices.Chunk(3).Count(corner => Vector3.Dot(Vector3.Cross(
            model.Mesh.Vertices[corner[2]].Position - model.Mesh.Vertices[corner[0]].Position,
            model.Mesh.Vertices[corner[1]].Position - model.Mesh.Vertices[corner[0]].Position), model.Mesh.Vertices[corner[0]].Normal) >= 0);
        Assert.True(same > model.Mesh.Indices.Count / 3 * 0.9);
    }

    /// <summary>지도에 나오는 모든 객체에 모델 파일이 있다. 임시 모형은 남지 않는다.</summary>
    [Fact]
    public void Map_EveryObjectHasModel()
    {
        // 부품이 나뉜 발사기·캐논과 동작이 나뉜 캐릭터는 파일 이름이 다르다
        Assert.All(Map.Objects.Select(item => item.Type).Distinct(), type => Assert.True(
            File.Exists(Model(type switch { "sunArcher" or "sunCannon" => type + "-base", "priest" or "sunWalker" => type + "-idle", _ => type })), type));
    }

    /// <summary>다리 조각은 칸에 꼭 맞고, 윗면이 그림자 높이보다 낮으며, 삼각형이 적다.</summary>
    /// <param name="name">모델 파일 이름이다.</param>
    [Theory]
    [InlineData("bridge-deck")]
    [InlineData("bridge-cracked")]
    [InlineData("bridge-hard")]
    [InlineData("bridge-rail")]
    [InlineData("bridge-end")]
    [InlineData("bridge-end-hard")]
    public void BridgePiece_FitsCell(string name)
    {
        GlbModel model = GlbModel.Load(Model(name));
        Assert.InRange(model.Mesh.Indices.Count / 3, 100, 2000);
        var mesh = new MeshData();
        mesh.Append(model.Mesh, model.Fit(BridgeLayout.Size(name)));
        Vector3 size = BridgeLayout.Size(name);
        Assert.Equal(0, mesh.Vertices.Max(vertex => vertex.Position.Y), 0.001f);
        Assert.Equal(size.X / 2, mesh.Vertices.Max(vertex => vertex.Position.X), 0.001f);
        Assert.Equal(-size.Z / 2, mesh.Vertices.Min(vertex => vertex.Position.Z), 0.001f);
        Assert.Equal(-size.Y, mesh.Vertices.Min(vertex => vertex.Position.Y), 0.001f);
    }

    /// <summary>걷는 유닛의 방향 글자는 북쪽(-Z)부터 시계 방향으로 45도씩 돈다.</summary>
    [Theory]
    [InlineData('A', 0, -1)]
    [InlineData('C', 1, 0)]
    [InlineData('E', 0, 1)]
    [InlineData('G', -1, 0)]
    public void Walker_FacesTheLetterDirection(char side, float x, float z)
    {
        Vector3 facing = Vector3.TransformNormal(Vector3.UnitZ, Matrix4x4.CreateRotationY(Assert.NotNull(UnitPose.Walker(side))));
        Assert.True(Vector3.Distance(new Vector3(x, 0, z), facing) < 0.001f);
        Assert.Null(UnitPose.Walker('K'));
    }

    /// <summary>네 방향 글자 L·M·N·O는 북·동·남·서다.</summary>
    [Theory]
    [InlineData('L', 0, -1)]
    [InlineData('M', 1, 0)]
    [InlineData('N', 0, 1)]
    [InlineData('O', -1, 0)]
    public void Quarter_FacesTheLetterDirection(char side, float x, float z)
    {
        Vector3 facing = Vector3.TransformNormal(Vector3.UnitZ, Matrix4x4.CreateRotationY(Assert.NotNull(UnitPose.Quarter(side))));
        Assert.True(Vector3.Distance(new Vector3(x, 0, z), facing) < 0.001f);
    }

    /// <summary>썬 캐논의 네 발사 자세는 포신을 눕히고, 기본 자세는 거의 세운다. 범위 밖 번호도 기본 자세다.</summary>
    [Fact]
    public void Cannon_AimsInFourDirections()
    {
        float[] yaws = [0, MathF.PI, -MathF.PI / 2, MathF.PI / 2];
        // 첫 네 장이 남·북·서·동으로 쏘는 모습이다
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(yaws[i], UnitPose.Cannon(i).Yaw, 3);
            Assert.True(UnitPose.Cannon(i).Pitch < 0.1f);
        }
        Assert.True(UnitPose.Cannon(16).Pitch > 1.4f);
        Assert.Equal(UnitPose.Cannon(16), UnitPose.Cannon(99));
    }

    /// <summary>방향을 바꿀 때는 가까운 쪽으로 돈다.</summary>
    [Fact]
    public void Approach_TurnsTheShortWay()
    {
        Assert.Equal(3.1f + (MathF.Tau - 6.2f) / 2, UnitPose.Approach(3.1f, -3.1f, 0.5f), 3);
        Assert.Equal(1, UnitPose.Approach(0, 1, 5), 3);
    }

    /// <summary>뼈대 행렬은 반복하지 않으면 마지막 자세에서 멈추고, 반복하면 한 바퀴 뒤 처음과 같다.</summary>
    [Fact]
    public void Bones_LoopOrHoldTheLastPose()
    {
        GlbModel walk = GlbModel.Load(Model("priest-walk"));
        List<Matrix4x4> first = [], looped = [], held = [], late = [];
        walk.Bones(0, first); walk.Bones(walk.Duration, looped);
        walk.Bones(walk.Duration * 3, held, false); walk.Bones(walk.Duration * 9, late, false);
        Assert.NotEmpty(first);
        Assert.Equal(first.Count, looped.Count);
        // 행렬마다 처음 자세와 같아야 한다
        for (int i = 0; i < first.Count; i++) Assert.True(Vector3.Distance(first[i].Translation, looped[i].Translation) < 0.01f);
        Assert.Equal(held, late);
    }

    /// <summary>다리 칸마다 바닥이 하나이고, 난간은 지날 수 없는 쪽에만 있으며, 부러진 끝은 바깥을 향한다.</summary>
    [Fact]
    public void BridgeLayout_PutsRailsOnOpenSides()
    {
        var places = BridgeLayout.Build(Map.Bridges, Map.IsWalkable);
        int open = Map.Bridges.Where(item => item.Value.Broken < 0).Sum(item => new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Count(step => !Map.IsWalkable(item.Key.X + step.Item1, item.Key.Y + step.Item2)));
        Assert.Equal(open, places.Count(item => item.Model == BridgeLayout.Rail));
        Assert.Equal(Map.Bridges.Count, places.Count(item => item.Model != BridgeLayout.Rail));
        // 모델의 부러진 쪽(+Z)이 시범 다리에서는 동쪽(+X)으로 가야 한다
        Vector3 broken = Vector3.TransformNormal(Vector3.UnitZ, Assert.Single(places, item => item.Model == BridgeLayout.End).Place);
        Assert.True(Vector3.Distance(Vector3.UnitX, broken) < 0.001f);
        // 난간은 자기 칸 밖으로 나가지 않는다
        Assert.All(places.Where(item => item.Model == BridgeLayout.Rail), item => Assert.Contains(((int)MathF.Floor(item.Place.M41), (int)MathF.Floor(item.Place.M43)), Map.Bridges.Keys));
    }

    /// <summary>원본 다리 그림 번호에서 상태와 부러진 방향을 읽는다.</summary>
    /// <param name="name">원본 bridge.type의 그림 이름이다.</param>
    /// <param name="state">기대하는 상태다.</param>
    /// <param name="broken">기대하는 부러진 방향이다.</param>
    [Theory]
    [InlineData("A01", BridgeState.Normal, -1)]
    [InlineData("J12", BridgeState.Cracked, -1)]
    [InlineData("E20", BridgeState.Hard, -1)]
    [InlineData("L01", BridgeState.Normal, 0)]
    [InlineData("M11", BridgeState.Cracked, 1)]
    [InlineData("N20", BridgeState.Hard, 2)]
    [InlineData("O01", BridgeState.Normal, 3)]
    public void Bridge_ReadsStateFromOriginalFrame(string name, BridgeState state, int broken)
    {
        var resources = new GameResources(GameFileSystem.Open(Path.Combine(Root, "assets", "game-data")), "english");
        TypeInfo type = resources.LoadTypes().Find("bridge")!;
        int shape = type.Definition.Clusters.Select((cluster, index) => (cluster.Name, index)).First(item => item.Name == name).index;
        FortObject item = new FortMap(resources.LoadFort("thewarbegins", resources.LoadTypes())).Objects.First(entry => entry.Object.BridgeShape != null).Object;
        Assert.Equal(new BridgeCell(state, broken), SampleMap.ReadBridge(item with { BridgeShape = (byte)shape }));
    }

    /// <summary>간헐천 물줄기는 수조 위에서만 움직이고, 마지막 장에서 첫 장으로 자연스럽게 이어진다.</summary>
    [Fact]
    public void Spray_LoopsInsidePool()
    {
        MeshData[] frames = [.. Enumerable.Range(0, WaterMeshes.SprayFrames + 1).Select(WaterMeshes.Spray)];
        Assert.All(frames[0].Vertices.Zip(frames[^1].Vertices), pair => Assert.True(Vector3.Distance(pair.First.Position, pair.Second.Position) < 0.001f));
        Assert.All(frames.SelectMany(mesh => mesh.Vertices), vertex => Assert.True(new Vector2(vertex.Position.X, vertex.Position.Z).Length() < 0.7f && vertex.Position.Y is > 0.2f and < 4.4f));
    }

    /// <summary>같은 캐릭터의 동작들은 정점과 뼈의 수가 같아 메시 하나를 함께 쓸 수 있다.</summary>
    /// <param name="name">캐릭터 이름이다.</param>
    /// <param name="clips">동작 이름이다.</param>
    [Theory]
    [InlineData("priest", "walk", "pray", "dead")]
    [InlineData("sunWalker", "walk")]
    public void Character_ClipsShareMesh(string name, params string[] clips)
    {
        GlbModel idle = GlbModel.Load(Model(name + "-idle"));
        // 동작마다 대기 동작과 비교한다
        foreach (string clip in clips)
        {
            GlbModel other = GlbModel.Load(Model($"{name}-{clip}"));
            Assert.Equal((idle.Mesh.Vertices.Count, idle.BoneCount), (other.Mesh.Vertices.Count, other.BoneCount));
            Assert.Equal(idle.Mesh.Indices, other.Mesh.Indices);
            Assert.True(other.Duration > 0.5f);
        }
    }

    /// <summary>쓰러지는 동작은 끝난 뒤 누운 자세로 머문다.</summary>
    [Fact]
    public void Priest_StaysDownAfterFalling()
    {
        GlbModel dead = GlbModel.Load(Model("priest-dead"));
        MeshVertex[] first = new MeshVertex[dead.Mesh.Vertices.Count], last = new MeshVertex[first.Length], later = new MeshVertex[first.Length];
        dead.Pose(0, first, false);
        dead.Pose(dead.Duration, last, false);
        dead.Pose(dead.Duration * 7.3f, later, false);
        Assert.Equal(last, later);
        Assert.True(last.Max(vertex => vertex.Position.Y) < first.Max(vertex => vertex.Position.Y) * 0.5f);
    }

    /// <summary>평면으로 자른 두 쪽을 합치면 넓이가 그대로이고, 어느 쪽도 평면을 넘지 않는다.</summary>
    [Fact]
    public void Slice_KeepsAreaAndSide()
    {
        MeshData whole = GlbModel.Load(Model("sunAviary")).Mesh, up = whole.Slice(Vector3.UnitY, 0.03f), down = whole.Slice(-Vector3.UnitY, -0.03f);
        Assert.Equal(Area(whole), Area(up) + Area(down), 0.001f);
        Assert.All(up.Vertices, vertex => Assert.True(vertex.Position.Y >= 0.0299f));
        Assert.All(down.Vertices, vertex => Assert.True(vertex.Position.Y <= 0.0301f));
    }

    /// <summary>훨리베이스의 꽃잎은 닫으면 돔 하나가 되고, 열면 가운데가 훨리기그가 지나갈 만큼 빈다.</summary>
    [Fact]
    public void Whirlibase_PetalsCloseIntoDomeAndOpenOutward()
    {
        MeshData model = GlbModel.Load(Model("sunAviary")).Mesh;
        var (_, petals) = UnitParts.Whirlibase(model);
        // 꽃잎은 안쪽 면을 더해 넓이가 두 배다
        Assert.Equal(Area(model.Slice(Vector3.UnitY, 0.03f)), petals.Sum(Area) / 2, 0.001f);
        // 꽃잎마다 닫힌 자리와 열린 자리를 본다
        for (int i = 0; i < petals.Length; i++)
        {
            Matrix4x4 closed = UnitParts.PetalPlace(i, 0), open = UnitParts.PetalPlace(i, 1);
            Assert.All(petals[i].Vertices, vertex => Assert.True(Vector3.Distance(vertex.Position, Vector3.Transform(vertex.Position, closed)) < 0.0001f));
            Assert.True(petals[i].Vertices.Min(vertex => Flat(Vector3.Transform(vertex.Position, open))) > 0.35f);
        }

        // 가운데 축에서 떨어진 거리다
        static float Flat(Vector3 point) => new Vector2(point.X, point.Z).Length();
    }

    /// <summary>훨리기그는 돔이 다 열린 동안에만 보이고, 기지 안에서 나와 기지 안으로 돌아가며, 중간에 순간 이동하지 않는다.</summary>
    [Fact]
    public void Whirligig_FliesOnlyThroughOpenDome()
    {
        var last = WhirlibaseCycle.At(0);
        // 한 바퀴를 잘게 나눠 이웃한 시각끼리 비교한다
        for (float time = 0; time < WhirlibaseCycle.Length * 2; time += 1 / 60f)
        {
            var now = WhirlibaseCycle.At(time);
            if (now.Visible) Assert.True(now.Open > 0.999f);
            if (now.Visible != last.Visible) Assert.True(now.Offset.Y < 0 && new Vector2(now.Offset.X, now.Offset.Z).Length() < 0.001f);
            Assert.True(Vector3.Distance(now.Offset, last.Offset) < 0.15f && MathF.Abs(now.Open - last.Open) < 0.05f);
            last = now;
        }
    }

    /// <summary>썬 캐논은 모든 면이 세 부품 중 하나에 들어가고, 포구가 겨눈 쪽을 향해 위로 들린다.</summary>
    [Fact]
    public void Cannon_SplitsAndAims()
    {
        MeshData stand = GlbModel.Load(Model("sunCannon-base")).Mesh, gun = GlbModel.Load(Model("sunCannon-barrel")).Mesh;
        var (ring, turret, barrel) = UnitParts.Cannon(stand, gun);
        Assert.Equal(stand.Indices.Count, ring.Indices.Count + turret.Indices.Count);
        Assert.Equal(gun.Indices.Count, barrel.Indices.Count);
        Assert.True(turret.Indices.Count > 3000);
        Vector3 muzzle = new(0, 0, barrel.Vertices.Max(vertex => vertex.Position.Z));
        Vector3 flat = Vector3.Transform(muzzle, UnitParts.BarrelPlace(0, 0)), raised = Vector3.Transform(muzzle, UnitParts.BarrelPlace(0, 0.3f)), turned = Vector3.Transform(muzzle, UnitParts.BarrelPlace(MathF.PI / 2, 0.3f));
        Assert.True(flat.Z > 0.3f && raised.Y > flat.Y + 0.1f);
        Assert.True(turned.X > 0.3f && MathF.Abs(turned.Y - raised.Y) < 0.001f);
        // 포신 뒤쪽 공이 가장 높이 들었을 때도 바닥을 뚫지 않는다
        Assert.True(barrel.Vertices.Min(vertex => Vector3.Transform(vertex.Position, UnitParts.BarrelPlace(0, 0.38f)).Y) > -0.07f);
    }

    /// <summary>훨리기그 날개와 바리케이트 거울은 몸통과 합쳐 빠짐이 없고, 가운데 축을 둘러싼다.</summary>
    [Fact]
    public void SpinningParts_SurroundAxis()
    {
        MeshData flyer = GlbModel.Load(Model("sunFlyer")).Mesh, fence = GlbModel.Load(Model("sunFence")).Mesh;
        var (body, rotor) = UnitParts.Whirligig(flyer);
        Assert.Equal(Area(flyer), Area(body) + Area(rotor), 0.001f);
        Assert.True(body.Vertices.Max(vertex => MathF.Abs(vertex.Position.X)) < 0.3f);
        var (stand, mirrors) = UnitParts.Barricade(fence);
        Assert.Equal(fence.Indices.Count, stand.Indices.Count + mirrors.Indices.Count);
        // 네 방향으로 고루 뻗어야 돌 때 흔들려 보이지 않는다
        foreach (MeshData part in new[] { rotor, mirrors })
        {
            Assert.True(MathF.Abs(part.Vertices.Max(vertex => vertex.Position.X) + part.Vertices.Min(vertex => vertex.Position.X)) < 0.06f);
            Assert.True(MathF.Abs(part.Vertices.Max(vertex => vertex.Position.Z) + part.Vertices.Min(vertex => vertex.Position.Z)) < 0.06f);
        }
    }

    /// <summary>모든 삼각형의 넓이 합이다.</summary>
    /// <param name="mesh">잴 메시다.</param>
    private static float Area(MeshData mesh) => mesh.Indices.Chunk(3).Sum(corner => Vector3.Cross(mesh.Vertices[corner[1]].Position - mesh.Vertices[corner[0]].Position, mesh.Vertices[corner[2]].Position - mesh.Vertices[corner[0]].Position).Length() / 2);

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
