// 메타 편집 owner 따라가기와 다리 순환을 실제 세션 장치에 연결한다.
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// 실제 메타 Session의 편집 owner·소유자·다리 본체다. 2026-12-08 H-1f3a3c1d2에서 추가했다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 Pool의 owner를 읽어 현재 Player Core를 고르고 월드 다시 그리기를 올린다.</summary>
    /// <param name="sid">따라갈 객체 SID다.</param>
    /// <remarks>사용법은 메타 우클릭 편집 선택과 편집 후처리 끝에서 호출한다. 원문 `RawCampaignSession::FollowObjectOwner`(004d5290 뒤 `FollowEditorObjectOwner`와 같은 Player Core 선택·0059a8b0 증가)와 같고 미니맵 갱신(005949d4)과 구별한다. 근거: cpppj `client/RawCampaignSession.cpp:5672~5678`·`client/ObjectOwnerCommands.cpp:25~29`다.</remarks>
    public void FollowObjectOwner(uint sid)
    {
        RequireWorldEffectLifetime();
        uint revision = _islandChanged.Value;
        ObjectOwnerCommands.FollowEditorObjectOwner(Pool, sid, ref revision, (owner, template) => Gameplay.CoreData.Select(MissionPlayer, OwnerMode.Challenge ? 1u : 0u, owner, template));
        _islandChanged.Value = revision;
    }
}
