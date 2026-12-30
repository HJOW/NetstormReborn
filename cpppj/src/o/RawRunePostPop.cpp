// Rune후처리의예약후현재조회와항상실행하는공통호출을원본순서대로유지한다.
#include "o/RawRunePostPop.h"
#include "o/RawConstructionProcess.h"
#include "o/SquidProcess.h"
#include <bit>
#include <cmath>
#include <stdexcept>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawRunePostPop 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: RuneNeed, Read, Cell.
namespace {
constexpr float kRunePayload=0.01F,kFinderBias=0.9999899864196777F; //304예약payload와좌표almostceil의원본float다.
constexpr std::uint32_t kRuneEvent=0x304; //두PE의최초Rune Regular사건번호다.
template<class Function> Function RuneNeed(const Function& function) { if (!function) throw std::logic_error("Rune 후처리의 선택된 실제 하위 미연결");return function; } // 도달한 장치만 요구하며 자기 연결 반납 중 callable 수명을 유지한다.
// 정렬되지않은littleendian필드를지정폭만읽는다.
std::uint32_t Read(std::span<const std::uint8_t> raw,std::size_t offset,std::size_t width=4) {
    std::uint32_t value=0;
    // 낮은바이트부터조합해ownerWORD와vtableDWORD를구별한다.
    for (std::size_t i=0;i<width;++i) value|=static_cast<std::uint32_t>(raw[offset+i])<<(8*i);
    return value;
}
// 유한정상지도좌표를원본CRT처럼0방향으로절삭한다.
int Cell(double value) {
    if (!std::isfinite(value) || value<-2147483648.0 || value>=2147483648.0) throw std::out_of_range("Rune 후처리 절삭 좌표 범위");return static_cast<int>(value);
}
}
// 같은 풀/물리 타입 표를 확인하며 CD의 기존 전수 장치 계약만 유지한다.
RawRunePostPop::RawRunePostPop(SidPool& pool,const SquidHash& hash,std::span<const RiftTypeRecord> types,RunePostPopState& state,SquidPostPop& base,RunePostPopHooks hooks)
    :pool_(pool),hash_(hash),types_(types),state_(state),base_(base),hooks_(std::move(hooks)) {
    if (&pool!=&base.Pool() || types.size()!=(pool.Edition()==OriginalEdition::Patch1078 ? 188U : 171U) || (pool.Edition()==OriginalEdition::Cd1072 && (!hooks_.reserveRegular || !hooks_.addRegular || !hooks_.startConstruction))) throw std::invalid_argument("Rune 후처리 실제몸체/판본 연결 누락");
}
// PATCH 가상 진입은 현재 TYPE와 무관하며 CD의 기존 분류는 유지한다.
bool RawRunePostPop::Handles(Sid sid) const {
    const auto raw=pool_.Slot(sid);return (pool_.Edition()==OriginalEdition::Patch1078 || raw[10]==state_.RuneType()) && Read(raw,0)==(pool_.Edition()==OriginalEdition::Patch1078 ? kPatchRuneVtable : kCdRuneVtable);
}
// 공통장부의원래예외/Graph조건도공간쓰기전에그대로검사한다.
void RawRunePostPop::Validate(Sid sid,std::uint32_t flags,const RawGraphPop* projected) const {
    if (!Handles(sid) || pool_.Slot(sid)[10]!=state_.RuneType()) throw std::invalid_argument("Rune 후처리 타입/가상표 오류");base_.ValidateBase(sid,flags,projected);
}
// 현재raw좌표를효과뒤에도각조회시다시읽는다.
std::array<float,2> RawRunePostPop::Position(Sid sid) const { const auto raw=pool_.Slot(sid);return {std::bit_cast<float>(Read(raw,14)),std::bit_cast<float>(Read(raw,18))}; }
// owner는원래ownerWORD가아닌patch+34/CD+32다.
std::uint32_t RawRunePostPop::Owner(Sid sid) const { return pool_.Slot(sid)[pool_.Edition()==OriginalEdition::Patch1078 ? 34 : 32]; }
// 반경1의기존일반finder를같은해시의현재후보에적용한다.
Sid RawRunePostPop::FindOwnedDais(Sid rune) const {
    return FindOwnedDaisIn(pool_,hash_,types_,state_.DaisType(),rune);
}
// 실제 같은 풀/현재 역할을 조회하며 추가 생명/할당 필터를 넣지 않는다.
Sid RawRunePostPop::FindOwnedDaisIn(const SidPool& pool,const SquidHash& hash,std::span<const RiftTypeRecord> types,const std::uint32_t& daisType,Sid rune) {
    const auto raw=pool.Slot(rune);const auto x=Cell(static_cast<double>(std::bit_cast<float>(Read(raw,14)))+kFinderBias),y=Cell(static_cast<double>(std::bit_cast<float>(Read(raw,18)))+kFinderBias);RawSquidFinder finder(pool,hash,types);const auto ownerOffset=pool.Edition()==OriginalEdition::Patch1078 ? 34U:32U;
    // free/dead/abstract는추가필터가아니며genericfinder가buried를제외한다.
    for (auto sid=finder.Begin({x-1,y-1,x+1,y+1});sid.value;sid=finder.Next()) if (pool.Slot(sid)[10]==daisType && pool.Slot(sid)[ownerOffset]==pool.Slot(rune)[ownerOffset]) return sid;
    return {};
}
// 기존 시간 helper의 typed altar 조회 본문을 같은 풀의 의식 소비자에 공개한다.
Sid RawRunePostPop::AltarAt(Sid rune) const {
    const auto type=state_.AltarType();if (type>=types_.size()) throw std::out_of_range("Rune 현재altar 타입범위");const auto point=Position(rune);const auto x=Cell(point[0]),y=Cell(point[1]);RawSquidFinder finder(pool_,hash_,types_);Sid altar;
    // 현재타입genus&6에따른시작단계와원본첫타입일치를재사용한다.
    for (auto sid=finder.Begin({x,y,x,y},(types_[type].flags2&6)==0 ? 1U : 0U);sid.value;sid=finder.Next()) if (pool_.Slot(sid)[10]==type) { altar=sid;break; }
    return altar;
}
// patch의char7/10/25와CD의int7/10/25를동일정수로반환한다.
std::int32_t RawRunePostPop::ConstructionSeconds(Sid rune) const {
    const auto altar=AltarAt(rune);
    if (!altar.value) return 10;const auto originalOwner=Read(pool_.Slot(altar),12,2);if (!originalOwner || (hooks_.suppressDuration ? RuneNeed(hooks_.suppressDuration)() : state_.SuppressDuration())) return 10;
    if (hooks_.playerFlags) return (RuneNeed(hooks_.playerFlags)(originalOwner)&1) ? 25 : 7;
    if (originalOwner>=state_.playerFlags.size()) throw std::out_of_range("Rune altar 원래ownerWORD/player범위");return (state_.playerFlags[originalOwner]&1) ? 25 : 7;
}
// 예약확보가실패해도신전/건설/공통후처리를계속한다.
// 발견한 Dais가 시간 helper의 this다. Rune의 위치로 대신 계산하지 않는다(두 판본의 실제 ECX 추적 확인).
void RawRunePostPop::PostPop(Sid rune,std::uint32_t flags) const {
    if (pool_.Edition()==OriginalEdition::Cd1072) Validate(rune,flags);
    if ((flags&1) && RuneNeed(hooks_.reserveRegular)()) RuneNeed(hooks_.addRegular)(rune,kRuneEvent,kRunePayload);
    if (flags&2) { const auto dais=FindOwnedDais(rune);if (dais.value && dais.value<pool_.Capacity()) { const auto seconds=static_cast<float>(ConstructionSeconds(dais));RuneNeed(hooks_.startConstruction)(rune,seconds); } }
    base_.PostPopBase(rune,flags);
}
// 등록/어댑터에동일한실제풀을제공한다.
const SidPool& RawRunePostPop::Pool() const { return pool_; }
// 기존localRegular와실제건설프로세스를직접재사용한다.
RunePostPopHooks MakeRunePostPopHooks(const SidPool& pool,SquidProcessHost& host,const RawConstructionProcess& construction,RunePostPopHooks hooks) {
    if (&pool!=&host.Pool() || &pool!=&construction.Pool()) throw std::invalid_argument("Rune Host/Construction SID 풀 불일치");
    hooks.addRegular=[&host](Sid sid,std::uint32_t event,float payload) { host.AddRegular(sid,event,payload); };
    hooks.startConstruction=[&construction](Sid sid,float seconds) { construction.Start(sid,seconds); };return hooks;
}
}
