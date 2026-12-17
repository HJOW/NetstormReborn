// 다이스·제단 삭제의 고유 순서를 같은 풀과 일반 공간 검색에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>제단 전처리가 선택하는 현재 다이스·권한·삭제 및 공통 부모다.</summary>
public sealed class DaisAltarPreHooks
{
    /// <summary>현재 제단 위치에서 typed 다이스를 찾는다.</summary>
    public Func<int, int>? FindDais { get; set; }
    /// <summary>각 룬을 삭제할 때 현재 권한을 읽는다.</summary>
    public Func<bool>? Boss { get; set; }
    /// <summary>선택한 다이스와 추상 룬을 가상 삭제한다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>마지막 실제 Damageable 전처리다.</summary>
    public Action<int, uint>? Pre { get; set; }
    /// <summary>현재 룬 TYPE 전역이다.</summary>
    public Func<uint>? RuneType { get; set; }
    /// <summary>장치 묶음 교체가 이미 연결한 본체를 바꾸지 않도록 복사한다.</summary>
    internal DaisAltarPreHooks Copy() => (DaisAltarPreHooks)MemberwiseClone();
}

/// <summary>제단 파생 전처리와 원본 공간 탐색 순서다.</summary>
public sealed class RawDaisDeletion
{
    /// <summary>원본 발자국 우하단의 부동소수점 보정이다.</summary>
    private const double AlmostCeil = 0.9999899864196777;
    /// <summary>같은 월드의 슬롯이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 월드의 일반 탐색 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 물리 타입 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 현재 발자국 몸체다.</summary>
    private readonly RawSquidNeighbors _footprint;
    /// <summary>실제 선택된 외부 장치다.</summary>
    private readonly DaisAltarPreHooks _hooks;
    /// <summary>선택한 장치가 없으면 앞선 효과를 유지하며 실패한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("제단 삭제의 선택된 실제 장치 미연결");
    /// <summary>유한 좌표를 원본 CRT처럼 0 방향으로 절삭한다.</summary>
    private static int Cell(double value)
    {
        if (!double.IsFinite(value) || value < -2147483648d || value >= 2147483648d)
            throw new ArgumentOutOfRangeException(nameof(value), "제단 삭제 발자국 좌표 범위");
        return (int)value;
    }
    /// <summary>동일한 풀과 해시의 발자국·TYPE 및 현재 장치를 빌린다.</summary>
    public RawDaisDeletion(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, RawSquidNeighbors footprint, DaisAltarPreHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(footprint); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(pool, footprint.Pool) || !ReferenceEquals(hash, footprint.Hash))
            throw new ArgumentException("제단 삭제의 동일 풀·해시 필요");
        _pool = pool; _hash = hash; _types = types; _footprint = footprint; _hooks = hooks.Copy();
    }
    /// <summary>일반 삭제면 살아 있는 다이스를 먼저 삭제하고 현재 발자국의 추상 룬과 공통 부모를 처리한다.</summary>
    public void AltarPre(int altar, uint flags)
    {
        if ((flags & 0x400000u) == 0)
        {
            int dais = Need(_hooks.FindDais)(altar);
            if (dais > 0 && dais < _pool.Capacity && (_pool.Slot(dais)[11] & 2) == 0)
                Need(_hooks.Destroy)(dais, flags);
        }
        SquidFootprint box = _footprint.Footprint(altar);
        var area = new SquidSearchArea(Cell(box.Left), Cell(box.Top), Cell(box.Right + AlmostCeil), Cell(box.Bottom + AlmostCeil));
        var finder = new RawSquidFinder(_pool, _hash, _types);
        int extra = _pool.Edition == OriginalEdition.Patch1078 ? 40 : 35;
        // 탐색기는 현재 후보를 반환하기 전에 다음 링크를 저장한다.
        for (int current = finder.Begin(area); current != 0; current = finder.Next())
        {
            if (_pool.Slot(current)[10] == Need(_hooks.RuneType)() && (_pool.Slot(current)[extra] & 1) != 0
                && (Need(_hooks.Boss)() || (current > 4 && current < _pool.ServerFirstValue)))
                Need(_hooks.Destroy)(current, 0);
        }
        Need(_hooks.Pre)(altar, flags);
    }
}
