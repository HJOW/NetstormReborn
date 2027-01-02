// 11차 난이도 조절: 적 인공지능 설정(600BYTE)에 다섯 단계 배율을 적용하는 순수 계산이다.
// 원본 10.78에는 난이도 개념이 없으므로 보통(기본)은 설정을 한 비트도 바꾸지 않는다.
#pragma once
#include <cstdint>
#include <span>
#include <string_view>
#include <vector>

namespace netstorm::o { // 게임 규칙 계산만 두며 UI·설정 파일·Session에 의존하지 않는다.
// 난이도 단계다. 값은 설정 파일(options.cfg)의 difficulty 값과 같고, 값이 없거나 범위 밖이면 보통이다(11차).
enum class AiDifficulty : std::uint32_t {
    Easy = 1,   // 쉬움: 주기 2배, 채취 유닛 수 2/3이다.
    Normal = 2, // 보통(기본값): 원본과 동일하다.
    Hard = 3,   // 어려움: AI 주기와 채취 유닛 수는 보통과 같다.
    VeryEasy = 4, // 아주 쉬움: 주기 4배, 채취 유닛 수 절반이다.
    VeryHard = 5  // 아주 어려움: 주기가 절반이다.
};
// 설정 파일에 저장하는 난이도 키 이름이다(옵션 메뉴와 Skirmish 화면이 공유한다).
inline constexpr std::string_view kDifficultyConfigKey = "difficulty";
// 두 숨김 난이도의 영구 해금 여부를 저장하는 설정 키다.
inline constexpr std::string_view kVeryEasyUnlockedKey = "difficultyVeryEasyUnlocked";
inline constexpr std::string_view kVeryHardUnlockedKey = "difficultyVeryHardUnlocked";
// 쉬움에서 주기에 곱하는 배율(느려짐)이다.
inline constexpr float kEasyCycleFactor = 2.0F;
// 아주 쉬움에서 주기에 곱하는 배율이다.
inline constexpr float kVeryEasyCycleFactor = 4.0F;
// 아주 어려움에서 주기에 곱하는 배율이다.
inline constexpr float kVeryHardCycleFactor = 0.5F;
// 난이도의 행동 주기 배율이다. 설정 세 값과 인공지능별 행동 속도(AiPace)가 같은 값을 쓴다(2027-01-02 CP1615 추가).
float AiCycleFactor(AiDifficulty level);
// 저장된 정수 1~5를 난이도로 바꾸고 0/누락과 범위 밖은 보통으로 바꾼다.
AiDifficulty AiDifficultyFromValue(std::uint32_t value);
// 난이도를 설정 파일에 저장하는 정수로 바꾼다(AiDifficultyFromValue의 역함수).
std::uint32_t AiDifficultyToValue(AiDifficulty level);
// 기본 간헐천 자원량 3000만 난이도에 맞춘다. 미션 적용 대상이 아니거나 별도 전투 옵션이면 입력을 유지한다.
std::int32_t DifficultyGeyserCapacity(std::int32_t original, AiDifficulty level, bool mission);
// 600BYTE AI 설정의 복사본에 난이도를 적용해 돌려준다. 입력은 바꾸지 않는다.
// 보통과 어려움은 입력과 같다. 다른 단계는 +0x220/+0x224/+0x228 주기에 배율을 곱한다.
// 쉬움과 아주 쉬움의 +0x234 음수가 아닌 채취 수는 각각 2/3과 1/2로 내림하며 최소 1이다. 비유한/0 이하 주기는 유지한다.
std::vector<std::uint8_t> ApplyAiDifficulty(std::span<const std::uint8_t> settings, AiDifficulty level);
// 메인 Options 난이도에 따른 플레이어·동맹 시작 자금 가산액이다. 아주 쉬움 2000·쉬움 1000이며 그 밖에는 0이다.
std::int32_t FriendlyDifficultyStartBonus(AiDifficulty level);
// 새 미션 동맹 AI의 대본 시작 자금에 아군 가산액을 더한다. signed DWORD 상한에서 포화한다.
void AddFriendlyDifficultyStartMoney(std::span<std::uint8_t> settings, AiDifficulty level);
// 적 AI의 미션 시작 설정에만 시작 자금을 더한다. 어려움은 1000, 아주 어려움은 2000이며 signed DWORD 상한을 넘지 않는다.
void AddEnemyDifficultyStartMoney(std::span<std::uint8_t> settings, AiDifficulty level);
// 적 AI의 채취 유닛 목표를 어려움에서 하나, 아주 어려움에서 둘 늘린다. 음수 오류값은 보존하고 signed DWORD 상한을 넘지 않는다.
void AddEnemyDifficultyCollector(std::span<std::uint8_t> settings, AiDifficulty level);
// 결과가 확정된 캠페인의 승패이며 중단과 미확정은 Other다.
enum class DifficultyMissionResult { Other, Victory, Defeat };
// 해금 상태를 보관한다. 참인 항목은 결과 판정으로 다시 잠기지 않는다.
struct DifficultyUnlocks {
    bool veryEasy{}; // 아주 쉬움의 영구 해금 여부다.
    bool veryHard{}; // 아주 어려움의 영구 해금 여부다.
};
// 공식 캠페인 미션 식별자와 플레이 당시 난이도·확정 승패를 이용해 해금을 누적한다.
// demo·편집·스커미시·사용자 맵은 campaign을 false로 공급한다.
DifficultyUnlocks UpdateDifficultyUnlocks(DifficultyUnlocks current, std::string_view mission, AiDifficulty level, DifficultyMissionResult result, bool campaign);
// 10차 NB10(싱글 미션의 잘못된 player side로 종료): 미션이 정한 강제 적(ai%sEnemy, 설정 +0x240)이 소유자 범위 밖(0 초과 8 미만이 아님)이거나 자기 자신이면
// 원문은 이 값을 AI의 적 소유자(+0x264)로 그대로 써서 동맹 표 밖을 읽거나 자기와 싸우려 한다. 이런 값을 0(적 자동 선택)으로 바꾼 복사본을 돌려준다.
// 바꿀 것이 없으면 빈 벡터를 돌려주며 입력은 바꾸지 않는다.
std::vector<std::uint8_t> SanitizeAiForcedEnemy(std::span<const std::uint8_t> settings, std::uint32_t owner);
}
