using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Netstorm.Three.Scene;

// 3D 샘플의 창·입력·그리기를 담는 네임스페이스다.
namespace Netstorm.Three.Game;

/// <summary>
/// 1-1 지도를 3D로 보여 주는 샘플이다. 왼쪽 단추로 고르고, 사제를 고른 뒤 오른쪽 단추로 보낸다.
/// 휠 단추를 누른 채 끌면 보는 방향이, 휠을 돌리면 높이가 바뀐다(AGENTS.md threepj 항목).
/// </summary>
public sealed class SampleGame : Microsoft.Xna.Framework.Game
{
    /// <summary>모델 하나를 지도에 놓는 방법이다.</summary>
    /// <param name="File">GLB 파일 이름이다.</param>
    /// <param name="Size">가장 긴 변을 몇 칸으로 맞출지다. 원본 그림 크기(16픽셀 = 1칸)에서 정했다.</param>
    /// <param name="Sink">지면 아래로 묻을 깊이(칸)다. 받침 판이 두꺼운 모델에 쓴다.</param>
    /// <param name="Tall">높이에만 더 곱할 비율이다. 원본보다 납작하거나 길쭉하게 만들어진 모델을 바로잡는다.</param>
    /// <param name="Turn">위에서 볼 때 시계 반대 방향으로 돌릴 각도(도)다.</param>
    private readonly record struct ModelRule(string File, float Size, float Sink = 0, float Tall = 1, float Turn = 0);

    /// <summary>타입마다 쓸 모델이다. 걷는 캐릭터는 <see cref="Characters"/>에 따로 있다.</summary>
    private static readonly Dictionary<string, ModelRule> Rules = new()
    {
        ["sunArcher"] = new("sunArcher-base", 2.6f),
        ["thunderCannon"] = new("thunderCannon", 4.6f),
        ["rainBlocker"] = new("rainBlocker", 4.0f),
        ["thunderVortex"] = new("thunderVortex", 7.8f),
        ["rainFactory"] = new("rainFactory", 7.4f, 0.5f),
        ["dais"] = new("dais", 6.8f),
        ["rainVortex"] = new("rainVortex", 7.8f),
        ["windVortex"] = new("windVortex", 7.8f, 0.82f, 1.3f, -50),
        ["sunFactory"] = new("sunFactory", 7.0f, 0.42f),
        ["windFactory"] = new("windFactory", 8.0f),
        ["thunderFactory"] = new("thunderFactory", 8.2f, 0.05f, 0.95f),
        ["geyser"] = new("geyser", 2.7f, 0, 1.25f),
        ["windBattery"] = new("windBattery", 3.0f, 0, 0.9f),
        ["sunBlocker"] = new("sunBlocker", 3.5f),
        ["residence"] = new("residence", 4.3f, 0.14f),
        ["sunCannon"] = new("sunCannon-base", 2.9f),
        ["sunAviary"] = new("sunAviary", 2.6f),
        ["sunFlyer"] = new("sunFlyer", 2.8f),
        ["rainBattery"] = new("rainBattery", 2.5f),
        ["thunderBattery"] = new("thunderBattery", 2.7f),
        ["sunFence"] = new("sunFence", 2.6f),
        ["nugget"] = new("nugget", 0.95f),
    };
    /// <summary>걷는 캐릭터의 키(칸)와 동작 파일이다. 동작은 대기, 걷기, 기도, 쓰러짐 순서이고 뒤의 둘은 없을 수 있다.</summary>
    private static readonly Dictionary<string, (float Height, string[] Clips)> Characters = new()
    {
        ["priest"] = (2.2f, ["priest-idle", "priest-walk", "priest-pray", "priest-dead"]),
        ["sunWalker"] = (2.0f, ["sunWalker-idle", "sunWalker-walk"]),
    };
    /// <summary>기도와 쓰러짐의 동작 번호다.</summary>
    private const int PrayClip = 2, DeadClip = 3;
    /// <summary>썬 캐논이 살피는 빠르기와 폭(라디안), 포신을 드는 가운데 각도와 흔들림(라디안)이다.</summary>
    private const float CannonSpeed = 0.35f, CannonSweep = 1.4f, CannonPitch = 0.28f, CannonSway = 0.10f;
    /// <summary>훨리기그 날개, 썬 바리케이트 거울, 폭풍 수정이 1초에 도는 각도다.</summary>
    private const float RotorSpeed = 14, MirrorSpeed = 0.8f, NuggetSpeed = 1.2f;
    /// <summary>썬 디스크 발사기 팔의 길이(칸)다.</summary>
    private const float ArmLength = 1.75f;
    /// <summary>휠 단추로 끌 때 1픽셀에 도는 각도다.</summary>
    private const float TurnSpeed = 0.006f;
    /// <summary>창 가장자리 스크롤이 시작되는 폭(픽셀)이다.</summary>
    private const int EdgeWidth = 4;
    /// <summary>구름층의 깊이와 한 변의 절반 길이다.</summary>
    private const float CloudDepth = 18, CloudHalf = 500;
    /// <summary>먼 곳을 덮는 안개 색이다. 원본의 보랏빛 하늘을 따랐다.</summary>
    private static readonly Vector3 FogColor = new(0.40f, 0.39f, 0.48f);
    /// <summary>해가 비추는 방향이다. 원본처럼 왼쪽 위에서 오른쪽 아래로 그림자가 진다.</summary>
    private static readonly Vector3 SunDirection = Vector3.Normalize(new Vector3(0.45f, -1, 0.35f));
    /// <summary>소유자별 선택 고리 색이다. 0은 중립이다.</summary>
    private static readonly Vector3[] OwnerColors = [new(0.9f, 0.9f, 0.9f), new(0.35f, 0.75f, 1f), new(1f, 0.35f, 0.25f)];

    /// <summary>레인 신전 수면의 반지름(가로·세로)과 높이, 세로로 옮길 거리(칸)다. 모델의 수조에 맞췄다.</summary>
    private const float PoolWidth = 2.3f, PoolLength = 2.6f, PoolHeight = 1.08f, PoolShift = -0.35f;
    /// <summary>레인 신전의 물이 1초에 도는 각도다.</summary>
    private const float PoolSpeed = 0.12f;
    /// <summary>썬더 워크샾 뜰의 반지름(가로·세로)과 가운데의 자리(칸)다. 모델의 뿔 울타리 안쪽에 맞췄다.</summary>
    private const float CourtWidth = 2.85f, CourtLength = 2.65f, CourtRight = 0.15f, CourtFront = 0.95f;
    /// <summary>간헐천 물줄기가 1초에 바뀌는 장 수다.</summary>
    private const float SprayRate = 20;

    /// <summary>그림자가 지면을 어둡게 하는 비율이다.</summary>
    private const float ShadowStrength = 0.4f;
    /// <summary>색만 쓰고 알파는 건드리지 않는다. 알파에는 그림자를 받을 자리를 따로 적는다.</summary>
    private static readonly BlendState ColorOnly = new() { ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.Zero, AlphaSourceBlend = Blend.One, AlphaDestinationBlend = Blend.Zero, ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue };
    /// <summary>그림자를 받을 윗면의 알파에 <see cref="ShadowStrength"/>를 적는다.</summary>
    private static readonly BlendState MarkGround = new() { ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.Zero, AlphaSourceBlend = Blend.One, AlphaDestinationBlend = Blend.Zero, ColorWriteChannels = ColorWriteChannels.Alpha };
    /// <summary>
    /// 적어 둔 알파만큼 어둡게 하고 알파를 0으로 지운다. 지면 밖에는 그림자가 생기지 않고, 겹친 그림자가 더 어두워지지도 않는다.
    /// 이 GPU(AMD)와 MonoGame 3.8.6.1에서는 스텐실이 든 깊이 형식을 쓸 수 없어 알파를 대신 쓴다.
    /// </summary>
    private static readonly BlendState ShadowOnce = new() { ColorSourceBlend = Blend.Zero, ColorDestinationBlend = Blend.InverseDestinationAlpha, AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.Zero };

    /// <summary>실행 옵션이다.</summary>
    private readonly SampleOptions _options;
    /// <summary>화면 크기와 장치 설정이다.</summary>
    private readonly GraphicsDeviceManager _graphics;
    /// <summary>읽어 온 지도다.</summary>
    private SampleMap _map = null!;
    /// <summary>화면의 모든 객체다.</summary>
    private readonly List<Actor> _actors = [];
    /// <summary>카메라다.</summary>
    private CameraRig _camera = null!;
    /// <summary>모든 물체에 쓰는 효과다.</summary>
    private BasicEffect _effect = null!;
    /// <summary>지면 이름별 윗면이다.</summary>
    private readonly List<GpuMesh> _tops = [];
    /// <summary>모델 종류별로 한 덩이로 합친 다리다.</summary>
    private readonly List<GpuMesh> _bridges = [];
    /// <summary>바위·구름·선택 고리·제단 구덩이·썬더 워크샾 뜰·레인 신전 수면이다.</summary>
    private GpuMesh _rock = null!, _clouds = null!, _ring = null!, _pit = null!, _court = null!, _pool = null!;
    /// <summary>간헐천 물줄기의 장들이다.</summary>
    private GpuMesh[] _spray = [];
    /// <summary>타입별 모델과, 발자국 가운데에 맞춰 놓는 행렬이다.</summary>
    private readonly Dictionary<string, (GpuMesh Mesh, Matrix Place, BoundingBox Box)> _models = [];
    /// <summary>썬 디스크 발사기의 도는 팔과 놓는 행렬이다.</summary>
    private (GpuMesh Mesh, Matrix Place) _arm;
    /// <summary>썬 캐논의 도는 바닥과 포신, 훨리기그의 날개, 썬 바리케이트의 거울이다.</summary>
    private GpuMesh _turret = null!, _barrel = null!, _rotor = null!, _mirrors = null!;
    /// <summary>훨리베이스의 황금 꽃잎이다.</summary>
    private GpuMesh[] _petals = [];
    /// <summary>캐릭터 타입마다의 동작들이다.</summary>
    private readonly Dictionary<string, GlbModel[]> _clips = [];
    /// <summary>캐릭터마다 자기 자세를 담는 메시다.</summary>
    private readonly Dictionary<Actor, GpuMesh> _bodies = [];
    /// <summary>캐릭터 타입마다 자세를 계산할 자리다.</summary>
    private readonly Dictionary<string, MeshVertex[]> _poses = [];
    /// <summary>고른 객체다.</summary>
    private Actor? _selected;
    /// <summary>바로 앞 프레임의 마우스 상태다.</summary>
    private MouseState _mouse;
    /// <summary>마우스가 창 안에서 한 번이라도 움직였는지다. 그 전의 좌표는 (0,0)이라 가장자리로 잘못 읽힌다.</summary>
    private bool _mouseMoved;
    /// <summary>시작 뒤 흐른 시간과 그린 프레임 수다.</summary>
    private float _time, _frames;
    /// <summary>화면 저장 때 속도를 재는 시계다.</summary>
    private readonly System.Diagnostics.Stopwatch _watch = new();

    /// <summary>창과 장치 설정을 준비한다.</summary>
    /// <param name="options">실행 옵션이다.</param>
    public SampleGame(SampleOptions options)
    {
        _options = options;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = options.Width,
            PreferredBackBufferHeight = options.Height,
            // AMD GPU는 24비트 깊이를 지원하지 않는데 백엔드가 오류 없이 깊이 검사를 꺼 버린다. 16비트는 어디서나 된다
            PreferredDepthStencilFormat = DepthFormat.Depth16,
            PreferMultiSampling = true,
            GraphicsProfile = GraphicsProfile.HiDef,
            SynchronizeWithVerticalRetrace = options.Screenshot == null,
        };
        IsFixedTimeStep = false;
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Netstorm 3D 샘플";
    }

    /// <summary>화면 비율이다.</summary>
    private float Aspect => GraphicsDevice.Viewport.AspectRatio;

    /// <summary>
    /// 창이 생긴 뒤 화면 버퍼를 요청한 크기로 다시 만든다. MonoGame 3.8.6.1의 Vulkan 백엔드는 처음 버퍼를 800×480으로 만들고
    /// 크기 값이 달라질 때만 새로 만들기 때문에, 너비를 1 늘렸다가 되돌린다.
    /// </summary>
    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = _options.Width + 1;
        _graphics.ApplyChanges();
        _graphics.PreferredBackBufferWidth = _options.Width;
        _graphics.ApplyChanges();
        base.Initialize();
    }

    /// <summary>지도와 모델을 읽어 장치에 올린다.</summary>
    protected override void LoadContent()
    {
        _map = SampleMap.Load(_options.Data);
        _actors.AddRange(_map.Objects.Select(item => new Actor(item)));
        Actor home = _actors.First(item => item.Source.Type == "priest" && item.Source.Owner == 1);
        _camera = new CameraRig(new System.Numerics.Vector3(112, 0, 114), new(55, 65), new(185, 170));
        if (_options.View is [var x, var z, var height, var yaw, var pitch])
        {
            _camera.LookAt(new System.Numerics.Vector3(x, 0, z));
            _camera.Lift(MathF.Log(height / _camera.Height) / MathF.Log(0.88f));
            _camera.Turn(MathHelper.ToRadians(yaw), MathHelper.ToRadians(pitch) - _camera.Pitch);
        }
        if (_options.Select != null) _selected = _actors.FirstOrDefault(item => item.Source.Type == _options.Select);
        Actor walker = _selected != null && Characters.ContainsKey(_selected.Source.Type) ? _selected : home;
        if (_options.Walk is [var toX, var toZ]) walker.Follow(WalkPath.Find(_map.IsWalkable, walker.Source.Center, new System.Numerics.Vector3(toX, 0, toZ)));

        _effect = new BasicEffect(GraphicsDevice) { PreferPerPixelLighting = true, TextureEnabled = true, VertexColorEnabled = true };
        Light(_effect.DirectionalLight0, _effect.DirectionalLight1, _effect.DirectionalLight2);
        _effect.LightingEnabled = true;
        _effect.AmbientLightColor = new Vector3(0.46f, 0.45f, 0.52f);
        _effect.SpecularColor = new Vector3(0.06f);

        var white = new Texture2D(GraphicsDevice, 1, 1);
        white.SetData([Color.White]);
        IslandMesh island = IslandMesh.Build(_map.Land);
        // 지면 이름마다 그림을 만들어 윗면에 입힌다
        foreach (var (theme, top) in island.Tops) _tops.Add(new GpuMesh(GraphicsDevice, top, Ground(theme)));
        Texture2D cliff = Ground("cliff");
        _rock = new GpuMesh(GraphicsDevice, island.Rock, cliff);
        LoadBridges();
        _clouds = new GpuMesh(GraphicsDevice, Plane(CloudHalf, 1 / 45f), Ground("cloud"));
        _pool = new GpuMesh(GraphicsDevice, Disc(0.4f, new(0.80f)), Ground("water"));
        _spray = [.. Enumerable.Range(0, WaterMeshes.SprayFrames).Select(frame => new GpuMesh(GraphicsDevice, WaterMeshes.Spray(frame), white))];
        _ring = new GpuMesh(GraphicsDevice, Turned([(1.06f, 0), (1.03f, 0.02f), (1f, 0)], 40, System.Numerics.Vector3.One), white);
        _pit = new GpuMesh(GraphicsDevice, Turned([(2.9f, 0.04f), (0, 0.04f)], 24, new(0.30f, 0.11f, 0.05f)), cliff);

        _court = new GpuMesh(GraphicsDevice, Disc(0.5f, new(0.50f, 0.07f, 0.06f)), cliff);

        // 지도에 나오는 타입마다 모델을 하나씩 준비한다
        foreach (string type in _actors.Select(item => item.Source.Type).Distinct())
        {
            if (Rules.ContainsKey(type)) _models[type] = LoadModel(type);
        }
        _models["sunFlyer"] = LoadModel("sunFlyer");
        GlbModel arm = GlbModel.Load(ModelPath("sunArcher-arm"));
        float armScale = ArmLength / (arm.Max.X - arm.Min.X);
        // 팔 모델의 회전축은 왼쪽 끝 기둥의 가운데다. 기둥 바닥을 돔 꼭대기 구멍에 꽂는다
        float domeTop = _models["sunArcher"].Box.Max.Y;
        _arm = (new GpuMesh(GraphicsDevice, arm.Mesh, GpuMesh.LoadTexture(GraphicsDevice, arm.Image)),
            Matrix.CreateTranslation(-arm.Min.X - 0.085f, -arm.Min.Y, 0) * Matrix.CreateScale(armScale) * Matrix.CreateTranslation(0, domeTop - 0.22f, 0));
        // 캐릭터 타입마다 동작을 읽는다. 같은 타입은 그림을 함께 쓰되 자세는 저마다 갖는다
        foreach (var (type, (tall, files)) in Characters)
        {
            GlbModel[] clips = _clips[type] = [.. files.Select(name => GlbModel.Load(ModelPath(name)))];
            _poses[type] = new MeshVertex[clips[0].Mesh.Vertices.Count];
            Texture2D cloth = GpuMesh.LoadTexture(GraphicsDevice, clips[0].Image);
            // 캐릭터마다 자세를 담을 메시를 만든다
            foreach (Actor actor in _actors.Where(item => item.Source.Type == type)) _bodies[actor] = new GpuMesh(GraphicsDevice, clips[0].Mesh, cloth, true);
            _models[type] = (_bodies.First(item => item.Key.Source.Type == type).Value, Matrix.CreateScale(tall / (clips[0].Max.Y - clips[0].Min.Y)), new BoundingBox(new Vector3(-0.6f, 0, -0.6f), new Vector3(0.6f, tall, 0.6f)));
        }
        if (_options.Action != null) Act(home, _options.Action == "dead" ? DeadClip : PrayClip);

        // 조명 세 개의 방향과 색을 정한다. 하나는 해, 둘은 그늘을 밝히는 약한 빛이다
        static void Light(DirectionalLight sun, DirectionalLight sky, DirectionalLight back)
        {
            (sun.Enabled, sun.Direction, sun.DiffuseColor, sun.SpecularColor) = (true, SunDirection, new Vector3(0.80f, 0.76f, 0.68f), Vector3.One);
            (sky.Enabled, sky.Direction, sky.DiffuseColor) = (true, Vector3.Normalize(new Vector3(-0.3f, -0.4f, -1)), new Vector3(0.22f, 0.23f, 0.30f));
            (back.Enabled, back.Direction, back.DiffuseColor) = (true, Vector3.Normalize(new Vector3(-0.6f, 0.8f, 0.2f)), new Vector3(0.10f, 0.08f, 0.10f));
        }

        // 계산으로 만든 그림을 텍스처로 올린다
        Texture2D Ground(string theme)
        {
            byte[] bytes = GroundTexture.Create(theme);
            return GpuMesh.WithMipmaps(GraphicsDevice, System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Color>(bytes).ToArray(), GroundTexture.Size, GroundTexture.Size);
        }

        // 회전체 하나만 있는 메시를 만든다
        static MeshData Turned((float, float)[] profile, int sides, System.Numerics.Vector3 color)
        {
            var mesh = new MeshData();
            mesh.Lathe(System.Numerics.Vector3.Zero, profile, sides, color);
            return mesh;
        }

        // 수면과 뜰 바닥으로 쓸 원판을 만든다
        static MeshData Disc(float repeat, System.Numerics.Vector3 color)
        {
            var mesh = new MeshData();
            mesh.Disc(40, repeat, color);
            return mesh;
        }

        // 구름층으로 쓸 넓은 사각형을 만든다
        static MeshData Plane(float half, float repeat)
        {
            var mesh = new MeshData();
            // 네 모서리를 놓는다
            for (int i = 0; i < 4; i++)
            {
                var corner = new System.Numerics.Vector2(i % 2 == 0 ? -half : half, i < 2 ? -half : half);
                mesh.Vertices.Add(new MeshVertex(new(corner.X, 0, corner.Y), System.Numerics.Vector3.UnitY, corner * repeat, System.Numerics.Vector3.One));
            }
            mesh.Triangle(0, 1, 2, System.Numerics.Vector3.UnitY);
            mesh.Triangle(1, 3, 2, System.Numerics.Vector3.UnitY);
            return mesh;
        }
    }

    /// <summary>실행 폴더의 모델 경로다.</summary>
    /// <param name="name">확장자를 뺀 이름이다.</param>
    private static string ModelPath(string name) => Path.Combine(AppContext.BaseDirectory, "models", name + ".glb");

    /// <summary>다리 조각의 모델을 읽고, 같은 모델을 쓰는 칸을 모두 합쳐 장치에 올린다.</summary>
    private void LoadBridges()
    {
        // 모델 종류마다 메시 하나가 된다
        foreach (var group in BridgeLayout.Build(_map).GroupBy(item => item.Model))
        {
            GlbModel model = GlbModel.Load(ModelPath(group.Key));
            System.Numerics.Matrix4x4 fit = model.Fit(BridgeLayout.Size(group.Key));
            var mesh = new MeshData();
            // 놓을 자리마다 한 벌씩 붙인다
            foreach (var (_, place) in group) mesh.Append(model.Mesh, fit * place);
            _bridges.Add(new GpuMesh(GraphicsDevice, mesh, GpuMesh.LoadTexture(GraphicsDevice, model.Image)));
        }
    }

    /// <summary>모델을 읽어 가장 긴 변을 정한 칸 수에 맞추고 바닥을 지면에 놓는다.</summary>
    /// <param name="type">타입 이름이다. 움직이는 부품이 있는 타입은 부품을 따로 올리고 몸통만 돌려준다.</param>
    private (GpuMesh Mesh, Matrix Place, BoundingBox Box) LoadModel(string type)
    {
        ModelRule rule = Rules[type];
        GlbModel model = GlbModel.Load(ModelPath(rule.File));
        System.Numerics.Vector3 size = model.Max - model.Min;
        float scale = rule.Size / MathF.Max(size.X, MathF.Max(size.Y, size.Z));
        Matrix place = Matrix.CreateTranslation(-(model.Min.X + model.Max.X) / 2, -model.Min.Y, -(model.Min.Z + model.Max.Z) / 2) * Matrix.CreateScale(scale, scale * rule.Tall, scale)
            * Matrix.CreateRotationY(MathHelper.ToRadians(rule.Turn)) * Matrix.CreateTranslation(0, -rule.Sink, 0);
        Vector3 half = new Vector3(size.X, 0, size.Z) * scale / 2;
        Texture2D texture = GpuMesh.LoadTexture(GraphicsDevice, model.Image);
        return (new GpuMesh(GraphicsDevice, Split(), texture), place, new BoundingBox(-half, half + Vector3.Up * (size.Y * scale * rule.Tall - rule.Sink)));

        // 움직이는 부품을 따로 올리고 움직이지 않는 몸통을 돌려준다
        MeshData Split()
        {
            switch (type)
            {
                case "sunCannon":
                    GlbModel gun = GlbModel.Load(ModelPath("sunCannon-barrel"));
                    var cannon = UnitParts.Cannon(model.Mesh, gun.Mesh);
                    _turret = new GpuMesh(GraphicsDevice, cannon.Turret, texture);
                    _barrel = new GpuMesh(GraphicsDevice, cannon.Barrel, GpuMesh.LoadTexture(GraphicsDevice, gun.Image));
                    return cannon.Ring;
                case "sunAviary":
                    var whirlibase = UnitParts.Whirlibase(model.Mesh);
                    _petals = [.. whirlibase.Petals.Select(petal => new GpuMesh(GraphicsDevice, petal, texture))];
                    return whirlibase.Body;
                case "sunFlyer":
                    var whirligig = UnitParts.Whirligig(model.Mesh);
                    _rotor = new GpuMesh(GraphicsDevice, whirligig.Rotor, texture);
                    return whirligig.Body;
                case "sunFence":
                    var barricade = UnitParts.Barricade(model.Mesh);
                    _mirrors = new GpuMesh(GraphicsDevice, barricade.Mirrors, texture);
                    return barricade.Body;
                default:
                    return model.Mesh;
            }
        }
    }

    /// <summary>입력을 처리하고 객체를 움직인다.</summary>
    /// <param name="gameTime">흐른 시간이다.</param>
    protected override void Update(GameTime gameTime)
    {
        // 화면 저장 때는 시간을 고정해 같은 그림이 나오게 한다
        float seconds = _options.Screenshot != null ? 1 / 60f : MathF.Min(0.1f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        _time += seconds;
        if (IsActive && _options.Screenshot == null) HandleInput(seconds);
        // 모든 객체를 시간만큼 움직인다
        foreach (Actor actor in _actors) actor.Update(seconds);
        base.Update(gameTime);
    }

    /// <summary>키보드와 마우스를 읽어 카메라와 선택을 바꾼다.</summary>
    /// <param name="seconds">흐른 시간이다.</param>
    private void HandleInput(float seconds)
    {
        KeyboardState keys = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        if (keys.IsKeyDown(Keys.Escape)) Exit();
        if (keys.IsKeyDown(Keys.P) && _selected is { Clip: 0 }) Act(_selected, PrayClip);
        bool turning = mouse.MiddleButton == ButtonState.Pressed;
        if (turning && _mouse.MiddleButton == ButtonState.Pressed) _camera.Turn((mouse.X - _mouse.X) * TurnSpeed, (mouse.Y - _mouse.Y) * TurnSpeed);
        if (mouse.ScrollWheelValue != _mouse.ScrollWheelValue) _camera.Lift((mouse.ScrollWheelValue - _mouse.ScrollWheelValue) / 120f);

        Viewport view = GraphicsDevice.Viewport;
        _mouseMoved |= mouse.Position != _mouse.Position && _mouse.Position != Point.Zero;
        bool inside = view.Bounds.Contains(mouse.Position), edge = inside && _mouseMoved && !turning;
        float right = Axis(keys.IsKeyDown(Keys.Right) || keys.IsKeyDown(Keys.D) || (edge && mouse.X >= view.Width - EdgeWidth), keys.IsKeyDown(Keys.Left) || keys.IsKeyDown(Keys.A) || (edge && mouse.X < EdgeWidth));
        float forward = Axis(keys.IsKeyDown(Keys.Up) || keys.IsKeyDown(Keys.W) || (edge && mouse.Y < EdgeWidth), keys.IsKeyDown(Keys.Down) || keys.IsKeyDown(Keys.S) || (edge && mouse.Y >= view.Height - EdgeWidth));
        // 높이 볼수록 같은 시간에 더 멀리 움직인다
        if (right != 0 || forward != 0) _camera.Move(right * seconds * _camera.Height, forward * seconds * _camera.Height);

        if (inside)
        {
            var ray = _camera.Ray(mouse.X * 2f / view.Width - 1, 1 - mouse.Y * 2f / view.Height, Aspect);
            if (mouse.LeftButton == ButtonState.Pressed && _mouse.LeftButton == ButtonState.Released) Select(Pick(ray));
            if (mouse.RightButton == ButtonState.Pressed && _mouse.RightButton == ButtonState.Released && _selected != null && _bodies.ContainsKey(_selected) && CameraRig.HitGround(ray) is { } ground)
            {
                var path = WalkPath.Find(_map.IsWalkable, new(_selected.Position.X, 0, _selected.Position.Z), ground);
                if (path.Count > 0) _selected.Follow(path);
            }
        }
        _mouse = mouse;

        // 두 방향 키를 -1·0·1로 바꾼다
        static float Axis(bool plus, bool minus) => (plus ? 1 : 0) - (minus ? 1 : 0);
    }

    /// <summary>캐릭터에게 특별한 동작을 시킨다. 그 동작이 없는 타입은 그대로 둔다.</summary>
    /// <param name="actor">움직일 캐릭터다.</param>
    /// <param name="clip">동작 번호다. 쓰러지면 그 자세로 머문다.</param>
    private void Act(Actor actor, int clip)
    {
        if (!_clips.TryGetValue(actor.Source.Type, out GlbModel[]? clips) || clip >= clips.Length) return;
        actor.Play(clip, clip == DeadClip ? float.PositiveInfinity : clips[clip].Duration);
    }

    /// <summary>시선에 가장 먼저 닿는 객체를 찾는다.</summary>
    /// <param name="ray">마우스 자리에서 나간 시선이다.</param>
    private Actor? Pick((System.Numerics.Vector3 Origin, System.Numerics.Vector3 Direction) ray)
    {
        Actor? best = null;
        float nearest = float.MaxValue;
        // 모든 객체의 상자와 비교한다
        foreach (Actor actor in _actors)
        {
            if (!_models.TryGetValue(actor.Source.Type, out var model)) continue;
            Vector3 min = model.Box.Min + actor.Position, max = model.Box.Max + actor.Position;
            if (CameraRig.HitBox(ray, min.ToNumerics(), max.ToNumerics()) is { } distance && distance < nearest) (best, nearest) = (actor, distance);
        }
        return best;
    }

    /// <summary>객체를 고르고 창 제목에 이름과 소유자를 보인다.</summary>
    /// <param name="actor">고를 객체다. null이면 선택을 푼다.</param>
    private void Select(Actor? actor)
    {
        _selected = actor;
        string owner = actor?.Source.Owner switch { 1 => "아군", 2 => "적", _ => "중립" };
        Window.Title = actor == null ? "Netstorm 3D 샘플" : $"Netstorm 3D 샘플 - {actor.Source.Name} ({owner})";
    }

    /// <summary>한 프레임을 그린다. 구름, 섬, 그림자, 객체 순서다.</summary>
    /// <param name="gameTime">흐른 시간이다.</param>
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, new Color(FogColor.X, FogColor.Y, FogColor.Z, 0), 1, 0);
        GraphicsDevice.BlendState = ColorOnly;
        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        GraphicsDevice.SamplerStates[0] = SamplerState.AnisotropicWrap;
        Matrix view = _camera.View, projection = _camera.Projection(Aspect);
        float far = (_camera.Position - _camera.Focus).Length();
        (_effect.View, _effect.Projection) = (view, projection);
        (_effect.FogEnabled, _effect.FogColor, _effect.FogStart, _effect.FogEnd) = (true, FogColor, far + 60, far + CameraRig.ViewDepth);
        // 캐릭터마다 이번 프레임의 자세를 한 번만 계산한다
        foreach (var (actor, mesh) in _bodies)
        {
            MeshVertex[] pose = _poses[actor.Source.Type];
            _clips[actor.Source.Type][actor.Clip].Pose(actor.ActionTime, pose, actor.Clip < PrayClip);
            mesh.Update(pose);
        }

        // 구름은 조명 없이 천천히 흐른다. 그림이 45칸마다 반복되므로 그만큼 지나면 되돌린다
        _effect.LightingEnabled = false;
        DrawMesh(_clouds, Matrix.CreateTranslation(120 + _time * 0.6f % 45, -CloudDepth, 120));
        _effect.LightingEnabled = true;

        DrawMesh(_rock, Matrix.Identity);
        DrawGround();
        // 같은 자리를 알파에만 한 번 더 그려 그림자를 받을 곳을 표시한다
        (GraphicsDevice.BlendState, _effect.Alpha) = (MarkGround, ShadowStrength);
        DrawGround();
        _effect.Alpha = 1;
        (GraphicsDevice.BlendState, GraphicsDevice.DepthStencilState) = (ShadowOnce, DepthStencilState.DepthRead);
        // 해 방향으로 납작하게 눌러 지면 바로 위에 그림자를 놓는다
        DrawActors(Matrix.CreateShadow(-SunDirection, new Plane(Vector3.Up, -0.03f)), true);
        (GraphicsDevice.BlendState, GraphicsDevice.DepthStencilState) = (ColorOnly, DepthStencilState.Default);
        DrawActors(Matrix.Identity, false);
        DrawRing();
        base.Draw(gameTime);
        CaptureWhenDone();
    }

    /// <summary>그림자를 받는 윗면과 다리를 그린다.</summary>
    private void DrawGround()
    {
        // 지면 이름마다 메시가 하나씩이다
        foreach (GpuMesh top in _tops) DrawMesh(top, Matrix.Identity);
        // 다리는 모델 종류마다 하나씩이다
        foreach (GpuMesh bridge in _bridges) DrawMesh(bridge, Matrix.Identity);
    }

    /// <summary>모든 객체를 그린다.</summary>
    /// <param name="after">객체를 놓은 뒤 곱할 행렬이다. 그림자일 때 납작하게 누르는 데 쓴다.</param>
    /// <param name="shadow">그림자만 그릴지다.</param>
    private void DrawActors(Matrix after, bool shadow)
    {
        // 객체마다 타입에 맞는 방법으로 그린다
        for (int i = 0; i < _actors.Count; i++)
        {
            Actor actor = _actors[i];
            if (!_models.TryGetValue(actor.Source.Type, out var model)) continue;
            // 폭풍 수정은 제자리에서 천천히 돈다
            float facing = actor.Source.Type == "nugget" ? _time * NuggetSpeed + i : actor.Facing;
            Matrix world = Matrix.CreateRotationY(facing) * Matrix.CreateTranslation(actor.Position) * after;
            DrawMesh(_bodies.GetValueOrDefault(actor, model.Mesh), model.Place * world, shadow);
            DrawParts(actor.Source.Type, i, model.Place, world, shadow);
            if (actor.Source.Type == "dais" && !shadow) DrawMesh(_pit, world);
            if (actor.Source.Type == "thunderFactory" && !shadow) DrawMesh(_court, Matrix.CreateScale(CourtWidth, 1, CourtLength) * Matrix.CreateTranslation(CourtRight, 0.04f, CourtFront) * world);
            if (actor.Source.Type == "rainVortex" && !shadow)
            {
                DrawMesh(_pool, Matrix.CreateRotationY(_time * PoolSpeed) * Matrix.CreateScale(PoolWidth, 1, PoolLength) * Matrix.CreateTranslation(0, PoolHeight, PoolShift) * world);
            }
            // 물줄기는 간헐천마다 다른 장에서 시작한다
            if (actor.Source.Type == "geyser" && !shadow) DrawMesh(_spray[((int)(_time * SprayRate) + i * 5) % _spray.Length], world);
            // 발사기 팔은 저마다 다른 박자로 좌우를 살핀다
            if (actor.Source.Type == "sunArcher") DrawMesh(_arm.Mesh, _arm.Place * Matrix.CreateRotationY(MathF.Sin(_time * 0.6f + i * 1.7f) * 1.3f + i * 2.1f) * world, shadow);
        }
    }

    /// <summary>썬 캐논, 훨리베이스, 썬 바리케이트의 움직이는 부품을 그린다. 다른 타입은 아무것도 하지 않는다.</summary>
    /// <param name="type">타입 이름이다.</param>
    /// <param name="index">객체 번호다. 여러 개가 같은 박자로 움직이지 않게 한다.</param>
    /// <param name="place">모델을 발자국에 맞추는 행렬이다.</param>
    /// <param name="world">객체를 놓는 행렬이다.</param>
    /// <param name="shadow">그림자만 그릴지다.</param>
    private void DrawParts(string type, int index, Matrix place, Matrix world, bool shadow)
    {
        switch (type)
        {
            case "sunCannon":
                float yaw = MathF.Sin(_time * CannonSpeed + index) * CannonSweep, pitch = CannonPitch + MathF.Sin(_time * CannonSpeed * 1.7f) * CannonSway;
                DrawMesh(_turret, (Matrix)UnitParts.TurretPlace(yaw) * place * world, shadow);
                DrawMesh(_barrel, (Matrix)UnitParts.BarrelPlace(yaw, pitch) * place * world, shadow);
                break;
            case "sunFence":
                DrawMesh(_mirrors, Matrix.CreateRotationY(_time * MirrorSpeed + index) * place * world, shadow);
                break;
            case "sunAviary":
                var cycle = WhirlibaseCycle.At(_time);
                // 꽃잎마다 제 축으로 연다
                for (int petal = 0; petal < _petals.Length; petal++) DrawMesh(_petals[petal], (Matrix)UnitParts.PetalPlace(petal, cycle.Open) * place * world, shadow);
                if (!cycle.Visible) break;
                var flyer = _models["sunFlyer"];
                Matrix fly = flyer.Place * Matrix.CreateScale(cycle.Scale) * Matrix.CreateTranslation(cycle.Offset) * world;
                DrawMesh(flyer.Mesh, fly, shadow);
                DrawMesh(_rotor, Matrix.CreateRotationY(_time * RotorSpeed) * fly, shadow);
                break;
        }
    }

    /// <summary>메시 하나를 그린다.</summary>
    /// <param name="mesh">그릴 메시다.</param>
    /// <param name="world">놓을 자리다.</param>
    /// <param name="shadow">검은 그림자로 그릴지다.</param>
    private void DrawMesh(GpuMesh mesh, Matrix world, bool shadow = false)
    {
        _effect.World = world;
        _effect.Texture = mesh.Texture;
        bool lighting = _effect.LightingEnabled;
        if (shadow) (_effect.LightingEnabled, _effect.FogEnabled) = (false, false);
        // 납작하게 누르면 앞뒤가 뒤집힐 수 있어 양면을 그린다
        GraphicsDevice.RasterizerState = shadow ? RasterizerState.CullNone : RasterizerState.CullCounterClockwise;
        mesh.Draw(GraphicsDevice, _effect);
        if (shadow) (_effect.LightingEnabled, _effect.FogEnabled) = (lighting, true);
    }

    /// <summary>고른 객체 둘레에 소유자 색 고리를 그린다.</summary>
    private void DrawRing()
    {
        if (_selected == null) return;
        float radius = MathF.Max(_selected.Source.FootX, _selected.Source.FootY) * 0.62f + 0.35f;
        _effect.LightingEnabled = false;
        _effect.DiffuseColor = OwnerColors[Math.Min(_selected.Source.Owner, OwnerColors.Length - 1)];
        DrawMesh(_ring, Matrix.CreateScale(radius, 1, radius) * Matrix.CreateTranslation(_selected.Position + Vector3.Up * 0.06f));
        _effect.DiffuseColor = Vector3.One;
        _effect.LightingEnabled = true;
    }

    /// <summary>화면 저장 실행이면 정한 프레임에서 PNG와 속도 기록을 남기고 끝낸다.</summary>
    private void CaptureWhenDone()
    {
        if (_options.Screenshot == null) return;
        if (_frames == 1) _watch.Start();
        if (++_frames < _options.Frames) return;
        double average = _watch.Elapsed.TotalMilliseconds / Math.Max(1, _frames - 2);
        int width = GraphicsDevice.PresentationParameters.BackBufferWidth, height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var pixels = new Color[width * height];
        GraphicsDevice.GetBackBufferData(pixels);
        // 알파에는 그림자 표시가 남아 있으므로 불투명으로 바꿔 저장한다
        for (int i = 0; i < pixels.Length; i++) pixels[i].A = 255;
        using var picture = new Texture2D(GraphicsDevice, width, height);
        picture.SetData(pixels);
        using (FileStream file = File.Create(_options.Screenshot)) picture.SaveAsPng(file, width, height);
        int triangles = _tops.Sum(mesh => mesh.Triangles) + _rock.Triangles + _bridges.Sum(mesh => mesh.Triangles) + _actors.Sum(item => _models.TryGetValue(item.Source.Type, out var model) ? model.Mesh.Triangles : 0);
        File.WriteAllText(_options.Screenshot + ".txt", $"{width}x{height} 프레임당 {average:F2}ms, 삼각형 {triangles:N0}, 객체 {_actors.Count}");
        Exit();
    }
}
