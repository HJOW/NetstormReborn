using System.Buffers.Binary;

// cpppj/o/RawSquidDefense.cpp의 실제 기본 방어와 현재 가상표 분배를 이식한다.
namespace Netstorm.Core.Original;

/// <summary>보호 PE의 현재 가상표와 실제 가상9c 진입 주소 쌍이다.</summary>
/// <param name="Vtable">raw 앞 네 BYTE와 비교할 가상표다.</param>
/// <param name="Address">호스트에서 호출하지 않고 기본 몸체와 비교할 원문 주소다.</param>
public readonly record struct SquidDefenseEntry(uint Vtable, uint Address);

/// <summary>두 판본의 인자 무관 false 몸체와 검증된 현재 표 분배다.</summary>
public static class RawSquidDefense
{
    /// <summary>원문 xor/ret4는 피해자/공격자 슬롯을 읽지 않고 false만 반환한다.</summary>
    public static bool Default(int victim, int attacker) => false;

    /// <summary>현재 같은 풀/진입 표를 빌리고 원문 함수 객체처럼 장치 값만 복사한다.</summary>
    public static DamageableHitHooks MakeHooks(RawSidPool pool, ReadOnlyMemory<SquidDefenseEntry> entries, DamageableHitHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hooks);
        if (entries.IsEmpty) throw new ArgumentException("실제 기본 방어 가상 진입 표 누락", nameof(entries));
        uint baseAddress = pool.Edition == OriginalEdition.Patch1078 ? 0x43d9b0u : 0x4aed90u;
        var result = hooks.Copy(); Func<int, int, bool>? fallback = result.RejectDamage;
        result.RejectDamage = (victim, attacker) =>
        {
            if (victim <= 0 || victim >= pool.Capacity) throw new ArgumentOutOfRangeException(nameof(victim), "실제 방어 현재 SID 범위 오류");
            uint table = BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(victim)), address = 0;
            // 같은 빌린 표에서 현재 실제 가상표와 일치하는 첫 진입만 선택한다.
            foreach (SquidDefenseEntry entry in entries.Span)
                if (entry.Vtable == table) { address = entry.Address; break; }
            if (address == baseAddress) return Default(victim, attacker);
            return (fallback ?? throw new InvalidOperationException("다른 파생 실제 방어 몸체 미복원"))(victim, attacker);
        };
        return result;
    }
}
