// 메타 접속 상태가 같은 Game의 장기 상태·캐시·포트를 빌리게 한다.
namespace Netstorm.Client.Host;

/// <summary>NativeMetaConnectedState.cpp의 실제 Game 전역 결선이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Client의 실제 상태와 캐시를 사본이나 초기화 없이 제공한다.</summary>
    /// <returns>같은 Game이 보유하는 메타 연결 전역이다.</returns>
    public ClientMetaConnectedGlobals BindNativeMetaConnectedGlobals() => new()
    {
        State = _localState.State, MetadataMode = _localState.MetadataMode, Connected = _localState.MetaConnected,
        Notified = _localState.ConnectionNotified, PeerIndex = _localState.CachedPeerIndex,
        PeerValue = _localState.CachedPeerValue, Battle = _localState.CachedPeerFieldA4,
        Seat = _localState.CachedPeerFieldA8, GamePort = _gameplay.GameServerPort,
    };
}
