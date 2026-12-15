// EL-9-03 후보: 초기화나 월드 대여 없이 현재 SID 풀과 공간 물리만 읽는다.
#pragma once
#include <cstdint>
#include <span>
#include <string>
namespace netstorm::o { class SidPool; class SquidHash; } // 현재 객체는 실제 Client가 소유한다.
namespace netstorm::observation { // 검사용 순수 관측 범위다.
std::string DumpObservedSurfaceSpatial(const o::SidPool& pool,const o::SquidHash& hash,std::span<const std::uint8_t> spots); // 모든 실제 물리와 장부를 출력한다.
}
