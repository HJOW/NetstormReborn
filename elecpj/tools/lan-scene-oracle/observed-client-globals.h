// 현재 Client의 지형 캐시·SP 물리 저장소를 초기화 없이 읽는 검사 API다.
#pragma once
#include <string>
namespace netstorm::client { class Client; } // 제품 Client 선언만 빌린다.
namespace netstorm::observation { // 제품과 분리한 관측 실행본 전용 범위다.
// 공개 접근자만 읽어 판번호1 TSV를 반환한다. 시각·난수·Get/Initialize는 호출하지 않는다.
std::string DumpClientGlobals(const client::Client& client);
}
