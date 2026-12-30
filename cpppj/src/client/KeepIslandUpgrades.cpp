// "Twisted Tide" 유닛 업그레이드의 본문이다. (2026-12-30 CP1595: 21차 캠페인)
#include "client/KeepIslandUpgrades.h"
#include "client/KeepIslandWorld.h"
#include "o/AiImprovedStrategy.h"
#include <algorithm>
#include <bit>
#include <cmath>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandUpgrades 형식의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: kAbstract, kFlyer, kPictureOffset.
namespace {
constexpr std::uint8_t kAbstract=1,kPicture=8,kParalyzed=0x20,kOffMap=7,kGone=3; // 추가 상태의 추상(짓는 중)·예측 그림·마비 비트와 상태의 지도 밖(반납·죽음 포함)·사라짐 비트다.
constexpr std::uint32_t kFlyer=0x100000; // 비행 유닛의 TYPE 부류다.
constexpr float kPictureOffset=0.0010000000474974513F; // 같은 자리의 그림이 본체 앞에 그려지게 하는 원본의 세로 오프셋이다.
}
double KeepIslandPowerScale(int level,double percent) { double scale=1;for (int step=1;step<level;++step) scale*=(100+percent)/100;return scale; } // 레벨을 하나 올릴 때마다 한 번 곱한다.
// 레벨에 따른 사거리 배율을 돌려주며 maxLevel 이후로는 늘지 않는다.
double KeepIslandRangeScale(int level,double percent,int maxLevel) { return (100+(std::min(level,maxLevel)-1)*percent)/100; }
// 원래 값에 레벨마다 같은 양을 더한 배율이다.
double KeepIslandLinearScale(int level,int percent) { return (100+(level-1)*percent)/100.0; }
KeepIslandUpgrades::KeepIslandUpgrades(const KeepIslandUpgradeRules& rules,KeepIslandUpgradeHooks hooks):rules_(rules),hooks_(std::move(hooks)) {
    if (!hooks_.pool || !hooks_.now || !hooks_.type || !hooks_.record || !hooks_.fixed || !hooks_.cost || !hooks_.money || !hooks_.pay || !hooks_.maxHitPoints || !hooks_.hitPoints || !hooks_.home || !hooks_.picture || !hooks_.owner || !hooks_.pop || !hooks_.construct || !hooks_.destroy || !hooks_.display || !hooks_.completed) throw std::invalid_argument("유닛 업그레이드의 장치 누락");
    for (const auto& [name,percent]:rules_.linearDamage) linear_[hooks_.type(name)]=percent; // 이름을 한 번만 번호로 바꾼다.
}
int KeepIslandUpgrades::Level(o::Sid sid) const { const auto found=levels_.find(sid.value);return found==levels_.end() ? 1 : found->second; }
int KeepIslandUpgrades::EffectiveLevel(o::Sid sid) const {
    if (levels_.empty() || !sid.value) return 1;if (const auto own=levels_.find(sid.value);own!=levels_.end()) return own->second;
    const auto raw=hooks_.pool->Slot(sid);if (raw[KeepIslandSlot::kOwner]!=KeepIslandWorld::kPlayer || !(hooks_.record(raw[KeepIslandSlot::kType]).flags2&kFlyer) || (raw[KeepIslandSlot::kState]&kGone)) return 1;
    const auto home=hooks_.home(sid);const auto level=home.value ? levels_.find(home.value) : levels_.end();return level==levels_.end() ? 1 : level->second;
}
// 올린 유닛은 많아야 수십 기라 차례로 찾는다.
double KeepIslandUpgrades::RangeAt(std::uint32_t type,std::uint32_t owner,float x,float y) const {
    if (owner!=KeepIslandWorld::kPlayer) return 1;
    // 업그레이드한 유닛을 돌며 같은 타입과 좌표의 것이 있으면 그 사거리 배율을 찾는다.
    for (const auto& [number,level]:levels_) {
        const auto raw=hooks_.pool->Slot({number});if (raw[KeepIslandSlot::kType]==type && !(raw[KeepIslandSlot::kState]&kGone) && KeepIslandSlot::Real(raw,KeepIslandSlot::kX)==x && KeepIslandSlot::Real(raw,KeepIslandSlot::kY)==y) return RangeAt(level);
    }
    return 1;
}
o::ArcSpireLink KeepIslandUpgrades::ArcLink(o::Sid parent,o::Sid other) const {
    const auto level=std::min(Level(parent),Level(other));const auto found=linear_.find(hooks_.pool->Slot(parent)[KeepIslandSlot::kType]);
    return {RangeAt(level),KeepIslandLinearScale(level,found==linear_.end() ? 0 : found->second)};
}
std::int32_t KeepIslandUpgrades::Price(std::uint32_t type,int level) const { return static_cast<std::int32_t>(std::floor(hooks_.cost(type)*KeepIslandPowerScale(level,rules_.costPercent)+0.5)); }
std::int32_t KeepIslandUpgrades::Invested(o::Sid sid) const {
    const auto found=levels_.find(sid.value);if (found==levels_.end()) return 0;const auto type=std::uint32_t(hooks_.pool->Slot(sid)[KeepIslandSlot::kType]);std::int32_t sum=0;
    for (int step=1;step<found->second;++step) sum+=Price(type,step); // 1레벨부터 지금 레벨 바로 앞까지, 레벨마다 냈던 값을 더한다.
    return sum;
}
std::optional<KeepIslandUpgradeState> KeepIslandUpgrades::State(o::Sid sid) const {
    if (!sid.value || sid.value>=hooks_.pool->Capacity()) return {};const auto raw=hooks_.pool->Slot(sid);const auto type=std::uint32_t(raw[KeepIslandSlot::kType]);
    if (raw[KeepIslandSlot::kOwner]!=KeepIslandWorld::kPlayer || (raw[KeepIslandSlot::kState]&kOffMap) || (raw[KeepIslandSlot::kExtra]&(kAbstract|kPicture)) || type<o::kFirstAssetTypeNumber || hooks_.fixed(sid)) return {};
    const auto& record=hooks_.record(type);const auto kind=o::ClassifyAiTarget(record.flags2,record.group);if (kind!=o::AiTargetKind::Gun && kind!=o::AiTargetKind::Supply) return {};
    const auto level=Level(sid);const auto cost=Price(type,level);if (cost<=0) return {};
    const auto reason=level>=rules_.maxLevel ? KeepIslandUpgradeReason::Max : Busy(sid) ? KeepIslandUpgradeReason::Busy : hooks_.money()<static_cast<float>(cost) ? KeepIslandUpgradeReason::Money : KeepIslandUpgradeReason::Ready;
    return KeepIslandUpgradeState{level,std::min(level+1,rules_.maxLevel),cost,reason};
}
bool KeepIslandUpgrades::Request(o::Sid sid) {
    const auto state=State(sid);if (!state || state->reason!=KeepIslandUpgradeReason::Ready) return false;
    hooks_.pay(static_cast<float>(state->cost));hooks_.pool->AllocatedBytes(sid)[KeepIslandSlot::kExtra]|=kParalyzed;
    running_[sid.value]={hooks_.now()+rules_.seconds,Cover(sid)};return true;
}
void KeepIslandUpgrades::Frame(double now) { const auto works=running_;for (const auto& [number,work]:works) if (now>=work.until && running_.contains(number)) Finish({number},work); } // 마무리하는 중에 목록이 바뀌므로 사본을 돈다.
void KeepIslandUpgrades::Removed(o::Sid sid) {
    const auto found=running_.find(sid.value);const auto picture=found==running_.end() ? o::Sid{} : found->second.picture;running_.erase(sid.value);levels_.erase(sid.value);if (picture.value) Uncover(picture);
}
void KeepIslandUpgrades::Finish(o::Sid sid,Work work) {
    running_.erase(sid.value);Uncover(work.picture);if (hooks_.pool->Slot(sid)[KeepIslandSlot::kState]&kGone) { levels_.erase(sid.value);return; }
    levels_[sid.value]=Level(sid)+1;hooks_.pool->AllocatedBytes(sid)[KeepIslandSlot::kExtra]&=static_cast<std::uint8_t>(~kParalyzed);
    hooks_.hitPoints(sid,hooks_.maxHitPoints(sid));hooks_.display(sid);hooks_.completed();
}
o::Sid KeepIslandUpgrades::Cover(o::Sid sid) {
    const auto source=hooks_.pool->Slot(sid);const auto type=std::uint32_t(source[KeepIslandSlot::kType]),owner=std::uint32_t(source[KeepIslandSlot::kOwner]),frame=KeepIslandSlot::Word(source,KeepIslandSlot::kFrame);
    const float x=KeepIslandSlot::Real(source,KeepIslandSlot::kX),y=KeepIslandSlot::Real(source,KeepIslandSlot::kY)+kPictureOffset;const auto picture=hooks_.picture(type);if (!picture.value) return picture;
    auto raw=hooks_.pool->AllocatedBytes(picture);KeepIslandSlot::Put(raw,KeepIslandSlot::kFrame,frame);raw[KeepIslandSlot::kExtra]|=kPicture|kAbstract;
    hooks_.owner(picture,owner);hooks_.pop(picture,x,y);hooks_.construct(picture,static_cast<float>(rules_.seconds));return picture;
}
void KeepIslandUpgrades::Uncover(o::Sid picture) { if (picture.value && !(hooks_.pool->Slot(picture)[KeepIslandSlot::kState]&kGone)) hooks_.destroy(picture); }
}
