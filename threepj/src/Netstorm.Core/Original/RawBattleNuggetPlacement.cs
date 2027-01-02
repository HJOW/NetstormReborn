// 원문0040e050의 현재 권한/지역 seed와 실제 AddRandom 경계를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>진단/시각 효과 뒤 같은 실제 전역을 다시 읽는 상태 참조다.</summary>
public sealed class BattleNuggetPlacementState
{
    /// <summary>진입 시 !inSingle 진단이 읽는 현재 미션 모드다.</summary>
    public Func<bool>? Single { get; set; }
    /// <summary>진단 뒤 지역 난수 seed의 출처를 고르는 현재 권한이다.</summary>
    public Func<bool>? Boss { get; set; }
    /// <summary>seed 준비 뒤 실제 배치에 전달할 현재 오벨리스크 TYPE다.</summary>
    public Func<uint>? BuriedType { get; set; }
}
/// <summary>선택된 현재 진단/시각·지역0/실제 반복 배치다.</summary>
public sealed class BattleNuggetPlacementHooks
{
    /// <summary>미션 진입의 원문 진단이며 복귀하면 다음 현재 권한을 읽는다.</summary>
    public Action? SingleAssertion { get; set; }
    /// <summary>권한이 있을 때만 TimeSeed에 전달하는 현재 실제 시각이다.</summary>
    public Func<double>? WallSeconds { get; set; }
    /// <summary>비권한일 때만 읽는 현재 지역0의6BYTE 값 사본이다.</summary>
    public Func<byte[]>? RegionZero { get; set; }
    /// <summary>같은 지역 난수·범위·지역-1/수량/현재TYPE/force1을 실제 AddRandom에 전달한다.</summary>
    public Action<GameRandom, FortRandomRectangle, int, uint, uint, uint>? Place { get; set; }
}
/// <summary>공유 게임 난수와 구별한 지역 난수로 보충 배치 부모를 실행한다.</summary>
public static class RawBattleNuggetPlacement
{
    /// <summary>선택되지 않은 효과는 요구하지 않고 실제 선택 위치의 누락만 거부한다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("전투 오벨리스크 배치의 실제 장치 미연결");
    /// <summary>진단→현재boss→wall/지역 seed→현재TYPE/실제 배치 순서이며 반환을 성공 분기로 해석하지 않는다.</summary>
    public static void Run(FortRandomRectangle rectangle, uint quantity, BattleNuggetPlacementState state, BattleNuggetPlacementHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (Need(state.Single)()) Need(hooks.SingleAssertion)(); var random = new GameRandom(0);
        if (Need(state.Boss)()) random.SetState(RawFortFinishOwner.TimeSeed(Need(hooks.WallSeconds)()));
        else
        {
            byte[] record = Need(hooks.RegionZero)(); if (record.Length != 6) throw new ArgumentException("현재 지역0의 실제6BYTE 필요"); random.SetState((uint)record[3] * 103);
        }
        Need(hooks.Place)(random, rectangle, -1, quantity, Need(state.BuriedType)(), 1);
    }
}
