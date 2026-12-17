// 다이스 삭제의 희생 완료·사제 중지·제단 정리와 공통 부모 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>다이스 전처리가 사용하는 현재 역할과 실제 삭제·의식 장치다.</summary>
public sealed class DaisPreDestroyHooks
{
    /// <summary>현재 다이스 위치의 제단을 찾는다.</summary>
    public Func<int, int>? FindAltar { get; set; }
    /// <summary>제단의 현재 24 Form마다 전체 희생 완료를 실행한다.</summary>
    public Action<int, int>? FinishForms { get; set; }
    /// <summary>현재 강한 아군 사제를 찾는다.</summary>
    public Func<int, int>? FindPriest { get; set; }
    /// <summary>현재 선택 사제의 의식 정기를 중지한다.</summary>
    public Action<int>? StopPriest { get; set; }
    /// <summary>각 후보에서 현재 제단 TYPE을 읽는다.</summary>
    public Func<uint>? AltarType { get; set; }
    /// <summary>선택된 제단을 가상 삭제한다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>현재 owner 1~8의 참여 상태를 순서대로 갱신한다.</summary>
    public Action<uint>? RefreshOwner { get; set; }
    /// <summary>마지막 실제 Damageable 전처리다.</summary>
    public Action<int, uint>? Pre { get; set; }
    /// <summary>연결 묶음을 사본으로 보관한다.</summary>
    internal DaisPreDestroyHooks Copy() => (DaisPreDestroyHooks)MemberwiseClone();
}

/// <summary>두 판본 다이스 파생 전처리의 고유 효과와 실제 공간 순회다.</summary>
public sealed class RawDaisPreDestroy
{
    /// <summary>발자국 우하단의 원본 부동소수점 보정이다.</summary>
    private const double AlmostCeil = 0.9999899864196777;
    /// <summary>동일한 월드의 현재 슬롯 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>일반 finder가 빌리는 현재 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>각 현재 후보의 물리 타입 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>효과 뒤 다시 읽는 실제 발자국 몸체다.</summary>
    private readonly RawSquidNeighbors _footprint;
    /// <summary>선택된 외부 장치다.</summary>
    private readonly DaisPreDestroyHooks _hooks;
    /// <summary>선택된 장치가 없으면 이미 수행한 효과를 유지하며 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("다이스 전처리의 선택 장치 미연결");
    /// <summary>정상 좌표를 원본 CRT처럼 0 방향으로 절삭한다.</summary>
    private static int Cell(double value)
    {
        if (!double.IsFinite(value) || value < -2147483648d || value >= 2147483648d)
            throw new ArgumentOutOfRangeException(nameof(value), "다이스 삭제 발자국 좌표 범위");
        return (int)value;
    }
    /// <summary>동일 풀·해시의 발자국과 외부 장치를 빌린다.</summary>
    public RawDaisPreDestroy(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, RawSquidNeighbors footprint, DaisPreDestroyHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(footprint); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(pool, footprint.Pool) || !ReferenceEquals(hash, footprint.Hash)) throw new ArgumentException("다이스 삭제의 동일 풀·해시 필요");
        _pool = pool; _hash = hash; _types = types; _footprint = footprint; _hooks = hooks.Copy();
    }
    /// <summary>extra 관문을 한 번 검사하고 완료·사제·제단·참여 갱신 뒤 공통 전처리를 실행한다.</summary>
    public void PreDestroy(int dais, uint flags)
    {
        if ((_pool.Slot(dais)[_pool.Edition == OriginalEdition.Patch1078 ? 40 : 35] & 9) == 0)
        {
            if ((flags & 0x400000u) != 0)
            {
                int altar = Need(_hooks.FindAltar)(dais);
                Need(_hooks.FinishForms)(dais, altar);
            }
            int priest = Need(_hooks.FindPriest)(dais);
            if (priest > 0 && priest < _pool.Capacity) Need(_hooks.StopPriest)(priest);
            SquidFootprint box = _footprint.Footprint(dais);
            var area = new SquidSearchArea(Cell(box.Left), Cell(box.Top), Cell(box.Right + AlmostCeil), Cell(box.Bottom + AlmostCeil));
            var finder = new RawSquidFinder(_pool, _hash, _types);
            // 현재 후보 반환 전 저장된 다음 링크를 따라 실제 제단만 삭제한다.
            for (int current = finder.Begin(area); current != 0; current = finder.Next())
                if (_pool.Slot(current)[10] == Need(_hooks.AltarType)()) Need(_hooks.Destroy)(current, 0x48);
            // 각 Player의 현재 참여 상태를 원본 1~8 순서로 갱신한다.
            for (uint owner = 1; owner <= 8; owner++) Need(_hooks.RefreshOwner)(owner);
        }
        Need(_hooks.Pre)(dais, flags);
    }
}
