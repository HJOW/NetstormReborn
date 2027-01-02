using Netstorm.Net;

// 현재 Game의 장기 시계/Registry로 원문 Login 시간 장치를 만든다.
namespace Netstorm.Client.Host;

/// <summary>같은 Client 전역만 보관하는 시간 동기화 장치의 실제 Game 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>Login이 같은 표본 owner를 빌리도록 만들며 생성만으로 시계/상태를 초기화하지 않는다.</summary>
    public RawClockSynchronization CreateNativeClockSynchronization() => ClientLocalClockSynchronization.Create(_surfaceGlobals, _connections);
}
