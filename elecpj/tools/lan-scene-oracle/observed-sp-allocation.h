// 검사 실행본에서 최초 SP 할당 입력과 초기화 직후 물리 상태를 보존한다.
#pragma once
#include <cstdint>
#include <span>
namespace netstorm::client { // 제품 소유자를 바꾸지 않는 관측 진입점이다.
class ClientSpGlobals;
void ReadObservedSpAllocation(std::span<std::uint8_t> bytes); // 원래 할당을 한 번 실행하고 반환 입력을 기록한다.
void RecordObservedSpInitial(const ClientSpGlobals& globals); // 같은 실제 저장소를 초기화 직후 읽기만 한다.
}
