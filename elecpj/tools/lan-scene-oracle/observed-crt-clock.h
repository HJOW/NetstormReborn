// 실제 CRT clock 반환을 게임 시각과 독립 관측하는 검사 전용 경계다.
#pragma once
#include <cstdint>
#include <ctime>
namespace netstorm::client { // 제품 API를 바꾸지 않고 검사 사본에서만 연결한다.
void SetObservedCrtClockFrame(std::uint32_t frame,std::uint32_t phase); // 같은 실제 캡처 위치를 시각 조회 없이 빌린다.
std::clock_t ReadObservedCrtClock(); // 실제 std::clock 한 번과 그 반환값만 기록한다.
}
