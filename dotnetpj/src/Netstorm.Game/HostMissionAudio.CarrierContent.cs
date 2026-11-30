using Netstorm.Core.Original;

// 실제 장기 이름표·전역/위치 재생기와 같은 미션 Sound47을 내용물 통지에 제공한다.
namespace Netstorm.Client.Host;

/// <summary>포획/해방·주문 획득 소리를 원문 인수 그대로 같은 실제 재생기에 연결한다.</summary>
public sealed partial class HostMissionAudio
{
    /// <summary>같은 세션의 실제 효과만 준비하고 이름 조회·재생·프로세스 생성은 실행하지 않는다.</summary>
    public CarrierContentNoticeHooks CarrierContentHooks(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session, _soundSession) || _soundProcesses is null) throw new InvalidOperationException("내용물 효과의 같은 실제 음향 Session 필요");
        return session.BuildCarrierContentWorldDevices(_soundProcesses, _list,
            token => _player.Play(token, 0, 0, 0, 1, 0),
            (x, y, name) => _player.PlayOnceAt(x, y, _list.Lookup(name), 0, 0),
            name => _player.Play(_list.Lookup(name), 0, 0, 0, 1, 0));
    }
}
