using Netstorm.Core.Original;

// RawCampaignDevastation.inc/RawBombBlastBindings의 공통 검색·폭발을 같은 실제 장치에 결합한다.
namespace Netstorm.Client.Host;

/// <summary>현재16VT 자격/TYPE 반경과 실제 피해·지면/다리 경계를 공유한다.</summary>
public sealed partial class HostSession
{
    /// <summary>외부 효과 뒤에도 같은 현재 TYPE/해시를 읽는 유일한 검색 본체다.</summary>
    private RawBombTargets? _worldBombTargets;
    /// <summary>공통 검색과 같은 좌표/반경을 사용하는 실제 폭발 본체다.</summary>
    private RawBombBlast? _worldBombBlast;
    /// <summary>같은 Native 권한/전체 역할·현재 동맹 배열의 장치다.</summary>
    private BombBlastState? _worldBombBlastState;
    /// <summary>설치/반납 경계를 확인하고 같은 실제 검색을 반환한다.</summary>
    public RawBombTargets WorldBombTargets { get { RequireBombTargetsWorld(); return _worldBombTargets!; } }
    /// <summary>같은 현재 폭발 본체를 빌리며 조회로 생성하지 않는다.</summary>
    public RawBombBlast WorldBombBlast { get { RequireBombTargetsWorld(); return _worldBombBlast!; } }
    /// <summary>현재 전역 장치만 빌리며 초기 상태 사본을 만들지 않는다.</summary>
    public BombBlastState WorldBombBlastState { get { RequireBombTargetsWorld(); return _worldBombBlastState!; } }
    /// <summary>원문 공통 시전/효과에 연결된 열여섯 실제 가상 표만 선택한다.</summary>
    private static bool IsWorldBombTable(uint table) => table is 0x503188 or 0x5026a0 or 0x502778 or 0x502840 or 0x502908 or 0x502b70 or 0x5029d0 or 0x502aa8 or 0x5030c0 or 0x502448 or 0x502370 or 0x502510 or 0x502ff8 or 0x5025d8 or 0x502e68 or 0x502f30;
    /// <summary>같은 현재 Pool/TYPE·해시와 기존 피해/지면/다리 본체만 한 번 결합한다.</summary>
    public void BuildBombTargetWorldDevices()
    {
        RequireWorldEffectLifetime(); if (_worldBombTargets is not null || _worldBombBlast is not null) throw new InvalidOperationException("실제 주문 대상/폭발 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("주문 대상 실제 Native Surface 미연결");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("주문 대상 실제 TYPE 미연결"); var hash = _terrainHash ?? throw new InvalidOperationException("주문 대상 실제 해시 미연결");
        var damage = WorldDamageBindings.DamageHooks(new()).Damage ?? throw new InvalidOperationException("폭발 실제 가상98 미연결"); _ = WorldDudeNotice; _ = WorldBridgeEvents;
        var targets = new RawBombTargets(Pool, hash, types, new() { CurrentBoss = () => { RequireBombTargetsWorld(); return Gameplay.Authority.Boss; } }, new()
        {
            Radius = (parent, table) => { RequireBombTargetsWorld(); if (!IsWorldBombTable(table)) throw new InvalidOperationException("주문 반경 실제 가상 표 오류"); return _worldBombTargets!.DefaultRadius(parent); },
            Eligible = MayTargetWorldBomb, Assertion = line => storage.AssertDisplay("boss", @".\Bomb.cpp", line),
        });
        var state = new BombBlastState
        {
            Alliances = Alliances, CurrentBoss = () => { RequireBombTargetsWorld(); return Gameplay.Authority.Boss ? 1u : 0; },
            CurrentGrowingRainBlockerType = () => { RequireBombTargetsWorld(); return GameAux.GrowingRainBlockerTypeBox.Value; }, CurrentPriestType = () => { RequireBombTargetsWorld(); return GameAux.PriestTypeBox.Value; },
        };
        var blast = new RawBombBlast(Pool, types, WorldFrames, targets, state, new()
        {
            Radius = (parent, table) => { RequireBombTargetsWorld(); if (table != 0x502370) throw new ArgumentException("폭발 반경 실제 가상 표 불일치"); return targets.DefaultRadius(parent); },
            Damage = (target, table, amount, owner, parent) => { RequireBombTargetsWorld(); damage(checked((ushort)target), amount, owner, checked((ushort)parent)); },
            Destroy = (target, table, flags) => { RequireBombTargetsWorld(); DestroyWorldObject(target, flags); }, Ground = EmitGroundGunImpact, Edge = ConvertWorldBridgeEnd,
        });
        _worldBombTargets = targets; _worldBombBlastState = state; _worldBombBlast = blast;
    }
    /// <summary>준비 전/실제 Host·Player 반납 뒤 첫 현재 값 조회나 효과를 거부한다.</summary>
    private void RequireBombTargetsWorld()
    {
        RequireWorldEffectLifetime(); if (_worldBombTargets is null || _worldBombBlast is null) throw new InvalidOperationException("실제 주문 대상/폭발 미설치");
    }
    /// <summary>현재 부모의 가상bc만 선택하며 소환의 자격 내부 부수 효과도 같은 몸체에 맡긴다.</summary>
    public bool MayTargetWorldBomb(int parent, uint table, int target)
    {
        RequireBombTargetsWorld(); if (!IsWorldBombTable(table)) throw new InvalidOperationException("주문 자격 실제 가상 표 오류");
        return table switch
        {
            0x503188 => MayTargetWorldBombTreason(parent, target),
            0x5026a0 or 0x502778 or 0x502840 => WorldManoSpell.MayTarget(parent, target),
            0x502908 or 0x502b70 or 0x5029d0 or 0x502aa8 => MayTargetWorldBombStrike(parent, target) != 0,
            0x5030c0 => MayTargetWorldBombHardener(target) != 0, 0x502448 => MayTargetWorldBombHeal(target) != 0,
            0x5025d8 or 0x502e68 or 0x502f30 => WorldWindSpell.MayTarget(parent),
            0x502370 => _worldBombBlast!.MayTarget(target), _ => MayTargetWorldBombStatus(parent, target),
        };
    }
    /// <summary>현재 검색과 같은 폭발의 가상 자격을 조회한다.</summary>
    public bool MayTargetWorldBombBlast(int target) { RequireBombTargetsWorld(); return _worldBombBlast!.MayTarget(target); }
    /// <summary>현재 QA/가상 피해/지면·다리 경계를 원문 순서로 실행한다.</summary>
    public void ApplyWorldBombBlast(int parent, int target) { RequireBombTargetsWorld(); _worldBombBlast!.Apply(parent, target); }
    /// <summary>같은 Host 자식 정리 뒤 이 Session의 검색/폭발 참조만 반납한다.</summary>
    private void ReleaseBombTargetsWorld() { _worldBombTargets = null; _worldBombBlastState = null; _worldBombBlast = null; }
}
