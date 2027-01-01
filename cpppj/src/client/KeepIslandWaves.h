// 21차 캠페인 "Twisted Tide"의 웨이브 진행(카운트다운·출현 순서·승패·집계)만 계산한다. 월드와 화면은 모른다.
// 사용: KeepIslandWaves waves(stage,rules,spawn); 프레임마다 waves.Advance(게임 시간 차이); 적이 전투로 사라지면 EnemyKilled, 신전에 닿아 사라지면 EnemyArrived, 신전이 파괴되면 TempleLost를 부른다.
// 게임 시간만 받으므로 일시 정지하면 같이 멈춘다. (2026-12-30 CP1595: 21차 캠페인)
#pragma once
#include "client/KeepIslandStages.h"
#include <deque>
#include <functional>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandSpawn, KeepIslandPhase, KeepIslandWaves 형식이 있다.
namespace netstorm::client {
struct KeepIslandSpawn { double at{};std::string unit;int tier{},path{}; }; // 나올 적 하나다: 웨이브 시작 뒤의 초, 종류, 단계, 갈래.
enum class KeepIslandPhase { Countdown,Wave,Won,Lost }; // 다음 웨이브 대기, 출현·전투, 승리, 패배다.
// 한 웨이브의 묶음을 출현 시각 순서로 편다. 자료의 시각을 pace배로 늘리고 같은 갈래는 minGap초 이상 띄우며 restEvery마리마다 restSeconds초를 더 쉰다. 뒤로 민 시간은 그 뒤의 적 모두에 더한다.
std::vector<KeepIslandSpawn> KeepIslandSpawnList(std::span<const KeepIslandGroup> groups,const KeepIslandSpawnRules& rules);
double KeepIslandWaveHp(int wave,const KeepIslandRules& rules); // 0부터 센 웨이브에 나오는 적의 HP 배율이다. 첫 웨이브가 1이고 rules.lateAfter번째를 지나면 더 빨리 는다. (2026-12-30 CP1601: 21차 조정)
double KeepIslandStageWaveHp(const KeepIslandStage& stage,int wave,const KeepIslandRules& rules); // 이 스테이지의 적 HP 배율이다. 무한 모드는 자료의 마지막 웨이브까지 위의 공통 식을 쓰고 그 뒤로는 복리로 늘린다. 네 판본의 값이 같도록 거듭제곱 함수 대신 차례로 곱한다. (2027-01-01 CP1612: CP-KYIS-9)
std::string KeepIslandClock(double seconds); // 초를 'M:SS'로 바꾼다. 0초가 되기 전에는 1초로 올려 보인다.
// 스테이지 하나의 진행 상태다.
class KeepIslandWaves {
public:
    KeepIslandWaves(const KeepIslandStage& stage,const KeepIslandRules& rules,std::function<void(const KeepIslandSpawn&)> spawn); // spawn은 적 하나를 월드에 내보낸다. 자료는 이 객체보다 오래 살아야 한다.
    KeepIslandPhase Phase() const { return phase_; } // 현재 단계다.
    int Wave() const { return wave_; } // 다음 또는 현재 웨이브 번호(0부터)다.
    int WaveCount() const { return stage_.endless ? 0 : static_cast<int>(stage_.waves.size()); } // 전체 웨이브 수다. 끝이 없는 무한 모드는 0이다.
    bool Finished() const { return phase_==KeepIslandPhase::Won || phase_==KeepIslandPhase::Lost; } // 승패가 정해졌는지다.
    int Remaining() const { return static_cast<int>(queue_.size())+alive_; } // 아직 나오지 않은 적과 살아 있는 적의 합이다.
    double Countdown() const { return countdown_; } // 남은 카운트다운(초)이다.
    double Elapsed() const { return elapsed_; } // 일시 정지를 뺀 플레이 시간(초)이다.
    int Kills() const { return kills_; } // 전투로 파괴한 적 수다.
    std::optional<std::int64_t> Money() const { return money_; } // 승패가 정해진 순간의 플레이어 스톰파워다(소수 버림). 정해지기 전에는 빈 값이며 그 뒤의 파괴와 채취로 바뀌지 않는다. (2027-01-01 CP1612: CP-KYIS-8)
    void SettleMoney(double money); // 승패가 정해진 순간의 금액을 한 번만 적는다. 아직 정해지지 않았거나 이미 적었으면 아무것도 하지 않는다. (2027-01-01 CP1612: CP-KYIS-8)
    bool StartNow(); // 카운트다운 중이면 다음 웨이브를 곧바로 시작하고 참이다. 보너스는 없다.
    void Advance(double seconds); // 게임 시간만큼 진행한다. 한 번에 긴 시간이 들어와도 카운트다운과 출현 순서를 건너뛰지 않는다.
    void EnemyKilled(); // 살아 있는 적 하나가 전투로 파괴되었다.
    void EnemyArrived(); // 살아 있는 적 하나가 신전에 닿아 사라졌다(파괴 수에 세지 않는다).
    void TempleLost(); // 신전이 파괴되었다. 이미 이긴 뒤에는 바뀌지 않는다.
private:
    void Begin(); // 현재 번호의 웨이브를 시작한다.
    void Settle(); // 나올 적과 살아 있는 적이 없으면 다음 카운트다운 또는 승리로 넘어간다.
    const KeepIslandStage& stage_;const KeepIslandRules& rules_;std::function<void(const KeepIslandSpawn&)> spawn_; // 자료와 출현 장치다.
    std::deque<KeepIslandSpawn> queue_; // 아직 나오지 않은 적이다.
    KeepIslandPhase phase_{KeepIslandPhase::Countdown};int wave_{},alive_{},kills_{};double countdown_{},waveTime_{},elapsed_{};std::optional<std::int64_t> money_; // 단계, 번호와 집계, 카운트다운·웨이브 시작 뒤·전체 시간, 승패가 난 순간의 금액이다.
};
}
