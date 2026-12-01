using Netstorm.Core.Original;

// 고정 0x3e 수신이 같은 실제 건설 요청·비용·환불과 장기 차단 전역을 사용한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Session의 건설 명령 수신과 실제 하위 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Session에 준비된 서버 명령 본체다.</summary>
    private RawConstructionCommand? _worldConstructionCommand;
    /// <summary>준비된 같은 명령 본체를 빌린다.</summary>
    public RawConstructionCommand WorldConstructionCommand { get { RequireConstructionCommandWorld(); return _worldConstructionCommand!; } }

    /// <summary>기존 실제 요청과 배치·현재 차단/소유자/비용 전역을 한 번 연결한다.</summary>
    public void BuildConstructionCommandWorldDevices()
    {
        RequireConstructionRequestWorld();
        if (_worldConstructionCommand is not null) throw new InvalidOperationException("실제 건설 명령 중복 설치");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("건설 명령 실제 저장소 미연결");
        var state = new ConstructionCommandState
        {
            SharedBlocked = GameAux.ConstructionBlockedBox,
            SharedLocalPlayer = () => { RequireConstructionCommandWorld(); return MissionPlayer.BattleOwner; },
            ChargeBlockedRead = () => { RequireConstructionCommandWorld(); return WorldGlobals.MissionPost; },
        };
        var hooks = new ConstructionCommandHooks
        {
            Money = player => { RequireConstructionCommandWorld(); return WorldConstructionPlace.Money(player); },
            Shortfall = request => { RequireConstructionCommandWorld(); WorldConstructionPlace.ChargeShortfall(request.Type, request.Player, request.X, request.Y, request.Argument, request.Direction); },
            Request = request => { RequireConstructionCommandWorld(); return RequestWorldConstruction(request); },
            Reject = request => { RequireConstructionCommandWorld(); WorldConstructionPlace.Reject(request.Type, request.Player, request.X, request.Y, request.Argument, request.Direction); },
        };
        _worldConstructionCommand = new RawConstructionCommand(storage.Types, state, hooks);
    }

    /// <summary>현재 차단값부터 같은 명령 본체의 원문 순서로 수신한다.</summary>
    public void ReceiveWorldConstructionCommand(uint sender, ReadOnlyMemory<byte> packet)
    {
        RequireConstructionCommandWorld(); _worldConstructionCommand!.Receive(sender, packet);
    }

    /// <summary>세션 반납과 미설치 경계를 현재 수신 전에 확인한다.</summary>
    private void RequireConstructionCommandWorld()
    {
        RequireWorldEffectLifetime();
        if (_worldConstructionCommand is null) throw new InvalidOperationException("고정 건설 수신 본체 미연결(0x444af0)");
    }

    /// <summary>장기 차단 전역은 보존하고 이번 Session의 명령 본체만 반납한다.</summary>
    private void ReleaseConstructionCommandWorld() => _worldConstructionCommand = null;
}
