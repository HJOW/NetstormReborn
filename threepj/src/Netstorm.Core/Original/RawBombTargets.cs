using System.Buffers.Binary;

// 원문41e4b0의 현재 네 해시·거리/기하·signed 출력 헤더를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>파생 자격 효과가 바꿀 수 있는 현재 동적 배열 헤더와 실제 버퍼다.</summary>
public sealed class BombTargetList
{
    /// <summary>현재 쓰기 가능한 실제 DWORD 메모리다.</summary>
    public Memory<uint> Storage { get; set; }
    /// <summary>자격 판정 뒤 다시 읽는 원문 signed 용량이다.</summary>
    public int Capacity { get; set; }
    /// <summary>자격 판정 뒤 다시 읽는 원문 signed 개수다.</summary>
    public int Count { get; set; }
    /// <summary>실제 메모리와 현재 헤더만 빌리며 배열 내용을 초기화하지 않는다.</summary>
    public BombTargetList(Memory<uint> storage, int capacity = 0, int count = 0) { Storage = storage; Capacity = capacity; Count = count; }
}

/// <summary>순회 전에 캡처한 원문 중심·반경과 정수 탐색기 변환 전 float 영역이다.</summary>
/// <param name="Center">스냅/0.5 차감/1..255 제한을 거친 중심이다.</param>
/// <param name="Radius">현재 가상b4가 반환한 signed 정수 반경이다.</param>
/// <param name="Area">원문 float 저장 경계를 거친 네 좌표다.</param>
public readonly record struct BombTargetGeometry((float X, float Y) Center, int Radius, (float Left, float Top, float Right, float Bottom) Area);

/// <summary>원문 권한 진단이 읽는 현재 세션 전역이다.</summary>
public sealed class BombTargetState
{
    /// <summary>독립 원문 입력의 전체 Boss DWORD다.</summary>
    public uint Boss { get; set; }
    /// <summary>실제 Native 권한을 소비 위치에서 조회한다.</summary>
    public Func<bool>? CurrentBoss { get; init; }
    /// <summary>같은 현재 전역 또는 독립 입력의 비영 의미를 읽는다.</summary>
    public bool ReadBoss() => CurrentBoss?.Invoke() ?? Boss != 0;
}

/// <summary>기하/공간 탐색을 대체하지 않는 실제 파생 가상 분배와 복귀 진단이다.</summary>
public sealed class BombTargetHooks
{
    /// <summary>현재 부모 가상 표+b4의 실제 정수 반경이다.</summary>
    public Func<int, uint, int>? Radius { get; set; }
    /// <summary>현재 부모 가상 표+bc가 후보를 받아들이는지 판단한다.</summary>
    public Func<int, uint, int, bool>? Eligible { get; set; }
    /// <summary>Bomb.cpp130의 복귀 가능한 원문 권한 진단이다.</summary>
    public Action<uint>? Assertion { get; set; }
}

/// <summary>RawBombTargets.cpp의 현재 TYPE·해시 순회·대상 기하/출력 몸체다.</summary>
public sealed class RawBombTargets
{
    /// <summary>원문502310의 float 상수다. 다른 탐색기의0.9999와 구별한다.</summary>
    private const float SnapBias = 0.9999899864196777f;
    /// <summary>원문_ftol의 유효 signed64 상한이다.</summary>
    private const double Signed64Limit = 9223372036854775808.0;
    /// <summary>현재 부모/후보50BYTE의 실제 저장소다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 네 단계 머리 배열이다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>효과 뒤 현재 발자국/반경을 다시 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>독립 원문 입력의 사거리다. null이면 실제 TYPE+44를 읽는다.</summary>
    private readonly IReadOnlyList<float>? _ranges;
    /// <summary>같은 현재 권한 전역이다.</summary>
    private readonly BombTargetState _state;
    /// <summary>선택된 파생/진단 장치다.</summary>
    private readonly BombTargetHooks _hooks;

    /// <summary>현재 TYPE+44를 직접 빌리며 사거리 사본이나 초기화 효과를 만들지 않는다.</summary>
    public RawBombTargets(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, BombTargetState state, BombTargetHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("Bomb 현재 TYPE 판본/크기 오류");
        _pool = pool; _hash = hash; _types = types; _state = state; _hooks = hooks;
    }
    /// <summary>독립 관측의 명시 사거리 표를 빌리며 현재 TYPE 모드와 같은 몸체를 사용한다.</summary>
    public RawBombTargets(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<float> ranges, BombTargetState state, BombTargetHooks hooks)
        : this(pool, hash, types, state, hooks)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        if (ranges.Count != types.Count) throw new ArgumentException("Bomb 대상 TYPE/사거리 크기 오류", nameof(ranges));
        _ranges = ranges;
    }
    /// <summary>다른 Session의 장치를 섞지 않도록 실제 풀을 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 실제 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Bomb 대상 실제 하위 미연결");
    /// <summary>비유한/범위 밖은0, 유효 signed64 절삭은 하위DWORD를 signed32로 읽는다.</summary>
    private static int Truncate(double value) => value >= -Signed64Limit && value < Signed64Limit ? unchecked((int)(long)value) : 0;
    /// <summary>원문41d770/41d7a0의 절삭 뒤 float 저장이다.</summary>
    private static float Snap(float value, bool upper) => Truncate((double)value + (upper ? (double)SnapBias : 0.0));
    /// <summary>현재 물리 슬롯의 원문 폭만 읽으며 생존/대역 필터를 추가하지 않는다.</summary>
    private uint Read(int sid, int offset, int width = 4) => width == 1 ? _pool.Slot(sid)[offset] : BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)[offset..]);
    /// <summary>외부 효과 뒤 현재 후보의 종류 번호를 다시 읽는다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        int kind = _pool.Slot(sid)[10];
        if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "Bomb 대상 현재TYPE 범위");
        return _types[kind];
    }
    /// <summary>실제41e3c0의 현재 반경을 정수화하며 가상b4 분배는 호출자에 남긴다.</summary>
    public int DefaultRadius(int parent)
    {
        int kind = _pool.Slot(parent)[10];
        if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "Bomb 반경 현재TYPE 범위");
        return Truncate(_ranges is null ? _types[kind].Range : _ranges[kind]);
    }
    /// <summary>검색과 폭발이 공유하는 현재 중심의 스냅/0.5 차감/보드 제한이다.</summary>
    public (float X, float Y) Center(int parent) =>
        (Math.Clamp(Snap(BinaryPrimitives.ReadSingleLittleEndian(_pool.Slot(parent)[14..]), true) - .5f, 1f, 255f),
         Math.Clamp(Snap(BinaryPrimitives.ReadSingleLittleEndian(_pool.Slot(parent)[18..]), true) - .5f, 1f, 255f));
    /// <summary>중심/반경은 먼저 캡처하고 자격/목록 헤더는 각 원문 소비 위치에서 다시 읽는다.</summary>
    public BombTargetGeometry Find(int parent, BombTargetList output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (!_state.ReadBoss()) Need(_hooks.Assertion)(0x130);
        (float x, float y) = Center(parent);
        int integerRadius = Need(_hooks.Radius)(parent, Read(parent, 0)); float radius = integerRadius;
        var area = (Left: (float)((double)x - radius), Top: (float)((double)y - radius), Right: (float)((double)integerRadius + x), Bottom: (float)((double)radius + y));
        var bounds = new SquidSearchArea(Truncate(Snap(area.Left, false)), Truncate(Snap(area.Top, false)), Truncate(Snap(area.Right, true)), Truncate(Snap(area.Bottom, true)));
        var finder = new RawSquidFinder(_pool, _hash, _types);
        // 실제 머리/next·발자국·매립과 네 단계 방문 순서는 공통 원문 탐색기가 처리한다.
        for (int candidate = finder.Begin(bounds); candidate != 0; candidate = finder.Next())
        {
            if (candidate >= 5 && candidate < 15000) continue;
            OriginalTypeRecord type = Type(candidate); float allowance = (float)(type.FootX * .5 + radius);
            if ((Read(candidate, 40, 1) & 1) != 0 || (Read(candidate, 11, 1) & 2) != 0) continue;
            float targetX = (float)((double)BinaryPrimitives.ReadSingleLittleEndian(_pool.Slot(candidate)[14..]) - type.FootX * .5);
            float targetY = (float)((double)BinaryPrimitives.ReadSingleLittleEndian(_pool.Slot(candidate)[18..]) - type.FootY * .5);
            double dx = (double)x - targetX, dy = (double)y - targetY;
            if (!(Math.Sqrt(dx * dx + dy * dy) <= (double)allowance)) continue;
            if (!Need(_hooks.Eligible)(parent, Read(parent, 0), candidate)) continue;
            if (output.Count < output.Capacity)
            {
                if (output.Count < 0 || output.Count >= output.Storage.Length) throw new ArgumentOutOfRangeException(nameof(output), "Bomb 대상 실제 출력 버퍼 범위");
                output.Storage.Span[output.Count++] = (uint)candidate;
            }
        }
        return new((x, y), integerRadius, area);
    }
}
