// 현재 Client 상태·연결 활동·난수 보조 전역을 새 장치 호출 없이 관측한다.
#pragma once
#include <string>
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다.
namespace netstorm::client { class ClientLocalStateGlobals; class ClientConnectionActivityGlobals; class ClientRandomGlobals; }
namespace netstorm::observation { // 실제 장기 소유자를 빌리는 검사 전용 범위다.
std::string DumpObservedLocalState(client::ClientLocalStateGlobals& local,client::ClientConnectionActivityGlobals& activity,client::ClientRandomGlobals& random); // 실제 물리와 Zone 관계를 TSV로 쓴다.
}
