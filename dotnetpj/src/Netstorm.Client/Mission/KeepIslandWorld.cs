using System.Buffers.Binary;
using Netstorm.Core.Original;

// 21차 캠페인 "Twisted Tide"의 스테이지를 실제 월드에 놓고 적·피해·수입·승패를 처리한다.
namespace Netstorm.Client.Mission;

/// <summary>정해진 경로를 따라가는 적의 이동 종류다.</summary>
public enum KeepIslandMovement
{
    /// <summary>골렘처럼 기어간다.</summary>
    Worm,
    /// <summary>다리로 걷는다.</summary>
    Walker,
    /// <summary>벌프처럼 걷는다.</summary>
    Bulf,
    /// <summary>벌룬처럼 떠서 곧장 난다.</summary>
    Balloon,
}

/// <summary>한 판의 시작 계획이다.</summary>
/// <param name="Data">여섯 스테이지의 공통 자료다.</param>
/// <param name="Stage">시작할 스테이지다.</param>
/// <param name="HitPoints">난이도에 따른 적 HP 배율이다.</param>
public sealed record KeepIslandPlan(KeepIslandStages Data, KeepIslandStage Stage, double HitPoints);

/// <summary>월드 처리가 빌리는 실제 세션의 장치다.</summary>
/// <remarks>단위 시험은 같은 자리에 기록용 함수를 넣는다. 2026-12-29 DN 2.495(DN-KYIS-02)에서 추가했다.</remarks>
public sealed class KeepIslandWorldHooks
{
    /// <summary>객체 슬롯을 읽고 쓰는 실제 풀이다.</summary>
    public required RawSidPool Pool { get; init; }
    /// <summary>현재 게임 시각(초)이다. 일시 정지하면 멈춘다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>유닛 이름의 TYPE 번호다. 모르는 이름이면 예외를 낸다.</summary>
    public required Func<string, uint> Type { get; init; }
    /// <summary>TYPE의 발자국 크기 등을 읽는다.</summary>
    public required Func<uint, OriginalTypeRecord> Record { get; init; }
    /// <summary>TYPE의 프레임 코드 표다.</summary>
    public required Func<uint, RiftTypeFrames> Frames { get; init; }
    /// <summary>객체를 만들고 SID를 돌려준다.</summary>
    public required Func<uint, int> Create { get; init; }
    /// <summary>소유자를 정한다.</summary>
    public required Action<int, uint> Owner { get; init; }
    /// <summary>워크샾의 저장 레벨을 정한다. 0이 화면의 레벨 I이다. 2026-12-29 DN 2.507(DN-KYIS-09)에서 추가했다.</summary>
    public required Action<int, uint> Level { get; init; }
    /// <summary>월드에 놓는다(SID, 가로 칸, 세로 칸, 플래그).</summary>
    public required Action<int, float, float, uint> Pop { get; init; }
    /// <summary>월드에서 잠시 뺀다(SID, 플래그).</summary>
    public required Action<int, uint> Unpop { get; init; }
    /// <summary>객체를 지운다.</summary>
    public required Action<int> Destroy { get; init; }
    /// <summary>현재 HP를 정한다.</summary>
    public required Action<int, int> HitPoints { get; init; }
    /// <summary>칸이 섬 지면인지 본다.</summary>
    public required Func<int, int, bool> Ground { get; init; }
    /// <summary>간헐천 밑에 받침 바위를 놓는다(3×3칸의 왼쪽 위 가로 칸, 세로 칸). 2026-12-29 DN 2.499에서 추가했다.</summary>
    public required Action<int, int> Support { get; init; }
    /// <summary>배치가 끝난 뒤 다리 연결을 다시 계산한다.</summary>
    public required Action RebuildGraph { get; init; }
    /// <summary>객체가 얼어 있는지 본다.</summary>
    public required Func<int, bool> Frozen { get; init; }
    /// <summary>정해진 경로 이동을 시작한다(SID, 종류, 점, 방향, 초당 칸 수, 도착 때 부를 함수).</summary>
    public required Func<int, KeepIslandMovement, RawPathPoint[], int[], float, Action, RawPathRuntime?> Walk { get; init; }
    /// <summary>불을 붙인다.</summary>
    public required Action<int> Burn { get; init; }
    /// <summary>폭발·파편·소리를 낸다. 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</summary>
    public required Action<int> Explode { get; init; }
    /// <summary>객체에 피해를 준다.</summary>
    public required Action<int, int> Damage { get; init; }
    /// <summary>폭발과 함께 객체를 지운다. 피해를 받지 않는 상태의 유닛에 쓴다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    public required Action<int> Wreck { get; init; }
    /// <summary>플레이어의 현재 스톰파워다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    public required Func<double> Money { get; init; }
    /// <summary>플레이어의 스톰파워를 늘린다.</summary>
    public required Action<int> Reward { get; init; }
    /// <summary>대본의 승패 안내를 연다. 다른 창이 열려 있어 열지 못했으면 거짓이다.</summary>
    public required Func<string, bool> Outcome { get; init; }
    /// <summary>무한 모드에서 웨이브가 시작될 때 그 번호(1부터)를 받는다. 최고 기록을 저장하는 쪽이 연결한다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    public Action<int>? WaveStarted { get; init; }
}

/// <summary>스테이지 하나의 배치·적·승패다.</summary>
/// <remarks>사용법은 만들고 <see cref="Build"/>를 한 번 부른 뒤 일시 정지가 아닌 프레임마다 <see cref="Frame"/>을 부르는 것이다.
/// 월드의 다른 부분은 <see cref="IsEnemy"/>·<see cref="Protects"/>·<see cref="HidesPlacement"/>·<see cref="Destroying"/>만 물어본다. 다른 미션에는 이 객체가 없다.
/// 본보기는 webpj의 core/keep-island-world.js다. 2026-12-29 DN 2.495(DN-KYIS-02~04)에서 추가했다.</remarks>
public sealed class KeepIslandWorld
{
    /// <summary>플레이어의 소유자 번호다.</summary>
    public const uint Player = 1;
    /// <summary>적의 소유자 번호다. 원본 인공지능은 만들지 않는다.</summary>
    public const uint Enemy = 2;
    /// <summary>다리의 공용 TYPE 번호다.</summary>
    private const uint BridgeType = 82;
    /// <summary>레인 신전의 공용 TYPE 번호다.</summary>
    private const uint TempleType = 124;
    /// <summary>간헐천의 공용 TYPE 번호다.</summary>
    private const uint GeyserType = 122;
    /// <summary>벌룬 이동이 떠 있는 높이다.</summary>
    private const byte CruiseHeight = 44;
    /// <summary>신전에 닿은 적이 타다가 사라질 때까지의 초다.</summary>
    private const double BurnSeconds = 0.6;
    /// <summary>직접 나는 비행체가 프레임을 넘기는 간격(초)이다.</summary>
    private const double FlyerFrameSeconds = 0.08;
    /// <summary>움직이는 객체를 다시 놓을 때의 Pop 플래그다.</summary>
    private const uint MovePopFlags = 0x40;
    /// <summary>공중 적이 가려진 구역의 아래쪽 끝에서 몇 칸 위에 나오는지다.</summary>
    private const int AirSpawnRows = 8;
    /// <summary>슬롯에서 상태 바이트의 위치다.</summary>
    private const int StateAt = 11;
    /// <summary>슬롯에서 수량의 위치다.</summary>
    private const int QuantityAt = 12;
    /// <summary>슬롯에서 세로 좌표의 위치다.</summary>
    private const int YAt = 18;
    /// <summary>슬롯에서 고도의 위치다.</summary>
    private const int HeightAt = 30;
    /// <summary>슬롯에서 프레임 번호의 위치다.</summary>
    private const int FrameAt = 36;
    /// <summary>빈 칸이거나 삭제 중인 상태 비트다.</summary>
    private const int Gone = 3;
    /// <summary>슬롯에서 가로 좌표의 위치다.</summary>
    private const int XAt = 14;
    /// <summary>슬롯에서 소유자의 위치다.</summary>
    private const int OwnerAt = 34;
    /// <summary>건물에서 나와 돌아다니는 사람의 TYPE 번호다. 배경 인물이라 패배 연출에서 부수지 않는다.</summary>
    private const uint DudeType = 70;
    /// <summary>폭발과 충돌 그림인 객체의 TYPE 번호다. 한 프레임에 한 장씩만 넘어가므로 화면이 느리면 늦게 사라진다.</summary>
    private const uint ExplosionType = 160;
    /// <summary>패배 연출에서 신전이 무너진 뒤 첫 유닛을 부술 때까지의 초다.</summary>
    private const double CollapseDelay = 0.6;
    /// <summary>패배 연출에서 유닛 사이의 최대 간격(초)이다.</summary>
    private const double CollapseGap = 0.15;
    /// <summary>패배 연출에서 모든 유닛을 부수는 데 쓰는 최대 초다. 유닛이 많으면 간격을 줄인다.</summary>
    private const double CollapseSpan = 3;
    /// <summary>마지막 유닛이 부서진 뒤 폭발이 사라질 때까지 기다리는 초다. 웹에서 잰 폭발은 0.85초다.</summary>
    private const double CollapseSettle = 1.2;
    /// <summary>연출이 끝나지 않아도 결과를 알리는 한도(초)다.</summary>
    private const double CollapseLimit = 8;
    /// <summary>어떤 유닛의 HP보다도 큰 피해다.</summary>
    private const int FatalDamage = int.MaxValue;
    /// <summary>프레임 코드의 강화 표시다. 최상위 다리는 이 표시가 있는 조각을 쓴다.</summary>
    private const byte HardFrame = 0x40;

    /// <summary>이웃 연결에 맞는 강화된 다리 조각의 프레임 번호다.</summary>
    /// <param name="codes">다리 TYPE의 프레임 코드다.</param>
    /// <param name="mask">연결 비트다(1 북, 2 동, 4 남, 8 서).</param>
    /// <returns>원본과 같은 방향 글자 표로 고른 번호다. 강화 조각이 없는 글자(이웃이 하나도 없는 P)는 같은 글자의 첫 조각이다.</returns>
    /// <remarks>숫자 표를 손으로 옮겨 적었을 때 막다른 끝과 세 갈래 조각이 뒤바뀌어 다리가 붙어만 있는 것처럼 보였다(사용자 제보). 2026-12-30 DN 2.512(DN-KYIS-13)에서 바꿨다.</remarks>
    public static byte BridgeFrame(IReadOnlyList<RiftFrameCode> codes, int mask)
    {
        ArgumentNullException.ThrowIfNull(codes); byte side = (byte)TerrainBuilder.Orientation(mask); int plain = -1;
        // 같은 글자의 조각 가운데 강화된 것을 먼저 고른다.
        for (int index = 0; index < codes.Count; index++)
        {
            if (codes[index].Side != side) continue;
            if ((codes[index].Flags & HardFrame) != 0) return (byte)index;
            if (plain < 0) plain = index;
        }
        return plain >= 0 ? (byte)plain : throw new InvalidOperationException("다리 조각 없음: " + (char)side);
    }

    /// <summary>살아 있는 적 하나의 기록이다.</summary>
    /// <param name="Air">하늘을 나는 적이면 참이다.</param>
    /// <param name="Speed">초당 이동 칸 수다.</param>
    /// <param name="Damage">신전에 주는 피해다.</param>
    /// <param name="Value">처치 수입을 계산하는 가치다.</param>
    /// <param name="Look">겉모습이다.</param>
    /// <param name="Start">나온 자리다.</param>
    /// <param name="End">도착할 자리다.</param>
    /// <param name="Begin">나온 게임 시각이다.</param>
    private sealed record EnemyRecord(bool Air, double Speed, int Damage, int Value, KeepIslandLook Look, RawPathPoint Start, RawPathPoint End, double Begin)
    {
        /// <summary>원본 이동을 쓰는 적의 경로다. 직접 옮기는 비행체는 null이다.</summary>
        public RawPathRuntime? Path { get; set; }
        /// <summary>신전에 닿아 타는 적이 사라질 게임 시각이다. 타지 않으면 null이다.</summary>
        public double? BurnUntil { get; set; }
    }

    /// <summary>실제 세션의 장치다.</summary>
    private readonly KeepIslandWorldHooks _hooks;
    /// <summary>시작 계획이다.</summary>
    private readonly KeepIslandPlan _plan;
    /// <summary>SID로 찾는 살아 있는 적이다.</summary>
    private readonly Dictionary<int, EnemyRecord> _enemies = [];
    /// <summary>부서지지 않는 다리의 SID다.</summary>
    private readonly HashSet<int> _bridges = [];
    /// <summary>지난 프레임의 게임 시각이다. 배치가 끝나기 전에는 null이다.</summary>
    private double? _last;
    /// <summary>방금 사라진 적의 SID다. 이어지는 삭제 보상 판정에서도 적으로 본다.</summary>
    private int _leaving;
    /// <summary>승패 안내를 열었는지다.</summary>
    private bool _reported;
    /// <summary>월드를 떠났는지다.</summary>
    private bool _closed;
    /// <summary>무한 모드에서 마지막으로 알린 웨이브 번호다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    private int _recorded;

    /// <summary>패배 연출의 진행이다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    private sealed class CollapseState
    {
        /// <summary>신전이 무너진 게임 시각이다.</summary>
        public required double Begin { get; init; }
        /// <summary>다음에 부수거나 다시 살펴볼 게임 시각이다.</summary>
        public double Next { get; set; }
        /// <summary>마지막으로 부순 게임 시각이다.</summary>
        public double Last { get; set; }
        /// <summary>유닛 사이의 간격(초)이다.</summary>
        public double Gap { get; set; } = CollapseGap;
        /// <summary>신전에서 가까운 순서로 부술 SID다.</summary>
        public Queue<int> Queue { get; set; } = new();
        /// <summary>폭발까지 모두 끝나 결과를 알려도 되는지다.</summary>
        public bool Done { get; set; }
    }
    /// <summary>패배 연출이다. 지기 전에는 null이다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    private CollapseState? _collapse;
    /// <summary>신전이 무너져 패배 연출이 시작됐는지다. 이때부터 건설과 업그레이드를 받지 않는다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    public bool Collapsing => _collapse is not null;

    /// <summary>계획과 장치를 받아 둔다. 월드는 바꾸지 않는다.</summary>
    /// <param name="plan">시작 계획이다.</param>
    /// <param name="hooks">실제 세션의 장치다.</param>
    public KeepIslandWorld(KeepIslandPlan plan, KeepIslandWorldHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(plan); ArgumentNullException.ThrowIfNull(hooks);
        _plan = plan; _hooks = hooks; Waves = new(plan.Stage, plan.Data.Rules, Spawn);
    }

    /// <summary>웨이브 진행이다. 화면과 메뉴가 읽는다.</summary>
    public KeepIslandWaves Waves { get; }
    /// <summary>신전의 SID다.</summary>
    public int Temple { get; private set; }
    /// <summary>가려진 위쪽 칸 수다.</summary>
    public int HiddenRows => _plan.Stage.HiddenRows;
    /// <summary>지금 살아 있는 적의 SID다.</summary>
    public IReadOnlyCollection<int> Enemies => _enemies.Keys;
    /// <summary>부서지지 않는 다리의 SID다.</summary>
    public IReadOnlyCollection<int> Bridges => _bridges;
    /// <summary>화면에 보일 현재 상태다.</summary>
    public KeepIslandStatus Status => new(Waves.Phase, Waves.Wave + 1, Waves.WaveCount, (int)Math.Ceiling(Waves.Countdown), Waves.Remaining);

    /// <summary>적의 겉모습이다. 적이 지나는 최상위 다리는 검붉은 색만 갖고, 그 밖의 객체는 null이다.</summary>
    public KeepIslandLook? Look(int sid) => _enemies.GetValueOrDefault(sid)?.Look ?? (_bridges.Contains(sid) ? _plan.Data.Rules.BridgeLook : null);
    /// <summary>이 객체가 이 캠페인의 적인지다.</summary>
    public bool IsEnemy(int sid) => sid != 0 && (sid == _leaving || _enemies.ContainsKey(sid));
    /// <summary>삭제해도 보상을 주지 않을 객체인지다. 적의 수입은 자료의 가치로 따로 주고 강화 다리는 지워지지 않는다. 패배 연출로 부서지는 유닛도 같다.</summary>
    public bool WithoutRefund(int sid) => Collapsing || IsEnemy(sid) || _bridges.Contains(sid);

    /// <summary>피해와 사격을 막는 객체인지다. 강화 다리, 가려진 구역 안의 적, 신전에 닿아 타는 적이 해당한다.</summary>
    public bool Protects(int sid) => _bridges.Contains(sid) || (_enemies.TryGetValue(sid, out EnemyRecord? enemy)
        && (enemy.BurnUntil is not null || BinaryPrimitives.ReadSingleLittleEndian(_hooks.Pool.Slot(sid)[YAt..]) < HiddenRows));

    /// <summary>가려진 구역에 걸치는 배치인지다. 처음 배치를 놓는 동안에는 막지 않고, 패배 연출 중에는 어디든 막는다.</summary>
    /// <param name="query">좌표가 발자국의 오른쪽 아래 칸인 배치 질의다.</param>
    public bool HidesPlacement(CanonPlacementQuery query) => _last is not null && (Collapsing || query.Y - _hooks.Record(query.Type).FootY + 1 < HiddenRows);

    /// <summary>자료의 경로를 이동용 점과 방향으로 편다. 꺾이는 곳은 같은 점을 새 방향으로 한 번 더 넣어 제자리에서 돈다.</summary>
    /// <param name="path">꼭짓점이다.</param>
    /// <returns>점과 방향(0 북, 2 동, 4 남, 6 서)이다.</returns>
    public static (RawPathPoint[] Points, int[] Directions) Route(IReadOnlyList<KeepIslandCell> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var points = new List<RawPathPoint>(); var directions = new List<int>();
        // 이어지는 두 점마다 그 구간의 시작과 끝을 같은 방향으로 넣는다.
        for (int index = 1; index < path.Count; index++)
        {
            KeepIslandCell from = path[index - 1], to = path[index]; int direction = RawSquidNeighbors.Direction(from.X, from.Y, to.X, to.Y);
            points.Add(new(from.X, from.Y)); points.Add(new(to.X, to.Y)); directions.Add(direction); directions.Add(direction);
        }
        return ([.. points], [.. directions]);
    }

    /// <summary>모든 갈래가 지나는 칸이다. 갈래가 합쳐지는 칸은 한 번만 든다.</summary>
    /// <param name="paths">갈래마다의 꼭짓점이다.</param>
    /// <returns>처음 지나는 순서의 칸이다.</returns>
    public static IReadOnlyList<KeepIslandCell> Cells(IReadOnlyList<IReadOnlyList<KeepIslandCell>> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var seen = new HashSet<KeepIslandCell>(); var cells = new List<KeepIslandCell>();
        // 갈래의 구간마다 시작 칸부터 끝 칸까지 한 칸씩 넣는다.
        foreach (IReadOnlyList<KeepIslandCell> path in paths)
            // 갈래의 꺾임점 사이를 한 칸씩 이어 경로 칸을 만든다.
            for (int index = 1; index < path.Count; index++)
            {
                KeepIslandCell cell = path[index - 1], to = path[index]; int stepX = Math.Sign(to.X - cell.X), stepY = Math.Sign(to.Y - cell.Y);
                if (stepX != 0 && stepY != 0) throw new InvalidDataException("Twisted Tide 경로가 가로나 세로가 아닙니다");
                // 끝 칸을 넣으면 다음 구간으로 넘어간다.
                while (true) { if (seen.Add(cell)) cells.Add(cell); if (cell == to) break; cell = new(cell.X + stepX, cell.Y + stepY); }
            }
        return cells;
    }

    /// <summary>시작 배치를 간헐천, 신전, 워크샾, 강화 다리 순서로 놓는다.</summary>
    public void Build()
    {
        if (_last is not null || _closed) throw new InvalidOperationException("Twisted Tide 배치 중복");
        KeepIslandStage stage = _plan.Stage;
        // 간헐천마다 매장량을 자료의 값으로 바꾼다.
        foreach (KeepIslandGeyser geyser in stage.Geysers)
        {
            // 섬이 아닌 자리면 일반 미션의 간헐천처럼 받침을 먼저 놓는다. 없으면 아랫부분이 평평하게 잘려 보인다(2.499, 사용자 제보).
            if (!_hooks.Ground(geyser.Cell.X, geyser.Cell.Y)) _hooks.Support(geyser.Cell.X - 2, geyser.Cell.Y - 2);
            int sid = Place(GeyserType, geyser.Cell, 0);
            BinaryPrimitives.WriteUInt16LittleEndian(_hooks.Pool.RawSlot(sid)[QuantityAt..], checked((ushort)geyser.Power));
        }
        Temple = Place(TempleType, stage.Temple, Player);
        // 속성마다 하나씩 놓는다.
        foreach ((string name, KeepIslandCell cell) in stage.Workshops) Place(_hooks.Type(name), cell, Player, null, (uint)(_plan.Data.Rules.WorkshopLevels.GetValueOrDefault(name, 1) - 1));
        // 곁가지는 이어 붙인 다리 조각의 남는 팔이다. 2026-12-29 DN 2.508(DN-KYIS-10)
        IReadOnlyList<KeepIslandCell> cells = [.. Cells(stage.Paths), .. stage.Stubs]; var white = new HashSet<KeepIslandCell>(cells);
        // 이웃 칸이 하얀 다리나 섬이면 잇는다.
        int Linked(int x, int y, int bit) => white.Contains(new(x, y)) || _hooks.Ground(x, y) ? bit : 0;
        // 섬 지면이 아닌 경로 칸마다 이웃에 맞는 강화 프레임의 다리를 놓는다.
        foreach (KeepIslandCell cell in cells)
        {
            if (_hooks.Ground(cell.X, cell.Y)) continue;
            int mask = Linked(cell.X, cell.Y - 1, 1) | Linked(cell.X + 1, cell.Y, 2) | Linked(cell.X, cell.Y + 1, 4) | Linked(cell.X - 1, cell.Y, 8);
            _bridges.Add(Place(BridgeType, cell, Player, BridgeFrame(_hooks.Frames(BridgeType).Codes, mask)));
        }
        _hooks.RebuildGraph(); _last = _hooks.Now();
    }

    /// <summary>게임 시각까지 진행한다. 배치 전이거나 월드를 떠난 뒤에는 아무 일도 하지 않는다.</summary>
    /// <param name="now">현재 게임 시각(초)이다.</param>
    public void Frame(double now)
    {
        if (_closed || _last is not { } last) return;
        _leaving = 0; double seconds = Math.Max(0, now - last); _last = now;
        // 진행 중 목록이 바뀌므로 사본을 돈다.
        foreach ((int sid, EnemyRecord enemy) in _enemies.ToArray()) Step(sid, enemy, now, seconds);
        Waves.Advance(seconds); if (Waves.Finished) Waves.SettleMoney(_hooks.Money());
        if (_plan.Stage.Endless is not null && Waves.Phase == KeepIslandPhase.Wave && Waves.Wave + 1 != _recorded) { _recorded = Waves.Wave + 1; _hooks.WaveStarted?.Invoke(_recorded); }
        if (Waves.Phase == KeepIslandPhase.Lost) Collapse(now); // 패배하면 유닛이 모두 부서진 뒤에 알린다(사용자 요청).
        // 승패 안내는 다른 창이 열려 있으면 거부되므로 열릴 때까지 매 프레임 다시 요청한다.
        if (Waves.Finished && !_reported && _collapse is null or { Done: true }) _reported = _hooks.Outcome(Waves.Phase == KeepIslandPhase.Won ? "Succeeded" : "Failed");
    }

    /// <summary>패배 연출 한 프레임이다. 신전에서 가까운 유닛부터 간격을 두고 부수고, 마지막 폭발이 사라지면 끝낸다.</summary>
    /// <param name="now">현재 게임 시각이다. 일시 정지하면 함께 멈춘다.</param>
    /// <remarks>부수는 동안 새로 나온 유닛도 이어서 부순다. 다리는 그대로 둔다. 본보기는 webpj의 #collapsing이다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</remarks>
    private void Collapse(double now)
    {
        if (_collapse is not { Done: false } work) return;
        if (now >= work.Begin + CollapseLimit) { work.Done = true; return; }
        if (now < work.Next) return;
        if (work.Queue.Count == 0)
        {
            work.Queue = new(Units());
            if (work.Queue.Count == 0) { work.Next = now + CollapseGap; work.Done = now >= work.Last + CollapseSettle && !Exploding(); return; }
            work.Gap = Math.Min(CollapseGap, CollapseSpan / work.Queue.Count);
        }
        // 지난 시간만큼 부순다. 이미 다른 폭발에 휩쓸려 사라진 유닛은 건너뛴다.
        while (work.Queue.Count != 0 && work.Next <= now)
        {
            int sid = work.Queue.Dequeue(); if (!Standing(sid)) continue;
            _hooks.Damage(sid, FatalDamage); if (Standing(sid)) _hooks.Wreck(sid); // 피해를 받지 않는 상태면 폭발과 함께 지운다.
            work.Last = now; work.Next += work.Gap;
        }
        if (work.Queue.Count == 0) work.Next = now + CollapseGap; // 남은 유닛이 있는지 잠시 뒤에 다시 본다.
    }

    /// <summary>폭발 그림이 아직 남아 있는지다. 화면이 느린 기기에서 폭발이 끝나기 전에 패배 창이 뜨는 것을 막는다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    private bool Exploding()
    {
        // 월드의 모든 슬롯에서 폭발 객체를 찾는다.
        for (int sid = 2; sid < _hooks.Pool.Capacity; sid++) { ReadOnlySpan<byte> raw = _hooks.Pool.Slot(sid); if (raw[RawSidPool.TypeOffset] == ExplosionType && (raw[StateAt] & Gone) == 0) return true; }
        return false;
    }

    /// <summary>아직 서 있는 플레이어의 건물이나 유닛인지다. HP가 없는 지형·효과, 배경 인물, 다리는 아니다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    private bool Standing(int sid)
    {
        ReadOnlySpan<byte> raw = _hooks.Pool.Slot(sid); uint type = raw[RawSidPool.TypeOffset];
        return (raw[StateAt] & Gone) == 0 && raw[OwnerAt] == Player && type != DudeType && type != BridgeType && sid != Temple && _hooks.Record(type).MaxHitPoints > 0;
    }

    /// <summary>남아 있는 플레이어 유닛이다. 신전에서 가까운 순서이고 거리가 같으면 번호가 작은 것이 먼저라 네 판본의 순서가 같다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    private IEnumerable<int> Units()
    {
        var list = new List<(double Distance, int Sid)>(); KeepIslandCell temple = _plan.Stage.Temple;
        // 월드의 모든 슬롯에서 플레이어 유닛만 모은다.
        for (int sid = 2; sid < _hooks.Pool.Capacity; sid++)
        {
            if (!Standing(sid)) continue;
            ReadOnlySpan<byte> raw = _hooks.Pool.Slot(sid); double x = BinaryPrimitives.ReadSingleLittleEndian(raw[XAt..]) - temple.X, y = BinaryPrimitives.ReadSingleLittleEndian(raw[YAt..]) - temple.Y;
            list.Add((Math.Sqrt(x * x + y * y), sid));
        }
        list.Sort(); return list.Select(item => item.Sid);
    }

    /// <summary>월드를 떠난다. 이 뒤에는 어떤 판정도 하지 않는다. 여러 번 불러도 된다.</summary>
    public void Close() { _closed = true; _enemies.Clear(); _bridges.Clear(); _leaving = 0; }

    /// <summary>모든 삭제 앞의 관문이다. 강화 다리는 거부하고 적과 신전은 집계한 뒤 그대로 지우게 둔다.</summary>
    /// <param name="sid">지울 객체다.</param>
    /// <returns>지우면 안 되는 객체면 참이다.</returns>
    public bool Destroying(int sid)
    {
        if (_closed) return false;
        if (_bridges.Contains(sid)) return true;
        if (_enemies.TryGetValue(sid, out EnemyRecord? enemy)) Leave(sid, enemy);
        else if (sid == Temple && Temple != 0)
        {
            bool over = Waves.Finished; Waves.TempleLost(); Waves.SettleMoney(_hooks.Money()); // 무너지는 순간의 금액이다.
            if (!over) { double begin = _last ?? 0; _collapse = new() { Begin = begin, Next = begin + CollapseDelay, Last = begin }; }
        }
        return false;
    }

    /// <summary>객체를 만들어 소유자와 프레임을 정하고 월드에 놓는다.</summary>
    private int Place(uint type, KeepIslandCell cell, uint owner, byte? frame = null, uint level = 0)
    {
        int sid = _hooks.Create(type);
        if (frame is { } number) BinaryPrimitives.WriteUInt32LittleEndian(_hooks.Pool.RawSlot(sid)[FrameAt..], number);
        if (level > 0) _hooks.Level(sid, level); // 저장한 요새를 읽을 때처럼 놓기 전에 정해, 놓을 때 그 레벨의 그림이 된다.
        _hooks.Owner(sid, owner); _hooks.Pop(sid, cell.X, cell.Y, 0); return sid;
    }

    /// <summary>공중 적의 시작 위치를 가로로 옮기는 칸 수다.</summary>
    /// <param name="index">갈래마다 따로 세는 순번이다(0부터).</param>
    /// <param name="spread">좌우로 퍼지는 최대 칸 수다.</param>
    /// <returns><c>-spread</c>부터 <c>spread</c>까지의 칸 수다. 황금비 순서라 앞뒤 적이 멀리 떨어지고 한쪽에 몰리지 않는다.</returns>
    /// <remarks>난수를 쓰지 않아 네 판본과 다시 하기에서 같은 자리에 나온다. 한 줄로만 내려오던 것을 사용자 요청으로 퍼뜨렸다. 2026-12-30 DN 2.513(DN-KYIS-14)에서 추가했다.</remarks>
    public static int AirOffset(int index, int spread) => (int)Math.Floor((0.5 + index * 0.618033988749895) % 1 * (2 * spread + 1)) - spread;

    /// <summary>갈래마다 다음 공중 적의 순번이다. 가로로 퍼진 시작 위치를 고른다. 갈래끼리 좌우로 똑같이 움직이지 않게 갈래 번호의 두 배에서 시작한다. 2026-12-30 DN 2.513(DN-KYIS-14)에서 추가했다.</summary>
    private readonly Dictionary<int, int> _airborne = [];

    /// <summary>적 하나를 경로 시작점(지상)이나 가려진 구역의 좌우로 퍼진 자리(공중)에 내보내고 이동을 시작한다.</summary>
    private void Spawn(KeepIslandSpawn spawn)
    {
        KeepIslandStage stage = _plan.Stage; KeepIslandUnit unit = _plan.Data.Units[spawn.Unit]; KeepIslandTier tier = _plan.Data.Tiers[spawn.Tier];
        uint type = _hooks.Type(spawn.Unit); OriginalTypeRecord record = _hooks.Record(type); IReadOnlyList<KeepIslandCell> path = stage.Paths[spawn.Path];
        (RawPathPoint[] points, int[] directions) = Route(path); double speed = unit.Speed * tier.Speed;
        // 공중 적의 좌표는 발자국의 오른쪽 아래라 절반만큼 옮겨 가운데를 맞춘다.
        float footX = (record.FootX - 1) / 2f, footY = (record.FootY - 1) / 2f;
        int order = 0; if (unit.Air) { order = _airborne.GetValueOrDefault(spawn.Path, spawn.Path * 2); _airborne[spawn.Path] = order + 1; }
        RawPathPoint start = unit.Air ? new(path[0].X + AirOffset(order, _plan.Data.Rules.Spawn.AirSpread) + footX, Math.Max(4, stage.HiddenRows - AirSpawnRows)) : points[0];
        RawPathPoint end = unit.Air ? new(stage.Temple.X - 3.5f + footX, stage.Temple.Y - 3.5f + footY) : points[^1];
        int sid = _hooks.Create(type);
        var enemy = new EnemyRecord(unit.Air, speed, Round(unit.Damage * tier.Damage), (int)Math.Floor(unit.Value * tier.Value), tier.Look, start, end, _hooks.Now());
        _enemies.Add(sid, enemy); _hooks.Owner(sid, Enemy);
        KeepIslandMovement? movement = Movement(spawn.Unit);
        if (movement == KeepIslandMovement.Balloon) _hooks.Pool.RawSlot(sid)[HeightAt] = CruiseHeight;
        _hooks.Pop(sid, start.X, start.Y, 0);
        double strength = Math.Max(1, Math.Floor(unit.Hp * tier.Hp * _plan.HitPoints * stage.WaveHp(Waves.Wave, _plan.Data.Rules) + 0.5));
        _hooks.HitPoints(sid, (int)Math.Min(strength, stage.Endless?.HpLimit ?? int.MaxValue)); // 무한 모드에서는 32비트를 넘지 않게 상한을 둔다.
        if (movement is { } kind) enemy.Path = _hooks.Walk(sid, kind, unit.Air ? [start, end] : points, directions, (float)speed, () => Arrive(sid, enemy));
    }

    /// <summary>유닛이 쓰는 원본 이동이다. 훨리기그와 맨 오 워는 원본 이동이 둥지를 요구하므로 null이며 여기서 직접 옮긴다.</summary>
    private static KeepIslandMovement? Movement(string unit) => unit switch
    {
        "sunWalker" => KeepIslandMovement.Worm,
        "windWalker" or "rainWalker" => KeepIslandMovement.Walker,
        "bulf" => KeepIslandMovement.Bulf,
        "sunBalloon" or "windBalloon" or "rainBalloon" => KeepIslandMovement.Balloon,
        _ => null,
    };

    /// <summary>다른 판본과 같이 절반을 올려 반올림한다.</summary>
    private static int Round(double value) => (int)Math.Floor(value + 0.5);

    /// <summary>적 하나의 프레임이다. 사라진 적, 타는 시간, 얼림, 직접 나는 비행체를 차례로 처리한다.</summary>
    private void Step(int sid, EnemyRecord enemy, double now, double seconds)
    {
        if ((_hooks.Pool.Slot(sid)[StateAt] & Gone) != 0) { Leave(sid, enemy); return; }
        if (enemy.BurnUntil is { } until) { if (now >= until) _hooks.Destroy(sid); return; }
        if (enemy.Path is { } path) { if (seconds > 0 && !enemy.Air && _hooks.Frozen(sid)) path.Delay(seconds); return; }
        double wide = enemy.End.X - enemy.Start.X, tall = enemy.End.Y - enemy.Start.Y, ratio = Math.Min(1, (now - enemy.Begin) * enemy.Speed / Math.Sqrt(wide * wide + tall * tall));
        if (ratio >= 1) { Arrive(sid, enemy); return; }
        ReadOnlySpan<byte> slot = _hooks.Pool.Slot(sid); RiftTypeFrames frames = _hooks.Frames(slot[RawSidPool.TypeOffset]);
        RiftTypeFrames.LetterRun run = frames.Run(frames.Codes[BinaryPrimitives.ReadInt32LittleEndian(slot[FrameAt..])].Side);
        _hooks.Unpop(sid, 0);
        // 현재 방향 글자의 프레임만 차례로 돌린다.
        if (run.Count > 1) BinaryPrimitives.WriteInt32LittleEndian(_hooks.Pool.RawSlot(sid)[FrameAt..], run.First + (int)((long)Math.Floor(now / FlyerFrameSeconds) % run.Count));
        _hooks.Pop(sid, (float)(enemy.Start.X + wide * ratio), (float)(enemy.Start.Y + tall * ratio), MovePopFlags);
    }

    /// <summary>신전에 닿은 적이다. 폭발하고 불이 붙은 채 잠시 뒤 사라지고 신전에 종류별 피해를 준다. 파괴 수에는 세지 않는다.</summary>
    private void Arrive(int sid, EnemyRecord enemy)
    {
        if (enemy.BurnUntil is not null || _closed) return;
        enemy.BurnUntil = _hooks.Now() + BurnSeconds; _hooks.Burn(sid); _hooks.Explode(sid);
        if (Temple != 0 && (_hooks.Pool.Slot(Temple)[StateAt] & Gone) == 0) _hooks.Damage(Temple, enemy.Damage);
    }

    /// <summary>적 하나를 목록에서 빼고, 전투로 파괴됐으면 가치의 정해진 비율을 플레이어에게 준다.</summary>
    private void Leave(int sid, EnemyRecord enemy)
    {
        _leaving = sid; _enemies.Remove(sid);
        if (enemy.BurnUntil is not null) { Waves.EnemyArrived(); return; }
        Waves.EnemyKilled(); if (Waves.Phase == KeepIslandPhase.Lost) return; // 진 뒤의 처치는 수입이 없다.
        int reward = enemy.Value * _plan.Data.Rules.KillRewardPercent / 100;
        if (reward > 0) _hooks.Reward(reward);
    }
}
