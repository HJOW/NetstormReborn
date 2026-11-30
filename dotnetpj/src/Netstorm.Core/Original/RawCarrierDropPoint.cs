using System.Buffers.Binary;

// 원본426a70 위치·49bfe0 발자국·41d7a0 기본53비트 좌표 절삭을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>선택된 외부 효과 뒤 다시 읽는 현재 지도 한계와 실패점이다.</summary>
public sealed class CarrierDropPointState
{
    /// <summary>signed 정수를 float로 저장해 엄격한 상한으로 비교한다.</summary>
    public int MapLimit { get; set; } = 256;
    /// <summary>00545370/374의 현재 실패점이며 임의 -1로 바꾸지 않는다.</summary>
    public (float X, float Y) InvalidPoint { get; set; }
}
/// <summary>위치 계산과 구별되는 실제 전체 배치 검사와 현재 중심 조회다.</summary>
public sealed class CarrierDropPointHooks
{
    /// <summary>타입/argument/flags/owner/mode를 보존하는 실제0049b510이다.</summary>
    public Func<CanonPlacementQuery, bool>? MayPlace { get; set; }
    /// <summary>실제004adea0의 현재 발자국 중심이다.</summary>
    public Func<int, (float X, float Y)>? Center { get; set; }
    /// <summary>함수 묶음은 값 복사하고 현재 물리/전역 소유자는 공유한다.</summary>
    internal CarrierDropPointHooks Copy() => (CarrierDropPointHooks)MemberwiseClone();
}
/// <summary>같은 PATCH50BYTE 풀/현재 TYPE로 실제 위치 선택·반복·유효성을 계산한다.</summary>
public sealed class RawCarrierDropPoint
{
    /// <summary>PE00502310의 실제 단정도 bias이며 ceil/round로 대신하지 않는다.</summary>
    private const float SnapBias = 0.9999899864196777F;
    /// <summary>signed64 변환의 배타적 상한2^63이다. double로 반올림된 long.MaxValue와 구별한다.</summary>
    private const double Signed64End = 9223372036854775808d;
    /// <summary>다른 실제 Session을 혼합하지 않도록 같은 물리를 빌린다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 genus/footX/footY를 복사하지 않는 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 지도 한계·실패점을 효과 뒤 다시 읽는 상태다.</summary>
    private readonly CarrierDropPointState _state;
    /// <summary>선택 위치에서만 필수인 실제 외부 효과다.</summary>
    private readonly CarrierDropPointHooks _hooks;
    /// <summary>PATCH/비어 있지 않은 TYPE와 같은 참조만 결합하며 배치 검사를 실행하지 않는다.</summary>
    public RawCarrierDropPoint(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, CarrierDropPointState state, CarrierDropPointHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count == 0) throw new ArgumentException("운반물 위치 Pool/TYPE 판본 오류");
        Pool = pool; _types = types; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>미연결 큰 효과를 조용한 실패점으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("운반물 위치의 실제 경계 미연결");
    /// <summary>현재 물리 TYPE 범위를 검사하고 같은 항목을 빌린다.</summary>
    private OriginalTypeRecord Type(uint type) => type < _types.Count ? _types[(int)type] : throw new ArgumentOutOfRangeException(nameof(type), "운반물 위치 TYPE");
    /// <summary>기본53비트 덧셈 뒤 signed64 절삭의 하위DWORD를 signed32→float로 저장한다.</summary>
    private static float SnapCoordinate(float coordinate)
    {
        double value = (double)coordinate + SnapBias;
        long integer = double.IsFinite(value) && value >= -Signed64End && value < Signed64End ? (long)value : 0;
        return unchecked((int)(uint)integer);
    }
    /// <summary>두 축을 각각 원문 절삭한다. NaN/무한대/범위 밖은 CRT 불확정 정수의 하위0이다.</summary>
    public static (float X, float Y) Snap((float X, float Y) point) => (SnapCoordinate(point.X), SnapCoordinate(point.Y));
    /// <summary>fild32+fadd 뒤 한 번만 단정도로 저장하는 원문 오프셋이다.</summary>
    private static float Offset(float coordinate, int offset) => (float)((double)coordinate + offset);
    /// <summary>현재 두 축이0 초과·현재 지도 한계 미만인지 ordered 비교한다.</summary>
    private bool Valid((float X, float Y) point) { float limit = _state.MapLimit; return 0 < point.X && point.X < limit && 0 < point.Y && point.Y < limit; }
    /// <summary>x 바깥/y 안쪽 순서이며 효과 뒤 현재 footX/Y를 반복 조건에서 다시 읽는다.</summary>
    public (float X, float Y) FindFootprint(uint type, uint argument, float x, float y, uint flags, uint owner)
    {
        OriginalTypeRecord record = Type(type);
        // 실패한 열을 건너뛰지 않고 현재 footX까지 각 열을 검사한다.
        for (int column = 0; column < record.FootX; column++)
        {
            // 현재 footY를 다시 읽으며 owner 인자는 이 helper 동안 유지한다.
            for (int row = 0; row < record.FootY; row++)
                if (Need(_hooks.MayPlace)(new(type, argument, Offset(x, column), Offset(y, row), flags, owner, 0))) return (Offset(x, column), Offset(y, row));
        }
        return _state.InvalidPoint;
    }
    /// <summary>현재 점 즉시 허용→북/동/남/서→대각선 순서이며 genus100은 실제 중심을 Snap한다.</summary>
    public (float X, float Y) Find(int carrier, uint type)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(carrier); var point = Snap((BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]))); OriginalTypeRecord record = Type(type);
        if ((record.Flags2 & 0x100) != 0) return Snap(Need(_hooks.Center)(carrier));
        if (Need(_hooks.MayPlace)(new(type, 0, point.X, point.Y, 0, Pool.Slot(carrier)[34], 0))) return point;
        // 같은 원문 여덟 이웃에서 짝수 방향을 먼저, 홀수 방향을 다음에 검사한다.
        for (int phase = 0; phase < 2; phase++)
        {
            // 각 helper 직전에 현재 소유자를 다시 읽고 최초 좌표 기준점을 유지한다.
            for (int index = 0; index < 4; index++)
            {
                var (dx, dy) = TerrainBuilder.NeighborCells[phase + index * 2]; var candidate = FindFootprint(type, 0, Offset(point.X, dx), Offset(point.Y, dy), 0, Pool.Slot(carrier)[34]);
                if (Valid(candidate)) return candidate;
            }
        }
        return _state.InvalidPoint;
    }
}
