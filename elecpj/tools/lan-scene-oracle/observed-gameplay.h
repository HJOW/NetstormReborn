// 같은 요청의 실제 Gameplay 원시 물리를 읽는 검사 전용 선언이다.
#pragma once
#include <string>
namespace netstorm::client { class ClientGameplayGlobals; } // 실제 장기 소유자는 호출자가 빌린다.
namespace netstorm::observation { // 게임 상태에 쓰지 않는 관측 범위다.
std::string DumpObservedGameplay(client::ClientGameplayGlobals& gameplay); // 초기화·난수·시각 없이 현재 비트를 TSV로 반환한다.
}
