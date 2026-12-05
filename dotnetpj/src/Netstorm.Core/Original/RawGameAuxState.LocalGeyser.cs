// 실제 로컬 간헐천의 장기 수량·고갈된 역할 DWORD를 보유한다.
namespace Netstorm.Core.Original;

/// <summary>후보/생성/다음 Player가 같은 주소에서 읽는 원본 전역이다.</summary>
public sealed partial class RawGameAuxState
{
    /// <summary>00540bd4의 실제 signed 요청 수이며 최초3이다.</summary>
    public IntBox FirstLocalGeyserQuantityBox { get; } = new() { Value = 3 };
    /// <summary>00540bd8의 실제 signed 요청 수이며 최초4이다.</summary>
    public IntBox LastLocalGeyserQuantityBox { get; } = new() { Value = 4 };
}
