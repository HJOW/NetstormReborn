using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// RawCampaignSession.cpp의 전투 애니메이션·미사일·빔·아이스 반사 장치를 같은 제품 세션에 결선한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Pool/TYPE/표적/공간과 실제 음향·피해·표시 장치를 빌려 원문 전투 파생을 조준한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 세션의 같은 TYPE/프레임 기하 표다. 2.271에서 R4-2b 제품 전투 결선용으로 추가했다.</summary>
    private RawProjectileGeometry? _worldProjectileGeometry;
    /// <summary>현재 세션의 배리어 교차 목적지 계산기다.</summary>
    private RawFenceTarget? _worldFenceTarget;
    /// <summary>아이스 투사체 반사 본체다.</summary>
    private RawIceRicochet? _worldIceRicochet;
    /// <summary>같은 제품 세션의 아처 현재 시계다.</summary>
    private readonly ArcherAnimationState _worldArcherState = new();
    /// <summary>같은 제품 세션의 미사일 현재 시계다.</summary>
    private readonly MissileState _worldMissileState = new();
    /// <summary>전투 공장이 요구하는 현재 발사 문맥 훅이다.</summary>
    private Func<ushort, uint[]>? _gunCombatShotContext;
    /// <summary>아처 공장이 감싼 현재 Gun 애니메이션 시작 훅이다.</summary>
    private Action<uint, ushort, ushort>? _gunCombatStartAnimation;
    /// <summary>현재 제품 미션 프레임의 게임 시각 경과다.</summary>
    private double _worldArcherFrameDelta;

    /// <summary>현재 표적·공적·피해·표시 장치를 빌려 전투 애니메이션·미사일·아이스 반사를 결선한다.</summary>
    /// <param name="definitions">같은 순서의 실제 자산 정의다.</param>
    /// <param name="lookupSound">현재 사운드 이름표에서 토큰을 조회하는 장치다.</param>
    /// <param name="playTokenAt">현재 위치에서 이미 조회한 음향 토큰을 재생하는 장치다.</param>
    /// <param name="playNameAt">현재 위치에서 사운드 이름을 조회해 재생하는 장치다.</param>
    /// <remarks>2026-12-18 2.271에서 R4-2b 제품 GunProcess 발사·애니메이션 부모를 실제 전투 공장에 연결하려고 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 1299~1326·1412~1413·1493~1545·1588~1591행이다.</remarks>
    public void BuildArcherCombatWorldDevices(IReadOnlyList<RiftTypeDefinition> definitions,
        Func<string, uint> lookupSound, Action<float, float, uint> playTokenAt, Action<float, float, string> playNameAt)
    {
        ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(lookupSound);
        ArgumentNullException.ThrowIfNull(playTokenAt); ArgumentNullException.ThrowIfNull(playNameAt);
        RequireGunTargetWorld(); RequireFlyerWorld();
        if (_archerAnimationCombat is not null) throw new InvalidOperationException("전투 애니메이션 공장 중복 설치");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("전투 공장 현재TYPE 미연결");
        IReadOnlyList<SquidDisplayShape> shapes = _terrainPopShapes ?? throw new InvalidOperationException("전투 공장 실제SHP 미연결");
        if (types.Count != 188 || definitions.Count + 70 > types.Count || shapes.Count != types.Count)
            throw new ArgumentException("전투 공장 실제188TYPE/정의 owner 필요", nameof(definitions));
        var animationTypes = new ArcherTypeData[types.Count];
        var missileTypes = new MissileTypeData[types.Count];
        var geometry = new ProjectileGeometryType[types.Count];
        // 오류가 없는 실행에서도 모든 번호를 같은 188칸 배열로 보장한다.
        for (int index = 0; index < types.Count; index++)
        {
            animationTypes[index] = new ArcherTypeData();
            missileTypes[index] = new MissileTypeData();
            geometry[index] = new ProjectileGeometryType();
        }
        // 자산 정의 번호70 이후를 cpp RawCampaignSession.cpp 1299~1326행과 같은 순서로 채운다.
        for (int block = 0; block < definitions.Count; block++)
        {
            int type = block + 70; RiftTypeDefinition definition = definitions[block];
            ArcherTypeData archer = RawArcherTypeData.Read(definition);
            animationTypes[type] = archer;
            GunTargetType targetType = WorldGunTargetTypes[type];
            GunHitType hitType = _worldGunHitTypes![type];
            MissileTypeData missile = missileTypes[type];
            missile.Range = targetType.Range; missile.FrameCount = archer.Directions;
            missile.DamagePerSecond = hitType.DamagePerSecond; missile.SpecialFlyerDamage = hitType.SpecialFlyerDamage;
            missile.FlyerDamagePerSecond = hitType.FlyerDamagePerSecond;
            string? firing = definition.String("fireSound"), impact = definition.String("impactSound");
            missile.FiringSound = string.IsNullOrEmpty(firing) ? 0u : lookupSound(firing);
            missile.ImpactSound = string.IsNullOrEmpty(impact) ? 0u : lookupSound(impact);
            var projectile = geometry[type];
            projectile.DefaultFrame = definition.SpecialFrames.DefaultFrame;
            projectile.Range = targetType.Range; projectile.FrameCount = archer.FrameCount;
            projectile.Directions = archer.Directions; projectile.HeightExtension = targetType.HeightExtension;
            projectile.ShotOffsets = shapes[type].Frames.Select(frame => (frame.MuzzleX, frame.MuzzleY)).ToArray();
        }
        PriestPlainCanonType[] frameTypes = WorldFrames.Select((frames, index) =>
            new PriestPlainCanonType { Frames = frames, DefaultFrame = index < 70 || index - 70 >= definitions.Count ? 0 : definitions[index - 70].SpecialFrames.DefaultFrame }).ToArray();
        _worldProjectileGeometry = new RawProjectileGeometry(Pool, types, geometry, 16f, 11f, _worldGunMode);
        _worldFenceTarget = new RawFenceTarget(Pool, _terrainHash!, types, geometry, _worldGunTarget!, _worldGunTargetState!, GunState);
        // 실제 미사일·빔·피해·음향·표시 경계를 현재 세션 장치에 잇는다.
        var effects = new RawCampaignArcherEffects();
        effects.Animation.Common.Sound = (sid, name) =>
        {
            ReadOnlySpan<byte> raw = Pool.Slot(sid);
            playNameAt(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), name);
        };
        effects.Animation.Common.TargetPoint = (firing, target) => _worldFenceTarget!.Point(firing, target);
        // 아이스 캐논의 냉각 김은 표시 전용이다(옛 설명: DN에 연기 입자 장치가 없어 그리지 않았다).
        // 연결이 없어 발사 뒤 냉각에서 종료하던 것을 2026-12-19 2.312에서 고쳤다. 근거: cpppj RawCampaignSession.cpp의 AddCooling이며 생성 실패도 무시한다.
        // 2026-12-24 DN 2.423(R6-01): cpppj iceCooling처럼 현재 포구 좌표로 냉각 연기(process21)를 만든다. 표시 월드가 없는 창 없는 Session은 cpp의 particles 부재처럼 그리지 않는다.
        effects.IceCooling = parent => { if (_worldSmoke is not null) _ = AddWorldCooling(parent); };
        MissileHooks missileHooks = effects.Missile;
        missileHooks.Muzzle = sid => _worldProjectileGeometry!.Muzzle(sid);
        missileHooks.RayEnd = (from, to, sid) => _worldProjectileGeometry!.CannonRayEnd(from, to, sid);
        missileHooks.Hotspot = sid => _worldProjectileGeometry!.Hotspot(sid);
        missileHooks.DirectionFrame = (from, to, type) => _worldProjectileGeometry!.DirectionFrame(from, to, type);
        missileHooks.TargetDimensions = sid => _worldProjectileGeometry!.Dimensions(sid);
        missileHooks.TargetBounds = (sid, point) => _worldProjectileGeometry!.TargetBounds(sid, point);
        missileHooks.FlightEffect = (type, parent) =>
        {
            if (type == 11) { _ = AddWorldFieryTail(parent); return; }
            throw new InvalidOperationException($"실제 비행 표시 효과 미복원 TYPE{type}");
        };
        missileHooks.Create = (type, flags) => checked((ushort)(_fortFactory ?? throw new InvalidOperationException("미사일 실제 공장 미연결")).Create(type, (SidAllocation)flags));
        missileHooks.FiringSound = playTokenAt; missileHooks.ImpactSound = playTokenAt; missileHooks.ImpactName = playNameAt;
        missileHooks.QueueCommand = (command, first, second) => FixedPacketNeed(_squidPacketEffects?.Command)(command, first, second);
        missileHooks.RandomFloat = (low, high) => (double)low + (Game.Next(65536) * (1.0 / 65536.0)) * Math.Abs((double)high - low);
        missileHooks.RandomInteger = (low, high) => high <= low ? throw new ArgumentException("투사체 아이스 정수 난수 구간 오류")
            : unchecked(low + (int)Game.Next((uint)(high - low)));
        missileHooks.Assertion = (expression, file, line) =>
            (_surfaceStorage ?? throw new InvalidOperationException("투사체 실제 Native 진단 미연결")).AssertDisplay(expression, file, line);
        missileHooks.Damage = WorldDamageBindings.DamageHooks(new()).Damage
            ?? throw new InvalidOperationException("투사체 실제 가상98 피해 미연결");
        missileHooks = RawGunHit.MakeMissileHooks(WorldGunHit, _worldMissileState, missileHooks);
        missileHooks = RawGunImpact.MakeMissileHooks(_worldGunImpact ?? throw new InvalidOperationException("투사체 실제 충돌 표시 미연결"), missileHooks);
        effects.Missile = missileHooks;
        // 아이스 반사는 같은 Finder·HP와 현재 생성 장치를 빌린다.
        _worldIceRicochet = new RawIceRicochet(Pool, types, missileTypes, Game, RawIceRicochet.MakeWorldHooks(Pool,
            _terrainHash ?? throw new InvalidOperationException("아이스 반사 실제 해시 미연결"), types, Reward, new IceRicochetHooks
            {
                Angles = _surfaceStorage?.AngleDiagnostics() ?? throw new InvalidOperationException("아이스 반사 실제 진단 미연결"),
                CreateProjectile = request =>
                {
                    if (RawMissile.Create(PlayerProcesses, _archerAnimationCombat?.Missile ?? throw new InvalidOperationException("아이스 반사 실제 미사일 공장 미연결"), request) is null)
                        throw new InvalidOperationException("아이스 반사 실제 Host 부착 실패");
                },
            }));
        effects.Missile.Ricochet = fields => _worldIceRicochet.Generate(fields);
        effects.Beam.Create = (source, target) => { _ = AddWorldLightning(source, target, "shortZap.wav"); };
        effects.Beam.Refresh = source => SetWorldGunTime(source);
        effects.Beam.Hit = (source, target) => HitWorldGun(source, target);
        var combat = new RawCampaignArcherBindings(Pool, types, _terrainFrames ?? throw new InvalidOperationException("전투 공장 실제 프레임 미연결"),
            _playerOwner ?? throw new InvalidOperationException("전투 공장 실제 소유자 미연결"), _fortFactory ?? throw new InvalidOperationException("전투 공장 실제 공장 미연결"),
            PlayerProcesses, _fortBuilding ?? throw new InvalidOperationException("전투 공장 실제 공간 미연결"),
            _squidPacketStorage ?? throw new InvalidOperationException("전투 공장 실제 저장소 미연결"),
            (sid, flags) => UnpopWorldObject(sid, flags), (sid, x, y, flags) => PopWorldObject(sid, x, y, flags),
            (sid, flags) => RepopWorldObject(sid, flags), (sid, flags) => DestroyWorldObject(sid, flags),
            WorldGunTarget, Game, animationTypes, frameTypes, missileTypes, _worldArcherState, _worldMissileState, effects);
        BindArcherAnimationCombat(combat);
        RegularHandler? regular = PlayerProcesses.Regular();
        if (regular is not null) PlayerProcesses.SetRegularHandler(combat.Handler(regular));
    }

    /// <summary>제품 미션 프레임의 현재 게임 초 경과를 전투 애니메이션에 전달하도록 기록한다.</summary>
    /// <param name="seconds">직전 프레임과의 게임 초 차이다.</param>
    public void SetMissionFrameDelta(double seconds)
    {
        // 네트워크 시각 정렬로 게임 시계가 뒤로 갈 수 있어 원문처럼 음수 경과를 받는다(DN-MP-06과 같은 처리, 2026-12-20 2.344).
        if (!double.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds), "미션 프레임 경과 초 오류");
        _worldArcherFrameDelta = seconds;
    }

    /// <summary>현재 세션의 전투 시계와 아처/미사일 상태를 다음 프레임에 맞춘다.</summary>
    /// <param name="time">현재 게임 시각/경과다.</param>
    private void PrepareArcherCombatFrame(FrameTime time)
    {
        if (_archerAnimationCombat is not null) _archerAnimationCombat.PrepareFrame(time);
    }

    /// <summary>실제 전투 공장이 만든 Gun 애니메이션을 지연 조회로 실행한다.</summary>
    private void StartGunCombatAnimation(uint stage, ushort form, ushort target)
    {
        RawCampaignArcherBindings combat = _archerAnimationCombat ?? throw new InvalidOperationException("캠페인 총 애니메이션의 실제 전투 공장 미연결");
        _gunCombatStartAnimation ??= combat.GunHooks(new GunProcessHooks
        {
            ShotContext = _gunCombatShotContext ?? throw new InvalidOperationException("캠페인 총 발사 문맥 미연결"),
        }).StartAnimation ?? throw new InvalidOperationException("캠페인 총 애니메이션 시작 훅 미연결");
        _gunCombatStartAnimation(stage, form, target);
    }

    /// <summary>Host 정리 뒤 전투 공장의 비소유 참조만 지운다.</summary>
    private void ReleaseArcherCombatWorld()
    {
        _worldProjectileGeometry = null; _worldFenceTarget = null; _worldIceRicochet = null;
        _gunCombatShotContext = null; _gunCombatStartAnimation = null;
    }
}
