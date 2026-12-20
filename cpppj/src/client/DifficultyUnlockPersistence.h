// 공식 캠페인의 확정 승패를 기존 설정의 난이도 해금 상태에 반영한다.
#pragma once
#include "o/AiDifficulty.h"
#include <cstdint>
#include <optional>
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
// 현재 설정의 두 해금 키를 읽는다. 키가 없으면 잠긴 상태다.
o::DifficultyUnlocks ReadDifficultyUnlocks(o::ConfigInterface& config);
// 양끝 단계는 해당 해금 상태에서만 선택할 수 있다.
bool DifficultyAvailable(o::AiDifficulty level, o::DifficultyUnlocks unlocks);
// 잠긴 양끝의 오래된 저장값은 보통으로 대체한다.
o::AiDifficulty AvailableDifficulty(o::AiDifficulty level, o::DifficultyUnlocks unlocks);
// 보통으로 해석되는 기존 0/범위 밖 값은 유지하고 잠긴 양끝 값만 보통 저장값 2로 대체한다.
std::uint32_t AvailableDifficultyValue(std::uint32_t value, o::DifficultyUnlocks unlocks);
// 현재 언어의 양끝 난이도 표시 문구다. 양끝 외에는 빈 문자열이다.
std::string_view ExtremeDifficultyLabel(o::AiDifficulty level, std::uint32_t language);
// 메인 메뉴의 유효한 난이도 Tell 대상만 해석한다. 잘못된 형식이나 값은 빈 결과다.
std::optional<o::AiDifficulty> ParseDifficultyTarget(std::string_view target);
}
