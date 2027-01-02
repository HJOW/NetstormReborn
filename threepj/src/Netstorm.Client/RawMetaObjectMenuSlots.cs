// 보호 10.78 생성자 83VT의 실제 open(+ac) 라우팅을 같은 풀에서 조회한다.
// 원문 `RawObjectMenuSlots::ObjectMenuSlots`의 타입 추정 없는 직접 대조를 이식한다.
namespace Netstorm.Client;

/// <summary>보호 PE 생성자 VT의 실제 open 주소를 조회한다. 호스트 함수 포인터가 아니다.</summary>
public static class RawMetaObjectMenuSlots
{
    /// <summary>원문 VT와 open(+ac) 쌍이다. populate(+a8)는 라우팅에 쓰지 않는다.</summary>
    private static readonly (uint Vtable, uint Open)[] Slots =
    [
        (0x00501dd0u, 0x004adb30u),
        (0x00501ea0u, 0x004adb30u),
        (0x00502370u, 0x0041e660u),
        (0x00502448u, 0x0041e660u),
        (0x00502510u, 0x0041e660u),
        (0x005025d8u, 0x0041e660u),
        (0x005026a0u, 0x0041e660u),
        (0x00502778u, 0x0041e660u),
        (0x00502840u, 0x0041e660u),
        (0x00502908u, 0x0041e660u),
        (0x005029d0u, 0x0041e660u),
        (0x00502aa8u, 0x0041e660u),
        (0x00502b70u, 0x0041e660u),
        (0x00502c38u, 0x004adb30u),
        (0x00502cf0u, 0x004adb30u),
        (0x00502db0u, 0x004adb30u),
        (0x00502e68u, 0x0041e660u),
        (0x00502f30u, 0x0041e660u),
        (0x00502ff8u, 0x0041e660u),
        (0x005030c0u, 0x0041e660u),
        (0x00503188u, 0x0041e660u),
        (0x00503360u, 0x004adb30u),
        (0x005034c8u, 0x004adb30u),
        (0x00503d80u, 0x004268c0u),
        (0x00503e50u, 0x004268c0u),
        (0x00503f20u, 0x004268c0u),
        (0x00503ff0u, 0x004268c0u),
        (0x005040c0u, 0x004268c0u),
        (0x00504198u, 0x004268c0u),
        (0x00506d98u, 0x004adb30u),
        (0x00506e50u, 0x004adb30u),
        (0x00506f08u, 0x004adb30u),
        (0x005070c0u, 0x004adb30u),
        (0x005075d8u, 0x004adb30u),
        (0x005076b8u, 0x004adb30u),
        (0x00507770u, 0x004adb30u),
        (0x00507950u, 0x004adb30u),
        (0x00508cc8u, 0x004adb30u),
        (0x00509148u, 0x004754b0u),
        (0x00509210u, 0x004754b0u),
        (0x005092d0u, 0x004adb30u),
        (0x00509388u, 0x004adb30u),
        (0x00509470u, 0x004adb30u),
        (0x005096a0u, 0x004adb30u),
        (0x00509758u, 0x004adb30u),
        (0x00509810u, 0x004adb30u),
        (0x00509930u, 0x004adb30u),
        (0x005099e8u, 0x004adb30u),
        (0x00509aa0u, 0x004adb30u),
        (0x00509b98u, 0x004adb30u),
        (0x0050a050u, 0x004adb30u),
        (0x0050a1e8u, 0x004adb30u),
        (0x0050a388u, 0x004adb30u),
        (0x0050a748u, 0x004adb30u),
        (0x0050a820u, 0x004adb30u),
        (0x0050a8e8u, 0x004adb30u),
        (0x0050b570u, 0x004adb30u),
        (0x0050b6e8u, 0x004adb30u),
        (0x0050b7c0u, 0x004adb30u),
        (0x0050b888u, 0x004adb30u),
        (0x0050b9b8u, 0x004adb30u),
        (0x0050bad0u, 0x004adb30u),
        (0x0050c3b0u, 0x004adb30u),
        (0x0050c9f0u, 0x004789b0u),
        (0x0050cc08u, 0x00479390u),
        (0x0050da88u, 0x004adb30u),
        (0x0050db78u, 0x004adb30u),
        (0x0050dc30u, 0x004adb30u),
        (0x0050e568u, 0x004268c0u),
        (0x0050e668u, 0x004adb30u),
        (0x0050e738u, 0x004adb30u),
        (0x0050e888u, 0x004adb30u),
        (0x0050e940u, 0x004adb30u),
        (0x0050ea08u, 0x004adb30u),
        (0x0050ead0u, 0x004adb30u),
        (0x0050eb98u, 0x004adb30u),
        (0x0050ee08u, 0x004adb30u),
        (0x0050f210u, 0x00492080u),
        (0x0050f540u, 0x004adb30u),
        (0x005196f0u, 0x004adb30u),
        (0x005197a8u, 0x004adb30u),
        (0x00519860u, 0x004adb30u),
        (0x00519918u, 0x004adb30u),
    ];

    /// <summary>현재 raw VT값을 대응표에서 직접 찾는다.</summary>
    public static uint OpenForVtable(uint vtable)
    {
        // 표에서 VT 주소가 같은 객체 메뉴의 열기 함수 주소를 찾는다.
        foreach (var slot in Slots)
            if (slot.Vtable == vtable) return slot.Open;
        throw new ArgumentOutOfRangeException(nameof(vtable), "현재 객체메뉴 VT 미등록");
    }
}
