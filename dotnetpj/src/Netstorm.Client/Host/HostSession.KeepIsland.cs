using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 21차 캠페인의 월드 처리를 같은 실제 세션의 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>"Keep Your Island Sacred" 스테이지의 세션 연결이다. 다른 미션에서는 아무 일도 하지 않는다.</summary>
public sealed partial class HostSession
{
    /// <summary>적이 얼어 있는 동안 붙어 있는 정기 사건의 번호다.</summary>
    private const uint FrozenEvent = 0x5105;
    /// <summary>현재 스테이지의 처리다. 이 캠페인이 아니면 null이다.</summary>
    private KeepIslandWorld? _keepIsland;
    /// <summary>이 판에서만 바꾼 가격의 원래 기록과 값이다. 세션을 반납할 때 되돌린다.</summary>
    private readonly List<(OriginalTypeRecord Type, float Cost)> _keepIslandCosts = [];

    /// <summary>현재 스테이지의 처리다. 이 캠페인이 아니거나 이미 떠났으면 null이다.</summary>
    public KeepIslandWorld? KeepIsland => _keepIsland;

    /// <summary>미션 월드를 적재하고 장치를 모두 설치한 뒤 스테이지의 시작 배치를 놓는다.</summary>
    /// <param name="plan">시작 계획이다.</param>
    /// <exception cref="InvalidOperationException">이미 배치했거나 필요한 장치가 없다.</exception>
    /// <remarks>본보기는 webpj의 keep-island-world.js와 raw-campaign-session.js buildKeepIslandWorld다. 2026-12-29 DN 2.495(DN-KYIS-02)에서 추가했다.</remarks>
    public void BuildKeepIslandWorld(KeepIslandPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan); RequireWorldEffectLifetime();
        if (_keepIsland is not null) throw new InvalidOperationException("Keep Your Island Sacred 배치 중복");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("Keep Your Island Sacred의 실제 표면 저장소 미연결");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("Keep Your Island Sacred의 실제 TYPE 미연결");
        RawSquidFactory factory = _fortFactory ?? throw new InvalidOperationException("Keep Your Island Sacred의 실제 공장 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("Keep Your Island Sacred의 실제 지면 표 미연결");
        RawSquidReward reward = storage.Reward(); GunTargetState guns = WorldGunTargetState;
        _keepIsland = new(plan, new()
        {
            Pool = Pool, Now = () => PlayerProcessClock.Now, Type = name => checked((uint)FindTypeByName(types, name)), Record = type => types[(int)type],
            Frames = type => WorldFrames[(int)type], Create = type => factory.Create(type, 0), Owner = SetWorldObjectOwner,
            Pop = PopWorldObject, Unpop = UnpopWorldObject, Destroy = sid => DestroyWorldObject(sid, 0), HitPoints = (sid, value) => RawSquidHitPoints.Set(Pool, sid, value),
            Ground = (x, y) => x is >= 0 and < 256 && y is >= 0 and < 256 && (spots[y * 256 + x] & 2) != 0, RebuildGraph = () => RebuildWorldGraph(true),
            Support = ConfirmGeyserSupport,
            Frozen = sid => PlayerProcesses.FindEvent(sid, FrozenEvent) is not null,
            Walk = (sid, kind, points, directions, speed, arrive) => StartFixedPath(sid, kind, points, directions, speed, arrive)?.Runtime,
            Burn = sid => _ = WorldBurning.Add(sid, 1), Damage = (sid, amount) => _ = DamageWorldResult(sid, amount, 0),
            Reward = amount => reward.AddSp(KeepIslandWorld.Player, amount),
            Outcome = name => (_missionOutcome ?? throw new InvalidOperationException("Keep Your Island Sacred의 승패 안내 미연결")).Event(new(), true, name),
        });
        ApplyKeepIslandPrices(plan, types, storage);
        RewardState.Excluded = storage.RewardState().Excluded = sid => _keepIsland?.WithoutRefund(sid) == true;
        guns.Excluded = sid => _keepIsland?.Protects(sid) == true;
        Gameplay.Camera.SetHiddenRows(plan.Stage.HiddenRows);
        _keepIsland.Build();
    }

    /// <summary>이 캠페인의 가격을 현재 TYPE과 최초 로딩 비용표에 함께 쓴다. 청구와 표시가 서로 다른 표를 읽기 때문이다.</summary>
    /// <param name="plan">시작 계획이다.</param>
    /// <param name="types">세션이 읽는 현재 TYPE이다.</param>
    /// <param name="storage">비용표를 가진 저장소다.</param>
    private void ApplyKeepIslandPrices(KeepIslandPlan plan, IReadOnlyList<OriginalTypeRecord> types, RawSurfaceStorage storage)
    {
        IReadOnlyList<OriginalTypeRecord> loaded = storage.Source()?.LoadedTypes ?? types;
        // 가격이 다른 유닛마다 서로 다른 표의 기록을 한 번씩 바꾼다.
        foreach ((string name, int price) in plan.Data.Rules.Prices)
        {
            int number = FindTypeByName(types, name);
            // 같은 기록을 여러 표가 함께 가리키면 원래 값을 두 번 저장하지 않는다.
            foreach (OriginalTypeRecord record in new[] { types[number], storage.Types[number], loaded[number] }.Distinct(ReferenceEqualityComparer.Instance).Cast<OriginalTypeRecord>())
            {
                _keepIslandCosts.Add((record, record.Cost)); record.Cost = price;
            }
        }
    }

    /// <summary>바꾼 가격·보상·사격·카메라 제한을 모두 되돌린다. 여러 번 불러도 된다.</summary>
    private void ReleaseKeepIslandWorld()
    {
        // 원래 가격을 되돌려 다음 미션과 스커미시에 남지 않게 한다.
        foreach ((OriginalTypeRecord type, float cost) in _keepIslandCosts) type.Cost = cost;
        _keepIslandCosts.Clear();
        if (_keepIsland is null) return;
        _keepIsland.Close(); _keepIsland = null;
        RewardState.Excluded = null; if (_surfaceStorage is { } storage) storage.RewardState().Excluded = null;
        if (_worldGunTargetState is { } guns) guns.Excluded = null;
        Gameplay.Camera.SetHiddenRows(0);
    }
}
