// 20차 개선 AI: 기존 10.78 AI의 합법 배치·다리·사격 기능을 그대로 쓰면서 "어디로 전진하고 무엇을 노릴지"만 다시 판단하는 순수 전략 계산이다.
// 월드 스냅샷(AiImprovedWorld)을 입력으로 받고 Session·UI·난수·벽시각에 의존하지 않는다. 같은 입력이면 항상 같은 결과를 낸다.
// 사용법: Session이 AI마다 AiImprovedPlan 하나를 두고, 주기마다 EvaluateAiImprovedPlan으로 거점·표적 메모를 갱신한 뒤
//         AdjustAiDropScore(배치 표적 점수 보정)·AllowAiRepeat(반복 배치 허용)·NoteAiBridgeProgress(다리 진척)·NoteAiDeployment(예정 화력)를 호출한다.
// (2026-12-24 신규: AGENTS.md 20차 목표 CP-AI20. 기존 AI는 AiPolicy::Legacy1078로 한 비트도 바뀌지 않는다.)
#pragma once
#include "o/AiDifficulty.h"
#include <array>
#include <cstdint>
#include <functional>
#include <optional>
#include <string>
#include <vector>

namespace netstorm::o { // 게임 규칙 계산만 두며 UI·설정 파일·Session에 의존하지 않는다.
// AI 전략 판본이다. Legacy1078은 원본 10.78 전략 그대로이고 Improved20은 이 파일의 전략 계층을 더한다.
enum class AiPolicy : std::uint32_t {
    Legacy1078 = 0, // 기존(원본) 전략이다. 보통 이하 난이도와 데모·편집·멀티플레이가 쓴다.
    Improved20 = 1  // 20차 개선 전략이다. 어려움/아주 어려움의 적 AI·아주 쉬움의 일반 동맹·테스트 자동 플레이의 아군 AI가 쓴다.
};
// AI 하나의 전략 판본을 정할 때 필요한 사실들이다. 생성 직전에 Session이 채운다.
struct AiPolicyQuery {
    bool demo{};         // 데모(자동 시연)이면 참이다. 원본 시연을 보존하려고 항상 기존 전략을 쓴다.
    bool editor{};       // 편집 모드(Test Battle 포함)이면 참이다.
    bool multiplayer{};  // LAN/메타 멀티플레이이면 참이다. 양쪽 클라이언트의 결정성을 위해 기존 전략을 쓴다.
    bool enemyOfLocal{}; // 이 AI가 로컬 플레이어의 적이면 참이다(AiAllianceSide.h의 판정).
    AiDifficulty level{AiDifficulty::Normal}; // 적은 옵션·스커미시·테스트 지정의 유효 난이도이며 일반 동맹은 메인 Options 난이도다.
    bool testAlly{};     // 테스트 자동 플레이(--test-ally-ai)가 켜져 있고 이 AI가 로컬 자신이거나 로컬의 동맹이면 참이다.
    std::optional<AiPolicy> forced; // 테스트 비교용 명시 지정(--test-ally-policy/--test-enemy-policy)이다. 일반 실행에는 없다.
};
// 전략 판본을 고른다. 데모·편집·멀티플레이는 항상 기존, 명시 지정이 있으면 그 값, 테스트 아군은 개선,
// 그 밖에는 어려움/아주 어려움의 적과 아주 쉬움의 일반 동맹이 개선이다(저장값 크기로 비교하지 않는다).
AiPolicy SelectAiPolicy(const AiPolicyQuery& query);
// 전략 판본의 영어 이름("legacy"/"improved")이다. 로그·덤프·테스트 인자가 같은 이름을 쓴다.
const char* AiPolicyName(AiPolicy policy);

// 표적의 전략적 종류다. TYPE의 flags2만으로 정하며 표시 이름·언어에 의존하지 않는다.
enum class AiTargetKind : std::uint8_t {
    Ignored,  // 섬·다리·간헐천·수정·투사체처럼 공격 계획의 표적이 아닌 것이다.
    Generic,  // 일반 시설(새집 등)이다.
    Gun,      // 사격 시설(아처·캐논·펜스)이다.
    Blocker,  // 방어벽(블로커)이다.
    Supply,   // 공급 시설(배터리)이다.
    Workshop, // 워크샾·아웃포스트(생산 시설)다. 핵심 표적이다.
    Temple,   // 신전이다. 핵심 표적이다.
    Priest,   // 사제다. 핵심 표적이다.
    Altar,    // 제단이다. 자기 사제를 억류했을 때 구출 표적이 된다.
    Carrier   // 걸어 다니거나 떠다니는 운반체다. 자기 사제를 싣고 있을 때 구출 표적이 된다.
};
// TYPE flags2와 group 번호에서 표적 종류를 정한다. 사제는 걷는 유닛 비트도 함께 가지므로 운반체보다 먼저 검사한다.
// group 3(aviary, 비행체를 날려 공격하는 새집)은 사격 시설로 본다. group을 모르면 -1을 준다.
AiTargetKind ClassifyAiTarget(std::uint32_t flags2, std::int32_t group = -1);
// 화력 계산에 쓰는 초당 피해다. TYPE의 hpPerSec을 그대로 쓰되, 값이 없는 새집(group 3)은 비행체 공격을 대신하는 고정값을 쓴다.
float AiUnitDps(std::int32_t group, float typeDps);
// 점유 지도 한 칸의 상태다(AiImprovedWorld::cell의 반환값).
enum class AiCell : std::uint8_t {
    Open,    // 아무것도 없는 열린 하늘이다. 다리 끝을 둘 수 있다.
    Own,     // 이 AI의 섬·다리·시설이 있는 칸이다. 다리 끝을 둘 수는 없지만 다리가 출발하거나 지나온 자리일 수 있다.
    Foreign  // 적·동맹·중립의 섬·다리·시설이 있거나 지도 밖인 칸이다. 다리가 지나갈 수 없다.
};
// 워크샾·신전·사제인지 돌려준다(일반 유닛보다 높은 전략 가치를 주는 세 종류).
bool IsAiCoreTarget(AiTargetKind kind);

// 사격 시설이 쏠 수 있는 방향의 모양이다. 사제 안전 판단(AiPriestSafety)만 읽으며 거점 계산은 거리만 본다. (2026-12-29 CP1592에서 추가)
enum class AiGunArc : std::uint8_t {
    Any,   // 사거리 안이면 어느 쪽이든 쏜다(윈드 아처가 아닌 아처, 새집).
    Cross, // 동서남북 네 직선으로만 쏜다(방향을 바꾸는 캐논).
    Line,  // 놓인 방향의 한 직선으로만 쏜다(레인·썬더 캐논).
    Cone   // 보는 방향 둘레의 부채꼴로 쏜다(윈드 아처).
};
// 스냅샷의 객체 하나다. Session이 현재 풀에서 읽어 채우며 전략 계산은 이 값만 본다.
struct AiImprovedUnit {
    std::uint32_t sid{};    // 객체 번호다. 스냅샷은 번호 오름차순으로 채운다.
    std::uint32_t owner{};  // 소유자 1..8이다(0은 중립).
    float x{}, y{};         // 칸 단위 위치다.
    std::int32_t hp{};      // 현재 체력이다.
    std::int32_t maxHp{};   // 최대 체력이다.
    float dps{};            // TYPE의 초당 피해(hpPerSec)다. 사격 시설이 아니면 0이다.
    float range{};          // TYPE의 사거리(칸)다.
    AiTargetKind kind{AiTargetKind::Ignored}; // 전략적 종류다.
    bool holdsOwnPriest{};  // 이 AI의 사제를 싣고 있거나(운반체) 억류하고 있으면(제단) 참이다. 원래 소유자로 확인한 값이다.
    bool hitsGround{true};  // 땅 위의 사제를 공격할 수 있으면 참이다. 공중만 쏘는 밴더 타워와 두 시설 사이에만 작용하는 펜스는 거짓이다.
    AiGunArc arc{AiGunArc::Any}; // 쏠 수 있는 방향의 모양이다.
    std::int32_t facing{};  // 놓인 방향 0..7이다(0은 위, 시계 방향으로 45도씩). Line과 Cone에서만 쓴다.
};
// 전략 계산 한 번의 입력이다. AI 하나의 시점에서 본 현재 월드다.
struct AiImprovedWorld {
    std::uint32_t owner{};            // 이 AI의 소유자 번호(+260)다.
    std::uint32_t enemy{};            // 기존 AI가 고른 주 적(+264)이다. 0이면 아직 없다.
    std::array<bool, 9> hostile{};    // 소유자별로 이 AI의 적(비동맹·참여 중)이면 참이다. 0번과 자기 자신은 거짓이다.
    std::vector<AiImprovedUnit> units; // 살아 있는 실제 객체다(번호 오름차순).
    std::vector<std::array<float, 2>> anchors; // 자기 다리·신전 위치다. 다리를 놓기 시작할 수 있는 곳의 표본이다.
    float homeX{}, homeY{};           // 자기 신전(없으면 자기 지역 중심)의 위치다.
    float reach{};                    // 자기 기술로 놓을 수 있는 사격 시설의 대표 사거리(칸)다. 0이면 기본값을 쓴다.
    float bridgePeriod{};             // 다리 한 조각이 보충되는 주기(초, +220)다. 정체 판단의 기한에 쓴다.
    std::int32_t bridgeStock{};       // 다리 재고 목표 개수(+238)다.
    std::int32_t mapLimit{256};       // 지도 한 변의 칸 수다.
    double now{};                     // 게임 논리 시각(초)이다. 벽시각을 쓰지 않는다.
    bool mayAdvance{};                // 미션이 허용한 기능(다리 건설 + 적 섬 접근 또는 포위)이 있으면 참이다.
    bool resourcesReady{};            // 기존 AI의 자원 연결 충족(+2d0)이다.
    std::int32_t wallet{};            // 기존 AI의 지갑(+2d8)이다.
    std::int32_t baseCost{};          // 기존 AI의 기준 비용(+290)이다. 원본 목표 선택이 공격 여유를 잴 때 쓰는 값이다.
    bool geyserIdle{};                // 자원 연결 목표인데 시도할 간헐천이 없는 상태면 참이다(자원 다리 정체). 거점용으로 경로 상태를 쓰는 동안에는 의미가 없어 평가가 읽지 않는다.
    std::array<bool, 9> templeAlive{}; // 소유자별로 신전이 살아 있으면 참이다(신전을 잃은 사제만 취약하다고 본다).
    bool priestCaptured{};            // 자기 사제가 포획/억류 상태면 참이다.
    std::uint32_t linkTarget{};       // 적 섬에 다리를 직접 이을 때 향할 객체 번호다(주 적의 신전, 신전이 없고 사제 포획 기능이 있으면 주 적의 사제). 0이면 없다.
    float linkX{}, linkY{};           // 그 객체의 발자국 중심이다.
    std::uint32_t ownWorkshops{};     // 살아 있는 자기 워크샾 수다. 신전과 워크샾이 하나도 없으면 사제가 더 위험한 자리도 감수한다. (2026-12-29 CP1592에서 추가)
    bool linked{};                    // 자기 신전의 지면 그래프가 이미 그 객체가 선 지면과 이어져 있으면 참이다(걷는 운반체가 건너갈 수 있다).
    std::function<AiCell(std::int32_t, std::int32_t)> cell; // 칸 (x,y)의 점유 상태다. 비어 있으면 모든 칸이 열린 하늘이다.
};

// 전략 가중치다. 반복 자동 플레이로 보정한 값이며 세 판본(cpppj·dotnetpj·webpj/elecpj)이 같은 값을 쓴다.
struct AiImprovedWeights {
    double evaluationSeconds = 2.0;   // 전략을 다시 평가하는 주기(게임 초)다.
    double horizonSeconds = 25.0;     // 지금 받고 있는 피해율로 이 시간 안에 표적이 처리되면 충분하다고 본다.
    double damageWindowSeconds = 6.0; // 표적 체력 표본을 이 간격으로 갱신한다. 피해율은 이 간격~두 배 사이의 창에서 잰다.
    double rescueHorizonSeconds = 8.0; // 구출 표적은 더 짧은 시간 안에 처리해야 충분하다고 본다.
    double minimumNeed = 4.0;         // 남은 필요 가치가 이보다 작은 표적은 새 거점의 목표로 삼지 않는다.
    double arriveDistance = 4.0;      // 다리 끝이 거점에서 이 거리 안에 오면 도달로 본다.
    double edgeMargin = 12.0;         // 지도 가장자리에서 이만큼 안쪽만 거점으로 쓴다(기존 다리 탐색의 가장자리 한계와 맞춘다).
    double distanceScale = 2.5;       // 다리로 가야 하는 거리 한 칸이 점수 분모에 더하는 값이다.
    double threatWeight = 0.5;        // 거점이 받는 적 초당 피해 1이 깎는 점수다.
    double threatBudget = 35.0;       // 일반 표적 거점이 감수하는 적 초당 피해 상한이다.
    double coreThreatBudget = 70.0;   // 핵심 표적 거점의 상한이다.
    double rescueThreatBudget = 140.0; // 구출 거점의 상한이다(무한하지 않다).
    double switchRatio = 1.3;         // 새 거점 점수가 현재 거점의 이 배수를 넘어야 갈아탄다(진동 방지).
    double minimumHoldSeconds = 20.0; // 거점을 고른 뒤 이 시간 동안은 더 좋은 후보가 있어도 유지한다.
    double reachedHoldSeconds = 45.0; // 도달한 표적은 이 시간 동안 새 거점 후보에서 뺀다(배치가 화력을 채울 시간).
    double failedHoldSeconds = 120.0; // 다리가 막히거나 정체한 표적은 이 시간 동안 뺀다.
    double geyserIdleSeconds = 20.0;  // 자원 다리가 이 시간 이상 할 일이 없으면 공격 거점에 다리를 쓴다.
    double idleSliceSeconds = 90.0;   // 자원 다리가 한가해서 연 공격 거점은 이 시간 뒤 한 번 자원 다리에 차례를 돌려준다(기존 재시도 목록이 다시 살아났는지 확인할 기회).
    std::int32_t attackReserve = 1200; // 지갑이 기준 비용보다 이만큼 넘으면 자원 연결이 덜 끝났어도 공격 거점을 연다(원본 목표 선택의 여유 1200과 같다).
    double stallBaseSeconds = 45.0;   // 무진척 판단 기한의 고정분이다.
    double stallPerPiece = 4.0;       // 무진척 기한에 (다리 주기 × 재고 개수)마다 곱해 더하는 배수다.
    double reservationSeconds = 20.0; // 방금 배치한 시설의 예정 화력을 인정하는 시간이다.
    std::int32_t lossLimit = 3;       // 손실 창 안에 자기 사격 시설을 이만큼 잃으면 전진을 멈추고 후퇴 시간을 둔다.
    double lossWindowSeconds = 120.0; // 손실을 세는 시간 창이다.
    double retreatSeconds = 180.0;    // 손실 한도를 넘은 뒤 새 거점(구출 제외)을 열지 않는 시간이다.
    double forceRatio = 1.5;          // 적 사격 시설의 화력 합이 자기 화력 합의 이 배수(와 아래 하한)를 넘으면 열세로 보고 전진하지 않는다.
    double forceFloor = 150.0;        // 적 화력 합이 이 값 이하면 자기 화력과 무관하게 열세로 보지 않는다(초반의 작은 적 방어를 상대로는 다리부터 보낸다).
    std::int32_t searchFailureLimit = 3; // 기존 다리 탐색이 연속으로 이만큼 실패하면 그 거점을 포기한다(한 번의 실패는 재고 조각이 바뀌면 풀릴 수 있다).
    std::int32_t detourLimitSteps = 60; // 우회 경로가 거친 격자로 이 걸음(한 걸음 4칸)을 넘으면 그 거점을 포기한다.
    double linkForceRatio = 1.0;      // 자기 화력 합이 적 화력 합의 이 배수 이상일 때만 적 섬에 직접 잇는다(우세할 때의 마무리).
    double linkScore = 1000.0;        // 연결 거점의 점수다. 통상 거점보다 항상 높고 구출 거점만 이를 앞선다.
    double saturationRatio = 2.0;     // 지금 피해율이 기간 안에 표적 체력의 이 배수를 넘게 줄 수 있으면 과잉으로 보고 추가 배치 점수를 최소(1)로 낮춘다.
    std::int32_t coveredDivisor = 4;  // 기존 화력이 충분한 표적의 배치 점수를 나누는 값이다.
    double partialPenalty = 0.6;      // 부분적으로 덮인 표적의 배치 점수 감점 비율(덮인 정도에 곱한다)이다.
    std::int32_t workshopValue = 70;  // 워크샾의 전략 가치다.
    std::int32_t templeValue = 60;    // 신전의 전략 가치다.
    std::int32_t priestValue = 90;    // 취약한(신전을 잃은) 사제의 전략 가치다.
    std::int32_t shieldedPriestValue = 15; // 신전이 살아 있어 아직 잡기 어려운 사제의 가치다.
    std::int32_t supplyValue = 20;    // 공급 시설의 가치다.
    std::int32_t altarValue = 18;     // 제단의 가치다.
    std::int32_t carrierValue = 12;   // 운반체의 가치다.
    std::int32_t genericValue = 10;   // 일반 시설의 가치다(기존 AI의 기본 10과 같다).
    std::int32_t blockerValue = 5;    // 방어벽의 가치다(기존 AI의 5와 같다).
    std::int32_t homeThreatValue = 80; // 자기 신전을 사거리에 둔 적 사격 시설에 더하는 가치다(본진 방어 우선).
    std::int32_t rescueValue = 400;   // 자기 사제를 붙잡은 운반체/제단에 더하는 가치다.
    std::int32_t workshopDropBonus = 40; // 배치 표적 점수에 더하는 워크샾 가산이다.
    std::int32_t templeDropBonus = 40;   // 신전 가산이다.
    std::int32_t priestDropBonus = 50;   // 취약한 사제 가산이다.
    std::int32_t supplyDropBonus = 10;   // 공급 시설 가산이다.
    std::int32_t rescueDropBonus = 600;  // 구출 표적 가산이다. 중복 화력 감점을 받지 않는다.
};
// 세 판본이 공유하는 기본 가중치다.
const AiImprovedWeights& DefaultAiImprovedWeights();

// 전진 거점 하나다. 다리의 목적지 좌표와 그 거점이 노리는 표적이다.
struct AiImprovedFoothold {
    bool valid{};           // 거점이 정해져 있으면 참이다.
    std::uint32_t target{}; // 노리는 표적의 객체 번호다.
    float x{}, y{};         // 다리를 보낼 좌표다.
    double score{};         // 고를 때의 점수다(추가 성과 × 거리 할인 − 위험).
    bool rescue{};          // 자기 사제 구출 거점이면 참이다.
    float wayX{}, wayY{};   // 지금 다리를 보낼 경유점이다. 직선으로 닿는 거점이면 x/y와 같고, 우회 중이면 우회 경로 위에서 지금 직선으로 닿는 가장 먼 지점이다.
    bool detour{};          // 자기 지면에서 거점까지의 직선이 막혀 우회 경로를 따르는 중이면 참이다.
    bool link{};            // 적 섬에 다리를 직접 잇는 연결 거점이면 참이다. 좌표는 적 신전(또는 사제)의 중심이며 열린 하늘·사거리 조건을 보지 않는다.
};
// 마지막 평가가 낸 결론이다. 관측(로그·덤프)용이며 게임 판단에는 쓰지 않는다.
enum class AiImprovedReason : std::uint8_t {
    None,         // 아직 평가하지 않았다.
    NoEnemy,      // 주 적이 없다.
    AbilityOff,   // 미션이 다리/접근 기능을 껐다.
    EconomyFirst, // 자원 연결이 먼저다.
    NoTarget,     // 노릴 표적이 없다.
    AllCovered,   // 모든 표적을 기존 화력이 충분히 덮고 있다.
    TooDangerous, // 남은 후보가 모두 손실 상한을 넘는다.
    Blocked,      // 남은 후보 지점이 모두 섬·시설 위이거나, 자기 지면에서 그 지점까지 직선으로도 우회로도 닿을 수 없다.
    Outgunned,    // 적 화력이 자기 화력보다 훨씬 커서 전진하지 않고 본진에서 버틴다.
    InPosition,   // 이미 표적 가까이에 자기 지면이 있어 다리가 더 필요 없다.
    Selected,     // 새 거점을 골랐다.
    Kept,         // 기존 거점을 유지했다.
    Reached,      // 다리가 거점에 도달했다.
    Failed,       // 다리가 막혔거나 정체해 거점을 포기했다.
    Losses        // 손실이 커서 거점을 포기했고 후퇴 시간 동안 새 거점을 열지 않는다.
};
// AiImprovedReason의 영어 이름이다(로그·덤프용).
const char* AiImprovedReasonName(AiImprovedReason reason);
// 다리 전략이 거점으로 한 번 진행한 결과다(RawAiBridgeStrategies::Foothold의 반환값과 같다).
enum class AiFootholdStatus : std::uint8_t {
    Gated,    // 신전·그래프·기능·디버그 관문에 막혀 아무것도 하지 않았다.
    Waiting,  // 다음 행동 기한 전이라 기다렸다.
    Advanced, // 기존 다리 진행(시작점 선택·탐색·배치·재고 대기)을 한 단계 실행했다.
    Failed    // 기존 다리 진행이 시간 초과로 실패를 돌려주었다.
};
// 표적 하나에 대한 평가 메모다. 배치 표적 점수 보정이 번호로 찾아 쓴다.
struct AiImprovedTargetNote {
    std::uint32_t sid{};   // 표적 번호다(오름차순으로 보관한다).
    AiTargetKind kind{};   // 전략적 종류다.
    double coverage{};     // 이 표적이 지금 받고 있는 실제 피해율(예정 화력 포함)이 기간 안에 체력을 덮는 정도 0..1이다.
    bool saturated{};      // 피해율이 과잉(saturationRatio 이상)이면 참이다. 이 표적을 노리는 추가 배치는 점수를 최소(1)로 낮춘다.
    std::int32_t value{};  // 전략 가치다.
    bool rescue{};         // 자기 사제를 붙잡고 있으면 참이다.
    bool vulnerablePriest{}; // 신전을 잃어 잡을 수 있는 사제면 참이다.
};
// 방금 배치한 시설이 곧 낼 화력의 예약이다. 같은 표적에 대한 중복 투자를 줄인다.
struct AiImprovedReservation {
    std::uint32_t target{}; // 화력을 받을 표적 번호다.
    float dps{};            // 예정 초당 피해다.
    double until{};         // 이 시각까지만 인정한다.
};
// 표적 하나의 체력 표본이다. 두 시점의 체력으로 실제 피해율을 잰다(어느 화력이 누구를 쏘는지 추정하지 않고 결과를 본다).
struct AiImprovedDamageSample {
    std::uint32_t sid{};      // 표적 번호다(오름차순으로 보관한다).
    std::int32_t olderHp{};   // 더 오래된 표본의 체력이다.
    double olderTime{};       // 더 오래된 표본의 시각이다.
    std::int32_t recentHp{};  // 최근 표본의 체력이다.
    double recentTime{};      // 최근 표본의 시각이다.
};
// 잠시 거점 후보에서 뺀 표적이다(도달했거나 실패한 경우).
struct AiImprovedHold {
    std::uint32_t sid{}; // 표적 번호다.
    double until{};      // 이 시각까지 제외한다.
};
// 관측용 횟수 기록이다. 반복 비교(기존/개선)의 지표로 쓴다.
struct AiImprovedCounters {
    std::uint32_t evaluations{};  // 전략 평가 횟수다.
    std::uint32_t selections{};   // 새 거점 선택 횟수다.
    std::uint32_t reached{};      // 거점 도달 횟수다.
    std::uint32_t failed{};       // 다리 실패/정체로 포기한 횟수다.
    std::uint32_t losses{};       // 손실 한도를 넘어 후퇴한 횟수다.
    std::uint32_t bridgeTicks{};  // 거점용 다리 진행을 실행한 프레임 수다.
    std::uint32_t adjusted{};     // 배치 표적 점수를 바꾼 횟수다.
    std::uint32_t covered{};      // 충분히 덮인 표적으로 감점한 횟수다(과잉 화력으로 거부한 경우 포함).
    std::uint32_t vetoedRepeats{}; // 반복 배치를 막은 횟수다.
    std::uint32_t deployments{};  // 예정 화력을 기록한 배치 횟수다.
};
// AI 하나의 개선 전략 상태다. Session이 AI 본체(0xb08)와 별도로 소유하며 AI가 사라지면 함께 버린다.
// 저장/복구 대상이 아니다. 불러온 뒤에는 현재 월드에서 다시 계산한다.
struct AiImprovedPlan {
    AiPolicy policy{AiPolicy::Legacy1078}; // 이 AI의 전략 판본이다.
    std::uint32_t owner{};          // 소유자 번호다.
    double nextEvaluation{};        // 다음 평가 시각이다.
    AiImprovedFoothold foothold;    // 현재 거점이다.
    bool overriding{};              // 기존 다리 경로 상태를 거점용으로 쓰는 중이면 참이다.
    std::uint32_t generation{};     // 새 거점을 고를 때마다 1씩 오르는 번호다.
    std::uint32_t pathGeneration{}; // 기존 다리 경로 상태가 어느 거점 번호용으로 초기화되었는지다. 다르면 경로 상태를 다시 초기화한다.
    double footholdSince{};         // 현재 거점을 고른 시각이다.
    double lastProgress{};          // 마지막으로 거점에 실제로 가까워진 시각이다.
    double bestDistance{};          // 다리 끝이 거점에 가장 가까웠던 거리다.
    double geyserIdleSince{-1.0};   // 자원 다리가 할 일이 없어진 시각이다(-1이면 할 일이 있다).
    double idleGrantUntil{};        // 자원 다리가 한가해서 공격 거점에 다리를 내준 기한이다(0이면 내주지 않았다).
    std::int32_t lastGuns{};        // 지난 평가의 자기 사격 시설 수다.
    std::vector<double> lossTimes;  // 최근 손실 창 안에 자기 사격 시설을 잃은 시각들이다(시설 하나에 한 칸).
    double retreatUntil{};          // 이 시각까지는 새 거점(구출 제외)을 열지 않는다(0이면 후퇴 중이 아니다).
    std::int32_t searchFailures{};  // 현재 거점에서 기존 다리 탐색이 연속으로 실패한 횟수다. 진척이 있으면 0으로 돌아간다.
    std::vector<AiImprovedHold> holds;   // 잠시 제외한 표적이다.
    std::vector<AiImprovedReservation> reservations; // 예정 화력이다.
    std::vector<AiImprovedTargetNote> targets;       // 지난 평가의 표적 메모다(번호 오름차순).
    std::vector<AiImprovedDamageSample> samples;     // 표적별 체력 표본이다(번호 오름차순). 사라진 표적의 표본은 다음 평가에서 버린다.
    AiImprovedReason reason{AiImprovedReason::None}; // 지난 평가의 결론이다.
    AiImprovedCounters counters;    // 관측용 횟수다.
};

// 표적의 전략 가치를 돌려준다. 종류별 기본값에 사격 시설의 위협(초당 피해), 본진 위협, 구출 가산을 더하고 주 적이 아니면 절반으로 줄인다(구출은 줄이지 않는다).
std::int32_t AiTargetValue(const AiImprovedWorld& world, const AiImprovedUnit& target, const AiImprovedWeights& weights);
// 표적의 체력 표본을 갱신하고 지금까지 관측한 실제 피해율(초당 체력 감소, 음수면 0)을 돌려준다. 표본이 없던 표적은 0이다.
// 같은 번호가 다른 객체로 바뀌어 체력이 늘었으면 피해율은 0이고 표본은 창 간격 뒤 새 값으로 넘어간다.
double ObserveAiDamage(AiImprovedDamageSample& sample, std::int32_t hp, double now, const AiImprovedWeights& weights);
// 아직 기한이 남은 예정 화력 가운데 이 표적 몫의 합이다.
double AiReservedDps(const std::vector<AiImprovedReservation>& reservations, std::uint32_t target, double now);
// 피해율이 기간 안에 표적 체력을 얼마나 덮는지 0..1로 돌려준다. 체력이 1 미만이면 1로 본다.
double AiCoverage(std::int32_t hp, double dps, double horizonSeconds);
// 우회 경로를 찾는 거친 격자다. 지도를 4칸 블록 64×64개로 나누고, 자기 다리·본진이 있는 블록에서 남의 섬·다리·시설이 없는 블록만 밟아 가는 걸음 수를 적는다.
// 원본 다리 탐색은 목표와의 거리만 줄여 가므로 섬을 돌아가지 못한다. 이 격자의 경로를 경유점 삼아 한 구간씩 직선으로 이어 가게 한다.
struct AiRouteField {
    static constexpr std::int32_t kCell = 4;   // 블록 한 변의 칸 수다.
    static constexpr std::int32_t kSize = 64;  // 한 변의 블록 수다(256칸 지도).
    std::array<std::int16_t, kSize * kSize> steps{};  // 자기 지면에서의 걸음 수다. 닿지 못하면 -1이다.
    std::array<std::int16_t, kSize * kSize> parent{}; // 한 걸음 앞 블록의 번호다. 출발 블록과 닿지 못한 블록은 -1이다.
};
// 우회 격자를 만든다. 출발 블록은 번호 오름차순으로 넣고 이웃은 동·남·서·북 순서로 넓혀 같은 입력이면 같은 경로가 나온다.
// 점유 조회(world.cell)가 없으면 모든 블록을 지날 수 있다.
AiRouteField BuildAiRouteField(const AiImprovedWorld& world);
// 거점 좌표 하나를 평가한다. 지도 밖·막힌 칸·이미 자기 지면 가까이·손실 상한 초과·직선 경로 차단이면 값이 없고, 아니면 점수를 돌려준다.
// 직선이 막혀 있으면 우회 격자의 걸음 수(×4칸)를 다리 거리로 쓰며, 우회로도 닿지 못하거나 걸음 한도를 넘으면 값이 없다.
// reason에는 값이 없는 이유(TooDangerous/Blocked/InPosition)를 적는다.
std::optional<double> ScoreAiFootholdPoint(const AiImprovedWorld& world, const AiImprovedTargetNote& note, const AiImprovedUnit& target, double x, double y, const AiImprovedWeights& weights, AiImprovedReason& reason);
// 표적 메모에서 가장 점수가 높은 거점을 고른다. 표적마다 "가장 가까운 자기 지면 방향"과 여덟 방위로, 사거리 안의 세 가지 거리만큼 물러난 열린 하늘 지점을 견준다(우회·측면 후보).
// 자기 다리가 이미 사거리 안에 닿은 표적은 다리 대신 배치에 맡긴다(InPosition).
// 제외 중인 표적과 필요 가치가 작은 표적은 건너뛴다. 동점은 표적 번호가 작은 쪽, 그다음 방향 번호가 작은 쪽이다.
// rescueOnly가 참이면(자원 연결이 아직 먼저일 때) 자기 사제 구출 표적만 후보로 삼는다.
AiImprovedFoothold ChooseAiFoothold(const AiImprovedWorld& world, const AiImprovedPlan& plan, const AiImprovedWeights& weights, AiImprovedReason& reason, bool rescueOnly = false);
// 전략을 한 번 평가한다. 표적 메모·예정 화력·제외 목록을 갱신하고 거점을 유지/교체/해제한다. 평가 주기와 무관하게 호출 즉시 계산한다.
void EvaluateAiImprovedPlan(AiImprovedPlan& plan, const AiImprovedWorld& world, const AiImprovedWeights& weights);
// 기존 AI의 배치 표적 점수를 보정한다. 구출 표적은 크게 올리고, 핵심 표적은 유한하게 올리며, 이미 충분한 피해를 받고 있는 표적은 낮춘다.
// 피해율이 과잉인 표적(구출 제외)은 최소 점수 1을 돌려준다. 기존 전략이거나 메모에 없는 표적이거나 점수가 0 이하면 입력을 그대로 돌려준다.
std::int32_t AdjustAiDropScore(AiImprovedPlan& plan, std::uint32_t target, std::int32_t score, const AiImprovedWeights& weights);
// 기존 AI가 "방금 성공한 배치를 한 번 더" 하려 할 때 허용할지 돌려준다. 표적이 이미 충분히 덮였으면(구출 표적 제외) 막는다.
bool AllowAiRepeat(AiImprovedPlan& plan, std::uint32_t target);
// 거점용 다리 진행의 결과와 현재 다리 끝 좌표를 기록한다. 도달·실패·무진척 기한 초과를 판단해 거점을 해제하고 표적을 잠시 제외한다.
// pathValid가 거짓이면 아직 시작점이 없다는 뜻이며 진척으로 세지 않는다.
// now는 게임 논리 시각, bridgePeriod/bridgeStock은 다리 보충 주기(초)와 재고 목표 개수다.
void NoteAiBridgeProgress(AiImprovedPlan& plan, AiFootholdStatus status, bool pathValid, double pathX, double pathY, double now, double bridgePeriod, std::int32_t bridgeStock, const AiImprovedWeights& weights);
// 방금 배치한 시설의 예정 화력을 표적에 예약한다. 다음 평가부터 같은 표적의 덮임에 반영된다.
void NoteAiDeployment(AiImprovedPlan& plan, std::uint32_t target, float dps, double now, const AiImprovedWeights& weights);
// 관측용 한 줄 요약이다(정책·결론·거점·횟수). 탭으로 구분하며 로그와 상태 덤프가 같은 형식을 쓴다.
std::string DescribeAiImprovedPlan(const AiImprovedPlan& plan);
}
