using Netstorm.Net;

// 같은 장기 Client 시계/표본/Registry를 원문 직접 시간 송수신에 연결한다.
namespace Netstorm.Client;

/// <summary>Login의 시간 장치가 짧은 Session을 보관하지 않고 같은 Client 전역을 빌리게 한다.</summary>
public static class ClientLocalClockSynchronization
{
    /// <summary>생성 시 표본·시계·등록을 변경하지 않고 실제 현재 시각과 고정 연결 token 송신을 묶는다.</summary>
    public static RawClockSynchronization Create(ClientSurfaceGlobals surface, ClientConnectionGlobals connections)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(connections);
        if (!ReferenceEquals(surface.Clock.LocalState, connections.LocalState) || !ReferenceEquals(surface.Gameplay, connections.LocalState.Gameplay))
            throw new ArgumentException("시간 동기화의 같은 Client Surface/시계/Registry 필요");
        var local = connections.LocalState; var registry = connections.Registry;
        return new(local.ClockSynchronization, local.ClockSamples, new()
        {
            GameSeconds = surface.GameSeconds, WallSeconds = surface.WallSeconds,
            Send = (token, packet) => registry.SendDirect(token, packet),
            Reply = (connection, packet, address) =>
            {
                if (address is { } target && !target.Span.SequenceEqual(connection.Address))
                    throw new InvalidOperationException("고정 TCP/내부 peer와 다른 시간 응답 주소는 LAN 범위 밖");
                registry.SendDirect(registry.TokenFor(connection), packet);
            },
        }, local);
    }
}
