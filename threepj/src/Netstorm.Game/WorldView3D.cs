using System.Buffers.Binary;
using System.Numerics;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using Netstorm.Three.Scene;

// 게임 월드의 현재 상태를 3D 장면으로 옮기는 부분이다. 2027-01-02 TP-2에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>이번 프레임에 월드를 읽는 데 필요한 것들이다.</summary>
/// <param name="Session">현재 미션 세션이다.</param>
/// <param name="Types">타입 표다.</param>
/// <param name="Definitions">타입 정의다. 번호는 타입에서 70을 뺀 값이다.</param>
/// <param name="Shapes">타입별 그림의 머리글이다.</param>
/// <param name="Local">이 컴퓨터를 쓰는 플레이어 번호다.</param>
/// <param name="Game">게임 시각(초)이다. 일시 정지하면 멈춘다.</param>
/// <param name="Seconds">앞 프레임 뒤로 흐른 실제 시간이다.</param>
/// <param name="OwnerColors">소유자 번호별 색이다.</param>
/// <param name="Previews">놓기 전 미리보기 객체의 번호다.</param>
/// <param name="Legal">지금 자리에 놓을 수 있는지다.</param>
public sealed record WorldReading(HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, IReadOnlyList<RiftTypeDefinition> Definitions, IReadOnlyList<SquidDisplayShape> Shapes,
    uint Local, double Game, float Seconds, Vector3[] OwnerColors, IReadOnlySet<int> Previews, bool Legal);

/// <summary>
/// 월드를 3D로 보여 준다. 좌표는 2D 월드 픽셀을 칸 크기(16×11)로 나눈 값이며, 번호가 k인 칸은 k-1~k를 차지한다.
/// 사용법: 프레임마다 <see cref="Build"/>로 장면을 채우고, 입력은 <see cref="IWorldPointer"/>로 이 카메라를 거친다.
/// </summary>
public sealed partial class WorldView3D : IWorldPointer
{
    /// <summary>객체마다 기억하는 모습이다. 원본 그림은 뚝뚝 끊기므로 방향과 각도를 부드럽게 잇는다.</summary>
    private sealed class Actor
    {
        /// <summary>객체의 타입이다. 같은 번호가 다른 객체로 바뀐 것을 알아낸다.</summary>
        public int Type;
        /// <summary>마지막으로 본 프레임이다.</summary>
        public long Seen;
        /// <summary>마지막 위치다.</summary>
        public Vector2 Position;
        /// <summary>마지막으로 움직인 게임 시각이다.</summary>
        public double Moved = double.MinValue;
        /// <summary>지금 방향과 포신 각도다.</summary>
        public float Yaw, Pitch;
        /// <summary>마지막 체력과 맞은 뒤의 번쩍임이다.</summary>
        public int HitPoints;
        /// <summary>맞은 뒤의 번쩍임이다.</summary>
        public float Flash;
        /// <summary>돔이 열린 정도다.</summary>
        public float Open;
        /// <summary>지금 동작과 시작한 시각이다.</summary>
        public int Clip;
        /// <summary>지금 동작을 시작한 게임 시각이다.</summary>
        public double ClipStart;
        /// <summary>앞 프레임의 배치다.</summary>
        public Matrix4x4 World;
    }

    /// <summary>고를 수 있는 객체 하나다.</summary>
    /// <param name="Sid">객체 번호다.</param>
    /// <param name="Model">모델이다. 캐릭터와 그림 조각은 null이며 상자로 판정한다.</param>
    /// <param name="World">배치다.</param>
    /// <param name="Min">감싸는 상자의 작은 모서리다.</param>
    /// <param name="Max">감싸는 상자의 큰 모서리다.</param>
    private readonly record struct Target(int Sid, WorldModel? Model, Matrix4x4 World, Vector3 Min, Vector3 Max);

    /// <summary>구름층의 깊이다.</summary>
    private const float CloudDepth = 18;
    /// <summary>나는 유닛의 높이(칸)다.</summary>
    private const float FlyHeight = 3.6f;
    /// <summary>방향을 부드럽게 바꾸는 빠르기다. 1초에 이 배수만큼 목표에 다가간다.</summary>
    private const float TurnRate = 10;
    /// <summary>마지막으로 움직인 뒤 걷는 동작을 잇는 시간(초)이다.</summary>
    private const double WalkHold = 0.18;
    /// <summary>골렘과 사제의 걷기 동작을 실제 이동 속도(초당 2칸)에 맞추는 배수다.</summary>
    private const float WalkTempo = 1.25f;
    /// <summary>모델이 있어도 원본에서 따로 그리는 지형·장식 타입이다. 3D에서는 그리지 않는다.</summary>
    private static readonly HashSet<string> Hidden = new(StringComparer.OrdinalIgnoreCase) { "island", "islandStalag", "fringe", "edgeFarm", "bridgeConnector", "blank", "blankMissile", "player" };

    /// <summary>날아가는 발사체다. 포신 높이에 맞춰 띄운다.</summary>
    private static readonly HashSet<string> Shots = new(StringComparer.OrdinalIgnoreCase) { "bolt", "rainCannonMissile", "thunderCannonMissile", "sunFlyerBomb" };
    /// <summary>바닥에 눕혀 그릴 표시다. 사정거리, 마나 범위, 울타리 자리, 바닥 문양이다.</summary>
    private static readonly HashSet<string> Flats = new(StringComparer.OrdinalIgnoreCase) { "range", "mana", "fencemark", "rune" };
    /// <summary>윈드 신전 그림 가운데 처음 13장이 가운데서 도는 회오리다. 모델 위에 원본 그림으로 그린다.</summary>
    private const int TornadoFrames = 13;
    /// <summary>날아가는 썬 디스크의 높이다. 발사기의 팔 끝보다 조금 낮다.</summary>
    private const float DiscHeight = 1.5f;
    /// <summary>기록에 남긴 모델 없는 타입이다.</summary>
    private readonly HashSet<string> _unknown = [];

    /// <summary>모델들이다.</summary>
    public WorldModels Models { get; } = new();
    /// <summary>카메라다.</summary>
    public CameraRig Camera { get; } = new(new Vector3(100, 0, 100), new Vector2(-40), new Vector2(300));
    /// <summary>이번 프레임의 장면이다.</summary>
    public SceneFrame Frame { get; } = new();
    /// <summary>객체별 모습이다.</summary>
    private readonly Dictionary<int, Actor> _actors = [];
    /// <summary>이번 프레임에 고를 수 있는 객체다.</summary>
    private readonly List<Target> _targets = [];
    /// <summary>프레임 번호다.</summary>
    private long _number;
    /// <summary>모델을 올려 둔 장치다. 장치가 바뀌면 다시 올린다.</summary>
    private VulkanScreenPresenter? _device;
    /// <summary>화면 덮개(8비트 화면)의 크기다. 마우스 좌표가 이 크기를 쓴다.</summary>
    private Vector2 _screen = new(800, 600);
    /// <summary>초점을 화면 한가운데가 아닌 지도 영역 한가운데에 두려고 옮기는 양(-1~1 좌표)이다.</summary>
    private Vector2 _shift;

    /// <summary>지도 영역 한가운데가 초점이 되는 투영이다.</summary>
    private Matrix4x4 Projection => Camera.Projection(_screen.X / _screen.Y) * Matrix4x4.CreateTranslation(_shift.X, _shift.Y, 0);

    /// <summary>모델과 지형을 이 장치에 준비한다.</summary>
    /// <param name="device">지금 출력 장치다.</param>
    public void Prepare(VulkanScreenPresenter device)
    {
        if (ReferenceEquals(_device, device)) return;
        _device = device;
        Models.Upload(device);
        ResetTerrain();
    }

    /// <summary>미션이 바뀌면 객체별 기억과 지형을 버린다.</summary>
    public void Reset()
    {
        _actors.Clear();
        _targets.Clear();
        ResetTerrain();
    }

    /// <summary>현재 월드로 장면을 채운다.</summary>
    /// <param name="reading">읽을 월드다.</param>
    /// <param name="screenWidth">8비트 화면의 너비다.</param>
    /// <param name="screenHeight">8비트 화면의 높이다.</param>
    /// <param name="map">화면에서 지도가 보이는 영역이다.</param>
    public void Build(WorldReading reading, int screenWidth, int screenHeight, ScreenRect map)
    {
        _number++;
        _fillOrder = 0;
        _screen = new Vector2(screenWidth, screenHeight);
        _shift = new Vector2((map.Left + map.Right) / _screen.X - 1, 1 - (map.Top + map.Bottom) / _screen.Y);
        SceneFrame frame = Frame;
        frame.Clear();
        _targets.Clear();
        float far = Vector3.Distance(Camera.Position, Camera.Focus);
        (frame.View, frame.Projection, frame.CameraPosition, frame.Focus) = (Camera.View, Projection, Camera.Position, Camera.Focus);
        (frame.Time, frame.Fog, frame.ShadowRadius) = ((float)(reading.Game % 3600), (far + 60, far + CameraRig.ViewDepth), Math.Clamp(far * 0.75f, 22, 90));
        float drift = frame.Time * 0.6f % 45;
        Add(Models.Clouds, Matrix4x4.CreateTranslation(MathF.Floor(Camera.Focus.X / 45) * 45 + drift, -CloudDepth, MathF.Floor(Camera.Focus.Z / 45) * 45), SceneDrawFlags.Unlit | SceneDrawFlags.NoShadow);
        BeginSprites();
        ReadObjects(reading);
        DrawTerrain();
        // 사라진 객체의 기억을 지운다
        foreach (int sid in _actors.Where(item => item.Value.Seen != _number).Select(item => item.Key).ToList()) _actors.Remove(sid);
    }

    /// <summary>모든 객체를 읽어 지형, 모델, 그림 조각으로 나눈다.</summary>
    private void ReadObjects(WorldReading reading)
    {
        BeginTerrain();
        RawSidPool pool = reading.Session.Pool;
        // 살아 있는 파일 자산 객체만 번호 순서로 본다
        for (int sid = RawSidPool.FirstOrdinary; sid < pool.Capacity; sid++)
        {
            ReadOnlySpan<byte> raw = pool.Slot(sid);
            int type = raw[10];
            bool preview = reading.Previews.Contains(sid);
            if (type < 70 || type >= reading.Types.Count || ((raw[11] & 3) != 0 && !preview)) continue;
            OriginalTypeRecord record = reading.Types[type];
            string name = record.AssetName.Length == 0 ? record.Name : record.AssetName;
            float x = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
            int frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]);
            if (name.Equals("isle", StringComparison.OrdinalIgnoreCase)) { if (!preview) AddLand((int)x, (int)y, Theme(reading, type, frame)); }
            else if (name.Equals("noIsland", StringComparison.OrdinalIgnoreCase)) { if (!preview) AddLand((int)x, (int)y, SampleMap.SupportTheme); }
            else if (name.Equals("bridge", StringComparison.OrdinalIgnoreCase)) AddBridge(reading, (int)x, (int)y, type, frame, preview);
            else if (!Hidden.Contains(name)) AddObject(reading, sid, raw, record, name, x, y, frame, preview);
        }
        EndTerrain();
    }

    /// <summary>땅 그림 번호에서 원소 이름을 얻는다.</summary>
    private static string Theme(WorldReading reading, int type, int frame)
    {
        var clusters = reading.Definitions[type - 70].Clusters;
        return (uint)frame < clusters.Count && clusters[frame].Images.Count > 0 ? Netstorm.Assets.MapSpriteFrames.ImageTheme(clusters[frame].Images[0].File) : "sun";
    }

    /// <summary>건물이나 유닛 하나를 장면에 더한다. 모델이 없는 타입은 나중에 원본 그림 조각으로 그린다.</summary>
    private void AddObject(WorldReading reading, int sid, ReadOnlySpan<byte> raw, OriginalTypeRecord record, string name, float x, float y, int frame, bool preview)
    {
        int owner = raw[34], extra = raw[40], type = raw[10];
        bool ghost = preview || (extra & 0x10) != 0;
        if (ghost && !preview && owner != reading.Local) return; // 상대가 놓기 전인 것은 원본도 보여 주지 않는다
        // 건설 중이면 완성될 건물을 아래부터 드러낸다
        float reveal = -1;
        if (name.Equals("building", StringComparison.OrdinalIgnoreCase))
        {
            int target = BinaryPrimitives.ReadInt32LittleEndian(raw[42..]);
            if (target < 70 || target >= reading.Types.Count) return;
            double total = Math.Max(1, reading.Definitions[target - 70].Number("constructionTime") ?? 1), left = BinaryPrimitives.ReadInt32LittleEndian(raw[46..]);
            (type, record, frame) = (target, reading.Types[target], 0);
            name = record.AssetName.Length == 0 ? record.Name : record.AssetName;
            reveal = (float)Math.Clamp(1 - left / total, 0.06, 1);
        }
        bool character = Models.Characters.ContainsKey(name), modeled = Models.Models.ContainsKey(name);
        var middle = new Vector3(x - record.FootX / 2f, 0, y - record.FootY / 2f);
        var pixel = new Vector2(x * 16 - record.FootX * 8, y * 11 - record.FootY * 5.5f);
        if (name.Equals("sunDisc", StringComparison.OrdinalIgnoreCase))
        {
            Add(Models.Disc, Matrix4x4.CreateRotationY(Frame.Time * 18) * Matrix4x4.CreateTranslation(middle + Vector3.UnitY * DiscHeight), SceneDrawFlags.None);
            return;
        }
        if (!character && !modeled)
        {
            if (_unknown.Add(name))
            {
                string note = $"3D 모델이 없어 원본 그림으로 그리는 타입: {name}({record.Name}) {record.FootX}x{record.FootY}";
                ErrorLog.Note(note);
                if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine(note);
            }
            _sprites.Add(new SpriteObject(sid, raw[10], middle + Vector3.UnitY * (Shots.Contains(name) ? ShotHeight : 0), pixel, false, Flats.Contains(name)));
            if (!ghost && !Flats.Contains(name)) _targets.Add(new Target(sid, null, Matrix4x4.Identity, middle - new Vector3(record.FootX / 2f, 0, record.FootY / 2f), middle + new Vector3(record.FootX / 2f, 1.5f, record.FootY / 2f)));
            return;
        }
        if (!ghost) _sprites.Add(new SpriteObject(sid, raw[10], middle, pixel, true, Frames: name.Equals("windVortex", StringComparison.OrdinalIgnoreCase) ? TornadoFrames : 0));
        Actor actor = Remember(sid, type, new Vector2(x, y), raw, reading);
        Vector4 tint = preview ? (reading.Legal ? new Vector4(0.55f, 1.1f, 0.6f, 0) : new Vector4(1.3f, 0.45f, 0.4f, 0)) : new Vector4(1, 1, 1, owner > 0 && owner < reading.OwnerColors.Length ? 0.55f : 0);
        // 고갈된 간헐천은 마른 흙빛으로, 쓰러진 유닛은 어둡게 보인다
        if (name.Equals("emptyGeyser", StringComparison.OrdinalIgnoreCase)) tint *= new Vector4(0.62f, 0.52f, 0.44f, 0);
        if (!preview && (extra & 1) != 0) tint *= new Vector4(0.4f, 0.4f, 0.4f, 1);
        var look = new Look(actor, tint, owner < reading.OwnerColors.Length ? reading.OwnerColors[owner] : Vector3.One, ghost ? SceneDrawFlags.Ghost : SceneDrawFlags.None, reveal);
        var foot = new Vector2(record.FootX, record.FootY);
        var center = new Vector3(x - foot.X / 2, 0, y - foot.Y / 2);
        RiftFrameCode code = Code(reading, type, frame);
        if (character) AddCharacter(reading, sid, Models.Characters[name], look, center, code);
        else AddModel(reading, sid, name, Models.Models[name], look, center, frame, raw);
        if (!preview && (extra & 4) != 0) AddRing(center, MathF.Max(foot.X, foot.Y) * 0.62f + 0.35f, look.Owner);
    }

    /// <summary>객체 하나를 그릴 때 함께 쓰는 값이다.</summary>
    /// <param name="Actor">객체의 기억이다.</param>
    /// <param name="Tint">곱할 색과 테두리 세기다.</param>
    /// <param name="Owner">소유자 색이다.</param>
    /// <param name="Flags">더할 그리기 방식이다.</param>
    /// <param name="Reveal">건설이 진행된 비율이다. 건설 중이 아니면 음수다.</param>
    private readonly record struct Look(Actor Actor, Vector4 Tint, Vector3 Owner, SceneDrawFlags Flags, float Reveal);

    /// <summary>그림 번호의 방향 글자와 번호다. 범위 밖은 0이다.</summary>
    private static RiftFrameCode Code(WorldReading reading, int type, int frame)
    {
        var codes = reading.Session.WorldFrames[type].Codes;
        return (uint)frame < codes.Count ? codes[frame] : default;
    }

    /// <summary>객체의 기억을 찾거나 만들고, 움직임과 맞은 것을 알아낸다.</summary>
    private Actor Remember(int sid, int type, Vector2 position, ReadOnlySpan<byte> raw, WorldReading reading)
    {
        int hitPoints = BinaryPrimitives.ReadInt32LittleEndian(raw[26..]);
        if (!_actors.TryGetValue(sid, out Actor? actor) || actor.Type != type) _actors[sid] = actor = new Actor { Type = type, Position = position, HitPoints = hitPoints, Yaw = float.NaN };
        if (actor.Position != position) (actor.Position, actor.Moved) = (position, reading.Game);
        if (hitPoints < actor.HitPoints && hitPoints >= 0) actor.Flash = 0.45f;
        actor.HitPoints = hitPoints;
        actor.Flash = MathF.Max(0, actor.Flash - reading.Seconds * 2.5f);
        actor.Seen = _number;
        return actor;
    }

    /// <summary>방향과 각도를 목표에 부드럽게 맞춘다. 처음 보는 객체는 바로 맞춘다.</summary>
    private static void Turn(Actor actor, float yaw, float pitch, float seconds)
    {
        if (float.IsNaN(actor.Yaw)) (actor.Yaw, actor.Pitch) = (yaw, pitch);
        actor.Yaw = UnitPose.Approach(actor.Yaw, yaw, seconds * TurnRate);
        actor.Pitch += (pitch - actor.Pitch) * Math.Clamp(seconds * TurnRate, 0, 1);
    }

    /// <summary>모델과 그 움직이는 부품을 그린다.</summary>
    private void AddModel(WorldReading reading, int sid, string name, WorldModel model, Look look, Vector3 center, int frame, ReadOnlySpan<byte> raw)
    {
        Actor actor = look.Actor;
        float time = Frame.Time, height = 0, facing = 0;
        // 타입마다 몸통의 방향을 정한다
        switch (name)
        {
            case "sunFlyer":
                height = FlyHeight + MathF.Sin(time * 2 + sid) * 0.08f;
                break;
            case "thunderCannon":
                Turn(actor, UnitPose.Quarter((char)Code(reading, actor.Type, frame).Side) ?? (float.IsNaN(actor.Yaw) ? 0 : actor.Yaw), 0, reading.Seconds);
                facing = actor.Yaw;
                break;
            case "nugget":
                facing = time * 1.2f + sid;
                height = 0.15f;
                break;
        }
        Matrix4x4 world = Matrix4x4.CreateRotationY(facing) * Matrix4x4.CreateTranslation(center + Vector3.UnitY * height);
        Draw(model.Body, model.Place, world, look, model.Box.Y);
        // 타입마다 부품을 움직인다
        switch (name)
        {
            case "sunArcher":
                SquidDisplayShape shape = reading.Shapes[actor.Type];
                if ((uint)frame < 32 && frame < shape.Frames.Count) Turn(actor, UnitPose.ArcherArm(shape.Frames[frame].MuzzleX, shape.Frames[frame].MuzzleY), 0, reading.Seconds * 2);
                float arm = (float.IsNaN(actor.Yaw) ? 0 : actor.Yaw) - MathF.PI / 2;
                Draw(model.Parts[0], model.Place * Matrix4x4.CreateRotationY(arm), world, look, model.Box.Y + 1);
                // 다음에 던질 디스크는 팔 끝의 접시에 얹힌다
                if ((raw[12] & 1) == 0 && (raw[40] & 0x11) == 0) Add(Models.Disc, Matrix4x4.CreateTranslation(1.5f, model.Box.Y + 0.42f, 0) * Matrix4x4.CreateRotationY(arm) * world, SceneDrawFlags.None);
                break;
            case "sunCannon":
                var (yaw, pitch) = UnitPose.Cannon(frame);
                Turn(actor, yaw, pitch, reading.Seconds);
                Draw(model.Parts[0], UnitParts.TurretPlace(actor.Yaw) * model.Place, world, look, model.Box.Y + 1);
                Draw(model.Parts[1], UnitParts.BarrelPlace(actor.Yaw, actor.Pitch) * model.Place, world, look, model.Box.Y + 1);
                break;
            case "sunAviary":
                // 그림 0~10이 돔이 열리는 정도다. 그 뒤는 수리 동작이라 열린 채로 둔다
                float open = Math.Clamp(Code(reading, actor.Type, frame).Number / 10f, 0, 1);
                actor.Open += (open - actor.Open) * Math.Clamp(reading.Seconds * 8, 0, 1);
                // 꽃잎마다 제 축으로 연다
                for (int i = 0; i < model.Parts.Length; i++) Draw(model.Parts[i], UnitParts.PetalPlace(i, actor.Open) * model.Place, world, look, model.Box.Y);
                break;
            case "sunFlyer":
                Draw(model.Parts[0], Matrix4x4.CreateRotationY(time * 14) * model.Place, world, look, model.Box.Y);
                break;
            case "sunFence":
                Draw(model.Parts[0], Matrix4x4.CreateRotationY(time * 0.8f + sid) * model.Place, world, look, model.Box.Y);
                break;
            case "geyser":
                // 다 떨어진 간헐천은 물을 뿜지 않는다
                if (BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]) > 0 && look.Reveal < 0) Add(Models.Spray[(int)(time * 20 + sid * 5) % Models.Spray.Length], world, SceneDrawFlags.NoShadow);
                break;
            case "rainVortex":
                if (look.Reveal is < 0 or >= 1) Add(Models.Pool, Matrix4x4.CreateRotationY(time * 0.12f) * Matrix4x4.CreateScale(2.3f, 1, 2.6f) * Matrix4x4.CreateTranslation(0, 1.08f, -0.35f) * world, SceneDrawFlags.NoShadow);
                break;
            case "dais":
                if (look.Reveal < 0) Add(Models.Pit, world, SceneDrawFlags.NoShadow);
                break;
            case "thunderFactory":
                if (look.Reveal < 0) Add(Models.Court, Matrix4x4.CreateScale(2.85f, 1, 2.65f) * Matrix4x4.CreateTranslation(0.15f, 0.04f, 0.95f) * world, SceneDrawFlags.NoShadow);
                break;
        }
        if (look.Flags == SceneDrawFlags.None) _targets.Add(new Target(sid, model, world, center + new Vector3(-model.Box.X, height, -model.Box.Z), center + new Vector3(model.Box.X, height + model.Box.Y + (name == "sunArcher" ? 0.8f : 0), model.Box.Z)));
    }

    /// <summary>모델 부품 하나를 그린다.</summary>
    /// <param name="part">그릴 부품이다.</param>
    /// <param name="place">모델 안에서의 배치다.</param>
    /// <param name="world">객체의 배치다.</param>
    /// <param name="look">색과 방식이다.</param>
    /// <param name="height">모델의 높이다. 건설 진행을 높이로 바꿀 때 쓴다.</param>
    private void Draw(WorldPart part, Matrix4x4 place, Matrix4x4 world, Look look, float height)
    {
        Matrix4x4 now = place * world;
        bool building = look.Reveal is >= 0 and < 1;
        Frame.Draws.Add(new SceneDraw
        {
            World = now, PreviousWorld = now, Tint = look.Tint, Owner = new Vector4(look.Owner, 0), Mesh = part.Mesh,
            Effect = new Vector4(building ? look.Reveal * height : 0, look.Actor.Flash, 0, 0), Flags = look.Flags | (building ? SceneDrawFlags.Reveal : 0),
        });
    }

    /// <summary>뼈대로 움직이는 캐릭터를 그린다.</summary>
    private void AddCharacter(WorldReading reading, int sid, WorldCharacter character, Look look, Vector3 center, RiftFrameCode code)
    {
        Actor actor = look.Actor;
        char side = (char)code.Side;
        Turn(actor, UnitPose.Walker(side) ?? (float.IsNaN(actor.Yaw) ? 0 : actor.Yaw), 0, reading.Seconds);
        bool walking = reading.Game - actor.Moved < WalkHold;
        // 사제의 그림 J는 공중에 떠 있는 모습, K~O는 제단의 의식이다
        bool pray = side is >= 'J' and <= 'O' && character.Clips.Length > 2;
        int clip = pray ? 2 : walking ? 1 : 0;
        if (clip != actor.Clip) (actor.Clip, actor.ClipStart) = (clip, reading.Game);
        int bones = Frame.Bones.Count;
        character.Clips[clip].Bones((float)(reading.Game - actor.ClipStart) * (clip == 1 ? WalkTempo : 1) + (clip == 0 ? sid * 0.37f : 0), Frame.Bones);
        Matrix4x4 world = Matrix4x4.CreateScale(character.Scale) * Matrix4x4.CreateRotationY(actor.Yaw) * Matrix4x4.CreateTranslation(center + (side == 'J' ? Vector3.UnitY * 0.8f : Vector3.Zero));
        Frame.Draws.Add(new SceneDraw
        {
            World = world, PreviousWorld = actor.World == default ? world : actor.World, Tint = look.Tint, Owner = new Vector4(look.Owner, 0), Mesh = character.Mesh,
            Effect = new Vector4(0, actor.Flash, 0, 0), Flags = look.Flags | SceneDrawFlags.Skinned, Bones = bones,
        });
        actor.World = world;
        if (look.Flags == SceneDrawFlags.None) _targets.Add(new Target(sid, null, world, center - new Vector3(0.55f, 0, 0.55f), center + new Vector3(0.55f, character.Height, 0.55f)));
    }

    /// <summary>지면에 선택 고리를 그린다.</summary>
    private void AddRing(Vector3 center, float radius, Vector3 color) =>
        Add(Models.Ring, Matrix4x4.CreateScale(radius, 1, radius) * Matrix4x4.CreateTranslation(center + Vector3.UnitY * 0.06f), SceneDrawFlags.Unlit | SceneDrawFlags.NoShadow, new Vector4(color, 0));

    /// <summary>메시 하나를 장면에 더한다.</summary>
    /// <param name="mesh">메시 번호다.</param>
    /// <param name="world">배치다.</param>
    /// <param name="flags">그리는 방식이다.</param>
    /// <param name="tint">곱할 색이다. 없으면 흰색이다.</param>
    private void Add(int mesh, Matrix4x4 world, SceneDrawFlags flags, Vector4? tint = null) =>
        Frame.Draws.Add(new SceneDraw { World = world, PreviousWorld = world, Tint = tint ?? new Vector4(1, 1, 1, 0), Mesh = mesh, Flags = flags });

    /// <inheritdoc/>
    public (float X, float Y)? ScreenToWorld(int x, int y)
    {
        // 지면을 가리키지 않으면 아주 먼 지면으로 본다
        Vector3? ground = CameraRig.HitGround(Ray(x, y));
        return ground is { } place ? (place.X + 1, place.Z + 1) : (-100, -100);
    }

    /// <inheritdoc/>
    public ScreenPoint Project(float x, float y)
    {
        Vector4 clip = Vector4.Transform(new Vector4(x, 0, y, 1), Camera.View * Projection);
        if (clip.W <= 0.01f) return new ScreenPoint(-10000, -10000);
        return new ScreenPoint((int)MathF.Round((clip.X / clip.W * 0.5f + 0.5f) * _screen.X), (int)MathF.Round((0.5f - clip.Y / clip.W * 0.5f) * _screen.Y));
    }

    /// <summary>화면 점에서 나가는 시선이다.</summary>
    private (Vector3 Origin, Vector3 Direction) Ray(int x, int y) => Camera.Ray((x + 0.5f) * 2 / _screen.X - 1 - _shift.X, 1 - (y + 0.5f) * 2 / _screen.Y - _shift.Y, _screen.X / _screen.Y);

    /// <summary>화면 점에 보이는 객체 번호다. 모델은 삼각형까지 판정한다.</summary>
    /// <param name="x">가로 점이다.</param>
    /// <param name="y">세로 점이다.</param>
    /// <returns>가장 앞에 있는 객체 번호이며, 없으면 0이다.</returns>
    public int Pick(int x, int y)
    {
        var ray = Ray(x, y);
        int best = 0;
        float nearest = float.MaxValue;
        // 상자에 닿는 객체만 자세히 본다
        foreach (Target target in _targets)
        {
            if (CameraRig.HitBox(ray, target.Min, target.Max) is not { } distance || distance >= nearest) continue;
            if (target.Model is { } model)
            {
                // 몸통에 직접 닿지 않아도 부품이 있는 모델은 상자 안쪽을 눌렀으면 인정한다
                float? hit = HitMesh(ray, model.Body.Data, model.Place * target.World) ?? (model.Parts.Length > 0 ? distance + 0.01f : null);
                if (hit is null || hit >= nearest) continue;
                distance = hit.Value;
            }
            (best, nearest) = (target.Sid, distance);
        }
        return best;
    }

    /// <summary>객체의 발자국 한가운데를 <see cref="ScreenToWorld"/>와 같은 좌표로 구한다. 원본 탐색이 이 점 둘레에서 객체를 찾는다.</summary>
    /// <param name="raw">객체의 원본 바이트다.</param>
    /// <param name="types">타입 표다.</param>
    public static (float X, float Y) PickPoint(ReadOnlySpan<byte> raw, IReadOnlyList<OriginalTypeRecord> types) =>
        (BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) - types[raw[10]].FootX / 2f + 1, BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) - types[raw[10]].FootY / 2f + 1);

    /// <summary>화면 점이 가리키는 지면이 다리 같은 바닥 객체의 칸인지다. 모델로 고르는 객체는 해당하지 않는다.</summary>
    /// <param name="sid">볼 객체다.</param>
    /// <param name="x">가로 점이다.</param>
    /// <param name="y">세로 점이다.</param>
    /// <param name="session">현재 세션이다.</param>
    /// <param name="types">타입 표다.</param>
    public bool HitsGround(int sid, int x, int y, HostSession session, IReadOnlyList<OriginalTypeRecord> types)
    {
        ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
        OriginalTypeRecord record = types[raw[10]];
        if (!record.AssetName.Equals("bridge", StringComparison.OrdinalIgnoreCase) || CameraRig.HitGround(Ray(x, y)) is not { } ground) return false;
        float right = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), bottom = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
        return ground.X > right - 1 && ground.X <= right && ground.Z > bottom - 1 && ground.Z <= bottom;
    }

    /// <summary>시선이 메시에 닿는 가장 가까운 거리다.</summary>
    private static float? HitMesh((Vector3 Origin, Vector3 Direction) ray, MeshData mesh, Matrix4x4 world)
    {
        if (!Matrix4x4.Invert(world, out Matrix4x4 back)) return null;
        Vector3 origin = Vector3.Transform(ray.Origin, back), direction = Vector3.TransformNormal(ray.Direction, back);
        float best = float.MaxValue;
        // 삼각형마다 시선과 만나는 점을 구한다(묄러-트럼보어)
        for (int i = 0; i < mesh.Indices.Count; i += 3)
        {
            Vector3 a = mesh.Vertices[mesh.Indices[i]].Position, edge1 = mesh.Vertices[mesh.Indices[i + 1]].Position - a, edge2 = mesh.Vertices[mesh.Indices[i + 2]].Position - a;
            Vector3 cross = Vector3.Cross(direction, edge2);
            float scale = Vector3.Dot(edge1, cross);
            if (MathF.Abs(scale) < 1e-9f) continue;
            Vector3 from = origin - a;
            float u = Vector3.Dot(from, cross) / scale;
            if (u is < 0 or > 1) continue;
            Vector3 other = Vector3.Cross(from, edge1);
            float v = Vector3.Dot(direction, other) / scale;
            if (v < 0 || u + v > 1) continue;
            float distance = Vector3.Dot(edge2, other) / scale;
            if (distance > 0 && distance < best) best = distance;
        }
        return best < float.MaxValue ? best : null;
    }
}
