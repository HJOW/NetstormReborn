using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 첫 World 전에 실제 finder/허용 genus와 현재 Runtime을 빌리는 피해 삭제 장치를 설치한다.
namespace Netstorm.Client;

/// <summary>ClientMain의 BindDamageableDevices를 같은 장기 owner와 실제 현재 Session에 연결한다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>실제 큰 효과를 선택한 호출 동안 현재 전체 Runtime을 유지한다.</summary>
    private void CallDamageableSession(Action<HostSession> action)
    {
        HostSession session = Gameplay.RequireSession();
        using IDisposable pin = Gameplay.PinCurrentRuntime(session);
        action(session);
    }

    /// <summary>전송/공통 삭제 뒤·첫 모듈 전에 같은 실제 owner와 함수 값만 설치한다. 효과는 실행하지 않는다.</summary>
    public void BindNativeDamageableDevices(Action<DamageableSoundEvent> sound)
    {
        ArgumentNullException.ThrowIfNull(sound);
        Storage.BindDamageableDevices(new()
        {
            Finder = Gameplay.ProductionFinder, AllowedGenus = Gameplay.FortKeepGenus,
            Collapse = sid => CallDamageableSession(session => session.EmitDamageableCollapse(sid)),
            Explosion = sid => CallDamageableSession(session => session.EmitDamageableExplosion(sid)),
            Sound = sound,
            SpawnPriest = (x, y, type, word) => CallDamageableSession(session => session.SpawnReleasedPriest(x, y, type, word)),
            DropDude = (sid, index, random) => CallDamageableSession(session => session.DropWorldDude(sid, index, random)),
            DropIsland = (x, y, flags, owner) => CallDamageableSession(session => session.DropDamageableIsland(x, y, flags, owner)),
        });
    }
}
