// 실제 원격 수입 패킷의 최초 할당 입력을 검사 실행본에서만 관측한다.
#pragma once
#include <cstdint>
#include <span>
namespace netstorm::client { // 제품 소유자와 분리된 읽기 관측이다.
void SetObservedIncomeAllocationFrame(std::uint32_t frame,std::uint32_t phase); // 기존 프레임의 위치만 보관한다.
void ReadObservedIncomeAllocation(std::span<std::uint8_t> bytes); // 실제 할당을 한 번 수행한 직후 입력을 기록한다.
}
