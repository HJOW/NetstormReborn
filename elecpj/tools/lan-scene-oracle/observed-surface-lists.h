// 실제 정적 SID 목록과 섬 기록을 월드 대여 없이 관측한다.
#pragma once
#include <cstdint>
#include <span>
#include <string>
namespace netstorm::o { struct RawStateSidLists; } // Client가 소유한 장기 목록이다.
namespace netstorm::observation { // 읽기 전용 관측 선언의 이름 범위다.
// 여덟 목록의 전체 물리·등록표와 3204BYTE 섬 원문을 읽는다.
std::string DumpObservedSurfaceLists(const o::RawStateSidLists& lists,std::span<const std::uint8_t> islands);
}
