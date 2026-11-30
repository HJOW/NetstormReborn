using Netstorm.Core.Original;

// 같은 실제 사제 HP·Frame·Host·감시 쌍·연소를 원문 피격 위치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignHitBindings.cpp의 사제 피해 조립을 현재 Session 수명으로 빌린다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 현재 피해 전역과 실제 공간/HP를 사용하는 사제 피격 본체다.</summary>
    private RawPriestDamage? _worldPriestDamage;
    /// <summary>이미 조립된 실제 사제 피해만 빌리며 조회로 게임 상태를 만들지 않는다.</summary>
    public RawPriestDamage WorldPriestDamage
    {
        get { RequireWorldEffectLifetime(); return _worldPriestDamage ?? throw new InvalidOperationException("실제 사제 피격 미설치"); }
    }
    /// <summary>현재 프레임 보기와 같은 HP/감시/연소를 연결하며 값 초기화나 회복 예약을 실행하지 않는다.</summary>
    public void BuildPriestDamageWorldDevices()
    {
        RequireWorldEffectLifetime();
        if (_worldPriestDamage is not null) throw new InvalidOperationException("실제 사제 피격 중복 설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("사제 피격 현재 TYPE 미연결");
        var frame = _terrainFrames ?? throw new InvalidOperationException("사제 피격 실제 Frame 미연결");
        PriestDamageState state = WorldPriestDamageState;
        _ = PriestWorld; _ = WorldDamageableBurning;
        var dependencies = WorldDependencies;
        _worldPriestDamage = new(Pool, types, new RiftFrameCodeTables(WorldFrames), state, new()
        {
            HasRegenEvent = sid => { RequireWorldEffectLifetime(); return PlayerProcesses.FindEvent(sid, 0x25d) is not null; },
            CancelEvent = CancelPriestDamageEvent,
            DefaultFrame = sid => types[Pool.Slot(sid)[10]].DefaultFrame,
            SetFrame = frame.Set,
            SetHitPoints = (sid, value) => { RequireWorldEffectLifetime(); PriestWorld.SetHitPoints(sid, value); },
            OwnerDamageNotice = (owner, victim, attacker) => NoticeWorldOwnerDamage(owner, victim, attacker),
            DamageableRefresh = sid => { RequireWorldEffectLifetime(); WorldDamageableBurning.Refresh(sid); },
        }, dependencies);
    }
    /// <summary>원문 취소 helper처럼 같은 현재 첫 Regular를 반복 찾아 실제 Form/Kernel에서 삭제한다.</summary>
    private void CancelPriestDamageEvent(int sid, uint ev)
    {
        RequireWorldEffectLifetime();
        // 삭제가 체인을 바꾸므로 같은 실제 Host에서 첫 일치 항목을 매번 다시 읽는다.
        while (PlayerProcesses.FindEvent(sid, ev) is { } process) PlayerProcesses.Kill(process, 0);
    }
    /// <summary>같은 Runtime의 실제 사제 피격을 호출하며 반납 뒤 HP/프로세스 변경을 거부한다.</summary>
    public bool HitWorldPriest(int victim, int amount, uint owner, int attacker) => WorldPriestDamage.Hit(victim, amount, owner, attacker);
    /// <summary>사제/Host를 반납하기 전에 빌린 피격 본체 참조를 지운다.</summary>
    private void ReleasePriestDamageWorld() => _worldPriestDamage = null;
}
