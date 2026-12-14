// 요청별 Session 사건 관측의 소유자·예외 복구를 게임 없이 검사한다.
#include "observed-session-event.h"
#include <stdexcept>
#include <string>
using namespace netstorm::client; // 검사 실행본의 관측 함수만 부른다.
// 같은 요청·빈 요청·불일치 및 재사용을 확인한다.
int main() {
    const auto* first=reinterpret_cast<const RawCampaignSession*>(1); // 역참조하지 않는 독립 소유자 토큰이다.
    const auto* second=reinterpret_cast<const RawCampaignSession*>(2); // 서로 다른 소유자 거부를 확인한다.
    RecordObservedSessionEvent(first,9); // 요청 밖 관측은 다음 결과에 섞이지 않는다.
    BeginObservedSessionEvent(); if(FinishObservedSessionEvent()!="sessionEvent\t0\n") return 1;
    BeginObservedSessionEvent(); RecordObservedSessionEvent(first,0x02000039); RecordObservedSessionEvent(first,0x02000039);
    if(FinishObservedSessionEvent()!="sessionEvent\t1\t33554489\n") return 2;
    BeginObservedSessionEvent(); RecordObservedSessionEvent(first,1);
    try { RecordObservedSessionEvent(second,1); return 3; } catch(const std::logic_error&) { CancelObservedSessionEvent(); }
    BeginObservedSessionEvent(); RecordObservedSessionEvent(first,1);
    try { RecordObservedSessionEvent(first,2); return 4; } catch(const std::logic_error&) { CancelObservedSessionEvent(); }
    BeginObservedSessionEvent(); if(FinishObservedSessionEvent()!="sessionEvent\t0\n") return 5;
    return 0;
}
