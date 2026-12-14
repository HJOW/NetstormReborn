// 하나의 MCP 요청에서 실제 Session이 공개한 Core 조회의 사건 값을 관측한다.
#include "observed-session-event.h"
#include <stdexcept>
namespace netstorm::client { // 검사 프로세스의 요청별 관측만 소유한다.
namespace { // 요청 밖의 게임 호출은 기록하지 않는다.
thread_local bool active{},seen{}; // 현재 스레드의 요청 수명과 실제 조회 여부다.
thread_local const RawCampaignSession* owner{}; // 한 요청에서 서로 다른 Session 혼합을 거부한다.
thread_local std::uint32_t value{}; // 같은 Session 조회 시점의 실제 DWORD 사본이다.
}
void BeginObservedSessionEvent() {
    if(active) throw std::logic_error("Session 사건 관측 요청 중첩");
    active=true;seen=false;owner=nullptr;value=0;
}
void RecordObservedSessionEvent(const RawCampaignSession* session,std::uint32_t event) {
    if(!active) return;
    if(!session || (seen && (owner!=session || value!=event))) throw std::logic_error("같은 요청의 Session 사건 소유자 또는 값 변경");
    seen=true;owner=session;value=event;
}
void CancelObservedSessionEvent() noexcept { active=false;seen=false;owner=nullptr; } // 실패한 요청의 결과를 다음 요청에 넘기지 않는다.
std::string FinishObservedSessionEvent() {
    if(!active) throw std::logic_error("Session 사건 관측 요청 미시작");
    active=false;
    return seen ? "sessionEvent\t1\t"+std::to_string(value)+"\n" : "sessionEvent\t0\n";
}
}
