using Netstorm.Core.Original;

// 로컬 건설 요청을 같은 Client의 현재 공유 헤더로 직렬화한다.
namespace Netstorm.Client.Host;

/// <summary>같은 Session의 로컬 건설 요청을 준비한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 요청의 고정 25바이트와 같은 장기 헤더 값을 원문 순서로 만든다.</summary>
    /// <param name="request">현재 로컬 건설 요청이다.</param>
    /// <returns>실제 송신 경계에 전달할 독립 패킷이다.</returns>
    public byte[] WriteWorldConstructionRequest(ConstructionLocalMessage request)
    {
        RequireWorldEffectLifetime(); var packet = new byte[25]; _ = RawConstructionCommand.Write(request, packet, GameAux.ConstructionRequest); return packet;
    }
}
