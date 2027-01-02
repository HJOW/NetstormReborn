using Netstorm.Core.Original;

// 현재 anim 시각 효과를 같은 공장·공간·Host·로그인 억제 owner에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Damageable 폭발과 실제 충돌 producer가 사용할 현재 Session 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 실제 충돌 시각 효과 본체다.</summary>
    private RawGunImpact? _worldGunImpact;
    /// <summary>로그인/State와 같은 현재 억제 owner를 가진 상태다.</summary>
    private GunImpactState? _worldGunImpactState;
    /// <summary>실제 현재 억제 상태를 빌리며 조회로 생성하지 않는다.</summary>
    public GunImpactState WorldGunImpactState
    {
        get { RequireWorldEffectLifetime(); return _worldGunImpactState ?? throw new InvalidOperationException("충돌 시각 효과 상태 미설치"); }
    }
    /// <summary>같은 Runtime에서 실제 anim 생성/Pop/Regular를 요청한다. 반납 뒤 저장소 변경은 거부한다.</summary>
    public void EmitGunImpact(float x, float y, uint variant, float interval)
    {
        RequireWorldEffectLifetime(); (_worldGunImpact ?? throw new InvalidOperationException("충돌 시각 효과 미설치")).Visual(x, y, variant, interval);
    }
    /// <summary>현재 실제 공장/Frame/공간/전체 삭제와 같은 Host를 설치한다. 현재 값을 초기화하지 않는다.</summary>
    public void BuildGunImpactDevices(Action<float, float>? notifyDudes = null)
    {
        RequireWorldEffectLifetime(); if (_worldGunImpact is not null) throw new InvalidOperationException("충돌 시각 효과 중복 설치");
        var factory = _fortFactory ?? throw new InvalidOperationException("충돌 효과 실제 공장 미연결");
        var frame = _terrainFrames ?? throw new InvalidOperationException("충돌 효과 실제 Frame 미연결");
        var state = new GunImpactState { SharedSuppressedTime = WorldLoginEnd };
        var impact = new RawGunImpact(Pool, WorldFrames, frame, Game, state, RawGunImpact.MakeRuntimeHooks(Pool, factory, Kernel, PlayerProcesses, new()
        {
            Pop = (sid, x, y, flags) => { RequireWorldEffectLifetime(); PopWorldObject(sid, x, y, flags); },
            Destroy = (sid, flags) => { RequireWorldEffectLifetime(); DestroyWorldObject(sid, flags); }, NotifyDudes = notifyDudes ?? ((x, y) => WorldDudeNotice.Around(x, y)),
        }));
        RegularHandler? previous = PlayerProcesses.Regular();
        // 현재 World의 Regular는 장기 기본 분배보다 우선하므로 anim을 명시적으로 같은 Native 본체에 연결한다.
        if (_surfaceStorage is { } storage && storage.UsesNativeTransmissionDevices())
            PlayerProcesses.SetRegularHandler((sid, ev, count, payload) => impact.Handles(sid) ? storage.ImpactRegular(sid, ev, count, payload)
                : (previous ?? throw new InvalidOperationException("충돌 효과 외 실제 World Regular 미연결"))(sid, ev, count, payload));
        else PlayerProcesses.SetRegularHandler(impact.Handler(previous));
        _worldGunImpactState = state; _worldGunImpact = impact;
    }
}
