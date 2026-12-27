// 11차 난이도: AI 설정 600BYTE에 쉬움/어려움 배율을 적용하는 순수 계산과 RawAiCreate 연결을 게임 실행 없이 검사한다.
#include "TestSupport.h"
#include "o/AiDifficulty.h"
#include "o/RawAiCreate.h"
#include <bit>
#include <cstring>
#include <stdexcept>
#include <utility>

using namespace netstorm::o;

namespace { // 이 파일의 검사 도우미다.
// 지정 위치에 float 값을 쓴다.
void PutFloat(std::vector<std::uint8_t>& bytes, std::size_t offset, float value) { const auto bits = std::bit_cast<std::uint32_t>(value); std::memcpy(bytes.data() + offset, &bits, 4); }
// 지정 위치에 signed 정수를 쓴다.
void PutInt(std::vector<std::uint8_t>& bytes, std::size_t offset, std::int32_t value) { std::memcpy(bytes.data() + offset, &value, 4); }
// 지정 위치의 float 값을 읽는다.
float GetFloat(const std::vector<std::uint8_t>& bytes, std::size_t offset) { std::uint32_t bits{}; std::memcpy(&bits, bytes.data() + offset, 4); return std::bit_cast<float>(bits); }
// 지정 위치의 signed 정수를 읽는다.
std::int32_t GetInt(const std::vector<std::uint8_t>& bytes, std::size_t offset) { std::int32_t value{}; std::memcpy(&value, bytes.data() + offset, 4); return value; }
// 원본 AI 기본 설정과 비슷한 600BYTE를 만든다(다리 0, 갱신 1.0, 이동 2.0, 지질 3, 채취 6). 다른 바이트는 구별 가능한 무늬로 채운다.
std::vector<std::uint8_t> SampleSettings() {
    std::vector<std::uint8_t> bytes(600);
    // 모든 칸을 위치 기반 무늬로 채워 배율이 다른 필드를 건드리는지 비교할 수 있게 한다.
    for (std::size_t index = 0; index < bytes.size(); ++index) bytes[index] = static_cast<std::uint8_t>(index * 7 + 1);
    PutFloat(bytes, 0x220, 0.0F); PutFloat(bytes, 0x224, 1.0F); PutFloat(bytes, 0x228, 2.0F); PutInt(bytes, 0x230, 3); PutInt(bytes, 0x234, 6);
    return bytes;
}
}

// 기존 저장값과 새 양끝 단계의 값 해석 및 왕복을 확인한다.
TEST_CASE(AiDifficulty_ValueMapping) {
    CHECK(AiDifficultyFromValue(0) == AiDifficulty::Normal && AiDifficultyFromValue(2) == AiDifficulty::Normal && AiDifficultyFromValue(99) == AiDifficulty::Normal); // 값 없음/보통/범위 밖은 보통이다.
    CHECK(AiDifficultyFromValue(1) == AiDifficulty::Easy && AiDifficultyFromValue(3) == AiDifficulty::Hard);
    CHECK(AiDifficultyFromValue(4) == AiDifficulty::VeryEasy && AiDifficultyFromValue(5) == AiDifficulty::VeryHard);
    // 다섯 난이도의 저장값 왕복을 확인한다.
    for (const auto level : {AiDifficulty::Easy, AiDifficulty::Normal, AiDifficulty::Hard, AiDifficulty::VeryEasy, AiDifficulty::VeryHard}) CHECK(AiDifficultyFromValue(AiDifficultyToValue(level)) == level);
}

// NB10: 강제 적 번호가 범위 밖이거나 자기 자신이면 0으로 정리하고, 정상 값과 자동 선택(0)은 그대로 둔다.
TEST_CASE(AiDifficulty_SanitizeForcedEnemy) {
    auto settings = SampleSettings();
    PutInt(settings, 0x240, 0); // 무늬로 채운 바이트를 자동 선택(0)으로 맞춘다.
    CHECK(SanitizeAiForcedEnemy(settings, 2).empty()); // 0(자동 선택)은 그대로다.
    PutInt(settings, 0x240, 3);
    CHECK(SanitizeAiForcedEnemy(settings, 2).empty() && !SanitizeAiForcedEnemy(settings, 3).empty()); // 자기 자신(3)은 정리한다.
    CHECK(GetInt(SanitizeAiForcedEnemy(settings, 3), 0x240) == 0);
    for (const std::int32_t bad : {9, 100, -1, 0x7fffffff}) { PutInt(settings, 0x240, bad); CHECK(GetInt(SanitizeAiForcedEnemy(settings, 2), 0x240) == 0); } // 소유자 범위(1..8) 밖이다.
    PutInt(settings, 0x240, 8);
    CHECK(SanitizeAiForcedEnemy(settings, 2).empty()); // 경계 8은 정상이다.
    const auto cleaned = SanitizeAiForcedEnemy(settings, 8);
    for (std::size_t index = 0; index < settings.size(); ++index) if (index < 0x240 || index >= 0x244) CHECK(cleaned[index] == settings[index]); // 다른 바이트는 그대로다.
}

// 보통은 설정을 한 비트도 바꾸지 않는다(현행과 동일).
TEST_CASE(AiDifficulty_NormalKeepsEveryByte) {
    const auto settings = SampleSettings();
    CHECK(ApplyAiDifficulty(settings, AiDifficulty::Normal) == settings);
}

// 기본 간헐천 용량은 다섯 단계에 따르고 LAN·비기본 옵션은 그대로 유지한다.
TEST_CASE(AiDifficulty_GeyserCapacity) {
    // 다섯 단계와 원본 옵션의 기본값을 독립적으로 비교한다.
    for (const auto [level, expected] : {std::pair{AiDifficulty::VeryEasy, 4000}, {AiDifficulty::Easy, 3000}, {AiDifficulty::Normal, 3000}, {AiDifficulty::Hard, 2000}, {AiDifficulty::VeryHard, 2000}}) {
        CHECK(DifficultyGeyserCapacity(3000, level, true) == expected);
        CHECK(DifficultyGeyserCapacity(3000, level, false) == 3000);
        CHECK(DifficultyGeyserCapacity(5000, level, true) == 5000);
    }
}

// 적 시작 자금은 높은 두 난이도에서만 가산하고 signed DWORD 상한을 넘지 않는다.
TEST_CASE(AiDifficulty_EnemyStartMoney) {
    auto settings = SampleSettings();
    // 모든 단계의 가산액을 각각 독립된 설정에 적용한다.
    for (const auto [level, expected] : {std::pair{AiDifficulty::VeryEasy, 1200}, {AiDifficulty::Easy, 1200}, {AiDifficulty::Normal, 1200}, {AiDifficulty::Hard, 2200}, {AiDifficulty::VeryHard, 3200}}) {
        PutInt(settings, 0x22c, 1200);
        AddEnemyDifficultyStartMoney(settings, level);
        CHECK(GetInt(settings, 0x22c) == expected);
    }
    PutInt(settings, 0x22c, 0x7fffffff - 100);
    AddEnemyDifficultyStartMoney(settings, AiDifficulty::VeryHard);
    CHECK(GetInt(settings, 0x22c) == 0x7fffffff);
}

// 아군 시작 보너스는 쉬움 계열에만 적용하고 AI의 signed 자금 상한에서도 포화한다.
TEST_CASE(AiDifficulty_FriendlyStartMoney) {
    auto settings = SampleSettings();
    // 메인 난이도별 독립 설정에 가산하며 다른 바이트는 그대로인지 확인한다.
    for (const auto [level, bonus] : {std::pair{AiDifficulty::VeryEasy, 2000}, {AiDifficulty::Easy, 1000}, {AiDifficulty::Normal, 0}, {AiDifficulty::Hard, 0}, {AiDifficulty::VeryHard, 0}}) {
        CHECK(FriendlyDifficultyStartBonus(level) == bonus);
        PutInt(settings, 0x22c, 1200); const auto before = settings;
        AddFriendlyDifficultyStartMoney(settings, level); CHECK(GetInt(settings, 0x22c) == 1200 + bonus);
        // 시작 자금 외 바이트의 불변성을 확인한다.
        for (std::size_t at = 0; at < settings.size(); ++at) if (at < 0x22c || at >= 0x230) CHECK(settings[at] == before[at]);
    }
    PutInt(settings, 0x22c, 0x7fffffff - 1); AddFriendlyDifficultyStartMoney(settings, AiDifficulty::VeryEasy); CHECK(GetInt(settings, 0x22c) == 0x7fffffff);
    PutInt(settings, 0x22c, -2000); AddFriendlyDifficultyStartMoney(settings, AiDifficulty::VeryEasy); CHECK(GetInt(settings, 0x22c) == 0);
}
// 적 채취 수는 어려움 +1·아주 어려움 +2이며 0·음수·정수 상한 경계를 구분한다.
TEST_CASE(AiDifficulty_EnemyExtraCollector) {
    auto settings = SampleSettings();
    // 다섯 단계의 독립 설정을 같은 기준값과 비교한다.
    for (const auto [level, expected] : {std::pair{AiDifficulty::VeryEasy, 6}, {AiDifficulty::Easy, 6}, {AiDifficulty::Normal, 6}, {AiDifficulty::Hard, 7}, {AiDifficulty::VeryHard, 8}}) {
        PutInt(settings, 0x234, 6); AddEnemyDifficultyCollector(settings, level); CHECK(GetInt(settings, 0x234) == expected);
    }
    PutInt(settings, 0x234, 0); AddEnemyDifficultyCollector(settings, AiDifficulty::Hard); CHECK(GetInt(settings, 0x234) == 1);
    PutInt(settings, 0x234, -1); AddEnemyDifficultyCollector(settings, AiDifficulty::Hard); CHECK(GetInt(settings, 0x234) == -1);
    // 아주 어려움의 두 개 가산이 0·음수 특수값·상한 직전과 상한을 정확히 처리하는지 검사한다.
    for (const auto [input, expected] : {std::pair{0, 2}, {-1, -1}, {-2147483647 - 1, -2147483647 - 1}, {0x7ffffffd, 0x7fffffff}, {0x7ffffffe, 0x7fffffff}, {0x7fffffff, 0x7fffffff}}) {
        PutInt(settings, 0x234, input); AddEnemyDifficultyCollector(settings, AiDifficulty::VeryHard); CHECK(GetInt(settings, 0x234) == expected);
    }
}

// 공식 미션 식별자·승패·난이도 경계와 이미 해금된 상태의 누적을 확인한다.
TEST_CASE(AiDifficulty_UnlockRules) {
    const auto update = [](std::string_view mission, AiDifficulty level, DifficultyMissionResult result, bool campaign = true) {
        return UpdateDifficultyUnlocks({}, mission, level, result, campaign);
    };
    // 세 공식 미션에서 쉬움과 보통 패배만 아주 쉬움을 해금한다.
    for (const auto mission : {"TheWarBegins", "MasterOfWhirligigs", "SaveTheIsland"}) {
        CHECK(update(mission, AiDifficulty::Easy, DifficultyMissionResult::Defeat).veryEasy);
        CHECK(update(mission, AiDifficulty::Normal, DifficultyMissionResult::Defeat).veryEasy);
        CHECK(!update(mission, AiDifficulty::Hard, DifficultyMissionResult::Defeat).veryEasy);
        CHECK(!update(mission, AiDifficulty::Easy, DifficultyMissionResult::Victory).veryEasy);
        CHECK(!update(mission, AiDifficulty::Easy, DifficultyMissionResult::Other).veryEasy);
        CHECK(!update(mission, AiDifficulty::Easy, DifficultyMissionResult::Defeat, false).veryEasy);
    }
    CHECK(update("FinalConfrontation", AiDifficulty::Normal, DifficultyMissionResult::Victory).veryHard);
    CHECK(update("FINALCONFRONTATION", AiDifficulty::Hard, DifficultyMissionResult::Victory).veryHard);
    CHECK(!update("FinalConfrontation", AiDifficulty::Easy, DifficultyMissionResult::Victory).veryHard);
    CHECK(!update("FinalConfrontation", AiDifficulty::VeryHard, DifficultyMissionResult::Victory).veryHard);
    CHECK(!update("FinalConfrontation", AiDifficulty::Normal, DifficultyMissionResult::Defeat).veryHard);
    CHECK(!update("FinalConfrontation", AiDifficulty::Hard, DifficultyMissionResult::Victory, false).veryHard);
    CHECK(!update("SaveTheIslands", AiDifficulty::Easy, DifficultyMissionResult::Defeat).veryEasy);
    const auto retained = UpdateDifficultyUnlocks({true, true}, "other", AiDifficulty::Hard, DifficultyMissionResult::Other, true);
    CHECK(retained.veryEasy && retained.veryHard);
}

// 아주 쉬움: 세 주기가 4배, 채취 유닛 수가 절반(내림·최소 1). 다른 필드와 주기 0은 그대로다.
TEST_CASE(AiDifficulty_VeryEasyScalesCyclesAndHalvesCollectors) {
    const auto settings = SampleSettings();
    const auto easy = ApplyAiDifficulty(settings, AiDifficulty::VeryEasy);
    CHECK(GetFloat(easy, 0x220) == 0.0F); // 다리 주기 0은 배율로 바뀌지 않는다.
    CHECK(GetFloat(easy, 0x224) == 4.0F && GetFloat(easy, 0x228) == 8.0F);
    CHECK(GetInt(easy, 0x234) == 3 && GetInt(easy, 0x230) == 3); // 채취 6→3, 지질 연결 수는 그대로다.
    // 주기·채취 필드만 달라야 한다.
    for (std::size_t index = 0; index < settings.size(); ++index) {
        const bool changed = (index >= 0x224 && index < 0x22c) || (index >= 0x234 && index < 0x238);
        if (!changed) CHECK(easy[index] == settings[index]);
    }
    auto bridged = SampleSettings(); PutFloat(bridged, 0x220, 6.0F); PutInt(bridged, 0x234, 1);
    const auto easyBridged = ApplyAiDifficulty(bridged, AiDifficulty::VeryEasy);
    CHECK(GetFloat(easyBridged, 0x220) == 24.0F && GetInt(easyBridged, 0x234) == 1); // 다리 6→24, 채취 1은 최소 1을 보장한다.
    auto none = SampleSettings(); PutInt(none, 0x234, 0);
    CHECK(GetInt(ApplyAiDifficulty(none, AiDifficulty::VeryEasy), 0x234) == 1); // 0에서도 최소 1을 보장한다.
    auto odd = SampleSettings(); PutInt(odd, 0x234, 5);
    CHECK(GetInt(ApplyAiDifficulty(odd, AiDifficulty::VeryEasy), 0x234) == 2); // 5→2(내림)다.
}

// 쉬움의 2배 주기와 2/3 내림·최소 1 및 큰 정수의 곱셈 경계를 확인한다.
TEST_CASE(AiDifficulty_EasyScalesCyclesAndCollectors) {
    auto settings = SampleSettings(); PutFloat(settings, 0x220, 6.0F);
    const auto easy = ApplyAiDifficulty(settings, AiDifficulty::Easy);
    CHECK(GetFloat(easy, 0x220) == 12.0F && GetFloat(easy, 0x224) == 2.0F && GetFloat(easy, 0x228) == 4.0F);
    CHECK(GetInt(easy, 0x234) == 4);
    // 정상 수량은 내림과 최소 1을 적용하고 큰 수에서도 곱셈이 넘치지 않는다.
    for (const auto [input, expected] : {std::pair{0, 1}, {1, 1}, {2, 1}, {5, 3}, {0x7fffffff, 1431655764}}) {
        PutInt(settings, 0x234, input);
        CHECK(GetInt(ApplyAiDifficulty(settings, AiDifficulty::Easy), 0x234) == expected);
    }
}

// 어려움은 AI 설정이 그대로이며 아주 어려움은 주기만 절반이다.
TEST_CASE(AiDifficulty_HardAndVeryHardCycles) {
    auto settings = SampleSettings(); PutFloat(settings, 0x220, 6.0F);
    CHECK(ApplyAiDifficulty(settings, AiDifficulty::Hard) == settings);
    const auto hard = ApplyAiDifficulty(settings, AiDifficulty::VeryHard);
    CHECK(GetFloat(hard, 0x220) == 3.0F && GetFloat(hard, 0x224) == 0.5F && GetFloat(hard, 0x228) == 1.0F);
    CHECK(GetInt(hard, 0x234) == 6);
    bool failed{};
    try { static_cast<void>(ApplyAiDifficulty(std::span<const std::uint8_t>(settings).first(100), AiDifficulty::Hard)); } catch (const std::invalid_argument&) { failed = true; }
    CHECK(failed); // 설정 크기가 600바이트가 아니면 명시 거부한다.
}
