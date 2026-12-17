using Netstorm.Core.Original;

// 장기 Wind의 큰 표적/피해만 현재 전체 Runtime을 빌리며 순수 정기/소리는 장기에 남긴다.
namespace Netstorm.Client;

/// <summary>RawSurfaceAttackBindings의 현재 Session 조회와 전체 Runtime pin이다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>같은 Client 수명의 묶음을 보유하며 Storage는 약하게 빌린다.</summary>
    private RawSurfaceAttackBindings? _nativeAttackBindings;
    /// <summary>현재 실제 함수/대여만 한 번 등록하며 TYPE·시각·풀·소리를 쓰지 않는다.</summary>
    public void BindNativeAttackDevices()
    {
        if (_nativeAttackBindings is not null) return;
        var bindings = new RawSurfaceAttackBindings
        {
            Pin = () => Gameplay.PinCurrentRuntime(Gameplay.RequireSession()), MayTarget = (source, target) => Gameplay.RequireSession().MayTargetWorldGun(source, target),
            Damage = (target, amount, owner, source) => (Gameplay.RequireSession().WorldDamageBindings.DamageHooks(new()).Damage ?? throw new InvalidOperationException("장기 공격의 현재 실제 가상98 미연결"))((ushort)target, amount, owner, (ushort)source),
            Beam = (source, target) => { _ = Gameplay.RequireSession().AddWorldLightning(checked((ushort)source), checked((ushort)target), "shortZap.wav"); },
        };
        Storage.BindAttackRuntime(bindings); _nativeAttackBindings = bindings;
    }
}
