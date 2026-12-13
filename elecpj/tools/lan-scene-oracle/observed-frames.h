// 검사 실행본만 사용하는 실제 주루프 프레임의 읽기 관측이다.
#pragma once
#include <cstdint>
namespace netstorm::client { // 제품 Client 소유권을 가져오지 않고 현재 호출 동안만 빌린다.
class Client; // 읽을 실제 장기 Client다.
void RecordObservedClientFrame(const Client& client,std::uint32_t phase); //0은 Capture 직후,2는 beforeInput/MCP 직전,1은 게임/표시 뒤 afterFrame 직전이다.
}
