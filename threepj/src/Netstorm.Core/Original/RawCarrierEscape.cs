using System.Buffers.Binary;

// 운반체 회피가 같은 현재 풀·해시·이동 경로를 사용하도록 원문 429010을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>원문 0052f83c의 겹쳐 읽는 17개 방향 DWORD다.</summary>
public sealed class CarrierEscapeState
{
    /// <summary>첫 난수 방향 4와 X/Y의 겹친 항목을 보존하는 현재 물리 표다.</summary>
    public int[] Directions { get; } = [0, 1, 1, 1, 0, -1, -1, -1, -1, -1, 0, 1, 1, 1, 0, -1, 0];
}

/// <summary>회피 본체가 도달한 지점에서만 사용하는 실제 경로·공간 장치다.</summary>
public sealed class CarrierEscapeHooks
{
    /// <summary>부모의 현재 경로를 빌린다.</summary>
    public Func<int, RawPathRuntime?>? Path { get; init; }
    /// <summary>현재 게임 난수의 반열림 범위를 읽는다.</summary>
    public Func<int, int, int>? Random { get; init; }
    /// <summary>부모의 기존 경로를 바꿀 수 있는 실제 새 경로 시작이다.</summary>
    public Func<int, RawPathPoint, RawPathRuntime?>? Start { get; init; }
    /// <summary>후보 좌표의 현재 운반체 장애물을 조회한다.</summary>
    public Func<RawPathPoint, int>? Blocker { get; init; }
    /// <summary>임시 경로에 같은 실제 BFS의 점과 방향을 채운다.</summary>
    public Action<RawPathRuntime, int, RawPathPoint, RawPathPoint, uint>? Search { get; init; }
    /// <summary>탐색 뒤 현재 부모 TYPE의 속도와 회전 속도를 읽는다.</summary>
    public Func<int, (float Speed, float Turning)>? Movement { get; init; }
    /// <summary>선택 좌표가 현재 지도 안인지 확인한다.</summary>
    public Func<RawPathPoint, bool>? Valid { get; init; }
    /// <summary>검사 모드에서 깊이 진단을 호출하고 복귀할 수 있다.</summary>
    public Action<uint>? Assertion { get; init; }
    /// <summary>실제 탐색 전에 원래 영역을 관측하는 선택적 장치다.</summary>
    public Action<SquidSearchArea>? Scan { get; init; }
}

/// <summary>네 방향 또는 실제 주변 후보의 경로 시각을 이용해 운반체를 회피시킨다.</summary>
public sealed class RawCarrierEscape
{
    /// <summary>spot 선형 주소와 정수 중심이 각각 사용하는 원본 float 편향이다.</summary>
    private const float SpotBias = 0.9999f, SnapBias = 0.99999f;
    /// <summary>원본 signed 64비트 절삭의 불확정 경계다.</summary>
    private const double Int64Boundary = 9223372036854775808d;
    /// <summary>회피와 실제 탐색이 공유하는 원본 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>후보가 현재 위치를 찾는 동일 공간 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 TYPE와 발자국·분류를 보유한다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 256×256 통행 물리다.</summary>
    private readonly ReadOnlyMemory<byte> _spots;
    /// <summary>소비 시점의 현재 게임 시각을 읽는다.</summary>
    private readonly Func<double> _now;
    /// <summary>효과 뒤에 다시 읽는 원본 진단 관문이다.</summary>
    private readonly RawCheckingFlag _checking;
    /// <summary>현재 네 방향 경로 타입 배열이다.</summary>
    private readonly IReadOnlyList<uint> _cardinal;
    /// <summary>겹친 방향 물리다.</summary>
    private readonly CarrierEscapeState _state;
    /// <summary>원문 생성자에서 선택한 실제 하위 장치다.</summary>
    private readonly CarrierEscapeHooks _hooks;

    /// <summary>PATCH와 실제 자료 폭을 검증하고 자료는 복사하지 않고 빌린다.</summary>
    public RawCarrierEscape(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types,
        ReadOnlyMemory<byte> spots, Func<double> now, RawCheckingFlag checking, IReadOnlyList<uint> cardinal,
        CarrierEscapeState state, CarrierEscapeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(now); ArgumentNullException.ThrowIfNull(checking); ArgumentNullException.ThrowIfNull(cardinal);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || spots.Length != 65536 || cardinal.Count != 4)
            throw new ArgumentException("캐리어 회피 판본/물리 자료 오류");
        Pool = pool; _hash = hash; _types = types; _spots = spots; _now = now; _checking = checking; _cardinal = cardinal; _state = state; _hooks = hooks;
    }

    /// <summary>선택된 하위가 없으면 그 호출 위치에서 명시 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("캐리어 회피 실제 하위 미연결");
    /// <summary>원문 signed64 절삭 후 하위 signed32만 보존한다.</summary>
    private static int Ftol(double value) => !double.IsFinite(value) || value >= Int64Boundary || value < -Int64Boundary ? 0 : unchecked((int)(long)value);
    /// <summary>정수 변환을 float에 저장한 뒤 재절삭한 중심이다.</summary>
    private static int Center(float value) => Ftol((float)Ftol((double)value + SnapBias));
    /// <summary>현재 부모의 경로와 진단 효과 뒤 깊이를 원문 순서로 읽는다.</summary>
    private int Depth(int parent)
    {
        RawPathRuntime? path = Need(_hooks.Path)(parent); if (path is null) return 0;
        if (_checking)
        {
            int depth = path.MoveAwayDepth;
            if (depth < 0) Need(_hooks.Assertion)(0x87b);
            if (_checking && depth > 3) Need(_hooks.Assertion)(0x87c);
        }
        return path.MoveAwayDepth;
    }
    /// <summary>지정 슬롯의 현재 두 float 좌표를 읽는다.</summary>
    private RawPathPoint Position(int sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        return new(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
    }
    /// <summary>현재 슬롯 타입의 물리 범위를 확인한다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        int type = Pool.Slot(sid)[10]; return type < _types.Count ? _types[type] : throw new ArgumentOutOfRangeException(nameof(sid), "캐리어 회피 TYPE 범위 오류");
    }
    /// <summary>좌표를 별도 clamp하지 않고 원문 DWORD 선형 주소의 통행 비트를 읽는다.</summary>
    private bool Blocked(RawPathPoint point)
    {
        int x = Ftol((double)point.X + SpotBias), y = Ftol((double)point.Y + SpotBias);
        uint index = unchecked((uint)y * 256u + (uint)x);
        if (index >= _spots.Length) throw new ArgumentOutOfRangeException(nameof(point), "캐리어 회피 spot 주소 범위 오류");
        return (_spots.Span[(int)index] & 0x10) != 0;
    }
    /// <summary>기존 경로를 다시 만지지 않고 새 경로가 있을 때만 깊이를 쓴다.</summary>
    private bool Start(int parent, RawPathPoint destination, int depth)
    {
        RawPathRuntime? path = Need(_hooks.Start)(parent, destination); if (path is null) return false;
        path.MoveAwayDepth = depth; return true;
    }

    /// <summary>깊이 거부는 1000, 시도 실패를 포함한 나머지는 원문대로 1001을 반환한다.</summary>
    public uint Run(int parent, float distance, uint @event)
    {
        int nextDepth = unchecked(Depth(parent) + 1);
        if (nextDepth > 3 || (distance == 1f && (Type(parent).Flags2 & 0x20000) != 0)) return 1000;
        RawPathPoint origin = Position(parent); bool around = @event == 0x1da1a; int direction = unchecked((int)@event) / 2;
        if (around || @event == uint.MaxValue) direction = Need(_hooks.Random)(0, 5000) / 1000;
        if (!around)
        {
            // 첫 방향 4도 현재 중복 물리에서 읽은 뒤 signed 나머지로 회전한다.
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (direction < 0 || direction > 4) throw new ArgumentOutOfRangeException(nameof(@event), "캐리어 회피 물리 방향 범위 오류");
                int index = direction * 2;
                var destination = new RawPathPoint((float)((double)_state.Directions[index] * distance + origin.X), (float)((double)_state.Directions[index + 8] * distance + origin.Y));
                if (!Blocked(destination) && Start(parent, destination, nextDepth)) return 1001;
                direction = unchecked(direction + 1) % 4;
            }
            return 1001;
        }
        int x = Center(origin.X), y = Center(origin.Y); var finder = new RawSquidFinder(Pool, _hash, _types);
        float best = 10000f; var chosen = new RawPathPoint(-10000f, -10000f);
        var area = new SquidSearchArea(unchecked(x - 5), unchecked(y - 5), unchecked(x + 5), unchecked(y + 5)); _hooks.Scan?.Invoke(area);
        // 일반 finder의 원래 체인과 현재 후보 위치를 매 단계 다시 읽는다.
        for (int candidate = finder.Begin(area); candidate != 0; candidate = finder.Next())
        {
            if ((Type(candidate).Flags1 & 0x800) == 0) continue;
            RawPathPoint point = Position(candidate); if (Blocked(point) || Need(_hooks.Blocker)(point) != 0) continue;
            var temporary = new RawPathRuntime(OriginalEdition.Patch1078); RawPathPoint destination = Position(candidate); uint kind = Pool.Slot(parent)[10];
            uint cardinal = _cardinal.Contains(kind) ? 1u : 0u; Need(_hooks.Search)(temporary, parent, origin, destination, cardinal);
            if (temporary.Count != 0)
            {
                var movement = Need(_hooks.Movement)(parent); double now = _now(); temporary.Prepare(now, now, movement.Speed, movement.Turning, 0);
                double metric = temporary.Time(temporary.Count - 1) - _now();
                if (metric < best) { best = (float)metric; chosen = Position(candidate); }
            }
        }
        if (Need(_hooks.Valid)(chosen)) _ = Start(parent, chosen, nextDepth);
        return 1001;
    }
}
