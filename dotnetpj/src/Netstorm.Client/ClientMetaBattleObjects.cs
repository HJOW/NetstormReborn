using Netstorm.Client.Gump;

// 같은 실제 Client의 메타 전투 객체 생성·표시·Rig 장치를 제공한다.
namespace Netstorm.Client;

/// <summary>메타 전투 생성의 현재 TYPE·Pool·공장과 Rig 장치다.</summary>
public sealed class ClientMetaBattleObjects
{
    /// <summary>같은 실제 Pool과 자산 공장이다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>현재 전투 TYPE과 CS를 보유한다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>현재 실제 Rig와 표시 장치를 만든다.</summary>
    private readonly ClientMetaRigDevices _rig;
    /// <summary>원본 수준9 진단 소비자다.</summary>
    private readonly Action<string> _log;

    /// <summary>현재 Client·CS와 UI 조회 장치를 보관하고 객체를 생성하지 않는다.</summary>
    public ClientMetaBattleObjects(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge,
        Func<MetaProjectionView> view, Func<GumpButtonTree> tree, Action<string> log)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface));
        _challenge = challenge ?? throw new ArgumentNullException(nameof(challenge));
        _rig = new ClientMetaRigDevices(surface, challenge, view, tree);
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    /// <summary>현재 같은 Session과 물리의 Runtime을 수신이 끝날 때까지 보유한다.</summary>
    private IDisposable PinCurrent()
    {
        var session = _surface.Gameplay.RequireSession();
        if (!ReferenceEquals(session.Pool, _surface.Storage.Pool) || !ReferenceEquals(session.LocalState, _surface.Clock.LocalState))
            throw new InvalidOperationException("메타 전투 생성의 현재 Session·표면 불일치");
        return _surface.Gameplay.PinCurrentRuntime(session);
    }

    /// <summary>현재 세션을 보유하며 전투 객체의 기존 Rig를 얻거나 새로 부착하고 위로 하차시킨다.</summary>
    public void Leave(uint sid) => LeaveCurrent(sid, false);

    /// <summary>현재 세션을 보유하며 참가자 Rig를 선택한 위·아래 방향으로 하차시킨다.</summary>
    public void LeaveParticipant(uint sid, bool downward) => LeaveCurrent(sid, downward);

    /// <summary>현재 세션과 실제 참가자 Rig를 보유하며 자기 여부에 맞게 아래에서 입장시킨다.</summary>
    public void EnterParticipant(uint sid, bool self)
    {
        using IDisposable pin = PinCurrent();
        NativeIslandRigFactory.EnterParticipant(_rig.Acquire(sid, -12f, 0), self, 0);
    }

    /// <summary>같은 Runtime과 객체의 기존 또는 새 Rig에 하차 명령을 보낸다.</summary>
    private void LeaveCurrent(uint sid, bool downward)
    {
        using IDisposable pin = PinCurrent();
        NativeIslandRigFactory.Leave(_rig.Acquire(sid, 0f, 1), downward);
    }

    /// <summary>선택된 위치에서 실제 공장·풀·표시·Rig 효과를 실행하는 장치를 제공한다.</summary>
    public ClientMetaBattleCreateHooks Hooks()
    {
        var devices = _rig.Hooks();
        return new ClientMetaBattleCreateHooks
        {
            Challenge = _challenge, Assertion = _surface.Storage.AssertDisplay, Log = _log, Pin = PinCurrent,
            BattleType = () => _challenge.BattleType,
            Create = (type, flags) => checked((uint)_surface.Storage.CreateAsset(type, flags)),
            Raw = devices.Gumps.Raw, SetKind = devices.SetKind, Pop = devices.Move,
            Animate = (sid, delay) => NativeIslandRigFactory.EnterBattle(_rig.Acquire(sid, 12f, 0), delay),
        };
    }
}
