// 운반체 입력의 현재 사제·골렘 TYPE과 내려놓기 지도 한계를 같은 실제 표에 연결한다.
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 CarrierInputStateSetup 형식이 있다.
namespace Netstorm.Client.Input;

// 원문 MakeCarrierInput 앞부분의 상태 결정을 같은 TYPE 번호 체계에 연결한다.
public static class CarrierInputStateSetup
{
    /// <summary>원문 골렘 조회 이름이다.</summary>
    /// <remarks>사용법은 골렘 TYPE 결정 때 찾는다. cpppj RawCampaignCarrierInput.inc의 "sunWalker"와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const string GolemTypeName = "sunWalker";

    /// <summary>원문 TypeTable().Find의 이름 조회를 TYPE 표에서 수행한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="name">찾을 이름이다.</param>
    /// <returns>찾은 TYPE 번호이며 없으면 음수다.</returns>
    /// <remarks>사용법은 골렘 TYPE 결정 때 호출한다. 파일 이름·유형 이름 모두 ASCII 대소문자 없이 구별한다. cpppj client/GameAssets.cpp의 Find와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static int FindTypeByName(IReadOnlyList<OriginalTypeRecord> types, string name)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(name);
        // 타입 표에서 이름이나 자산 이름이 같은 타입 번호를 찾는다.
        for (int index = 0; index < types.Count; index++)
        {
            OriginalTypeRecord record = types[index];
            if (string.Equals(record.Name, name, StringComparison.OrdinalIgnoreCase) || string.Equals(record.AssetName, name, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>원문 입력·하강 상태의 현재 값 설정이다.</summary>
    /// <param name="state">쓸 운반체 입력 상태다.</param>
    /// <param name="dropState">쓸 내려놓기 지도 한계 상태다.</param>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="priestType">현재 원본 사제 TYPE값이다.</param>
    /// <param name="mapLimit">현재 실제 장기 signed 지도 한계다.</param>
    /// <remarks>사용법은 운반체 입력 본체를 만들기 전에 호출한다. 골렘 조회 실패는 원문처럼 명시 거부하며 유효 번호를 바꾸지 않는다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void Resolve(CarrierInputState state, CarrierDropPointState dropState, IReadOnlyList<OriginalTypeRecord> types, uint priestType, int mapLimit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(dropState);
        ArgumentNullException.ThrowIfNull(types);
        state.PriestType = priestType;
        int golem = FindTypeByName(types, GolemTypeName);
        if (golem < 0) throw new InvalidOperationException("운반체 입력 골렘 타입 누락");
        state.GolemType = unchecked((uint)golem);
        dropState.MapLimit = mapLimit;
    }
}
