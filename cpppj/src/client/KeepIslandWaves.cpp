// "Twisted Tide" 웨이브 진행의 계산이다. (2026-12-30 CP1595: 21차 캠페인)
#include "client/KeepIslandWaves.h"
#include <algorithm>
#include <cmath>
#include <cstdio>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandWaves 형식의 함수 본문이 있다.
namespace netstorm::client {
// 웨이브의 적 묶음을 등장 시각 순서의 개별 적 목록으로 펼친다.
std::vector<KeepIslandSpawn> KeepIslandSpawnList(std::span<const KeepIslandGroup> groups,const KeepIslandSpawnRules& rules) {
    std::vector<KeepIslandSpawn> list;
    for (const auto& group:groups) for (int index=0;index<group.count;++index) list.push_back({group.delay+index*group.gap,group.unit,group.tier,group.path}); // 묶음마다 첫 적은 delay초에, 다음 적은 gap초 간격이다.
    std::stable_sort(list.begin(),list.end(),[](const auto& first,const auto& second) { return first.at<second.at; }); // 같은 시각이면 자료의 순서를 지킨다.
    double shift=0;std::map<int,double> last; // 지금까지 뒤로 민 시간과 갈래마다 마지막 적이 나온 시각이다.
    // 나오는 순서대로 실제 시각을 정한다.
    for (std::size_t index=0;index<list.size();++index) {
        auto& entry=list[index];if (index && index%static_cast<std::size_t>(rules.restEvery)==0) shift+=rules.restSeconds;
        const double wanted=entry.at*rules.pace+shift;const auto before=last.find(entry.path);const double at=std::max(wanted,before==last.end() ? 0.0 : before->second+rules.minGap);
        shift+=at-wanted;entry.at=at;last[entry.path]=at;
    }
    return list;
}
// 웨이브 번호에 percent 증가율을 적용한 적 HP 배율을 돌려준다.
double KeepIslandWaveHp(int wave,const KeepIslandRules& rules) { return (100+wave*rules.hpPerWave+std::max(0,wave+1-rules.lateAfter)*(rules.latePercent-rules.hpPerWave))/100; }
// 무한 모드에서 자료를 넘어선 웨이브 수만큼 복리로 곱한다. 상한은 부르는 쪽이 정한다.
double KeepIslandStageWaveHp(const KeepIslandStage& stage,int wave,const KeepIslandRules& rules) {
    const int last=static_cast<int>(stage.waves.size())-1;if (!stage.endless || wave<=last) return KeepIslandWaveHp(wave,rules);
    double scale=KeepIslandWaveHp(last,rules);for (int step=last;step<wave && std::isfinite(scale);++step) scale*=(100+stage.endless->hpPercent)/100;return scale; // 웨이브마다 한 번씩 곱한다.
}
// 초를 올림해 분:초 문자열로 만든다.
std::string KeepIslandClock(double seconds) { const auto whole=static_cast<long long>(std::max(0.0,std::ceil(seconds)));char text[32];std::snprintf(text,sizeof(text),"%lld:%02lld",whole/60,whole%60);return text; }
KeepIslandWaves::KeepIslandWaves(const KeepIslandStage& stage,const KeepIslandRules& rules,std::function<void(const KeepIslandSpawn&)> spawn):stage_(stage),rules_(rules),spawn_(std::move(spawn)),countdown_(rules.firstCountdown) { if (!spawn_) throw std::invalid_argument("웨이브 진행의 출현 장치 누락"); }
bool KeepIslandWaves::StartNow() { if (phase_!=KeepIslandPhase::Countdown) return false;countdown_=0;Begin();return true; }
void KeepIslandWaves::Advance(double seconds) {
    if (!(seconds>=0)) throw std::out_of_range("웨이브 진행 시간 오류");if (Finished()) return;
    elapsed_+=seconds;double left=seconds;
    if (phase_==KeepIslandPhase::Countdown) { if (left<countdown_) { countdown_-=left;return; }left-=countdown_;countdown_=0;Begin(); }
    waveTime_+=left;
    while (!Finished() && !queue_.empty() && queue_.front().at<=waveTime_) { const auto enemy=queue_.front();queue_.pop_front();++alive_;spawn_(enemy); } // 시각이 된 적을 순서대로 내보내며 그사이 승패가 정해지면 멈춘다.
    Settle();
}
void KeepIslandWaves::EnemyKilled() { if (alive_>0) --alive_;if (!Finished()) ++kills_; }
void KeepIslandWaves::EnemyArrived() { if (alive_>0) --alive_; }
void KeepIslandWaves::TempleLost() { if (!Finished()) { phase_=KeepIslandPhase::Lost;queue_.clear(); } }
void KeepIslandWaves::SettleMoney(double money) { if (Finished() && !money_) money_=static_cast<std::int64_t>(std::max(0.0,std::floor(money))); }
void KeepIslandWaves::Begin() { phase_=KeepIslandPhase::Wave;waveTime_=0;const auto list=KeepIslandSpawnList(stage_.Groups(wave_),rules_.spawn);queue_.assign(list.begin(),list.end()); }
void KeepIslandWaves::Settle() {
    if (phase_!=KeepIslandPhase::Wave || Remaining()) return;if (WaveCount() && wave_+1>=WaveCount()) { phase_=KeepIslandPhase::Won;return; }
    ++wave_;phase_=KeepIslandPhase::Countdown;countdown_=rules_.nextCountdown;
}
}
