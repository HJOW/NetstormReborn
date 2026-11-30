using Netstorm.Client.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// RawCampaignDevastation.inc의 네 직접 피해를 같은 현재 공장·가상 피해·빔/화면/음향에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Native 권한/역할·공유 난수와 실제 피해/생성 장치를 빌리는 주문 본체다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 Pool/TYPE·게임 난수와 하위 효과를 빌리는 네 주문 본체다.</summary>
    private RawBombStrike? _worldBombStrike;
    /// <summary>현재 콜백 전역을 보관하며 초기 사본으로 권한/역할을 대체하지 않는다.</summary>
    private BombStrikeState? _worldBombStrikeState;
    /// <summary>설치된 현재 본체만 빌리며 조회로 새 모듈을 만들지 않는다.</summary>
    public RawBombStrike WorldBombStrike
    {
        get { RequireWorldEffectLifetime(); return _worldBombStrike ?? throw new InvalidOperationException("실제 직접 피해 주문 미설치"); }
    }
    /// <summary>실제 현재 Native 전역의 조회 장치를 관측한다.</summary>
    public BombStrikeState WorldBombStrikeState
    {
        get { RequireWorldEffectLifetime(); return _worldBombStrikeState ?? throw new InvalidOperationException("실제 직접 피해 주문 전역 미설치"); }
    }
    /// <summary>시전/난수/월드 초기화 없이 같은 실제 장치를 한 번 조립한다.</summary>
    public void BuildBombStrikeWorldDevices(Action<float, float> sound)
    {
        ArgumentNullException.ThrowIfNull(sound); RequireWorldEffectLifetime();
        if (_worldBombStrike is not null) throw new InvalidOperationException("실제 직접 피해 주문 중복 설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("직접 피해 현재 TYPE 미연결");
        var factory = _fortFactory ?? throw new InvalidOperationException("직접 피해 실제 공장 미연결");
        var hit = WorldDamageBindings.DamageHooks(new()).Damage ?? throw new InvalidOperationException("직접 피해 실제 가상98 미연결");
        _ = WorldLightning;
        var state = new BombStrikeState
        {
            CurrentBoss = () => { RequireBombStrikeWorld(); return Gameplay.Authority.Boss ? 1u : 0u; },
            CurrentSpecialType = () => { RequireBombStrikeWorld(); return GameAux.WindFlyerTypeBox.Value; },
            CurrentFirstEffectType = () => { RequireBombStrikeWorld(); return GameAux.GravityEffectTypeBox.Value; },
            CurrentHailEffectType = () => { RequireBombStrikeWorld(); return GameAux.MeteorEffectTypeBox.Value; },
        };
        var body = new RawBombStrike(Pool, types, Game, state, new()
        {
            // 원문4af530만 호출하며 World.Create의 추가 changed 접두를 넣지 않는다.
            Create = (type, flags) => { RequireBombStrikeWorld(); return factory.Create(type, (SidAllocation)flags); },
            Pop = (created, table, x, y, flags) => { RequireBombStrikeWorld(); PopWorldObject(created, x, y, flags); },
            Destroy = (target, table, flags) => { RequireBombStrikeWorld(); DestroyWorldObject(target, flags); },
            Damage = (target, table, amount, owner, parent) => { RequireBombStrikeWorld(); hit(checked((ushort)target), amount, owner, checked((ushort)parent)); },
            Sound = (x, y) => { RequireBombStrikeWorld(); sound(x, y); },
            Beam = (source, target) => { RequireBombStrikeWorld(); _ = AddWorldLightning(checked((ushort)source), checked((ushort)target), "shortZap.wav"); },
            Project = (x, y) => { RequireBombStrikeWorld(); var point = RawCameraView.Project(Gameplay.Camera.Snapshot, x, y); return (point.X, point.Y); },
            Column = (target, from, to, life) => { RequireBombStrikeWorld(); _ = AddWorldScreenBolt(checked((ushort)target), from, to, life); },
        });
        _worldBombStrikeState = state; _worldBombStrike = body;
    }
    /// <summary>준비 전·실제 Host/Player 반납 뒤에 첫 raw 쓰기/난수 소비를 거부한다.</summary>
    private void RequireBombStrikeWorld()
    {
        RequireWorldEffectLifetime(); if (_worldBombStrike is null) throw new InvalidOperationException("실제 직접 피해 주문 미설치");
    }
    /// <summary>같은 현재 TYPE와 부모 VT의 원문 자격 비트를 반환한다.</summary>
    public uint MayTargetWorldBombStrike(int parent, int target) { RequireBombStrikeWorld(); return _worldBombStrike!.MayTarget(parent, target); }
    /// <summary>현재 QA/HP·가상 피해/공장/Pop·권한·실제 표시/음향을 원문 순서로 실행한다.</summary>
    public void ApplyWorldBombStrike(int parent, int target) { RequireBombStrikeWorld(); _worldBombStrike!.Apply(parent, target); }
    /// <summary>같은 Host 자식을 정리한 뒤 주문 참조만 반납한다.</summary>
    private void ReleaseBombStrikeWorld() { _worldBombStrike = null; _worldBombStrikeState = null; }
}
