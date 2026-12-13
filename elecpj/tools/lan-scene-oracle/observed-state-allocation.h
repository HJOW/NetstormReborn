// 빈 State의 실제 현재 할당 입력을 원문이 초기화하기 전에 읽는 검사 전용 장치다.
#pragma once
#include <cstdint>
#include <span>
namespace netstorm::client { // 제품 파일은 바꾸지 않고 검사 사본에서만 연결한다.
void SetObservedStateAllocationFrame(std::uint32_t frame,std::uint32_t phase); // 시각을 읽지 않고 실제 프레임 위치만 공유한다.
void ReadObservedStateAllocation(std::span<std::uint8_t> bytes,std::uint32_t site,std::uint32_t slot); // 실제 할당 한 번의 입력과 호출 위치를 기록한다.
}
