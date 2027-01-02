// cpppj/o/RawBulwarkHit.cpp의 현재 공격자 비행 genus 관문과 전체 DWORD 반환을 이식한다.
namespace Netstorm.Core.Original;

/// <summary>PATCH48ef20의 공격자0/비행 관문 뒤 같은 실제 일반 피격을 호출한다.</summary>
public static class RawBulwarkHit
{
    /// <summary>공격자의 free/dead/소유자 필터 없이 현재 TYPE의100000 비트만 판정한다.</summary>
    public static uint Run(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, int victim, int amount, uint owner, int attacker,
        Func<int, int, uint, int, uint>? general)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("불워크 피해 판본/현재TYPE 표 오류", nameof(types));
        if (attacker != 0)
        {
            byte type = pool.Slot(attacker)[10];
            if (type >= types.Count) throw new ArgumentOutOfRangeException(nameof(attacker), "불워크 현재 공격자TYPE 오류");
            if ((types[type].Flags2 & 0x100000u) != 0) return 0;
        }
        return (general ?? throw new InvalidOperationException("불워크 실제 일반 피해 미연결"))(victim, amount, owner, attacker);
    }
}
