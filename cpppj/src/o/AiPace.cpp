// 인공지능별 행동 속도 계산의 구현이다.
#include "o/AiPace.h"
#include <algorithm>
#include <cmath>

namespace netstorm::o { // 행동 속도 계산의 함수 본문이 있다.
// 이전 인공지능의 기록이 새 인공지능에 남지 않게 모두 비운다.
void AiPace::Reset(double factor) { factor_ = std::isfinite(factor) && factor > 0.0 ? factor : 1.0; building_ = supply_ = -1.0; rested_ = 0.0; walks_.clear(); }
// 현재 배율을 돌려준다.
double AiPace::Factor() const { return factor_; }
// 배율이 1이면 원본 상수와 비트까지 같다.
double AiPace::Wait(double seconds) const { return seconds * factor_; }
// 느린 난이도는 같은 탐색을 더 여러 프레임에 나눠 한다.
std::int32_t AiPace::Budget(std::int32_t cells) const { return std::max<std::int32_t>(1, static_cast<std::int32_t>(static_cast<double>(cells) / factor_)); }
// 마지막 배치만 기억한다.
void AiPace::PlaceBuilding(double now) { building_ = now; }
// 마지막 배치만 기억한다.
void AiPace::PlaceSupply(double now) { supply_ = now; }
// 배율이 1 이하이거나 이 인공지능이 배치한 기록이 없으면 원본처럼 0을 돌려준다.
double AiPace::Finish(double& placed, double now) const {
    const double started = placed; placed = -1.0;
    if (factor_ <= 1.0 || started < 0.0 || now < started) return 0.0;
    return now + (now - started) * (factor_ - 1.0);
}
// 신전·워크샾의 배치 기록을 쓴다.
double AiPace::FinishBuilding(double now) { return rested_ = Finish(building_, now); }
// 쉴 시각이 정해지지 않았으면 0이라 늘 지난 시각이다.
bool AiPace::Resting(double now) const { return now < rested_; }
// 에너지 시설의 배치 기록을 쓴다.
double AiPace::FinishSupply(double now) { return Finish(supply_, now); }
// 이동의 시작과 끝은 명령 경로마다 적지 않고 호출될 때 본 상태로 안다.
bool AiPace::UnitReady(std::uint32_t unit, bool moving, double now) {
    if (factor_ <= 1.0) return true;
    auto& walk = walks_[unit];
    if (moving) { if (!walk.moving) walk.started = now; walk.moving = true; walk.seen = now; return true; }
    if (walk.moving) { walk.moving = false; walk.ready = walk.seen + (walk.seen - walk.started) * (factor_ - 1.0); }
    return now >= walk.ready;
}
}
