namespace Netstorm.Core.Original; // 같은 표면 해시와 Form에서 실제 지면 소유자를 읽는다.

/// <summary>원본 표면 WORD 지도와 현재 지면 타입의 소유자 조회다.</summary>
public sealed class RawRegionOwner
{
    /// <summary>원본 표면 지도의 한 변이다.</summary>
    private const int Side = 256;
    /// <summary>원본 좌표 보정의 float 상수다.</summary>
    private const float SnapBias = 0.99999f;
    /// <summary>같은 실제 Form 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 표면 해시 0의 공유 WORD 배열이다.</summary>
    private readonly ushort[] _surfaces;
    /// <summary>현재 지면 TYPE을 소비할 때마다 읽는다.</summary>
    private readonly Func<uint> _terrain;

    /// <summary>정확한 256×256 실제 표면과 같은 풀·타입 getter를 빌린다.</summary>
    public RawRegionOwner(RawSidPool pool, ushort[] surfaces, Func<uint> terrain)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(surfaces); ArgumentNullException.ThrowIfNull(terrain);
        if (surfaces.Length != Side * Side) throw new ArgumentException("영역 소유자 실제 표면 크기 오류", nameof(surfaces));
        _pool = pool; _surfaces = surfaces; _terrain = terrain;
    }

    /// <summary>같은 현재 물리 풀을 돌려준다.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>정수 칸에 있는 같은 지면 Form의 현재 소유 BYTE를 읽는다.</summary>
    public uint At(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Side || y >= Side) return 0;
        uint sid = _surfaces[y * Side + x]; if (sid == 0) return 0;
        if (sid >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "영역 소유자 현재 SID 범위 오류");
        ReadOnlySpan<byte> raw = _pool.Slot((int)sid);
        return raw[10] == _terrain() ? raw[_pool.Edition == OriginalEdition.Patch1078 ? 34 : 32] : 0u;
    }

    /// <summary>원본 signed64 절삭의 하위 DWORD를 반환하고 무효 입력은 0으로 둔다.</summary>
    private static int Truncate(double value) => !double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0 ? 0 : unchecked((int)(long)value);

    /// <summary>원본 x87 합계·정수 절삭·float 저장·재절삭을 순서대로 수행한다.</summary>
    private static int Snap(float value) => Truncate((float)Truncate((double)value + SnapBias));

    /// <summary>두 좌표를 각각 원본 snap으로 정수 칸에 맞춰 현재 소유자를 조회한다.</summary>
    public uint At(float x, float y) => At(Snap(x), Snap(y));
}
