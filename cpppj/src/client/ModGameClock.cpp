// 모드 사건/tick만 보정하며 Native delta·동기화 패킷·RNG는 그대로 둔다.
#include "client/ModGameClock.h"
#include <algorithm>

namespace netstorm::client::modding { // JS shim의 기존 단조 시각 계약을 호스트 값 경계에서 지킨다.
double ModGameClock::Observe(double nativeSeconds){const auto nonnegative=std::max(0.0,nativeSeconds);if(nonnegative<published_)++held_;published_=std::max(published_,nonnegative);return published_;} // 뒤로 간 구간은 Native가 따라올 때까지 공개 시각을 진행하지 않는다.
void ModGameClock::Reset(){published_=0;held_=0;} // 실제 세션 교체 경계에서만 호출한다.
std::uint64_t ModGameClock::HeldObservations()const{return held_;} // 관측을 다시 실행하지 않는다.
} // namespace netstorm::client::modding
