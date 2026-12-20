// 공식 캠페인의 확정 승패를 기존 설정의 난이도 해금 상태에 반영한다.
#pragma once
#include <cstdint>
#include <string_view>

namespace netstorm::o { class ConfigInterface; } // 현재 Client가 소유한 설정 인터페이스를 빌린다.
namespace netstorm::client { // 미션 결과와 사용자 설정을 연결한다.
// 결과를 낸 미션의 시작 시점 난이도와 공식 캠페인 여부다.
struct DifficultyResultContext {
    std::string_view mission; // 실제 미션 식별자다.
    std::uint32_t startingDifficulty{}; // 미션 생성 때 고정한 options.cfg 난이도 값이다.
    bool officialCampaign{}; // 데모·편집·스커미시·LAN·사용자 작업본이 아닌 공식 캠페인이다.
};
// 실제 결과 창이 생성된 경우에만 해금 설정을 누적한다. 설정이 바뀌면 true를 돌려준다.
bool RecordDifficultyMissionResult(o::ConfigInterface& config, DifficultyResultContext context, std::string_view section, bool shown);
}
