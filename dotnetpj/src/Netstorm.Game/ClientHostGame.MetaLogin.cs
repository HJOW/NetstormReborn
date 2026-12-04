// State28이 같은 Game의 현재 CS와 영역을 직접 빌리게 한다.
namespace Netstorm.Client.Host;

/// <summary>메타 Challenge 로그인 상태의 실제 Game 전역 결선이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>상태·CS·영역의 같은 실제 소유자를 제공하며 값을 변경하지 않는다.</summary>
    /// <returns>현재 Game이 보유하는 State28 전역이다.</returns>
    public ClientMetaLoginGlobals BindNativeMetaLoginGlobals() => new()
    {
        State = _localState.State, Challenge = _challenge, Zone = _nsInfoGlobals.Zone,
    };
}
