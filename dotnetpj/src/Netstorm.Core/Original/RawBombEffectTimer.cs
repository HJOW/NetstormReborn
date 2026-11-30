// 원문420a40/41e100의 현재 목록·기한·상태 만료와 Kernel57 수명을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>원문+0c/+14 목록·+18 기한·+20 flags와+10 저장 한도다.</summary>
public sealed class BombEffectTimerFields
{
    /// <summary>순서/중복을 보존하며 외부 효과 뒤 다시 읽는 DWORD SID 목록이다.</summary>
    public List<uint> Members { get; set; } = [];
    /// <summary>생성 당시 현재 시각과 signed 지연의 합이다.</summary>
    public double EndTime { get; set; }
    /// <summary>1은 extra10 은신,2는 extra20 마비를 해제한다.</summary>
    public uint Flags { get; set; }
    /// <summary>실제 List 확보량과 구별한 원문 고정 저장 한도다.</summary>
    public uint Capacity { get; set; } = 100;
}

/// <summary>같은 현재 월드의 실제 가상 갱신/재배치/펜스 호출이다.</summary>
public sealed class BombEffectTimerHooks
{
    /// <summary>현재 가상48의 flags0 재배치 해제다.</summary>
    public Action<int, uint>? Unpop { get; set; }
    /// <summary>현재 가상4c의 flags40 재배치다.</summary>
    public Action<int, uint>? Repop { get; set; }
    /// <summary>현재 가상88의 실제 표시 갱신이다.</summary>
    public Action<int>? Refresh { get; set; }
    /// <summary>현재 TYPE136의 실제 펜스 재연결이다.</summary>
    public Action<int>? Fence { get; set; }
}

/// <summary>같은 실제 풀/TYPE/현재 게임 시각을 빌리는 전체 생성/Frame 본체다.</summary>
public sealed class RawBombEffectTimer
{
    /// <summary>현재 상태 비트를 직접 변경하는50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>갱신 뒤 현재 TYPE/genus를 다시 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>소비 위치에서 같은 현재 게임 시각을 조회한다.</summary>
    private readonly Func<double> _now;
    /// <summary>실제 도달한 하위만 요구하는 월드 장치다.</summary>
    private readonly BombEffectTimerHooks _hooks;
    /// <summary>10.78/188TYPE와 현재 시계를 빌리며 시각 조회/부착/초기화를 실행하지 않는다.</summary>
    public RawBombEffectTimer(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, Func<double> now, BombEffectTimerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(now); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("상태 효과 타이머 PATCH 풀/188TYPE 필요");
        _pool = pool; _types = types; _now = now; _hooks = hooks;
    }
    /// <summary>선택된 실제 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("상태 효과 타이머 실제 하위 미연결");
    /// <summary>원문 기본 생성의 빈100칸/기한0과 미작성 flags 입력을 보존하며 현재 시각을 읽지 않는다.</summary>
    public BombEffectTimerFields ConstructEmpty(uint initialFlags = 0) => new() { Members = new(100), Flags = initialFlags };
    /// <summary>초기100칸에서 목록을 잘라 복사하고 signed 지연을 현재 double 시각에 더한다.</summary>
    public BombEffectTimerFields Construct(int delay, ReadOnlySpan<uint> members, uint flags)
    {
        var result = ConstructEmpty(); Initialize(result, delay, members, flags); return result;
    }
    /// <summary>확보된 같은100칸/필드에 실제 생성 시각·목록을 초기화하며 새 타이머를 대신 만들지 않는다.</summary>
    public void Initialize(BombEffectTimerFields result, int delay, ReadOnlySpan<uint> members, uint flags)
    {
        ArgumentNullException.ThrowIfNull(result); result.EndTime = (double)delay + _now(); result.Flags = flags; result.Capacity = 100; result.Members.Clear();
        // 원문의100칸까지만 복사하며 중복/비활성 대상을 미리 제외하지 않는다.
        for (int i = 0; i < Math.Min(100, members.Length); i++) result.Members.Add(members[i]);
    }
    /// <summary>손상된 DWORD를 WORD로 줄이기 전에 실제 물리 SID 범위를 검사한다.</summary>
    private int Target(uint member) => member < _pool.Capacity && member <= ushort.MaxValue ? (int)member : throw new ArgumentOutOfRangeException(nameof(member), "상태 효과 목록의 물리 SID 범위");
    /// <summary>두 순회에서 현재 목록/상태를 다시 읽고 기한·flags·TYPE 변경과 원문 삭제 순서를 유지한다.</summary>
    public void Frame(BombEffectTimerFields fields, Action? finish)
    {
        ArgumentNullException.ThrowIfNull(fields);
        // 만료 여부와 관계없이 모든 현재 live 대상을 먼저 갱신한다.
        for (int i = 0; i < fields.Members.Count; i++)
        {
            int target = Target(fields.Members[i]); if ((_pool.Slot(target)[11] & 7) != 0) continue;
            Need(_hooks.Unpop)(target, 0); Need(_hooks.Repop)(target, 0x40);
        }
        if (!(fields.EndTime <= _now())) return;
        // 만료 뒤 같은 현재 목록을 다시 읽으며 중복 방문도 보존한다.
        for (int i = 0; i < fields.Members.Count; i++)
        {
            int target = Target(fields.Members[i]); if ((_pool.Slot(target)[11] & 7) != 0) continue;
            if ((fields.Flags & 1) != 0 && (_pool.Slot(target)[40] & 0x10) != 0)
            {
                _pool.RawSlot(target)[40] &= 0xef; Need(_hooks.Refresh)(target);
            }
            if ((fields.Flags & 2) != 0 && (_pool.Slot(target)[40] & 0x20) != 0)
            {
                _pool.RawSlot(target)[40] &= 0xdf; int kind = _pool.Slot(target)[10];
                if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(fields), "상태 효과 만료의 현재 TYPE 범위");
                if ((_types[kind].Flags2 & 0x200000) == 0) Need(_hooks.Refresh)(target);
                else { Need(_hooks.Unpop)(target, 0); Need(_hooks.Repop)(target, 0x40); }
                if (_pool.Slot(target)[10] == 136) Need(_hooks.Fence)(target);
            }
        }
        Need(finish)();
    }
}

/// <summary>Kernel57의 유일한 실제 목록/기한과 기존 ProcessForm/Host 수명이다.</summary>
public sealed class BombEffectTimerProcess : SquidProcess
{
    /// <summary>같은 풀/현재 시계의 전체 Frame 본체다.</summary>
    private readonly RawBombEffectTimer _logic;
    /// <summary>선택 표시/패킷/정기가 공유하는 유일한 현재 필드다.</summary>
    public BombEffectTimerFields Fields { get; }
    /// <summary>00420ad0/00420960의 Init 없는 기본 생성으로 시각/부모를 읽거나 부착하지 않는다.</summary>
    public BombEffectTimerProcess(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, Func<double> now, BombEffectTimerHooks hooks, uint initialFlags = 0)
    {
        _logic = new(pool, types, now, hooks); Fields = _logic.ConstructEmpty(initialFlags);
    }
    /// <summary>같은 실제 생성 본체로 단일 목록/기한을 초기화하며 Host 부착은 호출자에게 남긴다.</summary>
    public BombEffectTimerProcess(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, Func<double> now, int delay, ReadOnlySpan<uint> members, uint flags, BombEffectTimerHooks hooks)
    {
        _logic = new(pool, types, now, hooks); Fields = _logic.Construct(delay, members, flags);
    }
    /// <summary>원문 확보 뒤 같은 미부착 객체를 실제 현재 시각/목록으로 생성한다.</summary>
    public void InitializeReserved(int delay, ReadOnlySpan<uint> members, uint flags)
    {
        if (HostLink is not null || Form() != 0) throw new InvalidOperationException("부착된 상태 타이머 예약 재초기화 불가");
        _logic.Initialize(Fields, delay, members, flags);
    }
    /// <summary>만료 시 기존 실제 Host에 자기 삭제를 맡기며 삭제 뒤 필드/자신을 다시 읽지 않는다.</summary>
    public override void RunFrame() => _logic.Frame(Fields, () => (Host() ?? throw new InvalidOperationException("상태 효과 타이머 Host 미부착")).Kill(this, 0));
    /// <summary>VT50330c+1c의 원문480260은 인자만 버리는 ret12다.</summary>
    public override void Notify(uint ev, uint info, uint value) { }
    /// <summary>같은 유일한 목록에 실제41e230의 누적 읽기를 적용한다.</summary>
    public void ReadPacket(ReadOnlySpan<byte> packet) => RawBombTimerPacket.Read(Fields, packet);
    /// <summary>현재 Host Form/부모와 DWORD 선언 길이를 실제41e280에 전달한다.</summary>
    public uint WritePacket(Span<byte> packet, uint declaredLength, byte protocol = 1, byte message = 0x7d) => RawBombTimerPacket.Write(Fields, Form(), Parent(), packet, declaredLength, protocol, message);
}
