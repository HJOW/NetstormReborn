// 21차 캠페인 "Twisted Tide"의 스테이지 자료를 읽고 시작에 쓸 대본·월드 fort를 만든다. 자료 형식은 assets/keep-your-island/README.md를 따른다.
// 사용: auto data=ParseKeepIslandStages(바이트); const auto* stage=data->Find("KeepIsland1"); 뒤에 MakeKeepIslandFileSource가 돌려준 읽기 함수로 일반 미션처럼 시작한다.
// 내부 이름은 처음 정한 KeepIsland를 그대로 쓴다. (2026-12-30 CP1595: AGENTS.md 21차 캠페인 추가)
#pragma once
#include "o/ConfigInterface.h"
#include "o/RiftType.h"
#include <array>
#include <cstdint>
#include <map>
#include <memory>
#include <optional>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace netstorm::client { // 스테이지 자료는 네 판본이 같은 파일을 읽으므로 규칙 값을 코드에 적지 않는다.
inline constexpr std::string_view kKeepIslandDataPath="\\D\\keepIslandStages.json"; // 스테이지 자료의 게임 데이터 경로다.
inline constexpr std::string_view kKeepIslandEndlessPath="\\D\\keepIslandEndless.json"; // 무한 모드 자료의 게임 데이터 경로다. (2027-01-01 CP1612)
inline constexpr std::string_view kKeepIslandEndlessName="KeepIsland7"; // 무한 모드 스테이지의 이름이다. 최고 웨이브는 설정 키 Done+이름에 적는다. (2027-01-01 CP1612)
inline constexpr std::string_view kKeepIslandList="KeepIsland"; // 캠페인 목록 대본의 이름이다(확장자는 언어).
inline constexpr std::string_view kKeepIslandBaseFort="FWOS9"; // 기술·덱 같은 섹션만 빌리는 바탕 요새다.
using KeepIslandCell=std::array<int,2>; // 칸 좌표 {가로, 세로}다.
// 적(또는 최상위 다리)의 겉모습이다.
struct KeepIslandLook {
    std::array<int,3> tint{}; // 섞을 색(빨강, 초록, 파랑)이다.
    double mix{},scale{1},stretch{1},wobble{}; // 섞는 비율, 전체 배율, 세로 배율, 물결의 화소 수다.
    bool Flat() const { return scale==1 && stretch==1 && wobble==0; } // 크기와 흔들림 없이 색만 바꾸는지다.
};
// 적 종류 하나의 기본값이다.
struct KeepIslandUnit { bool air{};double hp{},speed{},damage{},value{}; }; // 공중 유닛인지, HP, 초당 칸 수, 신전에 주는 피해, 처치 가치다.
// 적의 단계 하나다. 기본값에 곱하는 배율과 겉모습이다.
struct KeepIslandTier { double hp{1},speed{1},damage{1},value{1};KeepIslandLook look; };
// 웨이브의 묶음 하나다.
struct KeepIslandGroup { std::string unit;int tier{},count{},path{};double gap{},delay{}; }; // 유닛 이름, 단계, 수, 갈래, 간격, 첫 적까지의 초다.
// 적이 나오는 속도다.
struct KeepIslandSpawnRules { double pace{1},minGap{};int restEvery{1};double restSeconds{};int airSpread{}; }; // 시각 배율, 같은 갈래의 최소 간격, 쉬는 단위(마리)와 그때마다 더 쉬는 초, 공중 적이 갈래의 시작점에서 좌우로 퍼지는 최대 칸 수다(마지막은 2026-12-30 CP1598에서 추가).
// 유닛 업그레이드의 규칙이다.
struct KeepIslandUpgradeRules { int maxLevel{1};double percent{},costPercent{},rangePercent{};int rangeMaxLevel{1};double seconds{};std::vector<std::pair<std::string,int>> linearDamage; }; // 최고 레벨, HP·공격력과 가격이 레벨마다 복리로 느는 비율(%), 사거리에 레벨마다 더하는 비율(%)과 그 증가가 멈추는 레벨, 걸리는 게임 초, 공격력이 복리로 늘지 않고 원래 값의 정해진 비율(%)만 더해지는 유닛이다. (2026-12-30 CP1596: 10레벨 정책)
// 모든 스테이지가 함께 쓰는 규칙이다.
struct KeepIslandRules {
    int killRewardPercent{}; // 처치 수입 비율(%)이다.
    double hpPerWave{},firstCountdown{},nextCountdown{}; // 웨이브마다 더하는 HP(%)와 첫/다음 카운트다운(초)이다.
    KeepIslandSpawnRules spawn;KeepIslandUpgradeRules upgrade;KeepIslandLook bridgeLook; // 출현 속도, 업그레이드, 최상위 다리의 색이다.
    int lateAfter{};double latePercent{}; // 이 번째 웨이브를 지나면 웨이브마다 더하는 HP 비율(%)이 latePercent로 바뀐다. (2026-12-30 CP1601: 21차 조정)
    std::vector<int> difficultyMoney; // 아주 쉬움부터 아주 어려움까지의 시작 스톰 파워다. (2026-12-30 CP1601: 21차 조정)
    std::vector<double> difficultyHp; // 아주 쉬움부터 아주 어려움까지의 적 HP 배율이다.
    std::vector<std::pair<std::string,int>> prices,workshopLevels; // 이 캠페인만의 가격과 처음부터 올려 두는 워크샾의 화면 레벨이다.
    std::vector<std::string> forbidden; // 만들 수 없는 유닛이다.
};
// 끝이 없는 스테이지의 규칙이다: 자료가 끝난 뒤 되풀이할 첫 웨이브(1부터), 그 뒤 웨이브마다 복리로 느는 적 HP(%), 적 하나의 HP 상한(HP를 32비트에 저장하므로 둔다). (2027-01-01 CP1612: CP-KYIS-9)
struct KeepIslandEndless { int repeatFrom{1};double hpPercent{};int hpLimit{}; };
// 스테이지 하나다.
struct KeepIslandStage {
    std::string id; // 미션 이름(KeepIsland1~7)이다. 7이 무한 모드다.
    int hiddenRows{},pattern{},rotation{},column{},row{},seed{}; // 가려진 위쪽 칸 수와 섬 기록의 다섯 값이다.
    KeepIslandCell temple{}; // 레인 신전의 칸이다.
    std::vector<std::pair<std::string,KeepIslandCell>> workshops; // 워크샾의 이름과 칸이다.
    std::vector<std::array<int,3>> geysers; // 간헐천의 칸과 매장량이다.
    std::vector<std::vector<KeepIslandCell>> paths; // 갈래마다의 꺾이는 칸이다.
    std::vector<KeepIslandCell> stubs; // 적이 지나지 않는 곁가지 다리 칸이다.
    std::vector<std::vector<KeepIslandGroup>> waves; // 웨이브마다의 묶음이다.
    std::optional<KeepIslandEndless> endless; // 무한 모드의 규칙이다. 끝이 있는 스테이지는 빈 값이다. (2027-01-01 CP1612: CP-KYIS-9)
    const std::vector<KeepIslandGroup>& Groups(int wave) const; // 0부터 센 이 웨이브에 나오는 묶음이다. 무한 모드는 자료가 끝나면 정해진 웨이브부터 마지막까지를 되풀이한다. (2027-01-01 CP1612)
};
// 자료 전체다. 읽은 뒤에는 바꾸지 않는다.
struct KeepIslandData {
    KeepIslandRules rules;std::map<std::string,KeepIslandUnit,std::less<>> units;std::vector<KeepIslandTier> tiers;std::vector<KeepIslandStage> stages; // 공통 규칙, 적 종류, 단계, 스테이지다.
    const KeepIslandStage* Find(std::string_view name) const; // 이름(대소문자 무시)으로 스테이지를 찾는다. 없으면 nullptr이다.
};
// 한 판의 시작 계획이다. stage는 data 안을 가리키므로 함께 보관한다.
struct KeepIslandPlan { std::shared_ptr<const KeepIslandData> data;const KeepIslandStage* stage{};int difficulty{2}; }; // difficulty는 0(아주 쉬움)~4(아주 어려움)이며 적 HP에 쓴다. 다시 시작하면 그때의 난이도로 바꾼다.
// 스테이지 자료(UTF-8 JSON)를 읽는다. endless는 무한 모드 자료이며 비어 있으면 여섯 스테이지만 읽는다. 형식 번호가 다르거나 필요한 값이 없으면 std::runtime_error다.
std::shared_ptr<const KeepIslandData> ParseKeepIslandStages(std::span<const std::uint8_t> bytes,std::span<const std::uint8_t> endless={});
bool IsKeepIslandMissionName(std::string_view name); // 이 캠페인의 스테이지(KeepIsland1~7)인지 대소문자를 무시하고 본다.
int KeepIslandDifficultyIndex(std::uint32_t value); // 저장된 난이도 값을 rules.difficultyHp와 rules.difficultyMoney의 자리로 바꾼다.
// 시작 기술 목록(`;` 구분)이다: 원본 "all"과 같은 종류(group이 정해진 타입)에서 금지 유닛만 뺀다. "all"을 쓰면 만들 수 없는 유닛이 워크샾의 지식 목록에 남는다.
std::string KeepIslandTechnology(std::span<const o::RiftTypeRecord> types,const KeepIslandRules& rules);
std::string BuildKeepIslandHeader(const KeepIslandRules& rules,std::string_view technology,int difficulty); // 대본 앞에 붙이는 [Header]다. 시작 자금은 난이도 자리(0~4)가 정하고 금지 유닛은 같다.
std::vector<std::uint8_t> MakeKeepIslandWorldFort(std::span<const std::uint8_t> baseFort,const KeepIslandStage& stage); // 섬 하나만 있는 월드 fort다. 바탕이 잘못되었으면 빈 벡터다.
std::vector<std::uint8_t> JoinKeepIslandScript(std::string_view header,std::span<const std::uint8_t> body); // 대본 앞(BOM이 있으면 그 뒤)에 머리말을 붙인다.
// 이 스테이지의 대본과 월드 fort만 내주는 읽기 함수를 만든다. 미션 중 언어를 바꾸면 새 언어의 대본을 다시 물으므로 read로 그때마다 읽는다.
o::ConfigInterface::FileReader MakeKeepIslandFileSource(const KeepIslandStage& stage,std::function<std::string()> header,std::vector<std::uint8_t> emptyWorld,std::string fortPath,o::ConfigInterface::FileReader read);
}
