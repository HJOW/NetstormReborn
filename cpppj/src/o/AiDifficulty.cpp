// 난이도 배율의 구현이다. AI 설정의 정확한 위치는 원문 AI 설정 파서(004c2f30대)가 쓰는 오프셋을 따른다.
#include "o/AiDifficulty.h"
#include "o/OriginalText.h" // 공식 미션 식별자의 ASCII 대소문자를 무시한다.
#include <algorithm>
#include <array>
#include <bit>
#include <cmath>
#include <cstring>
#include <limits>
#include <stdexcept>

namespace netstorm::o { // 난이도 계산의 구현이다.
namespace { // 이 파일에서만 쓰는 오프셋과 작은 접근자다.
// AI 설정(600BYTE)의 float 주기 필드 오프셋이다. ai%sBridgeDrawRate/StuffRefreshRate/TimeBetweenMoves에 해당한다.
constexpr std::array<std::size_t, 3> kCycleOffsets{0x220, 0x224, 0x228};
// AI 설정의 채취 유닛 수(ai%sCollectors, signed long) 오프셋이다.
constexpr std::size_t kCollectorsOffset = 0x234;
// AI 설정의 시작 자금(ai%sStartMoney, signed DWORD) 위치다.
constexpr std::size_t kStartMoneyOffset = 0x22c;
// AI 설정의 강제 적 소유자(ai%sEnemy, signed long) 오프셋이다.
constexpr std::size_t kForcedEnemyOffset = 0x240;
// 설정 전체 크기이며 RawMissionAiSettings::kSize와 같다.
constexpr std::size_t kSettingsBytes = 600;
// 지정 위치의 DWORD를 little endian으로 읽는다.
std::uint32_t ReadDword(std::span<const std::uint8_t> bytes, std::size_t offset) {
    std::uint32_t value{};
    std::memcpy(&value, bytes.data() + offset, sizeof value); // 호스트도 little endian이므로 그대로 복사한다.
    return value;
}
// 지정 위치에 DWORD를 쓴다.
void WriteDword(std::span<std::uint8_t> bytes, std::size_t offset, std::uint32_t value) {
    std::memcpy(bytes.data() + offset, &value, sizeof value);
}
}
// 기존 1~3의 의미를 보존하고 새 양끝은 4/5에 배정한다. 0과 모르는 값은 보통이다.
AiDifficulty AiDifficultyFromValue(std::uint32_t value) {
    if (value == static_cast<std::uint32_t>(AiDifficulty::Easy)) return AiDifficulty::Easy;
    if (value == static_cast<std::uint32_t>(AiDifficulty::Hard)) return AiDifficulty::Hard;
    if (value == static_cast<std::uint32_t>(AiDifficulty::VeryEasy)) return AiDifficulty::VeryEasy;
    if (value == static_cast<std::uint32_t>(AiDifficulty::VeryHard)) return AiDifficulty::VeryHard;
    return AiDifficulty::Normal;
}
// 보통과 어려움은 1이다.
float AiCycleFactor(AiDifficulty level) { return level == AiDifficulty::VeryEasy ? kVeryEasyCycleFactor : level == AiDifficulty::Easy ? kEasyCycleFactor : level == AiDifficulty::VeryHard ? kVeryHardCycleFactor : 1.0F; }
// 열거값 그대로가 저장값이다.
std::uint32_t AiDifficultyToValue(AiDifficulty level) { return static_cast<std::uint32_t>(level); }
// 미션의 기본 간헐천 용량을 난이도에 맞추고 별도로 지정된 원본 옵션은 보존한다.
std::int32_t DifficultyGeyserCapacity(std::int32_t original, AiDifficulty level, bool mission) {
    if (!mission || original != 3000) return original;
    if (level == AiDifficulty::VeryEasy) return 4000;
    if (level == AiDifficulty::Hard || level == AiDifficulty::VeryHard) return 2000;
    return original;
}
// 메인 난이도에서 플레이어와 동맹의 시작 가산액을 고른다.
std::int32_t FriendlyDifficultyStartBonus(AiDifficulty level) {
    return level == AiDifficulty::VeryEasy ? 2000 : level == AiDifficulty::Easy ? 1000 : 0;
}
// 적 자금 계산과 같은 포화 규칙을 아군의 양수 시작 보너스에도 사용한다.
void AddFriendlyDifficultyStartMoney(std::span<std::uint8_t> settings, AiDifficulty level) {
    AddEnemyDifficultyStartMoney(settings, level == AiDifficulty::VeryEasy ? AiDifficulty::VeryHard : level == AiDifficulty::Easy ? AiDifficulty::Hard : AiDifficulty::Normal);
}
// 미션에 지정된 시작 자금에 적 난이도의 가산액을 더한다.
void AddEnemyDifficultyStartMoney(std::span<std::uint8_t> settings, AiDifficulty level) {
    if (settings.size() != kSettingsBytes) throw std::invalid_argument("AI 시작 자금: 설정은 600바이트여야 한다");
    const std::int64_t bonus = level == AiDifficulty::Hard ? 1000 : level == AiDifficulty::VeryHard ? 2000 : 0;
    if (!bonus) return;
    const auto current = std::bit_cast<std::int32_t>(ReadDword(settings, kStartMoneyOffset));
    const auto total = std::min<std::int64_t>(static_cast<std::int64_t>(current) + bonus, std::numeric_limits<std::int32_t>::max());
    WriteDword(settings, kStartMoneyOffset, std::bit_cast<std::uint32_t>(static_cast<std::int32_t>(total)));
}
// 적 AI의 채취 수를 어려움에서 하나, 아주 어려움에서 둘 늘리고 다른 설정은 유지한다.
void AddEnemyDifficultyCollector(std::span<std::uint8_t> settings, AiDifficulty level) {
    if (settings.size() != kSettingsBytes) throw std::invalid_argument("AI 채취 유닛: 설정은 600바이트여야 한다");
    if (level != AiDifficulty::Hard && level != AiDifficulty::VeryHard) return;
    const auto count = std::bit_cast<std::int32_t>(ReadDword(settings, kCollectorsOffset));
    const std::int64_t bonus = level == AiDifficulty::VeryHard ? 2 : 1; // 정수 상한 직전에서도 덧셈을 넓은 정수로 계산한다.
    if (count >= 0) {
        const auto total = std::min<std::int64_t>(static_cast<std::int64_t>(count) + bonus, std::numeric_limits<std::int32_t>::max());
        WriteDword(settings, kCollectorsOffset, std::bit_cast<std::uint32_t>(static_cast<std::int32_t>(total)));
    }
}
// 공식 캠페인에서 지정된 난이도의 확정 승패만 양끝 해금에 반영한다.
DifficultyUnlocks UpdateDifficultyUnlocks(DifficultyUnlocks current, std::string_view mission, AiDifficulty level, DifficultyMissionResult result, bool campaign) {
    if (!campaign) return current;
    const auto name = AsciiLower(mission);
    if (result == DifficultyMissionResult::Victory && name == "finalconfrontation" && (level == AiDifficulty::Normal || level == AiDifficulty::Hard)) current.veryHard = true;
    if (result == DifficultyMissionResult::Defeat && (name == "thewarbegins" || name == "masterofwhirligigs" || name == "savetheisland") && (level == AiDifficulty::Easy || level == AiDifficulty::Normal)) current.veryEasy = true;
    return current;
}
// 강제 적 번호가 1..8 밖이거나 자기 자신이면 0으로 정리한다. 0은 원래 "자동 선택"이라 그대로 둔다.
std::vector<std::uint8_t> SanitizeAiForcedEnemy(std::span<const std::uint8_t> settings, std::uint32_t owner) {
    if (settings.size() != kSettingsBytes) throw std::invalid_argument("AI 설정은 600바이트여야 한다");
    const auto forced = ReadDword(settings, kForcedEnemyOffset);
    if (forced == 0 || (forced <= 8 && forced != owner)) return {}; // 정상이거나 자동 선택이면 바꾸지 않는다.
    std::vector<std::uint8_t> result(settings.begin(), settings.end());
    WriteDword(result, kForcedEnemyOffset, 0);
    return result;
}
// 주기 필드 세 개와 채취 유닛 수에 난이도를 적용한다.
std::vector<std::uint8_t> ApplyAiDifficulty(std::span<const std::uint8_t> settings, AiDifficulty level) {
    if (settings.size() != kSettingsBytes) throw std::invalid_argument("AI 난이도: 설정은 600바이트여야 한다");
    std::vector<std::uint8_t> result(settings.begin(), settings.end());
    if (level == AiDifficulty::Normal || level == AiDifficulty::Hard) return result; // 두 단계의 AI 설정은 원본 그대로다.
    const float factor = AiCycleFactor(level);
    // 세 주기 필드를 차례로 곱한다. 0 이하/비유한 값(예: 다리 주기 0)은 배율로 바꿀 수 없어 그대로 둔다.
    for (const auto offset : kCycleOffsets) {
        const float value = std::bit_cast<float>(ReadDword(result, offset));
        if (std::isfinite(value) && value > 0.0F) WriteDword(result, offset, std::bit_cast<std::uint32_t>(value * factor));
    }
    if (level == AiDifficulty::Easy || level == AiDifficulty::VeryEasy) { // 정상 수량은 0에서도 최소 한 개를 보장한다.
        const auto collectors = std::bit_cast<std::int32_t>(ReadDword(result, kCollectorsOffset));
        if (collectors >= 0) {
            const auto reduced = level == AiDifficulty::Easy ? static_cast<std::int32_t>(static_cast<std::int64_t>(collectors) * 2 / 3) : collectors / 2;
            WriteDword(result, kCollectorsOffset, std::bit_cast<std::uint32_t>(std::max<std::int32_t>(1, reduced)));
        }
    }
    return result;
}
}
