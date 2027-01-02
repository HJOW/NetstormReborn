using System.Buffers.Binary;

// cpppj/o/RawSpecialDamage.cpp의 건설 신전 피해와 현재 프레임/중심 방어를 이식한다.
namespace Netstorm.Core.Original;

/// <summary>신전 피해의 같은 현재 건설 Form/끝 시각/표시와 일반 피해 경계다.</summary>
public sealed class VortexDamageHooks
{
    /// <summary>도달 위치에서 읽을 현재 건설 프로세스 TYPE다.</summary>
    public Func<uint>? ConstructionType { get; set; }
    /// <summary>현재 부모의 TYPE/순번/삭제 인수를 실제 contained 조회에 전달한다.</summary>
    public Func<int, uint, uint, bool, int>? Find { get; set; }
    /// <summary>선택된 실제 건설 Form의 끝 시각을 피해 DWORD 인자로 갱신한다.</summary>
    public Action<int, uint>? ResetEnd { get; set; }
    /// <summary>끝 시각 변경 뒤 같은 신전의 현재 가상88을 호출한다.</summary>
    public Action<int>? Refresh { get; set; }
    /// <summary>완공 신전이 호출하는 같은 실제 일반 피격의 반환이다.</summary>
    public Func<int, int, uint, int, bool>? General { get; set; }
}

/// <summary>같은 원본 풀·현재 TYPE/프레임과 기존 네 방향 기하를 사용하는 특수 피해다.</summary>
public static class RawSpecialDamage
{
    /// <summary>선택된 피해자의 실제 PATCH 물리 슬롯만 확인한다.</summary>
    private static ReadOnlySpan<byte> Slot(RawSidPool pool, int sid)
    {
        if (pool.Edition != OriginalEdition.Patch1078 || sid <= 0 || sid >= pool.Capacity) throw new ArgumentException("특수 피해 판본/SID 오류", nameof(sid));
        return pool.Slot(sid);
    }
    /// <summary>건설 중에는 현재 첫 Form을 지연하고 true, 완공 뒤에는 실제 일반 피해 반환을 보존한다.</summary>
    public static bool Vortex(RawSidPool pool, int victim, int damage, uint owner, int attacker, VortexDamageHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hooks);
        if ((Slot(pool, victim)[40] & 1) != 0)
        {
            if (hooks.ConstructionType is null || hooks.Find is null) throw new InvalidOperationException("신전 피해 현재 건설 조회 미연결");
            uint type = hooks.ConstructionType();
            int form = (hooks.Find ?? throw new InvalidOperationException("신전 피해 현재 건설 조회 미연결"))(victim, type, 0, false);
            if (form != 0)
            {
                if (hooks.ResetEnd is null || hooks.Refresh is null) throw new InvalidOperationException("신전 피해 건설 끝 시각/표시 미연결");
                hooks.ResetEnd(form, unchecked((uint)damage));
                (hooks.Refresh ?? throw new InvalidOperationException("신전 피해 현재 표시 미연결"))(victim);
            }
            return true;
        }
        return (hooks.General ?? throw new InvalidOperationException("완공 신전 실제 일반 피해 미연결"))(victim, damage, owner, attacker);
    }
    /// <summary>발자국 절반을 double로 계산한 뒤 현재 중심의 각 성분을 float로 저장한다.</summary>
    private static (float X, float Y) Center(ReadOnlySpan<byte> raw, IReadOnlyList<OriginalTypeRecord> types)
    {
        OriginalTypeRecord type = types[raw[10]];
        return ((float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) - type.FootX * 0.5),
            (float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) - type.FootY * 0.5));
    }
    /// <summary>공격자 제외 뒤에만 피해자 프레임을 읽고 L/M/N/O와 중심의 네 방향을 비교한다.</summary>
    public static bool WindTowerDefense(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames,
        int victim, int attacker, uint arcSpireType = 149)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        if (pool.Edition != OriginalEdition.Patch1078 || (uint)attacker >= (uint)pool.Capacity) throw new ArgumentException("윈드 타워 공격자 판본/SID 오류", nameof(attacker));
        ReadOnlySpan<byte> source = pool.Slot(attacker); byte type = source[10];
        if (type >= types.Count) throw new ArgumentOutOfRangeException(nameof(attacker), "윈드 타워 공격자TYPE 범위 오류");
        if ((types[type].Flags2 & 0x100100u) != 0 || type == arcSpireType) return false;
        ReadOnlySpan<byte> target = Slot(pool, victim); byte targetType = target[10];
        if (targetType >= types.Count || targetType >= frames.Count) throw new ArgumentOutOfRangeException(nameof(victim), "윈드 타워 방어자TYPE 범위 오류");
        var from = Center(target, types); var to = Center(source, types);
        int direction = RawSquidNeighbors.Direction(from.X, from.Y, to.X, to.Y);
        uint number = BinaryPrimitives.ReadUInt32LittleEndian(target[36..]); IReadOnlyList<RiftFrameCode> codes = frames[targetType].Codes;
        if (number >= codes.Count) throw new ArgumentOutOfRangeException(nameof(victim), "윈드 타워 현재 프레임 범위 오류");
        byte side = codes[(int)number].Side;
        return (side == 'L' && direction == 0) || (side == 'M' && direction == 2) || (side == 'N' && direction == 4) || (side == 'O' && direction == 6);
    }
}
