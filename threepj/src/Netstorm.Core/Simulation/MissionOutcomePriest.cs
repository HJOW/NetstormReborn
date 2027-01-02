using Netstorm.Core.Original;

namespace Netstorm.Core.Simulation; // 현재 Player와 사제 소유 상태로 미션 조건을 판정한다.

/// <summary>미션 사제 조건이 현재 조회 시점에 사용하는 장치다.</summary>
public sealed class MissionOutcomePriestHooks
{
    /// <summary>선택한 실제 Player의 활성 플래그 BYTE다.</summary>
    public required Func<uint, byte> PlayerFlags { get; init; }
    /// <summary>선택한 실제 소유자의 현재 사제 상태 DWORD다.</summary>
    public required Func<uint, uint> OwnerState { get; init; }
    /// <summary>패치판의 범위 밖 번호 진단이다. 진단 장치가 없으면 생략한다.</summary>
    public Action<uint>? InvalidPlayerAssert { get; init; }
}

/// <summary>원본 미션의 사제 사망과 포획 조건이다.</summary>
public static class MissionOutcomePriest
{
    /// <summary>판본별 진단 뒤 실제 Player 번호 범위를 확인한다.</summary>
    private static bool Valid(OriginalEdition edition, uint player, MissionOutcomePriestHooks hooks)
    {
        bool valid = player >= 1 && player <= 8;
        if (!valid && edition == OriginalEdition.Patch1078) hooks.InvalidPlayerAssert?.Invoke(player);
        return valid;
    }

    /// <summary>범위 밖·비활성 또는 사제 소유 상태 2를 사망으로 본다.</summary>
    /// <param name="edition">현재 원본 판본이다.</param>
    /// <param name="player">검사할 현재 Player 번호다.</param>
    /// <param name="hooks">현재 활성·소유 상태 조회다.</param>
    public static bool Dead(OriginalEdition edition, uint player, MissionOutcomePriestHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        return !Valid(edition, player, hooks) || (hooks.PlayerFlags(player) & 0x22) == 0 || hooks.OwnerState(player) == 2;
    }

    /// <summary>범위 밖은 참이며 활성 Player의 사제 소유 상태 1만 포획으로 본다.</summary>
    /// <param name="edition">현재 원본 판본이다.</param>
    /// <param name="player">검사할 현재 Player 번호다.</param>
    /// <param name="hooks">현재 활성·소유 상태 조회다.</param>
    public static bool Captured(OriginalEdition edition, uint player, MissionOutcomePriestHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        return !Valid(edition, player, hooks) || (hooks.PlayerFlags(player) & 0x22) != 0 && hooks.OwnerState(player) == 1;
    }
}
