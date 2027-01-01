using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 21차 캠페인의 월드 처리를 같은 실제 세션의 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>"Twisted Tide" 스테이지의 세션 연결이다. 다른 미션에서는 아무 일도 하지 않는다.</summary>
public sealed partial class HostSession
{
    /// <summary>폭발과 함께 지우는 삭제 표시다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 추가했다.</summary>
    private const uint ExplodeDelete = 0x100000;
    /// <summary>적이 얼어 있는 동안 붙어 있는 정기 사건의 번호다.</summary>
    private const uint FrozenEvent = 0x5105;
    /// <summary>현재 스테이지의 처리다. 이 캠페인이 아니면 null이다.</summary>
    private KeepIslandWorld? _keepIsland;
    /// <summary>이 판에서만 바꾼 가격의 원래 기록과 값이다. 세션을 반납할 때 되돌린다.</summary>
    private readonly List<(OriginalTypeRecord Type, float Cost)> _keepIslandCosts = [];

    /// <summary>현재 스테이지의 처리다. 이 캠페인이 아니거나 이미 떠났으면 null이다.</summary>
    public KeepIslandWorld? KeepIsland => _keepIsland;

    /// <summary>현재 스테이지의 유닛 업그레이드다. 이 캠페인이 아니면 null이다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    private KeepIslandUpgrades? _keepIslandUpgrades;
    /// <summary>업그레이드한 사거리에 맞춰 넓히기 전의 두 검색 반경(아처, 캐논)이다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    private (float Archer, float Cannon) _keepIslandRanges;
    /// <summary>현재 스테이지의 유닛 업그레이드다. 메뉴와 화면이 읽는다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public KeepIslandUpgrades? KeepIslandUpgrades => _keepIslandUpgrades;
    /// <summary>유닛 한 기의 최대 HP·피해 배율이다. 이 캠페인이 아니면 항상 1이다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    private double UnitScale(int sid) => _keepIslandUpgrades?.Scale(sid) ?? 1;
    /// <summary>유닛 한 기의 사정거리 배율이다. 이 캠페인이 아니면 항상 1이다. 2026-12-30 DN 2.511(DN-KYIS-12)에서 나눴다.</summary>
    private double UnitRange(int sid) => _keepIslandUpgrades?.Range(sid) ?? 1;

    /// <summary>정해진 길만 따라가는 적인지다. 건설이나 건물에서 나온 사람이 자리를 비울 때 이 적의 경로를 지우면 그 자리에 멈춘다(사용자 제보). 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</summary>
    private bool KeepsFixedPath(int sid) => _keepIsland?.IsEnemy(sid) == true;

    /// <summary>신전에 닿은 적의 폭발·파편·소리다. 건물이 터질 때와 같은 효과를 쓴다. 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</summary>
    private void ExplodeKeepIslandEnemy(int sid)
    {
        EmitDamageableExplosion(sid); ReadOnlySpan<byte> raw = Pool.Slot(sid);
        _keepIslandSoundAt?.Invoke(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), "explosion.wav");
    }

    /// <summary>미션 월드를 적재하고 장치를 모두 설치한 뒤 스테이지의 시작 배치를 놓는다.</summary>
    /// <param name="plan">시작 계획이다.</param>
    /// <param name="record">무한 모드에서 웨이브가 시작될 때 그 번호를 받는 장치다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</param>
    /// <exception cref="InvalidOperationException">이미 배치했거나 필요한 장치가 없다.</exception>
    /// <remarks>본보기는 webpj의 keep-island-world.js와 raw-campaign-session.js buildKeepIslandWorld다. 2026-12-29 DN 2.495(DN-KYIS-02)에서 추가했다.</remarks>
    public void BuildKeepIslandWorld(KeepIslandPlan plan, Action<int>? record = null)
    {
        ArgumentNullException.ThrowIfNull(plan); RequireWorldEffectLifetime();
        if (_keepIsland is not null) throw new InvalidOperationException("Twisted Tide 배치 중복");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("Twisted Tide의 실제 표면 저장소 미연결");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("Twisted Tide의 실제 TYPE 미연결");
        RawSquidFactory factory = _fortFactory ?? throw new InvalidOperationException("Twisted Tide의 실제 공장 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("Twisted Tide의 실제 지면 표 미연결");
        RawSquidReward reward = storage.Reward(); GunTargetState guns = WorldGunTargetState;
        _keepIsland = new(plan, new()
        {
            Pool = Pool, Now = () => PlayerProcessClock.Now, Type = name => checked((uint)FindTypeByName(types, name)), Record = type => types[(int)type],
            Frames = type => WorldFrames[(int)type], Create = type => factory.Create(type, 0), Owner = SetWorldObjectOwner, Level = SetFortObjectLevel,
            Pop = PopWorldObject, Unpop = UnpopWorldObject, Destroy = sid => DestroyWorldObject(sid, 0), HitPoints = (sid, value) => RawSquidHitPoints.Set(Pool, sid, value),
            Ground = (x, y) => x is >= 0 and < 256 && y is >= 0 and < 256 && (spots[y * 256 + x] & 2) != 0, RebuildGraph = () => RebuildWorldGraph(true),
            Support = ConfirmGeyserSupport,
            Frozen = sid => PlayerProcesses.FindEvent(sid, FrozenEvent) is not null,
            Walk = (sid, kind, points, directions, speed, arrive) => StartFixedPath(sid, kind, points, directions, speed, arrive)?.Runtime,
            Burn = sid => _ = WorldBurning.Add(sid, 1), Damage = (sid, amount) => _ = DamageWorldResult(sid, amount, 0),
            Reward = amount => reward.AddSp(KeepIslandWorld.Player, amount),
            Explode = ExplodeKeepIslandEnemy, WaveStarted = record,
            Wreck = sid => DestroyWorldObject(sid, ExplodeDelete), Money = () => BitConverter.UInt32BitsToSingle(Sp.Get(KeepIslandWorld.Player)),
            Outcome = name =>
            {
                _outcomeRunsOn = name == "Succeeded"; // 이겼을 때는 안내가 떠 있어도 게임이 계속 흐른다.
                try { return (_missionOutcome ?? throw new InvalidOperationException("Twisted Tide의 승패 안내 미연결")).Event(new(), true, name); }
                finally { _outcomeRunsOn = false; }
            },
        });
        ApplyKeepIslandPrices(plan, types, storage);
        RewardState.Excluded = storage.RewardState().Excluded = sid => _keepIsland?.WithoutRefund(sid) == true;
        guns.Excluded = sid => _keepIsland?.Protects(sid) == true;
        // 적이 지나는 최상위 다리는 더스트 데빌과 주변 건물 붕괴에도 약해지지 않는다(사용자 제보). 2026-12-29 DN 2.507(DN-KYIS-09)
        storage.DamageablePost().Hardened = sid => _keepIsland?.Bridges.Contains(sid) == true;
        Gameplay.Camera.SetHiddenRows(plan.Stage.HiddenRows);
        _keepIsland.Build();
        BindKeepIslandUpgrades(plan, types, reward, guns);
    }

    /// <summary>유닛 업그레이드를 만들고 값을 읽는 본문들에 배율 장치를 연결한다.</summary>
    /// <param name="plan">시작 계획이다.</param>
    /// <param name="types">세션이 읽는 현재 TYPE이다.</param>
    /// <param name="reward">가격·SP·최대 HP의 본체다.</param>
    /// <param name="guns">사거리 배율을 읽는 표적 상태다.</param>
    /// <remarks>본보기는 webpj의 keep-island-upgrades.js bind다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</remarks>
    private void BindKeepIslandUpgrades(KeepIslandPlan plan, IReadOnlyList<OriginalTypeRecord> types, RawSquidReward reward, GunTargetState guns)
    {
        _keepIslandUpgrades = new(plan.Data.Rules.Upgrade, name => checked((uint)FindTypeByName(types, name)), new()
        {
            Pool = Pool, Now = () => PlayerProcessClock.Now, Record = type => types[(int)type], Fixed = sid => _keepIsland is not { } island || island.Collapsing || sid == island.Temple || island.Bridges.Contains(sid),
            Cost = reward.TypeCostUnits, Money = () => BitConverter.UInt32BitsToSingle(Sp.Get(KeepIslandWorld.Player)), Pay = amount => reward.AddSp(KeepIslandWorld.Player, -amount),
            MaxHitPoints = reward.MaxHitPoints, Home = sid => FlyerBody.Home(checked((ushort)sid)),
            Picture = type => FixedPacketNeed(BindLivePlayerWorld().Create)(type, 2), Owner = SetWorldObjectOwner, Pop = (sid, x, y) => PopWorldObject(sid, x, y, 0),
            Construct = (sid, seconds) => WorldConstructionProgress.Start(sid, seconds), Destroy = sid => DestroyWorldObject(sid, 0),
            Display = sid => _terrainDisplay!.Update(Pool.Slot(sid)), Completed = () => _keepIslandCompleted?.Invoke("upgradeComplete.wav"),
        });
        RawSurfaceStorage storage = _surfaceStorage!;
        RewardState.HitPointScale = storage.RewardState().HitPointScale = UnitScale; guns.Scale = UnitRange; _worldMissileState.Scale = UnitRange; _worldMissileState.DamageScale = UnitScale; storage.UnitScale = UnitScale;
        // 회수 금액에는 업그레이드에 들어간 돈을 넣고, 아크 스파이어의 전류는 이어진 둘 중 낮은 레벨을 쓴다. 2026-12-30 DN 2.514(DN-KYIS-15)
        RewardState.Invested = storage.RewardState().Invested = sid => _keepIslandUpgrades?.Invested(sid) ?? 0; storage.ArcLink = (parent, other) => _keepIslandUpgrades?.ArcLink(parent, other);
        if (_worldGunHit is { } hit) hit.Scale = UnitScale;
        if (_worldProjectileGeometry is { } geometry) geometry.Scale = UnitRange;
        EnergyState.Reach = sid => _keepIslandUpgrades?.Reach(sid) ?? 1; // 진행 중인 제네레이터는 공급하지 않는다.
        // 아처와 캐논을 찾는 검색 반경은 종류별 최대 사거리로 미리 정해져 있어, 가장 높은 레벨까지 닿게 넓힌다.
        _ = AiGunBlocker; GunBlockerState ranges = _aiGunBlockerRanges!; float top = (float)_keepIslandUpgrades.TopRange;
        _keepIslandRanges = (ranges.ArcherRange, ranges.CannonRange); ranges.ArcherRange *= top; ranges.CannonRange *= top;
    }

    /// <summary>검사 전용: 플레이어의 유닛을 놓고 SP 5,000을 준다. 건설 과정과 가격은 거치지 않는다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    /// <param name="name">유닛 이름이다.</param>
    /// <param name="x">오른쪽 아래의 가로 칸이다.</param>
    /// <param name="y">오른쪽 아래의 세로 칸이다.</param>
    /// <param name="owner">소유자다. 2를 주면 아크 스파이어의 피해를 잴 적이 된다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</param>
    /// <returns>놓은 유닛의 SID다.</returns>
    public int TestPlaceKeepIsland(string name, float x, float y, uint owner = KeepIslandWorld.Player)
    {
        int sid = FixedPacketNeed(_fortFactory).Create(checked((uint)FindTypeByName(FixedPacketNeed(_terrainPopTypes), name)), 0);
        SetWorldObjectOwner(sid, owner); PopWorldObject(sid, x, y, 0); FixedPacketNeed(_surfaceStorage).Reward().AddSp(KeepIslandWorld.Player, 5000); return sid;
    }

    /// <summary>업그레이드가 끝났을 때 파일 이름으로 소리를 내는 장치다. 창이 있는 제품만 연결하고, 없으면 소리만 나지 않는다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    private Action<string>? _keepIslandCompleted;
    /// <summary>업그레이드 완료 소리의 출력 장치를 연결한다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    /// <param name="play">소리 파일 이름을 받아 재생하는 함수다.</param>
    /// <param name="playAt">월드 칸의 위치와 소리 파일 이름을 받아 재생하는 함수다. 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</param>
    public void BindKeepIslandSound(Action<string> play, Action<float, float, string> playAt) => (_keepIslandCompleted, _keepIslandSoundAt) = (play, playAt);
    /// <summary>신전에 닿은 적의 폭발 소리를 위치에 맞게 내는 장치다. 없으면 소리만 나지 않는다. 2026-12-30 DN 2.509(DN-KYIS-11)에서 추가했다.</summary>
    private Action<float, float, string>? _keepIslandSoundAt;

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
        _keepIsland.Close(); _keepIsland = null; _keepIslandUpgrades?.Close(); _keepIslandUpgrades = null; _keepIslandCompleted = null; _keepIslandSoundAt = null;
        // 배율 장치를 모두 떼어 다음 미션이 원래 값을 읽게 한다.
        RewardState.HitPointScale = null; RewardState.Invested = null; EnergyState.Reach = null; _worldMissileState.Scale = null; _worldMissileState.DamageScale = null;
        if (_worldGunHit is { } hit) hit.Scale = null;
        if (_worldProjectileGeometry is { } geometry) geometry.Scale = null;
        if (_aiGunBlockerRanges is { } ranges) (ranges.ArcherRange, ranges.CannonRange) = _keepIslandRanges;
        RewardState.Excluded = null; if (_surfaceStorage is { } storage) { storage.RewardState().Excluded = null; storage.RewardState().HitPointScale = null; storage.RewardState().Invested = null; storage.ArcLink = null; storage.UnitScale = null; storage.DamageablePost().Hardened = null; }
        if (_worldGunTargetState is { } guns) { guns.Excluded = null; guns.Scale = null; }
        Gameplay.Camera.SetHiddenRows(0);
    }
}
