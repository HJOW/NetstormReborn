// 21차 캠페인 "Twisted Tide"의 유닛 업그레이드 규칙이다. 플레이어가 지은 공격 시설과 제네레이터를 레벨 10까지 올린다.
// 사용: 프레임마다 Frame(게임 초), 삭제 전에 Removed(sid), 떠날 때 Clear(). 메뉴는 State(sid)로 문구를 정하고 Request(sid)로 시작한다.
// 공격력·사정거리·에너지 범위는 원래 유닛 종류마다 한 값이다. 값을 읽는 본문의 선택 장치에 힘 배율(Scale: HP·공격력)과 사거리 배율(Range·Reach)을 따로 알려 준다.
// 진행 중에는 원본의 마비 비트로 멈추고, 워크샾 업그레이드와 같은 예측 그림과 건설 효과를 겹쳐 어두워졌다가 아래부터 밝아지게 한다. (2026-12-30 CP1595: 21차 캠페인)
#pragma once
#include "client/KeepIslandStages.h"
#include "o/RawArcSpire.h"
#include "o/SidPool.h"
#include <functional>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandUpgradeReason, KeepIslandUpgradeState, KeepIslandUpgradeHooks 등 형식이 있다.
namespace netstorm::client {
double KeepIslandPowerScale(int level,double percent); // 레벨마다 복리로 커지는 배율이다(20%면 1, 1.2, 1.44 … 10레벨 약 5.16). HP·공격력과 가격에 쓴다. 네 판본의 값이 같도록 거듭제곱 함수 대신 차례로 곱한다. (2026-12-30 CP1596: 10레벨 정책)
double KeepIslandRangeScale(int level,double percent,int maxLevel); // 원래 값의 정해진 비율을 레벨마다 더하되 maxLevel까지만 커지는 배율이다(10%, 3레벨이면 1, 1.1, 1.2 뒤로 계속 1.2). 사정거리와 공급 범위에 쓴다.
double KeepIslandLinearScale(int level,int percent); // 원래 값의 정해진 비율을 레벨마다 더하는 배율이다(5%면 1, 1.05 … 10레벨 1.45). 아크 스파이어의 공격력에 쓴다. (2026-12-30 CP1601: 21차 조정)
enum class KeepIslandUpgradeReason { Ready,Max,Busy,Money }; // 고를 수 있음, 최고 레벨, 진행 중, 돈 부족이다.
struct KeepIslandUpgradeState { int level{},next{},cost{};KeepIslandUpgradeReason reason{}; }; // 지금 레벨, 다음 레벨, 가격, 고를 수 있는지다.
// 세션의 실제 장치다. 모두 필요하다.
struct KeepIslandUpgradeHooks {
    o::SidPool* pool{}; // 실제 객체 풀이다.
    std::function<double()> now; // 게임 시각(초)이다.
    std::function<std::uint32_t(std::string_view)> type; // 유닛 이름의 TYPE 번호다.
    std::function<const o::RiftTypeRecord&(std::uint32_t)> record; // 현재 TYPE 기록이다.
    std::function<bool(o::Sid)> fixed; // 올릴 수 없는 고정 시설(신전·최상위 다리)인지다.
    std::function<std::int32_t(std::uint32_t)> cost; // 이 판의 건설 가격이다.
    std::function<float()> money; // 플레이어의 스톰 파워다.
    std::function<void(float)> pay; // 플레이어의 스톰 파워를 뺀다.
    std::function<std::int32_t(o::Sid)> maxHitPoints; // 배율까지 곱한 최대 HP다.
    std::function<void(o::Sid,std::int32_t)> hitPoints; // 현재 HP를 정한다.
    std::function<o::Sid(o::Sid)> home; // 비행 유닛을 내보낸 시설이다. 없으면 0이다.
    std::function<o::Sid(std::uint32_t)> picture; // 공간에 놓이지 않은 추상 그림을 만든다(생성 표시 2).
    std::function<void(o::Sid,std::uint32_t)> owner; // 소유자를 정한다.
    std::function<void(o::Sid,float,float)> pop; // 월드에 놓는다.
    std::function<void(o::Sid,float)> construct; // 건설 효과를 이 시간 동안 돌린다.
    std::function<void(o::Sid)> destroy,display; // 지우기와 화면 갱신이다.
    std::function<void()> completed; // 완료 소리다.
};
// 스테이지 하나의 업그레이드 상태다.
class KeepIslandUpgrades {
public:
    KeepIslandUpgrades(const KeepIslandUpgradeRules& rules,KeepIslandUpgradeHooks hooks); // 규칙은 이 객체보다 오래 살아야 한다.
    int Level(o::Sid sid) const; // 이 유닛의 레벨(1부터)이다.
    bool Busy(o::Sid sid) const { return running_.contains(sid.value); } // 업그레이드 중인지다.
    double Scale(o::Sid sid) const { return KeepIslandPowerScale(EffectiveLevel(sid),rules_.percent); } // 이 유닛의 최대 HP와 피해에 곱할 배율이다.
    double Range(o::Sid sid) const { return RangeAt(EffectiveLevel(sid)); } // 이 유닛의 사정거리에 곱할 배율이다. (2026-12-30 CP1596: 10레벨 정책)
    double Reach(o::Sid sid) const { return Busy(sid) ? 0 : Range(sid); } // 제네레이터의 공급 반경 배율이다. 진행 중에는 0이라 공급하지 않는다.
    double RangeAt(std::uint32_t type,std::uint32_t owner,float x,float y) const; // 아직 번호를 모르는 표적 질의의 사거리 배율이다. 같은 자리·종류·소유자의 유닛을 찾는다. 놓기 전의 후보나 올리지 않은 유닛은 1이다.
    double TopRange() const { return RangeAt(rules_.maxLevel); } // 가장 높은 레벨의 사거리 배율이다.
    o::ArcSpireLink ArcLink(o::Sid parent,o::Sid other) const; // 이어진 두 아크 스파이어에 쓸 배율이다. 거리와 공격력 모두 둘 중 낮은 레벨을 따르므로 가로와 세로의 값이 다를 수 있다. (2026-12-30 CP1601: 21차 조정)
    std::int32_t Invested(o::Sid sid) const; // 건설 뒤에 업그레이드에 들어간 돈이다. 워크샾처럼 끝난 업그레이드만 세고 진행 중인 것은 넣지 않는다. (2026-12-30 CP1601: 21차 조정)
    std::optional<KeepIslandUpgradeState> State(o::Sid sid) const; // 메뉴에 보일 상태다. 대상이 아니면 빈 값이다.
    bool Request(o::Sid sid); // 값을 치르고 시작한다. 고를 수 없는 상태면 아무것도 바꾸지 않고 거짓이다.
    void Frame(double now); // 끝난 업그레이드를 마무리한다. 게임 시각을 쓰므로 일시 정지하면 함께 멈춘다.
    void Removed(o::Sid sid); // 유닛이 사라지기 전에 부른다. 같은 번호를 받은 다음 유닛에 기록이 남지 않게 한다.
    void Clear() { levels_.clear();running_.clear(); } // 월드를 떠날 때 기록을 비운다.
private:
    std::int32_t Price(std::uint32_t type,int level) const; // 이 레벨에서 다음 레벨로 올리는 값이다. 첫 업그레이드는 건설 가격이고 그다음부터 복리로 비싸진다. 소수는 반올림한다.
    double RangeAt(int level) const { return KeepIslandRangeScale(level,rules_.rangePercent,rules_.rangeMaxLevel); } // 이 레벨의 사거리 배율이다.
    int EffectiveLevel(o::Sid sid) const; // 배율에 쓰는 레벨이다. 비행 유닛은 자기를 내보낸 시설의 레벨을 쓴다.
    struct Work { double until{};o::Sid picture{}; }; // 끝나는 시각과 겹쳐 놓은 그림이다.
    void Finish(o::Sid sid,Work work); // 레벨을 올리고 HP를 가득 채운 뒤 다시 움직이게 한다.
    o::Sid Cover(o::Sid sid); // 본체와 같은 모양의 추상 그림을 겹쳐 놓고 건설 효과를 돌린다.
    void Uncover(o::Sid picture); // 겹쳐 놓은 그림을 지운다.
    const KeepIslandUpgradeRules& rules_;KeepIslandUpgradeHooks hooks_;std::map<std::uint32_t,int> linear_; // 규칙, 장치, 공격력을 더해서 올리는 TYPE과 그 비율(%)이다.
    std::map<std::uint16_t,int> levels_;std::map<std::uint16_t,Work> running_; // 2 이상의 레벨과 진행 중인 유닛이다.
};
}
