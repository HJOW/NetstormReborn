using Netstorm.Core.Original;

// 장기 표면 삭제가 선택한 큰 효과를 현재 실제 Runtime에 연결한다.
namespace Netstorm.Client;

/// <summary>다리 삭제의 실제 파편·낙하·위치 소리와 호출 수명이다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>Storage의 약한 표면 장치를 보유하며 Session 교체 후 현재 Runtime을 다시 조회한다.</summary>
    private RawSurfaceLifetimeBindings? _nativeSurfaceLifetime;

    /// <summary>첫 World 전에 함수/대여만 설치한다. 실제 효과를 선택한 호출 동안 전체 Runtime을 유지한다.</summary>
    public void BindNativeSurfaceLifetime(Action<float, float, string, uint> playAt)
    {
        ArgumentNullException.ThrowIfNull(playAt);
        if (_nativeSurfaceLifetime is not null) throw new InvalidOperationException("Native 표면 수명 장치 중복 연결");
        var bindings = new RawSurfaceLifetimeBindings
        {
            Pin = () => Gameplay.PinCurrentRuntime(Gameplay.RequireSession()),
            FallWalker = sid =>
            {
                if (!Gameplay.RequireSession().PriestWorld.FallWalker(sid)) throw new InvalidOperationException("월드 낙하 처리 실패");
            },
            BridgeEffect = effect =>
            {
                if (effect.Effect == BridgeLifecycleEffect.NotifyRemoval)
                {
                    _ = Gameplay.RequireSession().AddWorldShrapnel(effect.Sid, ShrapnelKind.Variant2); return;
                }
                if (effect.Effect == BridgeLifecycleEffect.FallSound) { playAt(effect.X, effect.Y, "bridgeFall.wav", 0); return; }
                throw new InvalidOperationException("다리 파편/소리 경계의 다른 수명 효과");
            },
        };
        Storage.BindSurfaceLifetimeRuntime(bindings); _nativeSurfaceLifetime = bindings;
    }
}
