using System.Buffers.Binary;

// 원문41ebb0/41ebd0의 힐 자격·HP 평균·현재 상태/배치와 효과 생성을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>같은 Runtime의 실제 HP/역할/펜스/배치·공장 장치다.</summary>
public sealed class BombHealHooks
{
    /// <summary>현재 HP 수치와 구별한 실제 HP 보유 여부다.</summary>
    public Func<int, bool>? HasHitPoints { get; set; }
    /// <summary>현재 HP를 캡처한 뒤 조회할 실제 최대 HP다.</summary>
    public Func<int, int>? MaximumHitPoints { get; set; }
    /// <summary>현재 전체 펜스 TYPE DWORD다.</summary>
    public Func<uint>? FenceType { get; set; }
    /// <summary>현재 전체 힐 버스트 TYPE DWORD다.</summary>
    public Func<uint>? BurstType { get; set; }
    /// <summary>현재 펜스 재연결 부모다.</summary>
    public Action<int>? Fence { get; set; }
    /// <summary>현재 대상 표/flags0의 실제 가상48이다.</summary>
    public Action<int, uint, uint>? Unpop { get; set; }
    /// <summary>해제 뒤 현재 표/flags40의 실제 가상4c다.</summary>
    public Action<int, uint, uint>? Repop { get; set; }
    /// <summary>현재 가상88의 실제 표시/공간 갱신이다.</summary>
    public Action<int, uint>? Refresh { get; set; }
    /// <summary>현재 효과 TYPE/flags2로 실제4af530을 실행한다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>생성 뒤 대상 중심과 새 객체의 현재 가상90으로 배치한다.</summary>
    public Action<int, uint, float, float, uint>? Pop { get; set; }
}

/// <summary>현재 HP·extra를 같은 물리 풀에 쓰는 원문 힐 자격/직접 효과다.</summary>
public sealed class RawBombHeal
{
    /// <summary>시전자/대상의 실제50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>효과 뒤 현재 genus/발자국을 다시 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>실제 도달한 하위만 요구하는 현재 장치다.</summary>
    private readonly BombHealHooks _hooks;
    /// <summary>10.78/188TYPE와 같은 실제 장치를 빌리며 외부 효과를 실행하지 않는다.</summary>
    public RawBombHeal(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, BombHealHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("힐 주문 PATCH/188TYPE 계약 오류");
        _pool = pool; _types = types; _hooks = hooks;
    }
    /// <summary>상위 조립이 실제 같은 풀인지 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택된 함수 참조를 복귀까지 유지하고 누락은 그 위치에서 보고한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("힐 주문 선택된 실제 하위 미연결");
    /// <summary>free/dead나 추가 자격을 넣지 않고 원문 물리 폭만 읽는다.</summary>
    private uint Read(int sid, int offset, int width = 4) => width switch { 1 => _pool.Slot(sid)[offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(sid)[offset..]), _ => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)[offset..]) };
    /// <summary>현재 raw TYPE를 매 원문 소비 위치에서 다시 읽는다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        int kind = (int)Read(sid, 10, 1); if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "힐 주문 현재TYPE 범위 오류"); return _types[kind];
    }
    /// <summary>생성 뒤 현재 대상 발자국의 절반을 빼고 두 결과를 float에 저장한다.</summary>
    private (float X, float Y) Center(int sid)
    {
        OriginalTypeRecord type = Type(sid); return ((float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 14)) - type.FootX * .5), (float)((double)BitConverter.UInt32BitsToSingle(Read(sid, 18)) - type.FootY * .5));
    }
    /// <summary>현재 genus의 실제 마스크를 bool로 줄이지 않고 반환한다.</summary>
    public uint MayTarget(int target) => Type(target).Flags2 & 0x81574204;
    /// <summary>QA 제외→저장 HP 평균→상태 해제→현재 펜스/배치→생성 뒤 현재 중심 순서다.</summary>
    public void Apply(int parent, int target)
    {
        if (target == Read(parent, 12, 2)) return;
        if (Need(_hooks.HasHitPoints)(target))
        {
            uint health = Read(target, 26); int maximum = Need(_hooks.MaximumHitPoints)(target);
            int sum = unchecked((int)(health + (uint)maximum)); RawSquidHitPoints.Set(_pool, target, sum / 2);
        }
        _pool.RawSlot(target)[40] &= 0xcf;
        uint kind = Read(target, 10, 1); if (kind == Need(_hooks.FenceType)()) Need(_hooks.Fence)(target);
        bool walking = (Type(target).Flags2 & 0x200000) != 0; uint table = Read(target, 0);
        if (walking) { Need(_hooks.Unpop)(target, table, 0); Need(_hooks.Repop)(target, Read(target, 0), 0x40); }
        else Need(_hooks.Refresh)(target, table);
        if ((Type(target).Flags2 & 0x1000004) != 0) return;
        uint burst = Need(_hooks.BurstType)(); int created = Need(_hooks.Create)(burst, 2); var center = Center(target);
        Need(_hooks.Pop)(created, Read(created, 0), center.X, center.Y, 0);
    }
}

/// <summary>힐/미티어 공통41f9d0과 그라비테이션41f760의 실제 현재 프레임/Host 정기다.</summary>
public static class BombBurstRegular
{
    /// <summary>원문 선택된 갱신/삭제 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("버스트 정기의 실제 하위 미연결");
    /// <summary>new(nothrow) 실패 때 새 예약만 생략하고 뒤 삭제는 계속한다.</summary>
    private static void AttachNext(SquidProcessHost host, int sid)
    {
        RegularProcess? next;
        try { next = new(2, .05f); } catch (OutOfMemoryException) { next = null; }
        if (next is not null) host.AttachRegular(next, sid, false, 0x50);
    }
    /// <summary>signed count와 현재 A count-1을 비교하고 종료 시 일반 Regular2를 삭제 전에 부착한다.</summary>
    public static float Heal(RawSidPool pool, IReadOnlyList<RiftTypeFrames> frames, SquidFrame setter, SquidProcessHost host, Action<int>? refresh, Action<int, uint>? destroy, int sid, uint count, float payload)
    {
        if (pool.Edition != OriginalEdition.Patch1078 || frames.Count != 188 || !ReferenceEquals(host.Pool(), pool)) throw new ArgumentException("힐 버스트 실제 풀/프레임/Host 계약 오류");
        int kind = pool.Slot(sid)[10]; if (kind >= frames.Count) throw new ArgumentOutOfRangeException(nameof(sid), "힐 버스트 현재TYPE 범위 오류");
        int limit = unchecked(frames[kind].Run((byte)'A').Count - 1);
        if (unchecked((int)count) < limit)
        {
            uint frame = BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(sid)[36..]); setter.Set(sid, unchecked((int)(frame + 1)), 0); Need(refresh)(sid); return payload;
        }
        AttachNext(host, sid); Need(destroy)(sid, 0x100048); return -1f;
    }
    /// <summary>진행/역방향 DWORD 감김과 종료 시 현재0프레임 확인 뒤의 실제 Regular2 부착을 보존한다.</summary>
    public static float Gravity(RawSidPool pool, IReadOnlyList<RiftTypeFrames> frames, SquidFrame setter, SquidProcessHost host, Action<int>? refresh, Action<int, uint>? destroy, int sid, uint count, float payload)
    {
        if (pool.Edition != OriginalEdition.Patch1078 || frames.Count != 188 || !ReferenceEquals(host.Pool(), pool) || !ReferenceEquals(setter.Pool, pool)) throw new ArgumentException("그라비테이션 실제 풀/프레임/Host 계약 오류");
        int kind = pool.Slot(sid)[10]; if (kind >= frames.Count) throw new ArgumentOutOfRangeException(nameof(sid), "그라비테이션 현재 TYPE 범위 오류");
        uint total = unchecked((uint)frames[kind].Run((byte)'A').Count); int limit = unchecked((int)(total - 1));
        uint frame = BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(sid)[36..]), next = unchecked(frame + 1);
        if (unchecked((int)count) >= limit)
        {
            if (frame == 0) { AttachNext(host, sid); Need(destroy)(sid, 0x100048); return -1f; }
            next = unchecked(total + total - count - 2);
        }
        setter.Set(sid, unchecked((int)next), 0); Need(refresh)(sid); return payload;
    }
}
