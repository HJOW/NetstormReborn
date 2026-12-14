// 검사 실행본에서 첫 타이틀 종료 뒤부터 첫 입력 경계까지만 실제 시각 호출자를 읽는다.
#pragma once
#include <cstdint>
namespace netstorm::client { // 게임 시계·상태를 쓰지 않는 선택적 진단 경계다.
void BeginObservedTitleCallers(); // 실제 RunTitleBitmaps 정상 반환 뒤 관측을 연다.
void EndObservedTitleCallers(); // 같은 프레임의 입력 직전 관측을 닫는다.
void ObserveClientCallersBoundary(std::uint32_t state,std::uint32_t phase,std::uint64_t frame,bool deadlinesDue); // 선택 상태/프레임 또는 실제 두 기한이 도달한 경계의 호출자를 읽는다.
void RecordObservedTitleCaller(std::uint32_t kind,std::uint32_t value,std::uint64_t offset); // 실제 반환값과 기록 위치·호출 스택만 쓴다.
}
