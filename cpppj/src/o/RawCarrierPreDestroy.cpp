// 종속의 next를 먼저 읽고 원본 DWORD 타입과 두 WORD 조건을 순서대로 평가한다.
#include "o/RawCarrierPreDestroy.h"
#include <stdexcept>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawCarrierPreDestroy 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: Word.
namespace {
// 두 판본에서 공통인 종속 링크·타입·상태와 조회 조건의 raw 위치다.
constexpr std::size_t kType=10,kState=11,kKind=18,kMask=20;
// free/contained는 직접 자산 호출에서 거부하고 dead는 원본 삭제 준비에서 허용한다.
constexpr std::uint8_t kFreeContained=9;
// 정렬되지 않은 little endian WORD를 읽는다.
std::uint16_t Word(std::span<const std::uint8_t> raw,std::size_t offset) {
    return static_cast<std::uint16_t>(raw[offset]|(static_cast<std::uint16_t>(raw[offset+1])<<8));
}
}
// 전체 Damageable와 전역 후처리 경계를 공급해야 직접 호출할 수 있다.
RawCarrierPreDestroy::RawCarrierPreDestroy(SidPool& pool,const CarrierPreDestroyState& state,CarrierPreDestroyHooks hooks)
    :pool_(pool),state_(state),hooks_(std::move(hooks)) {
    if (!hooks_.validateDamageable || !hooks_.damageablePre || !hooks_.dependentFound)
        throw std::invalid_argument("Carrier preDestroy 하위 효과 누락");
}
// 실제PATCH몸체만선택하며게임상태/내용물/난수를조회하거나변경하지않는다.
void RawCarrierPreDestroy::EnableNativeBody() { if (pool_.Edition()!=OriginalEdition::Patch1078) throw std::invalid_argument("Native Carrier 전처리 판본 오류");nativeBody_=true; }
// 독립typed의순수경계검사를유지하고Native의실제부모앞에추가소비를넣지않는다.
void RawCarrierPreDestroy::Validate(Sid sid,std::uint32_t flags) const {
    if (nativeBody_) return;
    const auto raw=pool_.AllocatedBytes(sid);
    const auto typeEnd=pool_.Edition()==OriginalEdition::Patch1078 ? 188U : 171U;
    if ((raw[kState]&kFreeContained) || raw[kType]<kFirstAssetTypeNumber || raw[kType]>=typeEnd)
        throw std::invalid_argument("Carrier preDestroy raw 자산 상태/타입 오류");
    hooks_.validateDamageable(sid,flags);
}
// Damageable에 전달한 flags는 종속 조회 인자에 영향을 주지 않는다.
void RawCarrierPreDestroy::PreDestroy(Sid sid,std::uint32_t flags) const {
    Validate(sid,flags);hooks_.damageablePre(sid,flags);
    if (state_.Boss() && FindContained(sid,1,0,0).value) hooks_.dependentFound();
}
// 실제 contained finder는 전체 종속 중 전역 타입과 같은 BYTE만 기본 true 필터에 넘긴다.
Sid RawCarrierPreDestroy::FindContained(Sid parent,std::uint32_t mask,std::uint32_t kind,std::uint32_t index,bool allowDead) const {
    RawContainedFinder finder(pool_,state_);
    // 공용 커서는 가장 최근 종속부터 진행하며 다음 링크를 먼저 저장한다.
    for (Sid current=finder.Begin(parent,allowDead);current.value;current=finder.Next()) {
        const auto candidate=pool_.Slot(current);
        if ((!kind || Word(candidate,kKind)==kind)
            && (!mask || (Word(candidate,kMask)&mask))) {
            if (!index) return current;
            --index;
        }
    }
    return {};
}
// raw 참조 대신 풀 동일성만 공개한다.
const SidPool& RawCarrierPreDestroy::Pool() const { return pool_; }
const CarrierPreDestroyState& RawCarrierPreDestroy::FinderState() const { return state_; } // 값 사본 없이 같은 내용물 종류/권한/진단을 조회한다.
// 하위 검사를 사제 목록 효과 전에 호출하도록 같은 풀의 두 경계를 교체한다.
PriestPreDestroyHooks MakeCarrierPreDestroyHooks(const SidPool& pool,const RawCarrierPreDestroy& carrier,PriestPreDestroyHooks hooks) {
    if (&carrier.Pool()!=&pool) throw std::invalid_argument("사제/Carrier preDestroy의 SID 풀이 다릅니다");
    hooks.validateCarrier=[&carrier](Sid sid,std::uint32_t flags) { carrier.Validate(sid,flags); };
    hooks.carrierPre=[&carrier](Sid sid,std::uint32_t flags) { carrier.PreDestroy(sid,flags); };
    return hooks;
}
}
