using System.Buffers.Binary;

// 원문117/118의 자격과 같은41fc50을 쓰는 Wind 적용을 정확한 현재 표로 분배한다.
namespace Netstorm.Core.Original;

/// <summary>외부 효과 뒤 읽는 현재 TYPE 역할과 동맹 표다.</summary>
public sealed class BombStatusState
{
    /// <summary>은신 자격이 허용하는 현재 제단 TYPE다.</summary>
    public uint Altar { get; set; } = 164;
    /// <summary>은신 자격이 허용하는 현재 아웃포스트 TYPE다.</summary>
    public uint Outpost { get; set; } = 126;
    /// <summary>마비 동맹 예외의 현재 사제 TYPE다.</summary>
    public uint Priest { get; set; } = 158;
    /// <summary>마비 뒤 연결을 정리할 현재 펜스 TYPE다.</summary>
    public uint Fence { get; set; } = 136;
    /// <summary>현재 방향 플레어 TYPE다.</summary>
    public uint Flare { get; set; } = 106;
    /// <summary>실제 동맹 예외에 도달했을 때만 요구하는 현재81DWORD다.</summary>
    public IReadOnlyList<uint> Alliances { get; set; } = [];
}

/// <summary>상태 쓰기 뒤의 실제 표시/재배치/연결/방향 플레어 장치다.</summary>
public sealed class BombStatusHooks
{
    /// <summary>현재 가상88의 실제 표시 갱신이다.</summary>
    public Action<int>? Refresh { get; set; }
    /// <summary>현재 가상48의 flags0 재배치 해제다.</summary>
    public Action<int, uint>? Unpop { get; set; }
    /// <summary>현재 가상4c의 flags40 재배치다.</summary>
    public Action<int, uint>? Repop { get; set; }
    /// <summary>현재 썬 바리케이드의 실제 연결 정리다.</summary>
    public Action<int>? Fence { get; set; }
    /// <summary>현재 대상/count/event/TYPE/direction의 실제 플레어다.</summary>
    public Action<int, int, uint, uint, uint>? Flare { get; set; }
}

/// <summary>현재 같은 물리 풀의 은신/마비 자격과 상태 비트/가상 효과를 실행한다.</summary>
public sealed class RawBombStatus
{
    /// <summary>상태를 직접 변경하는 현재50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>외부 효과 뒤 바뀐 현재 TYPE/genus를 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 역할과 동맹을 읽는 같은 장기 상태다.</summary>
    private readonly BombStatusState _state;
    /// <summary>실제 도달한 하위만 요구하는 장치다.</summary>
    private readonly BombStatusHooks _hooks;
    /// <summary>10.78/188TYPE와 실제 전역을 빌리며 효과를 실행하지 않는다.</summary>
    public RawBombStatus(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, BombStatusState state, BombStatusHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("상태 주문 PATCH/188TYPE 필요");
        _pool = pool; _types = types; _state = state; _hooks = hooks;
    }
    /// <summary>선택된 실제 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("상태 주문 실제 하위 미연결");
    /// <summary>정확한 현재 은신/마비 적용 표와 같은 은신 함수를 쓰는 두 Wind 표만 구분한다.</summary>
    private uint Kind(int parent) => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(parent)) switch { 0x502510 or 0x502e68 or 0x502f30 => 1, 0x502ff8 => 2, _ => throw new ArgumentException("상태 주문의 현재 VT 불일치") };
    /// <summary>외부 효과 뒤의 현재 TYPE genus를 다시 읽는다.</summary>
    private uint Genus(int sid)
    {
        int kind = _pool.Slot(sid)[10]; if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "상태 주문의 현재 TYPE 범위"); return _types[kind].Flags2;
    }
    /// <summary>Wind 소환 자격과 혼용하지 않고 실제 두 상태 주문의 현재 자격만 실행한다.</summary>
    public bool MayTarget(int parent, int target)
    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(parent)); if (table != 0x502510 && table != 0x502ff8) throw new ArgumentException("상태 주문 자격의 현재 VT 불일치");
        if (Kind(parent) == 2) return (Genus(target) & 0x170000) != 0;
        if ((Genus(target) & 0x1570004) != 0) return true;
        uint kind = _pool.Slot(target)[10]; return kind == _state.Altar || kind == _state.Outpost;
    }
    /// <summary>현재 효과 선택/QA 제외·동맹 예외 뒤 raw 상태를 먼저 쓰고 실제 가상 효과를 호출한다.</summary>
    public void Apply(int parent, int target)
    {
        uint effect = Kind(parent); if (target == BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(parent)[12..])) return;
        if (effect == 2 && _pool.Slot(target)[10] == _state.Priest)
        {
            uint owner = _pool.Slot(parent)[34], other = _pool.Slot(target)[34];
            if (owner >= 9 || other >= 9 || _state.Alliances.Count != 81) throw new ArgumentOutOfRangeException(nameof(target), "상태 주문의 현재 동맹 범위");
            if (_state.Alliances[(int)(owner * 9 + other)] != 0) return;
        }
        _pool.RawSlot(target)[40] |= effect == 1 ? (byte)0x10 : (byte)0x20;
        if (effect == 1)
        {
            Need(_hooks.Refresh)(target);
            if ((Genus(target) & 0x1000004) != 0) Need(_hooks.Flare)(target, 1, 1, _state.Flare, 2);
            return;
        }
        if ((Genus(target) & 0x200000) != 0) { Need(_hooks.Unpop)(target, 0); Need(_hooks.Repop)(target, 0x40); }
        else Need(_hooks.Refresh)(target);
        if (_pool.Slot(target)[10] == _state.Fence) Need(_hooks.Fence)(target);
        Need(_hooks.Flare)(target, 1, 3, _state.Flare, 3);
    }
}
