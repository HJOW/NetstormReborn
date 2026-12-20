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
    const auto result=name=="failed" ? o::DifficultyMissionResult::Defeat : name=="badteamdead" ? o::DifficultyMissionResult::Victory : o::DifficultyMissionResult::Other;
    const o::DifficultyUnlocks before{config.GetInt(o::kVeryEasyUnlockedKey)!=0,config.GetInt(o::kVeryHardUnlockedKey)!=0};
    const auto after=o::UpdateDifficultyUnlocks(before,context.mission,o::AiDifficultyFromValue(context.startingDifficulty),result,true);
    if (!before.veryEasy && after.veryEasy) config.SetInt(o::kVeryEasyUnlockedKey,1);
    if (!before.veryHard && after.veryHard) config.SetInt(o::kVeryHardUnlockedKey,1);
    return before.veryEasy!=after.veryEasy || before.veryHard!=after.veryHard;
}
}
