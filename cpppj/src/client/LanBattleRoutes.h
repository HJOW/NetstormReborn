// Native Player 주소와 별개로 로비에서 합의한 실제 subscriber의 광고 listen 포트를 보존한다.
#pragma once
#include <cstdint>
#include <optional>
#include <span>
#include <utility>
#include <vector>

namespace netstorm::client { // 게임 소켓/설정/Native 저장 형식을 소유하거나 변경하지 않는다.
// 한 실제 참가자의 불변 경로 목록 항목이며 주소는 기존 Native 후보 선택에 맡긴다.
struct LanBattleRoute {
    std::uint32_t subscriber; // 0이 아닌 실제 Fort subscriber ID다.
    std::uint16_t port; // 1~65535 범위를 검증한 참가자의 광고 listen 포트다.
};
// 현재 전투의 광고 포트만 값 사본으로 소유하며 MOD 활성 여부와 무관하게 사용한다.
class LanBattleRoutes final {
public:
    explicit LanBattleRoutes(std::span<const std::pair<std::uint32_t,std::uint32_t>> entries); // 넓은 입력 포트를 검증한 뒤 ID 오름차순의 독립 사본을 만든다.
    std::optional<std::uint16_t> Find(std::uint32_t subscriber) const; // 목록에 없는 기존 ID는 추정하지 않고 빈 값을 반환한다.
    std::uint32_t Resolve(std::uint32_t subscriber,std::uint32_t nativePort) const; // 경로가 없으면 원문의 포트 DWORD를 모든 비트 그대로 보존한다.
    std::span<const LanBattleRoute> Entries() const; // 불변 목록의 읽기 전용 뷰이며 owner보다 오래 보유하지 않는다.
private:
    const std::vector<LanBattleRoute> entries_; // 중복/0/범위를 검증한 최대8개 값이며 생성 이후 교체하지 않는다.
};
} // namespace netstorm::client
