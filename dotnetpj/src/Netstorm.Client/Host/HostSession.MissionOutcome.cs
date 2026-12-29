using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host; // 같은 세션의 실제 미션 승패 장치를 조립한다.

/// <summary>현재 미션 화면이 승패 사건에 제공하는 안내 경계다.</summary>
public sealed class HostMissionOutcomeHooks
{
    /// <summary>현재 미션의 데모 상태다.</summary>
    public required Func<uint> Demo { get; init; }
    /// <summary>현재 미션 안내 차단 상태다.</summary>
    public required Func<uint> TellBlocked { get; init; }
    /// <summary>현재 대본의 실제 사건 섹션을 연다.</summary>
    public required Func<string, bool> Section { get; init; }
    /// <summary>현재 임시 팝업을 정리한다.</summary>
    public required Action CloseTransient { get; init; }
    /// <summary>미션의 안내 정지 효과다.</summary>
    public required Action OnSection { get; init; }
    /// <summary>현재 패치의 잘못된 Player 진단이다.</summary>
    public Action<uint>? InvalidPlayerAssert { get; init; }
}

/// <summary>현재 세션의 Player·사제·표면과 승패 상태를 공유한다.</summary>
public sealed partial class HostSession
{
    /// <summary>세션 수명의 실제 승패 판정기다.</summary>
    private MissionOutcomeEvaluation? _missionOutcome;
    /// <summary>지금 여는 안내가 게임을 멈추지 않아야 하는지다. 21차 캠페인의 승리에서만 참이다. 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</summary>
    private bool _outcomeRunsOn;
    /// <summary>세션 수명의 같은 미션 사건 잠금이다.</summary>
    private MissionOutcomeState? _missionOutcomeState;

    /// <summary>현재 풀·표면·체력·Player·사제·동맹과 미션 화면을 한 번 연결한다.</summary>
    /// <param name="hooks">현재 미션 안내·정지의 실제 장치다.</param>
    public void BindMissionOutcome(HostMissionOutcomeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (_missionOutcome is not null || PlayerRecordViewsReleased) throw new InvalidOperationException("미션 승패 세션 중복 또는 반납");
        if (hooks.Demo is null || hooks.TellBlocked is null || hooks.Section is null || hooks.CloseTransient is null || hooks.OnSection is null)
            throw new ArgumentException("미션 승패 화면 장치 누락", nameof(hooks));
        RawSquidReward reward = Reward;
        if (!ReferenceEquals(reward.Pool, Pool)) throw new InvalidOperationException("미션 승패의 실제 최대 체력 풀 불일치");
        var region = new RawRegionOwner(Pool, IslandHash.BorrowEntries(0), () => GameAux.TerrainType);
        var state = new MissionOutcomeState();
        var outcome = new MissionOutcomeEvaluation(Pool, PriestState.Priests, state, new()
        {
            MaximumHitPoints = sid => reward.MaxHitPoints(checked((int)sid)), RegionOwner = region.At,
            Section = hooks.Section, CloseTransient = hooks.CloseTransient, OnSection = () => { if (!_outcomeRunsOn) hooks.OnSection(); },
            InvalidPlayerAssert = hooks.InvalidPlayerAssert
        });
        outcome.BindCurrentInputs(new()
        {
            Players = PlayerRecords, Allies = Alliances, LocalPlayer = () => Gameplay.Player.BattleOwner,
            Demo = hooks.Demo, TellBlocked = hooks.TellBlocked
        });
        _missionOutcomeState = state; _missionOutcome = outcome;
    }

    /// <summary>반납되지 않은 현재 세션의 실제 미션 승패를 원본 순서로 한 번 확인한다.</summary>
    public void CheckMissionOutcome()
    {
        if (PlayerRecordViewsReleased) throw new ObjectDisposedException(nameof(HostSession), "미션 승패 Player 뷰 반납");
        if (_keepIsland is not null) return; // 21차 캠페인은 사제가 없어 원래 승패 조건을 쓰지 않는다. 2026-12-29 DN 2.495
        (_missionOutcome ?? throw new InvalidOperationException("미션 승패 실제 세션 미연결")).Check();
    }

    /// <summary>현재 세션의 같은 미션 사건 잠금이다.</summary>
    public MissionOutcomeState MissionOutcomeState => PlayerRecordViewsReleased
        ? throw new ObjectDisposedException(nameof(HostSession), "미션 승패 Player 뷰 반납")
        : _missionOutcomeState ?? throw new InvalidOperationException("미션 승패 상태 미연결");
}
