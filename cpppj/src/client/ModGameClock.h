// Native LAN 시계의 합법적인 역행을 MOD 공개 시각과 분리한다.
#pragma once
#include <cstdint>

namespace netstorm::client::modding { // 실제 게임 시계를 수정하는 참조/장치는 받지 않는다.
// 한 로컬 MOD 세션 안에서 최대 관측 게임 시각만 공개한다.
class ModGameClock {
public:
    double Observe(double nativeSeconds); // Native 값 사본만 읽고 역행 동안 마지막 공개 시각을 유지한다.
    void Reset(); // 다른 실제 World의 새 세션은 이전 시각을 물려받지 않는다.
    std::uint64_t HeldObservations() const; // Native 시각을 덮지 않고 공개 시각을 유지한 관측 수의 순수 진단이다.
private:
    double published_=0; // 기존 비음수 공개 규칙과 세션 내 단조성을 함께 유지한다.
    std::uint64_t held_=0; // 역행 보정을 실제로 적용한 관측만 세며 보고 조회는 늘리지 않는다.
};
} // namespace netstorm::client::modding
