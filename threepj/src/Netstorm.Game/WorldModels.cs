using System.Numerics;
using Netstorm.Three.Scene;

// 3D 모델을 읽고 GPU에 올리는 부분이다. 2027-01-02 TP-2에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>모델 하나를 지도에 놓는 방법이다.</summary>
/// <param name="File">GLB 파일 이름이다.</param>
/// <param name="Size">가장 긴 변을 몇 칸으로 맞출지다. 원본 그림 크기(16픽셀 = 1칸)에서 정했다.</param>
/// <param name="Sink">지면 아래로 묻을 깊이(칸)다. 받침 판이 두꺼운 모델에 쓴다.</param>
/// <param name="Tall">높이에만 더 곱할 비율이다. 원본보다 납작하거나 길쭉하게 만들어진 모델을 바로잡는다.</param>
/// <param name="Turn">위에서 볼 때 시계 반대 방향으로 돌릴 각도(도)다.</param>
public readonly record struct ModelRule(string File, float Size, float Sink = 0, float Tall = 1, float Turn = 0);

/// <summary>GPU에 올린 메시와, 클릭 판정에 쓸 CPU 쪽 메시다.</summary>
/// <param name="Mesh">렌더러의 메시 번호다.</param>
/// <param name="Data">같은 메시의 정점이다.</param>
public sealed record WorldPart(int Mesh, MeshData Data);

/// <summary>타입 하나의 모델이다.</summary>
/// <param name="Body">움직이지 않는 몸통이다.</param>
/// <param name="Parts">움직이는 부품이다. 순서는 타입마다 다르며 그리는 쪽이 정한다.</param>
/// <param name="Place">모델을 발자국 가운데에 맞춰 놓는 행렬이다.</param>
/// <param name="Box">놓은 뒤 모델을 감싸는 상자의 반지름과 높이다.</param>
public sealed record WorldModel(WorldPart Body, WorldPart[] Parts, Matrix4x4 Place, Vector3 Box);

/// <summary>걷는 캐릭터의 모델이다.</summary>
/// <param name="Mesh">뼈대 메시의 번호다.</param>
/// <param name="Clips">대기, 걷기, 기도, 쓰러짐 동작이다. 뒤의 둘은 없을 수 있다.</param>
/// <param name="Scale">키를 맞추는 비율이다.</param>
/// <param name="Height">키(칸)다.</param>
public sealed record WorldCharacter(int Mesh, GlbModel[] Clips, float Scale, float Height);

/// <summary>
/// 모든 모델을 읽어 둔다. <see cref="StartLoading"/>이 배경에서 파일을 읽고, 처음 쓸 때 <see cref="Upload"/>로 GPU에 올린다.
/// </summary>
public sealed class WorldModels
{
    /// <summary>타입마다 쓸 모델이다. 걷는 캐릭터는 <see cref="CharacterRules"/>에 따로 있다.</summary>
    public static readonly IReadOnlyDictionary<string, ModelRule> Rules = new Dictionary<string, ModelRule>(StringComparer.OrdinalIgnoreCase)
    {
        ["sunArcher"] = new("sunArcher-base", 2.6f), ["sunCannon"] = new("sunCannon-base", 2.9f), ["sunBlocker"] = new("sunBlocker", 3.5f), ["sunFence"] = new("sunFence", 2.6f),
        ["sunAviary"] = new("sunAviary", 2.6f), ["sunFlyer"] = new("sunFlyer", 2.8f), ["thunderCannon"] = new("thunderCannon", 4.6f), ["rainBlocker"] = new("rainBlocker", 4.0f),
        ["windBattery"] = new("windBattery", 3.0f, 0, 0.9f), ["rainBattery"] = new("rainBattery", 2.5f), ["thunderBattery"] = new("thunderBattery", 2.7f),
        ["rainVortex"] = new("rainVortex", 7.8f), ["windVortex"] = new("windVortex", 7.8f, 0.82f, 1.3f, -50), ["thunderVortex"] = new("thunderVortex", 7.8f),
        ["rainFactory"] = new("rainFactory", 7.4f, 0.5f), ["sunFactory"] = new("sunFactory", 7.0f, 0.42f), ["windFactory"] = new("windFactory", 8.0f), ["thunderFactory"] = new("thunderFactory", 8.2f, 0.05f, 0.95f),
        ["dais"] = new("dais", 6.8f), ["geyser"] = new("geyser", 2.7f, 0, 1.25f), ["residence"] = new("residence", 4.3f, 0.14f), ["nugget"] = new("nugget", 0.95f),
    };

    /// <summary>걷는 캐릭터의 키(칸)와 동작 파일이다.</summary>
    public static readonly IReadOnlyDictionary<string, (float Height, string[] Clips)> CharacterRules = new Dictionary<string, (float, string[])>(StringComparer.OrdinalIgnoreCase)
    {
        ["priest"] = (2.2f, ["priest-idle", "priest-walk", "priest-pray", "priest-dead"]),
        ["sunWalker"] = (2.0f, ["sunWalker-idle", "sunWalker-walk"]),
    };

    /// <summary>썬 디스크 발사기 팔의 길이(칸)와 돔 구멍에 꽂는 깊이다.</summary>
    private const float ArmLength = 1.75f, ArmDepth = 0.22f;
    /// <summary>팔 모델에서 회전축까지의 거리다(왼쪽 끝 기준).</summary>
    private const float ArmPivot = 0.085f;
    /// <summary>다리 조각의 모델 이름이다.</summary>
    private static readonly string[] BridgePieces = ["bridge-deck", "bridge-cracked", "bridge-hard", BridgeLayout.Rail, BridgeLayout.End, BridgeLayout.HardEnd];

    /// <summary>읽은 파일이다. 그림은 RGBA로 푼 뒤 담는다.</summary>
    private sealed record LoadedFile(GlbModel Model, byte[] Pixels, int Width, int Height);

    /// <summary>배경에서 읽는 일이다.</summary>
    private Task<Dictionary<string, LoadedFile>>? _loading;

    /// <summary>타입 이름별 모델이다.</summary>
    public Dictionary<string, WorldModel> Models { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>타입 이름별 캐릭터다.</summary>
    public Dictionary<string, WorldCharacter> Characters { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>다리 조각 이름별 메시 번호다. 칸 하나에 맞춘 크기이며 윗면이 0이다.</summary>
    public Dictionary<string, int> Bridges { get; } = [];
    /// <summary>지면 이름별 표면 그림 번호다.</summary>
    public Dictionary<string, int> Grounds { get; } = [];
    /// <summary>구름층, 선택 고리, 제단 구덩이, 썬더 워크샾 뜰, 수면, 디스크의 메시 번호다.</summary>
    public int Clouds, Ring, Pit, Court, Pool, Disc;
    /// <summary>간헐천 물줄기의 장들이다.</summary>
    public int[] Spray { get; private set; } = [];

    /// <summary>모델 파일을 배경에서 읽기 시작한다. 게임을 켤 때 한 번 부른다.</summary>
    public void StartLoading() => _loading ??= Task.Run(() =>
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "models");
        string[] names = [.. Rules.Values.Select(rule => rule.File), .. CharacterRules.Values.SelectMany(rule => rule.Clips), .. BridgePieces, "sunArcher-arm", "sunCannon-barrel"];
        var files = new System.Collections.Concurrent.ConcurrentDictionary<string, LoadedFile>();
        Parallel.ForEach(names.Distinct(), name =>
        {
            GlbModel model = GlbModel.Load(Path.Combine(folder, name + ".glb"));
            var image = StbImageSharp.ImageResult.FromMemory(model.Image, StbImageSharp.ColorComponents.RedGreenBlueAlpha);
            files[name] = new LoadedFile(model, image.Data, image.Width, image.Height);
        });
        return files.ToDictionary();
    });

    /// <summary>모든 모델을 GPU에 올린다. 장치를 다시 만든 뒤에도 다시 부를 수 있다.</summary>
    /// <param name="device">올릴 장치다.</param>
    public void Upload(VulkanScreenPresenter device)
    {
        StartLoading();
        Dictionary<string, LoadedFile> files = _loading!.GetAwaiter().GetResult();
        Models.Clear(); Characters.Clear(); Bridges.Clear(); Grounds.Clear();
        // 계산으로 만드는 지면 그림을 올린다
        foreach (string theme in new[] { "sun", "rain", "wind", "thunder", SampleMap.SupportTheme, "cliff", "cloud", "water" })
        {
            Grounds[theme] = device.UploadTexture(GroundTexture.Create(theme), GroundTexture.Size, GroundTexture.Size);
        }
        int white = device.UploadTexture([255, 255, 255, 255], 1, 1);
        // 타입마다 모델을 맞추고 움직이는 부품을 나눈다
        foreach (var (type, rule) in Rules) Models[type] = CreateModel(device, type, rule, files);
        Models["emptyGeyser"] = Models["geyser"]; // 고갈된 간헐천은 물이 마른 같은 바위다
        // 캐릭터는 대기 동작의 메시를 함께 쓴다
        foreach (var (type, (height, clips)) in CharacterRules)
        {
            LoadedFile idle = files[clips[0]];
            int mesh = device.UploadMesh(idle.Model.Mesh, Texture(device, idle), idle.Model.Skin);
            Characters[type] = new WorldCharacter(mesh, [.. clips.Select(name => files[name].Model)], height / (idle.Model.Max.Y - idle.Model.Min.Y), height);
        }
        // 다리 조각은 칸 하나의 크기로 맞춰 둔다
        foreach (string piece in BridgePieces)
        {
            var mesh = new MeshData();
            mesh.Append(files[piece].Model.Mesh, files[piece].Model.Fit(BridgeLayout.Size(piece)));
            Bridges[piece] = device.UploadMesh(mesh, Texture(device, files[piece]));
        }
        Clouds = device.UploadMesh(Quad(600, 1 / 45f), Grounds["cloud"]);
        Ring = device.UploadMesh(Turned([(1.06f, 0), (1.03f, 0.02f), (1f, 0)], 48, Vector3.One), white);
        Pit = device.UploadMesh(Turned([(2.9f, 0.04f), (0, 0.04f)], 24, new(0.30f, 0.11f, 0.05f)), Grounds["cliff"]);
        Court = device.UploadMesh(Round(0.5f, new(0.50f, 0.07f, 0.06f)), Grounds["cliff"]);
        Pool = device.UploadMesh(Round(0.4f, new(0.80f)), Grounds["water"]);
        Disc = device.UploadMesh(Turned([(0, 0), (0.30f, 0.02f), (0.36f, 0.06f), (0.30f, 0.10f), (0, 0.13f)], 16, new(0.86f, 0.62f, 0.20f)), white);
        Spray = [.. Enumerable.Range(0, WaterMeshes.SprayFrames).Select(frame => device.UploadMesh(WaterMeshes.Spray(frame), white))];

        // 회전체 하나만 있는 메시를 만든다
        static MeshData Turned((float, float)[] profile, int sides, Vector3 color) { var mesh = new MeshData(); mesh.Lathe(Vector3.Zero, profile, sides, color); return mesh; }

        // 반지름 1의 원판을 만든다
        static MeshData Round(float repeat, Vector3 color) { var mesh = new MeshData(); mesh.Disc(40, repeat, color); return mesh; }
    }

    /// <summary>파일의 표면 그림을 올린다.</summary>
    private static int Texture(VulkanScreenPresenter device, LoadedFile file) => device.UploadTexture(file.Pixels, file.Width, file.Height);

    /// <summary>가운데가 원점인 넓은 사각형이다. 구름층에 쓴다.</summary>
    private static MeshData Quad(float half, float repeat)
    {
        var mesh = new MeshData();
        // 네 모서리를 놓는다
        for (int i = 0; i < 4; i++)
        {
            var corner = new Vector2(i % 2 == 0 ? -half : half, i < 2 ? -half : half);
            mesh.Vertices.Add(new MeshVertex(new(corner.X, 0, corner.Y), Vector3.UnitY, corner * repeat, Vector3.One));
        }
        mesh.Triangle(0, 1, 2, Vector3.UnitY);
        mesh.Triangle(1, 3, 2, Vector3.UnitY);
        return mesh;
    }

    /// <summary>모델 하나를 맞추고 부품을 나눠 올린다.</summary>
    private static WorldModel CreateModel(VulkanScreenPresenter device, string type, ModelRule rule, Dictionary<string, LoadedFile> files)
    {
        LoadedFile file = files[rule.File];
        GlbModel model = file.Model;
        Vector3 size = model.Max - model.Min;
        float scale = rule.Size / MathF.Max(size.X, MathF.Max(size.Y, size.Z));
        Matrix4x4 place = Matrix4x4.CreateTranslation(-(model.Min.X + model.Max.X) / 2, -model.Min.Y, -(model.Min.Z + model.Max.Z) / 2) * Matrix4x4.CreateScale(scale, scale * rule.Tall, scale)
            * Matrix4x4.CreateRotationY(rule.Turn * MathF.PI / 180) * Matrix4x4.CreateTranslation(0, -rule.Sink, 0);
        int texture = Texture(device, file);
        MeshData body = model.Mesh;
        WorldPart[] parts = [];
        // 움직이는 부품이 있는 타입만 나눈다
        switch (type)
        {
            case "sunCannon":
                var cannon = UnitParts.Cannon(model.Mesh, files["sunCannon-barrel"].Model.Mesh);
                body = cannon.Ring;
                parts = [Part(cannon.Turret, texture), Part(cannon.Barrel, Texture(device, files["sunCannon-barrel"]))];
                break;
            case "sunAviary":
                var whirlibase = UnitParts.Whirlibase(model.Mesh);
                body = whirlibase.Body;
                parts = [.. whirlibase.Petals.Select(petal => Part(petal, texture))];
                break;
            case "sunFlyer":
                var whirligig = UnitParts.Whirligig(model.Mesh);
                body = whirligig.Body;
                parts = [Part(whirligig.Rotor, texture)];
                break;
            case "sunFence":
                var barricade = UnitParts.Barricade(model.Mesh);
                body = barricade.Body;
                parts = [Part(barricade.Mirrors, texture)];
                break;
            case "sunArcher":
                // 팔 모델의 회전축은 왼쪽 끝 기둥이다. 몸통과 함께 놓이므로 몸통 배치를 거꾸로 곱해 둔다
                GlbModel arm = files["sunArcher-arm"].Model;
                var turned = new MeshData();
                Matrix4x4.Invert(place, out Matrix4x4 back);
                turned.Append(arm.Mesh, Matrix4x4.CreateTranslation(-arm.Min.X - ArmPivot, -arm.Min.Y, 0) * Matrix4x4.CreateScale(ArmLength / (arm.Max.X - arm.Min.X)) * Matrix4x4.CreateTranslation(0, size.Y * scale - ArmDepth, 0) * back);
                parts = [Part(turned, Texture(device, files["sunArcher-arm"]))];
                break;
        }
        return new WorldModel(Part(body, texture), parts, place, new Vector3(size.X * scale / 2, size.Y * scale * rule.Tall - rule.Sink, size.Z * scale / 2));

        // 메시를 올리고 클릭 판정용으로도 간직한다
        WorldPart Part(MeshData mesh, int image) => new(device.UploadMesh(mesh, image), mesh);
    }
}
