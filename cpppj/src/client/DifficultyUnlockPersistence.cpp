// 공식 미션의 승패 섹션을 난이도 해금 계산과 기존 설정 저장에 연결한다.
#include "client/DifficultyUnlockPersistence.h"
#include "o/AiDifficulty.h"
#include "o/ConfigInterface.h"
#include "o/OriginalText.h"

namespace netstorm::client { // 미션 결과 저장 구현이다.
// 원본 결과 창이 실제 표시된 경우에만 새 해금 키를 설정한다.
bool RecordDifficultyMissionResult(o::ConfigInterface& config, DifficultyResultContext context, std::string_view section, bool shown) {
    if (!shown || !context.officialCampaign) return false;
    const auto name=o::AsciiLower(section);
    const auto result=(name=="failed" || name=="goodteamdead") ? o::DifficultyMissionResult::Defeat : name=="badteamdead" ? o::DifficultyMissionResult::Victory : o::DifficultyMissionResult::Other; // 팀 전멸 창이 개인 사망 창보다 먼저 열릴 수도 있다.
    const o::DifficultyUnlocks before{config.GetInt(o::kVeryEasyUnlockedKey)!=0,config.GetInt(o::kVeryHardUnlockedKey)!=0};
    const auto after=o::UpdateDifficultyUnlocks(before,context.mission,o::AiDifficultyFromValue(context.startingDifficulty),result,true);
    if (!before.veryEasy && after.veryEasy) config.SetInt(o::kVeryEasyUnlockedKey,1);
    if (!before.veryHard && after.veryHard) config.SetInt(o::kVeryHardUnlockedKey,1);
    return before.veryEasy!=after.veryEasy || before.veryHard!=after.veryHard;
}
// 두 설정을 비영 여부로 읽으며 기존 설정에 키를 새로 만들지 않는다.
o::DifficultyUnlocks ReadDifficultyUnlocks(o::ConfigInterface& config) {
    return {config.GetInt(o::kVeryEasyUnlockedKey)!=0,config.GetInt(o::kVeryHardUnlockedKey)!=0};
}
// 숨긴 양끝을 제외한 세 단계는 항상 선택할 수 있다.
bool DifficultyAvailable(o::AiDifficulty level, o::DifficultyUnlocks unlocks) {
    if (level==o::AiDifficulty::VeryEasy) return unlocks.veryEasy;
    if (level==o::AiDifficulty::VeryHard) return unlocks.veryHard;
    return level==o::AiDifficulty::Easy || level==o::AiDifficulty::Normal || level==o::AiDifficulty::Hard;
}
// 설정 이관과 Reset All 뒤 잠겨 있는 선택은 기본 난이도로 해석한다.
o::AiDifficulty AvailableDifficulty(o::AiDifficulty level, o::DifficultyUnlocks unlocks) {
    return DifficultyAvailable(level,unlocks) ? level : o::AiDifficulty::Normal;
}
// 기존 설정의 0과 미지 값을 바꾸지 않고 선택 불가능한 양끝만 보통으로 해석한다.
std::uint32_t AvailableDifficultyValue(std::uint32_t value, o::DifficultyUnlocks unlocks) {
    return DifficultyAvailable(o::AiDifficultyFromValue(value),unlocks) ? value : o::AiDifficultyToValue(o::AiDifficulty::Normal);
}
// 양끝 난이도의 표시 문구를 지원하는 여섯 언어로 제공한다.
std::string_view ExtremeDifficultyLabel(o::AiDifficulty level, std::uint32_t language) {
    const bool easy=level==o::AiDifficulty::VeryEasy;
    if (!easy && level!=o::AiDifficulty::VeryHard) return {};
    switch (language) {
    case 2: return easy ? "Très facile" : "Très difficile";
    case 3: return easy ? "Sehr leicht" : "Sehr schwer";
    case 4: return easy ? "Muy fácil" : "Muy difícil";
    case 5: return easy ? "とても易しい" : "とても難しい";
    case 7: return easy ? "아주 쉬움" : "아주 어려움";
    default: return easy ? "Very Easy" : "Very Hard";
    }
}
// Tell에는 정확한 단계 숫자 하나만 허용한다.
std::optional<o::AiDifficulty> ParseDifficultyTarget(std::string_view target) {
    const auto lower=o::AsciiLower(target);
    constexpr std::string_view prefix="patch1101.setdifficulty("; // 메인 메뉴가 생성하는 고정 명령 접두다.
    if (!lower.starts_with(prefix) || lower.size()!=prefix.size()+2 || lower.back()!=')') return std::nullopt;
    const auto digit=lower[prefix.size()];if (digit<'1' || digit>'5') return std::nullopt;
    return o::AiDifficultyFromValue(static_cast<std::uint32_t>(digit-'0'));
}
}
