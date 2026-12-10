// 실제 게임 지갑을 변경하지 않고 모드 공개 사본의 정수 SP만 정규화한다.
#pragma once
#include "client/ModInputBoundary.h"
#include <cmath>
#include <cstdint>

namespace netstorm::client::modding { // 공개 API의 값 변환만 담당하고 Session/난수를 빌리지 않는다.
// 유한 SP는 음수를0, 상한 초과를UINT32_MAX로 제한하고 소수를 버린다. 비유한 값은 내부 오류로 남긴다.
inline std::uint32_t PublicModStormPower(double value) {
    if (!std::isfinite(value)) throw ModBoundaryError("실제 Player SP의 비유한 값 오류");
    if (value<=0) return 0;
    if (value>=static_cast<double>(0xffffffffU)) return 0xffffffffU;
    return static_cast<std::uint32_t>(std::trunc(value));
}
} // namespace netstorm::client::modding
