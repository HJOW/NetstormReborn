using Netstorm.Core.Original;

namespace Netstorm.Client.Gump; // 전투 방 메뉴가 읽는 현재 TYPE 별칭 조회다.

/// <summary>전투 방의 유닛 제외 메뉴가 읽는 원본 TYPE 전역 주소를 현재 저장소의 값으로 바꾼다.</summary>
/// <remarks>
/// 근거: cpppj <c>client/RawCampaignSession.cpp</c>의 <c>MetaMenuType</c>이다. 메타맵도 같은 Gameplay 저장소를 빌리므로
/// 별도 사본을 만들지 않는다. 2026-12-23 RU-3a에서 "Click To Add"가 <c>Root 바깥 UI 읽기 확장</c>으로 종료하던 것을 고치며 추가했다.
/// </remarks>
public static class NativeBattleTypeAliases
{
    /// <summary>알고 있는 TYPE 별칭 주소면 현재 타입 번호를 돌려준다.</summary>
    /// <param name="aux">현재 Gameplay의 타입 저장소다.</param>
    /// <param name="address">원본 전역 주소다.</param>
    /// <param name="type">알고 있는 주소일 때의 타입 번호다.</param>
    /// <returns>TYPE 별칭 주소면 참이다.</returns>
    public static bool TryRead(RawGameAuxState aux, uint address, out uint type)
    {
        ArgumentNullException.ThrowIfNull(aux);
        type = address switch
        {
            0x5412d0u => aux.PriestTypeBox.Value,
            0x54126cu => aux.TempleProductTypeBox.Value,
            0x5411e8u => aux.WorldDecorationTypes[0],
            0x5411ecu => aux.WorldDecorationTypes[2],
            // 지형 테두리 조각과 운반 생략 타입은 세션 저장소가 바꾸지 않는 원본 초기값이다
            0x5411f0u => new TerrainStampState().FringeType,
            0x5412f8u => new CarrierPickupState().SilentType,
            0x5411a8u => aux.EmptyGeyserTypeBox.Value,
            0x541240u => aux.GeyserType,
            0x54123cu => aux.EdgeFarmType,
            0x541280u => aux.WindFlyerTypeBox.Value,
            0x541298u => aux.RainFlyerTypeBox.Value,
            0x5412b0u => aux.GrowingRainBlockerTypeBox.Value,
            0x54117cu => aux.SunFlyerTypeBox.Value,
            _ => uint.MaxValue,
        };
        return type != uint.MaxValue;
    }
}
