// 같은 검사 요청에서 실제 게임 보조 전역을 읽기 위한 관측 API다.
#pragma once
#include <string>
namespace netstorm::o { class RawGameAuxState; } // 실제 장기 소유자의 선언만 빌린다.
namespace netstorm::observation { // 제품 게임 상태를 보관하지 않는 검사 범위다.
std::string DumpObservedGameAux(o::RawGameAuxState& aux); // 현재 필드 비트만 읽고 게임 효과를 실행하지 않는다.
std::string DumpObservedGameAuxArrays(o::RawGameAuxState& aux); // 같은 장기 배열의 현재 원소를 읽는다.
std::string DumpObservedGameAuxWire(o::RawGameAuxState& aux); // 같은 장기 송신 헤더와 전체 버퍼를 읽는다.
}
