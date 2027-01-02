using Netstorm.Core.Original;

// 실제 Game의 장기 장부/변환표와 SP·랭크 표시를 기존 Fort 자식에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Fort의 네 실제 자식이 같은 Game/Session/UI를 빌리는 조립 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 Game/Template/Session의 Editor 객체 모듈을 조립한다. 전체 World 시작/적재·checkpoint는 실행하지 않는다.</summary>
    public HostEditorFortObjects BuildNativeEditorFortObjects(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session.Gameplay, _gameplay) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool)
            || !ReferenceEquals(session.Game, _gameRandom) || !ReferenceEquals(session.Kernel, _kernel)
            || !ReferenceEquals(session.Templates, _stateResources.Templates))
            throw new ArgumentException("Editor Objects의 같은 실제 Game/Session/Template 필요", nameof(session));
        return session.BuildEditorFortObjects(_surfaceGlobals);
    }

    /// <summary>같은 현재 장기 owner를 확인한 뒤 실제 Game의 SP·Chat 랭크 UI를 연결한다. 파일/World/적재 완료는 실행하지 않는다.</summary>
    public HostExistingFortChildren BuildNativeExistingFortChildren(HostSession session, RawFortObjectLoad objects)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session.Gameplay, _gameplay) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool)
            || !ReferenceEquals(session.Game, _gameRandom) || !ReferenceEquals(session.Kernel, _kernel)
            || !ReferenceEquals(session.Templates, _stateResources.Templates))
            throw new ArgumentException("기존 Fort 자식의 같은 실제 Game/Session/Template 필요", nameof(session));
        return session.BuildExistingFortChildren(objects, _stateResources.FortBadges, _stateResources.FortTypeConversion,
            RefreshNativeStormPower, RefreshNativeChatRankPrefix);
    }
}
