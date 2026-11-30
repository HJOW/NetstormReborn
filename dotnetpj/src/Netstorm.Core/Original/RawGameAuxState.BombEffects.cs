// 상태 효과/펜스와 Native 타이머 writer가 빌리는 실제 장기 전역이다.
namespace Netstorm.Core.Original;

/// <summary>RawGameAuxState.h의 현재 DWORD/BYTE를 Session 교체와 구별해 보관한다.</summary>
public sealed partial class RawGameAuxState
{
    /// <summary>005411a8의 현재84이며 고갈된 간헐천 비교가 같은 장기 DWORD를 읽는다.</summary>
    public UIntBox EmptyGeyserTypeBox { get; } = new() { Value = 84 };
    /// <summary>00541310의 현재174이며 그라비테이션 생성 직전에 같은 장기 DWORD를 읽는다.</summary>
    public UIntBox GravityEffectTypeBox { get; } = new() { Value = 174 };
    /// <summary>0054131c의 현재177이며 미티어 반복의 각 생성 직전에 같은 장기 DWORD를 읽는다.</summary>
    public UIntBox MeteorEffectTypeBox { get; } = new() { Value = 177 };
    /// <summary>00541278의 최초136 펜스 역할이며 진단 부모가 전체 DWORD를 읽는다.</summary>
    public UIntBox SunFenceTypeBox { get; } = new() { Value = 136 };
    /// <summary>0052ee9a/b의 최초7d/1 메시지·프로토콜 두 BYTE다.</summary>
    public byte[] BombTimerHeader { get; } = [0x7d, 1];
    /// <summary>00544c98의 최초DWORD0이며 writer는 최소4와 비교한 뒤 WORD로 저장한다.</summary>
    public UIntBox BombTimerInitialLengthBox { get; } = new();
}
