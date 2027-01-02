using Netstorm.Core.Original;

// RawCampaignCarrierDrop.inc의 공통 명령 부모를 현재 실제 소유권/가상98·삭제에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>CarrierDrop 부모가 공유할 동일 Session의 공통 명령이다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Game 장치를 사용하는 실제 공통 본체다.</summary>
    private RawObjectCommand? _worldObjectCommand;
    /// <summary>현재 소유자/모드 getter를 빌리는 같은 상태다.</summary>
    private ObjectCommandState? _worldObjectCommandState;
    /// <summary>생성/초기화하지 않고 이미 준비된 현재 본체만 빌린다.</summary>
    public RawObjectCommand WorldObjectCommand { get { RequireWorldEffectLifetime(); return _worldObjectCommand ?? throw new InvalidOperationException("실제 공통 객체 명령 미설치"); } }
    /// <summary>현재 getter를 보유한 같은 상태를 빌린다.</summary>
    public ObjectCommandState WorldObjectCommandState { get { _ = WorldObjectCommand; return _worldObjectCommandState!; } }
    /// <summary>실제 가상 효과와 현재 전역만 조립하며 명령/게임값 변경은 실행하지 않는다.</summary>
    public void BuildObjectCommandWorldDevices()
    {
        RequireWorldEffectLifetime(); if (_worldObjectCommand is not null) throw new InvalidOperationException("실제 공통 객체 명령 중복 설치");
        var hit = WorldDamageBindings.DamageHooks(new()).Damage ?? throw new InvalidOperationException("공통 객체 명령의 실제 가상98 미연결");
        var state = new ObjectCommandState
        {
            LocalOwner = () => { RequireWorldEffectLifetime(); return Gameplay.Player.BattleOwner; },
            Editor = () => { RequireWorldEffectLifetime(); return WorldGlobals.Editor != 0; },
            Mission = () => { RequireWorldEffectLifetime(); return WorldGlobals.MissionPost; },
        };
        _worldObjectCommand = new(Pool, state, new()
        {
            Owner = (sid, owner) => { RequireWorldEffectLifetime(); SetFortObjectOwner(sid, owner); },
            Hit = (sid, amount, owner, attacker) => { RequireWorldEffectLifetime(); hit(checked((ushort)sid), amount, unchecked((byte)owner), checked((ushort)attacker)); },
            Destroy = (sid, flags) => { RequireWorldEffectLifetime(); DestroyWorldObject(sid, flags); },
            // CPP도 별도 복원 대상으로 남긴 개발용4b0fb0 진단이며 일반 메뉴를 열어 성공으로 대신하지 않는다.
            Describe = _ => { RequireWorldEffectLifetime(); throw new InvalidOperationException("공통 객체 명령의 개발용 가상70 진단 미복원"); },
        });
        _worldObjectCommandState = state;
    }
    /// <summary>Host 자식 정리 뒤 이번 Session의 공통 본체/상태 참조만 지운다.</summary>
    private void ReleaseObjectCommandWorld() { _worldObjectCommand = null; _worldObjectCommandState = null; }
}
