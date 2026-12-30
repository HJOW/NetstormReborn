// 원본 회복 분기와 가상 효과 뒤 재조회, 패치 전용 추적 필드 폭을 유지한다.
#include "o/RawPriestRegen.h"
#include "o/RawPriestRegenHitPoints.h" // 실제 Getter의 부작용 사이에서 각 판본의 읽기 순서를 유지한다.
#include <bit>
#include <stdexcept>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawPriestRegen 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: Vtable, Add.
namespace {
// 패치 추적 순환 상한과 측정 비교의 원본 float 리터럴이다.
constexpr std::int32_t kSequenceLimit=9600;
constexpr double kMeasurementLimit=7000.0;
// 정렬되지 않은 vtable DWORD를 읽는다.
std::uint32_t Vtable(std::span<const std::uint8_t> raw) {
    std::uint32_t value=0;
    // 낮은 바이트부터 원본 주소 기록값을 조합한다.
    for (std::size_t i=0;i<4;++i) value|=static_cast<std::uint32_t>(raw[i])<<(8*i);
    return value;
}
// 원본 signed ADD의 32비트 감기를 C++ 부호 오버플로 없이 표현한다.
std::int32_t Add(std::int32_t a,std::int32_t b) {
    return std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(a)+static_cast<std::uint32_t>(b));
}
}
// 같은 추적 전역 주소를 확인하며 초기화/회전 이후 값도 동기화 없이 직접 읽는다.
PriestRegenSpReads BindPriestRegenSpStore(const ScrambledSpStore& store,const PriestRegenPatchState& patch) {
    if (&store.TrackingOffsetCurrent()!=&patch.sequence)
        throw std::invalid_argument("사제 회복과 SP 저장소의 추적 주소 불일치");
    return {
        [&store] { return std::bit_cast<std::int32_t>(store.OffsetCurrent()); },
        [&store] { return store.FirstPoolCurrent(); },
        [&store] { return store.Permutation().front(); }
    };
}
// 초기화가 끝난 같은 저장소와 같은 추적 DWORD의 주소를 직접 빌리며 프레임별 값 복사를 만들지 않는다.
PriestRegenSpReads BindPriestRegenSpStore(ScrambledSpStore& store) {
    static_cast<void>(store.TrackingOffsetCurrent());
    return {[&store] { return std::bit_cast<std::int32_t>(store.OffsetCurrent()); },[&store] { return store.FirstPoolCurrent(); },[&store] { return store.Permutation().front(); },[&store]()->std::int32_t& { return store.TrackingOffsetCurrent(); }};
}
// 미복원 효과를 빠뜨린 연결과 서로 다른 풀을 실행 전에 거부한다.
RawPriestRegen::RawPriestRegen(SidPool& pool,const SquidReward& hp,const RawPriestState& priest,
    const PriestHitPointMode& mode,PriestHitPointHooks space,GameRandom& random,PriestRegenState& state,PriestRegenHooks hooks)
    :pool_(pool),hp_(hp),priest_(priest),mode_(mode),space_(std::move(space)),random_(random),state_(state),hooks_(std::move(hooks)) {
    if (&hp.Pool()!=&pool || &priest.Pool()!=&pool || !space_.unpop || !space_.repop || !hooks_.refresh ||
        !hooks_.damageable || !hooks_.shape || !hooks_.occupied || !hooks_.neutralAction ||
        (pool.Edition()==OriginalEdition::Patch1078 && (!hooks_.patchAudit || !hooks_.measurement)) ||
        (hooks_.spReads && (!hooks_.spReads->observedSequence || !hooks_.spReads->firstPool || !hooks_.spReads->firstPermutation)))
        throw std::invalid_argument("사제 회복 풀/외부 효과 연결 오류");
}
// 분배기의 동일 풀 보호에 쓴다.
const SidPool& RawPriestRegen::Pool() const { return pool_; }
// 00494580 / CD 0040ccd0의 회복 분기를 실행하며 다른 이벤트를 회복으로 오인하지 않는다.
float RawPriestRegen::Handle(Sid sid,std::uint32_t event,std::uint32_t count,float payload) const {
    (void)count;
    if (event!=kPriestRegenEvent) throw std::invalid_argument("미복원 사제 이벤트");
    const bool patch=pool_.Edition()==OriginalEdition::Patch1078;
    const auto raw=pool_.Slot(sid);
    if (Vtable(raw)!=(patch ? kPatchPriestVtable : kCdPriestVtable)) // 원본 가상 진입은 현재 TYPE BYTE가158인지 별도 검사하지 않는다.
        throw std::invalid_argument("사제 회복 타입/가상 표 오류");
    if (patch) {
        state_.patch.Sample()=random_.Next(9);
        auto& sequence=hooks_.spReads && hooks_.spReads->trackingSequence ? hooks_.spReads->trackingSequence() : state_.patch.sequence; // 실제 사제/통지/SP가 공유하는 현재 추적 DWORD다.
        sequence=Add(sequence,3);
        if (sequence>kSequenceLimit) sequence=Add(sequence,-kSequenceLimit);
    }
    PriestRegenHitPointHooks hpHooks;
    hpHooks.current=[&] { return priest_.CurrentHitPoints(sid); };hpHooks.maximum=[&] { return hp_.MaxHitPoints(sid); };
    hpHooks.priestType=[this] { return state_.PriestType(); };hpHooks.typeMaximum=[this](auto type) { return hp_.TypeHitPoints(type); };
    if (const auto value=ReadPriestRegenHitPoints(pool_.Edition(),hpHooks)) {
        priest_.SetHitPoints(sid,*value,mode_,space_);
        hooks_.refresh(sid);hooks_.damageable(sid);
    }
    if (patch) hooks_.patchAudit();
    // HP setter/외부 효과가 바꾼 현재 소유자·HP·전역을 이 시점에 다시 읽는다.
    const auto owner=pool_.Slot(sid)[patch ? 34 : 32];
    if (mode_.Authority() && !state_.neutralBlocked && owner==0 && !state_.modeBlocked &&
        priest_.CurrentHitPoints(sid)>=hp_.MaxHitPoints(sid)/2) {
        const auto shape=hooks_.shape(pool_.Slot(sid)[10]);
        if (!hooks_.occupied(sid,shape)) hooks_.neutralAction(sid);
    }
    if (patch) {
        auto& tracking=state_.patch;
        const auto observed=hooks_.spReads ? hooks_.spReads->observedSequence() : tracking.observedSequence;
        const auto sequence=hooks_.spReads && hooks_.spReads->trackingSequence ? hooks_.spReads->trackingSequence() : tracking.sequence; // 중립/외부 효과 뒤 같은 현재 추적 전역을 다시 읽는다.
        if (observed!=sequence) tracking.ChangedSample()=tracking.Sample();
        if (tracking.remaining!=0) {
            if (hooks_.measurement()>kMeasurementLimit) tracking.ChangedSample()=tracking.Sample();
            --tracking.remaining;
        }
        // 원본은 두 독립 if다. 첫 배열이 NULL이어도 뒤의 signed WORD를 반드시 현재 읽는다.
        if (hooks_.spReads ? hooks_.spReads->firstPool()==nullptr : tracking.gate==0) tracking.ChangedSample()=tracking.Sample();
        if ((hooks_.spReads ? hooks_.spReads->firstPermutation() : tracking.sentinel)==-1) tracking.ChangedSample()=tracking.Sample();
    }
    return payload;
}
// 다리 이벤트 분배기와 fallback으로 합성할 수 있다. 사제의 다른 사건은 명시적인 구현을 요구한다.
RegularHandler MakePriestRegenHandler(const SidPool& pool,const RawPriestRegen& regen,RegularHandler fallback) {
    if (&regen.Pool()!=&pool) throw std::invalid_argument("사제 회복 분배 풀 불일치");
    // 실제 vtable 기록값으로 구별하되 일반 Pop 지원 여부는 바꾸지 않는다.
    return [&pool,&regen,fallback=std::move(fallback)](Sid sid,std::uint32_t event,std::uint32_t count,float payload) {
        const auto vtable=Vtable(pool.Slot(sid));
        const bool priest=vtable==(pool.Edition()==OriginalEdition::Patch1078 ? kPatchPriestVtable : kCdPriestVtable);
        if (priest && event==kPriestRegenEvent) return regen.Handle(sid,event,count,payload);
        if (fallback) return fallback(sid,event,count,payload);
        if (priest) throw std::invalid_argument("미복원 사제 이벤트 분배");
        return payload;
    };
}
}
