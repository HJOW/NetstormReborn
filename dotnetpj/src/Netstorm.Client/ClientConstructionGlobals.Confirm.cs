using Netstorm.Core.Original;

// 건설 확정이 미션 교체에서도 유지하는 실제 Client 전역이다.
namespace Netstorm.Client;

/// <summary>현재 건설 통지 헤더와 별도 재생 관문을 보유한다.</summary>
public sealed partial class ClientConstructionGlobals
{
    /// <summary>같은 Client 수명의 현재 3f 통지 헤더다.</summary>
    public ConstructionPacketHeader ConstructionNoticeHeader { get; } = new();
    /// <summary>0059a7e4의 현재 빌드 재생 관문이며 파일 기록 플래그와 다르다.</summary>
    public UIntBox BuildReplayPlayingBox { get; } = new();
}
