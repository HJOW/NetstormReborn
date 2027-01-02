// 보호 10.78 생성자 VT의 객체 메뉴 작성/열기 주소를 직접 대조한다.
namespace Netstorm.Client.Input;

// 원문 생성자 VT와 서로 다른 두 가상 슬롯을 한 조회 결과로 보관한다.
public readonly record struct WorldObjectMenuSlot(uint Vtable, uint Populate, uint Open);

/// <summary>보호 PE 생성자 VT의 실제 populate(+a8)/open(+ac) 쌍을 조회한다. 타입 이름으로 메뉴 종류를 추정하지 않는다.</summary>
/// <remarks>사용법은 월드 우클릭 Pick 뒤 객체 메뉴 열기에서 현재 슬롯 VT를 분배한다. 근거: cpppj src/client/ObjectMenuSlots.inc(83행)·src/client/RawObjectMenuSlots.cpp 10행의 직접 대조다. 2026-12-14 R6-G5c2a에서 추가했다.</remarks>
public static class RawWorldObjectMenuSlots
{
    /// <summary>원문 VT와 populate(+a8)/open(+ac) 대응표다. 호스트 함수 포인터가 아니다.</summary>
    private static readonly WorldObjectMenuSlot[] Slots =
    [
        new(0x00501dd0u, 0x004b1270u, 0x004adb30u),
        new(0x00501ea0u, 0x0041c210u, 0x004adb30u),
        new(0x00502370u, 0x00420b30u, 0x0041e660u),
        new(0x00502448u, 0x00420b30u, 0x0041e660u),
        new(0x00502510u, 0x00420b30u, 0x0041e660u),
        new(0x005025d8u, 0x00420b30u, 0x0041e660u),
        new(0x005026a0u, 0x00420b30u, 0x0041e660u),
        new(0x00502778u, 0x00420b30u, 0x0041e660u),
        new(0x00502840u, 0x00420b30u, 0x0041e660u),
        new(0x00502908u, 0x00420b30u, 0x0041e660u),
        new(0x005029d0u, 0x00420b30u, 0x0041e660u),
        new(0x00502aa8u, 0x00420b30u, 0x0041e660u),
        new(0x00502b70u, 0x00420b30u, 0x0041e660u),
        new(0x00502c38u, 0x004b1270u, 0x004adb30u),
        new(0x00502cf0u, 0x004b1270u, 0x004adb30u),
        new(0x00502db0u, 0x004b1270u, 0x004adb30u),
        new(0x00502e68u, 0x00420b30u, 0x0041e660u),
        new(0x00502f30u, 0x00420b30u, 0x0041e660u),
        new(0x00502ff8u, 0x00420b30u, 0x0041e660u),
        new(0x005030c0u, 0x00420b30u, 0x0041e660u),
        new(0x00503188u, 0x00420b30u, 0x0041e660u),
        new(0x00503360u, 0x004b1270u, 0x004adb30u),
        new(0x005034c8u, 0x00422000u, 0x004adb30u),
        new(0x00503d80u, 0x004288f0u, 0x004268c0u),
        new(0x00503e50u, 0x004288f0u, 0x004268c0u),
        new(0x00503f20u, 0x004288f0u, 0x004268c0u),
        new(0x00503ff0u, 0x004288f0u, 0x004268c0u),
        new(0x005040c0u, 0x004288f0u, 0x004268c0u),
        new(0x00504198u, 0x004288f0u, 0x004268c0u),
        new(0x00506d98u, 0x004b1270u, 0x004adb30u),
        new(0x00506e50u, 0x004b1270u, 0x004adb30u),
        new(0x00506f08u, 0x004b1270u, 0x004adb30u),
        new(0x005070c0u, 0x004b1270u, 0x004adb30u),
        new(0x005075d8u, 0x004b1270u, 0x004adb30u),
        new(0x005076b8u, 0x0044cbd0u, 0x004adb30u),
        new(0x00507770u, 0x004b1270u, 0x004adb30u),
        new(0x00507950u, 0x0044cbd0u, 0x004adb30u),
        new(0x00508cc8u, 0x004b1270u, 0x004adb30u),
        new(0x00509148u, 0x00454c00u, 0x004754b0u),
        new(0x00509210u, 0x00454c00u, 0x004754b0u),
        new(0x005092d0u, 0x004b1270u, 0x004adb30u),
        new(0x00509388u, 0x004b1270u, 0x004adb30u),
        new(0x00509470u, 0x0044cbd0u, 0x004adb30u),
        new(0x005096a0u, 0x004b1270u, 0x004adb30u),
        new(0x00509758u, 0x004b1270u, 0x004adb30u),
        new(0x00509810u, 0x004b1270u, 0x004adb30u),
        new(0x00509930u, 0x0044cbd0u, 0x004adb30u),
        new(0x005099e8u, 0x0044cbd0u, 0x004adb30u),
        new(0x00509aa0u, 0x0044cbd0u, 0x004adb30u),
        new(0x00509b98u, 0x004b1270u, 0x004adb30u),
        new(0x0050a050u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050a1e8u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050a388u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050a748u, 0x00462390u, 0x004adb30u),
        new(0x0050a820u, 0x00462550u, 0x004adb30u),
        new(0x0050a8e8u, 0x00462550u, 0x004adb30u),
        new(0x0050b570u, 0x004b1270u, 0x004adb30u),
        new(0x0050b6e8u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050b7c0u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050b888u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050b9b8u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050bad0u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050c3b0u, 0x004b1270u, 0x004adb30u),
        new(0x0050c9f0u, 0x004b1270u, 0x004789b0u),
        new(0x0050cc08u, 0x004b1270u, 0x00479390u),
        new(0x0050da88u, 0x00485600u, 0x004adb30u),
        new(0x0050db78u, 0x004b1270u, 0x004adb30u),
        new(0x0050dc30u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050e568u, 0x004288f0u, 0x004268c0u),
        new(0x0050e668u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050e738u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050e888u, 0x0048eca0u, 0x004adb30u),
        new(0x0050e940u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050ea08u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050ead0u, 0x0044cbd0u, 0x004adb30u),
        new(0x0050eb98u, 0x004b1270u, 0x004adb30u),
        new(0x0050ee08u, 0x004b1270u, 0x004adb30u),
        new(0x0050f210u, 0x00494870u, 0x00492080u),
        new(0x0050f540u, 0x004b1270u, 0x004adb30u),
        new(0x005196f0u, 0x004dcca0u, 0x004adb30u),
        new(0x005197a8u, 0x004dcca0u, 0x004adb30u),
        new(0x00519860u, 0x004dcca0u, 0x004adb30u),
        new(0x00519918u, 0x004dcca0u, 0x004adb30u),
    ];

    /// <summary>현재 raw VT값을 대응표에서 직접 찾는다. 지원 목록 밖은 임의 base 메뉴로 바꾸지 않고 거부한다.</summary>
    public static WorldObjectMenuSlot ForVtable(uint vtable)
    {
        // 표에서 VT 주소가 같은 객체 메뉴 항목을 찾는다.
        foreach (var slot in Slots)
            if (slot.Vtable == vtable) return slot;
        throw new ArgumentOutOfRangeException(nameof(vtable), "현재 객체메뉴 VT 미등록");
    }
}
