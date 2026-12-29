// 20차 개선 AI: 자기 사제가 위험한 곳으로 채집하거나 건설하러 가지 않게 하는 판단이다. 규칙과 예외는 docs/ai-priest-safety-contract-20261229.md에 있다.
// 사제는 신전 곁이 제자리다. 신전이 공격받아도 다른 곳으로 달아나지 않는다. 회수·제단·희생 의식·미션 대본의 이동에는 관여하지 않는다.
// 위 절반은 Session·난수·벽시각에 의존하지 않는 순수 계산이고, 아래 AiPriestGuard는 그 계산을 기존 사제 행동의 채집·건설 요청 앞뒤에 끼워 넣는 연결 계층이다.
// 사용법: AiImprovedDirector가 평가 주기마다 AiPriestPlan의 위협 자료를 채운다. Session은 건설 후보마다 Candidate, 탐색 뒤 Settle,
//         이동 요청 자리에서 Build/Collect, 프레임마다 사제 행동 앞에서 Watch를 부른다. 기존 전략 AI에는 계획이 없어 모든 호출이 원래 동작을 그대로 한다.
// (2026-12-29 신규: CP1592 CP-AISAFE)
#pragma once
#include "o/AiImprovedStrategy.h"
#include <functional>
#include <vector>

namespace netstorm::o { // 게임 규칙 계산만 두며 UI·설정 파일·Session에 의존하지 않는다.
// 사제가 가려는 까닭이다. 머무는 시간과 감수할 위험이 다르다.
enum class AiPriestErrand : std::uint8_t {
    None,    // 허락한 채집이나 건설이 없다. 신전 곁에 있거나 원래 행동이 정한 다른 일을 한다.
    Build,   // 건물을 세운다.
    Rebuild, // 신전이나 워크샾이 하나도 없어 다시 세운다.
    Collect  // 간헐천이나 크리스털을 거둔다.
};
// 사제 안전 수치다. 네 판본(cpppj·dotnetpj·webpj/elecpj)이 같은 값을 쓴다.
struct AiPriestSafetyWeights {
    double rangeMargin = 1.5;      // 시설의 사거리에 더하는 여유 칸이다.
    double lineHalfWidth = 2.5;    // 캐논 사선의 중심에서 양쪽으로 위험하다고 보는 칸 수다.
    double coneCosine = 0.766044443118978; // 윈드 아처가 보는 방향에서 양쪽으로 위험하다고 보는 각도의 코사인이다(실제 30도에 여유 10도를 더한 40도).
    double checkSeconds = 0.5;     // 이동하거나 서 있는 사제를 다시 살피는 간격(게임 초)이다.
    double buildSeconds = 12.0;    // 보통 건설 자리에서 견뎌야 한다고 보는 시간이다. 새 건물도 함께 공격받으므로 넉넉히 잡는다.
    double workSeconds = 2.0;      // 도착해 건설을 시작하기까지의 시간이다. 건물은 스스로 완성되므로 사제는 곧 신전으로 돌아간다. 다시 세울 때의 위험은 이 시간으로 본다.
    double collectSeconds = 4.0;   // 채집하는 동안 머무는 시간으로 본다.
    double enterRatio = 0.25;      // 예상 피해가 현재 체력의 이 비율을 넘으면 새로 들어가지 않는다.
    double urgentRatio = 0.5;      // 신전·워크샾을 다시 세울 때의 비율이다.
    double leaveMargin = 0.25;     // 이미 가고 있거나 채집 중일 때는 위 비율에 이만큼 더 넘어야 그만둔다(같은 자리를 오가지 않게 한다).
    double lastResortRatio = 0.9;  // 안전한 건설 자리가 하나도 없고 다시 세워야 할 때 가장 덜 위험한 자리에 허용하는 비율이다.
    double holdSeconds = 30.0;     // 위험해서 포기한 자리를 후보에서 빼는 시간이다.
    double holdRadius = 3.0;       // 포기한 자리 둘레에서 함께 빼는 칸 수다.
};
// 네 판본이 공유하는 기본 수치다.
const AiPriestSafetyWeights& DefaultAiPriestSafetyWeights();

// 사제가 지나갈 경로의 한 점이다. 시각은 실제 경로 계산이 정한 도착 시각(게임 초)이다.
struct AiPriestRoutePoint {
    float x{}, y{}; // 칸 단위 위치다.
    double time{};  // 이 점에 닿는 시각이다.
};
// 위험해서 잠시 뺀 자리다.
struct AiPriestHold {
    float x{}, y{}; // 포기한 자리다.
    double until{}; // 이 시각까지 뺀다.
};
// 관측용 횟수다.
struct AiPriestCounters {
    std::uint32_t refusedSpots{};  // 위험해서 뺀 건설 후보 수다.
    std::uint32_t refusedMoves{};  // 목적지나 경로가 위험해서 보내지 않은 횟수다.
    std::uint32_t retreats{};      // 채집이나 건설을 하러 가다가 위험해져 신전으로 돌아간 횟수다.
    std::uint32_t lastResorts{};   // 안전한 자리가 없어 가장 덜 위험한 자리를 고른 횟수다.
};
// AI 하나의 사제 안전 상태다. 개선 전략 계획과 함께 생기고 사라지며 저장하지 않는다.
struct AiPriestPlan {
    std::vector<AiImprovedUnit> guns;            // 사제를 쏠 수 있는 적 사격 시설이다(번호 오름차순).
    bool rebuilding{};                           // 신전이나 워크샾이 하나도 없으면 참이다.
    std::vector<AiPriestHold> holds;             // 잠시 뺀 자리다.
    double nextCheck{};                          // 다음에 사제를 살필 시각이다.
    AiPriestErrand errand{AiPriestErrand::None}; // 지금 하러 간 일이다.
    double workUntil{};                          // 이 시각까지는 도착해서 건설을 시작하도록 둔다. 지나면 신전으로 돌아간다.
    float errandX{}, errandY{};                  // 실제 경로가 끝나는 곳이다. 다른 곳으로 가는 중이면 미션 대본이 옮기는 것으로 보고 막지 않는다.
    bool fallbackValid{};                        // 이번 건설 탐색에서 위험해서 뺀 후보가 있으면 참이다.
    bool fallbackHeld{};                         // 그 자리가 잠시 뺀 자리면 참이다. 그렇지 않은 후보가 있으면 그쪽을 쓴다.
    double fallbackThreat{};                     // 뺀 후보 가운데 가장 낮은 위험도다.
    float fallbackX{}, fallbackY{};              // 그 자리다.
    bool lastResort{};                           // 목적지가 가장 덜 위험한 자리로 고른 것이면 참이다.
    AiPriestCounters counters;                   // 관측용 횟수다.
};

// 그 까닭으로 목적지에 머무는 시간(초)이다.
double AiPriestStaySeconds(AiPriestErrand errand, const AiPriestSafetyWeights& weights);
// 그 까닭으로 감수할 피해의 비율이다.
double AiPriestRiskRatio(AiPriestErrand errand, const AiPriestSafetyWeights& weights);
// 이 시설이 (x,y)를 쏠 수 있는지 본다. 사거리에 여유를 더하고, 방향이 제한된 시설은 쏠 수 있는 방향만 인정한다.
bool AiPriestInFire(const AiImprovedUnit& gun, double x, double y, const AiPriestSafetyWeights& weights);
// (x,y)를 쏠 수 있는 살아 있는 적 시설의 초당 피해 합이다.
double AiPriestThreatAt(const std::vector<AiImprovedUnit>& guns, double x, double y, const AiPriestSafetyWeights& weights);
// 경로를 따라가는 동안 받을 피해다. 이웃한 두 점 사이를 한 칸 간격으로 나눠 위험도와 걸리는 시간을 곱해 더한다.
double AiPriestRouteDamage(const std::vector<AiImprovedUnit>& guns, const std::vector<AiPriestRoutePoint>& route, const AiPriestSafetyWeights& weights);
// 예상 피해를 받아들일지 돌려준다. 체력이 1 이하면 피해가 0일 때만 참이다.
bool AiPriestAccepts(double damage, std::int32_t hp, double ratio);
// (x,y)가 잠시 뺀 자리 근처인지 본다.
bool AiPriestHeld(const AiPriestPlan& plan, double x, double y, double now, const AiPriestSafetyWeights& weights);
// (x,y)를 잠시 뺀다. 기한이 지난 항목은 함께 지운다.
void HoldAiPriestSpot(AiPriestPlan& plan, double x, double y, double now, const AiPriestSafetyWeights& weights);
// 평가 주기의 스냅샷에서 사제 판단에 쓰는 자료만 옮긴다. 잠시 뺀 자리와 이동 상태는 그대로 둔다.
void UpdateAiPriestPlan(AiPriestPlan& plan, const AiImprovedWorld& world);

// 관측용 한 줄이다(뺀 후보·거부한 이동·물러남·마지막 선택 횟수).
std::string DescribeAiPriestPlan(const AiPriestPlan& plan);

// 연결 계층이 현재 사제를 읽고 원래 이동을 실행하는 경계다. 모두 Session이 공급한다.
struct AiPriestGuardHooks {
    std::function<AiPriestPlan*(std::uint32_t)> plan; // token의 사제 상태다. 기존 전략 AI면 nullptr이다.
    std::function<bool(std::uint32_t)> priest; // 이 객체가 사제면 참이다. 골렘 등 다른 운반체는 검사하지 않는다.
    std::function<std::array<float, 2>(std::uint32_t)> position; // 객체의 현재 위치다.
    std::function<std::int32_t(std::uint32_t)> hitPoints; // 객체의 현재 체력이다.
    std::function<bool(std::uint32_t)> occupied; // 의식 중이거나 건설 예약이 있어 움직이면 안 되면 참이다.
    std::function<std::vector<AiPriestRoutePoint>(std::uint32_t)> route; // 지금 자리부터 남은 경로다. 멈춰 있으면 비어 있다.
    std::function<void(std::uint32_t)> stop; // 진행 중인 이동을 없앤다.
    std::function<void(std::uint32_t, std::uint32_t)> home; // (token, 사제) 원래 신전 복귀다. 이미 신전 곁이거나 신전이 없으면 아무 일도 하지 않는다.
    std::function<void(std::uint32_t, std::string_view)> log; // 관측용 한 줄이다. 비어 있으면 남기지 않는다.
};
// 기존 사제 행동의 이동 요청을 감싸는 판단이다. 상태는 계획에만 두고 자신은 갖지 않는다.
class AiPriestGuard {
public:
    // now는 게임 논리 시각의 참조다.
    AiPriestGuard(const double& now, AiPriestGuardHooks hooks, AiPriestSafetyWeights weights = DefaultAiPriestSafetyWeights());
    // 건설 탐색을 시작할 때 이번 탐색의 가장 덜 위험한 후보를 비운다.
    void BeginSearch(std::uint32_t token) const;
    // 건설 후보 하나를 받아들일지 돌려준다. legal은 원래 배치 판정이며 필요할 때만 부른다. 위험해서 뺀 합법 후보는 가장 덜 위험한 것을 기억한다.
    bool Candidate(std::uint32_t token, std::uint32_t priest, float x, float y, const std::function<bool()>& legal) const;
    // 탐색이 자리를 찾지 못했을 때 대신 쓸 가장 덜 위험한 자리다. 다시 세워야 하거나 required(자리가 없으면 자기 건물을 파는 다이스)일 때만 준다.
    bool Settle(std::uint32_t token, bool required, float& x, float& y) const;
    // 건설 자리로 보낸다. 위험하면 보내지 않고 신전으로 돌려보낸 뒤 거짓을 돌려준다.
    bool Build(std::uint32_t token, std::uint32_t priest, float x, float y, const std::function<void()>& move) const;
    // 채집 대상으로 보낸다. 위험하면 보내지 않고 신전으로 돌려보낸 뒤 거짓을 돌려준다.
    bool Collect(std::uint32_t token, std::uint32_t priest, float x, float y, const std::function<void()>& move) const;
    // 채집 후보로 받아들일지 돌려준다.
    bool Allows(std::uint32_t token, std::uint32_t priest, float x, float y) const;
    // 채집이나 건설을 하러 간 사제를 살핀다. 신전으로 돌려보냈으면 참이며 이번 프레임의 사제 행동을 건너뛴다.
    bool Watch(std::uint32_t token, std::uint32_t priest) const;
private:
    // 이 객체가 개선 AI의 사제면 계획을, 아니면 nullptr을 돌려준다.
    AiPriestPlan* Find(std::uint32_t token, std::uint32_t priest) const;
    // 하던 일을 그만두고 신전으로 돌려보낸다.
    void SendHome(std::uint32_t token, AiPriestPlan& plan, std::uint32_t priest) const;
    // 이동을 실행한 뒤 실제 경로까지 더해 다시 판단한다. 위험하면 멈추고 자리를 잠시 뺀다.
    bool Move(std::uint32_t token, AiPriestPlan& plan, std::uint32_t priest, float x, float y, AiPriestErrand errand, double ratio, const std::function<void()>& move) const;
    const double& now_;             // 게임 논리 시각이다.
    AiPriestGuardHooks hooks_;      // Session 경계다.
    AiPriestSafetyWeights weights_; // 안전 수치다.
};
}
