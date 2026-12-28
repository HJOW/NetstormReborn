using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 현재 Session의 일반·건설 신전 피해를 같은 방어/삭제/연소/표시 장치에 합성한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignHitBindings 생성자의 일반 피격과 Vortex 하위를 실제 월드 수명으로 빌린다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 현재 피해 전역·HP·방어·경고를 사용하는 일반 본체다.</summary>
    private RawDamageableHit? _worldGeneralDamage;
    /// <summary>같은 일반/사제/건설 신전 본체를 사용하는 현재 가상98 분배기다.</summary>
    private RawCampaignHitBindings? _worldDamageBindings;
    /// <summary>조회로 생성하지 않고 이미 준비된 실제 일반 피격만 빌린다.</summary>
    public RawDamageableHit WorldGeneralDamage
    {
        get { RequireWorldEffectLifetime(); return _worldGeneralDamage ?? throw new InvalidOperationException("실제 일반 피격 미설치"); }
    }
    /// <summary>현재 raw 가상표를 읽는 같은 실제 반환/총기 피해 분배기다.</summary>
    public RawCampaignHitBindings WorldDamageBindings
    {
        get { RequireWorldEffectLifetime(); return _worldDamageBindings ?? throw new InvalidOperationException("실제 현재 피해 분배 미설치"); }
    }
    /// <summary>외부 벽 시계/메시지 제거/소리/Tell만 받으며 나머지는 같은 Session의 현재 장치로 연결한다.</summary>
    public void BuildGeneralDamageWorldDevices(Func<double> wallSeconds, Action removeWarning, Action warningSound, Action warningText)
    {
        ArgumentNullException.ThrowIfNull(wallSeconds); ArgumentNullException.ThrowIfNull(removeWarning);
        ArgumentNullException.ThrowIfNull(warningSound); ArgumentNullException.ThrowIfNull(warningText);
        RequireWorldEffectLifetime();
        if (_worldGeneralDamage is not null || _worldDamageBindings is not null) throw new InvalidOperationException("실제 일반 피해 중복 설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("일반 피격 현재 TYPE 미연결");
        var display = _terrainDisplay ?? throw new InvalidOperationException("일반 피격 실제 표시 미연결");
        var hash = _terrainHash ?? throw new InvalidOperationException("일반 피격 실제 지면 해시 미연결");
        DamageableHitState state = WorldGeneralDamageState; RawPriestDamage priest = WorldPriestDamage;
        RawDamageableBurning burning = WorldDamageableBurning;
        _ = WorldConstructionProgress;
        var hooks = new DamageableHitHooks
        {
            RejectDamage = (victim, attacker) =>
            {
                RequireWorldEffectLifetime();
                if (BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(victim)) == 0x50ead0)
                    return RawSpecialDamage.WindTowerDefense(Pool, types, WorldFrames, victim, attacker);
                throw new InvalidOperationException("캠페인 다른 파생 실제 방어 미연결");
            },
            Destroy = (sid, flags) => { RequireWorldEffectLifetime(); DestroyWorldObject(sid, flags); },
            Unrealize = sid => { RequireWorldEffectLifetime(); display.Update(Pool.Slot(sid), 0); },
            IslandAt = (x, y) => { RequireWorldEffectLifetime(); return RawPathSurface.SurfaceAt(hash, new(x, y)); },
            OwnerDamageNotice = (owner, victim, attacker) => NoticeWorldOwnerDamage(owner, victim, attacker),
            RealTime = () => { RequireWorldEffectLifetime(); return wallSeconds(); },
            WarningEvent = () => { RequireWorldEffectLifetime(); if (!WorldGlobals.MissionPost) removeWarning(); },
            WarningSound = () => { RequireWorldEffectLifetime(); warningSound(); },
            WarningText = () => { RequireWorldEffectLifetime(); warningText(); },
        };
        hooks = RawSquidDefense.MakeHooks(Pool, CampaignDamageVtables.Defenses, hooks);
        // 기본 방어의 인자 무관 false 경로에서도 반납 뒤 HP 쓰기 전에 같은 수명을 검사한다.
        Func<int, int, bool> defense = hooks.RejectDamage!;
        hooks.RejectDamage = (victim, attacker) => { RequireWorldEffectLifetime(); return _keepIsland?.Protects(victim) == true || defense(victim, attacker); }; // 21차 캠페인의 가려진 구역 안의 적을 먼저 막는다. 2026-12-29 DN 2.495
        hooks.Refresh = sid => { RequireWorldEffectLifetime(); burning.Refresh(sid); };
        var general = new RawDamageableHit(Pool, types, state, hooks);
        var contained = new RawContainedLookup(Pool, DestroyWorldObject);
        var bindings = new RawCampaignHitBindings(Pool, types, WorldFrames, general, priest, new()
        {
            ConstructionType = () => { RequireWorldEffectLifetime(); return WorldConstructionProgressState.Type(); },
            Find = (victim, type, index, remove) => { RequireWorldEffectLifetime(); return contained.Find(victim, type, index, remove); },
            ResetEnd = (form, damage) => { RequireWorldEffectLifetime(); WorldConstructionProgress.ResetEndFromForm(form, damage); },
            Refresh = victim => { RequireWorldEffectLifetime(); display.Update(Pool.Slot(victim), 0); },
        });
        _worldGeneralDamage = general; _worldDamageBindings = bindings;
    }
    /// <summary>같은 현재 target VT와 source ownerBYTE로 실제 반환형 피해를 호출한다.</summary>
    public uint DamageWorldResult(int victim, int amount, int attacker) => WorldDamageBindings.DamageResult(victim, amount, attacker);
    /// <summary>실제 Host/Player 장치를 반납하기 전에 이 Session의 피해 참조만 지운다.</summary>
    private void ReleaseGeneralDamageWorld() { _worldDamageBindings = null; _worldGeneralDamage = null; }
}
