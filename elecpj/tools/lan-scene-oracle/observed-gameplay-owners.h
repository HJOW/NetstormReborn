// 같은 Gameplay 하위 owner를 초기화/대여하지 않고 관측한다.
#pragma once
#include <string>
namespace netstorm::client { class ClientGameplayGlobals; } // 실제 Client 데이터 소유자 전방 선언이다.
namespace netstorm::observation { // 읽기 전용 도구의 별도 이름 공간이다.
std::string DumpObservedGameplayOwners(client::ClientGameplayGlobals& gameplay); // 현재 숫자 비트·owner 관계·문자열을 반환한다.
}
