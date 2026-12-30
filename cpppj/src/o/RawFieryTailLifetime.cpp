// 원본 공통 생성자가 쓰지 않는 필드는 유지하고 실제 부착/확보/반납 순서를 지킨다.
#include "o/RawFieryTailLifetime.h"
#include <new>
#include <stdexcept>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawFieryTailLifetime 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: kProcessType, kDepth.
namespace {
// 보호10.78 PE의 process11·120입자·24바이트 stride·공유 객체8바이트다.
constexpr std::uint32_t kProcessType=11,kParticleCount=120,kParticleBytes=24,kPaletteBytes=8;
// Fiery Tail 파생 생성자가 마지막에 쓰는 깊이와 최대 수명이다.
constexpr std::int32_t kDepth=-25,kMaximumLife=4;
}
// 다른 월드/판본과 메모리 경계 누락은 등록 전에 거부한다.
RawFieryTailLifetime::RawFieryTailLifetime(const SidPool& pool,RawRenderRegistry& registry,
    FieryTailLifetimeState& state,FieryTailLifetimeHooks hooks,FieryTailVariant variant)
    :registry_(registry),state_(state),hooks_(std::move(hooks)),variant_(variant) {
    if (pool.Edition()!=OriginalEdition::Patch1078 || &pool!=&registry.Pool() || !hooks_.reserve)
        throw std::invalid_argument("Fiery Tail 실제 생성 월드/확보 경계 오류");
}
// 공통 등록이 끝나야 System 필드를 초기화한다. 생성 중 프레임 재진입은 상위 호스트가 차단한다.
void RawFieryTailLifetime::Initialize(FieryTailFrameFields& fields,std::uint32_t token,Sid parent) const {
    const bool streak=variant_==FieryTailVariant::Streak; // 생성 함수 부류와 생성자 내부의 현재 process TYPE를 구별한다.
    const auto type=state_.sharedProcessType ? *state_.sharedProcessType : streak ? 12U : kProcessType; // 등록/확보 콜백 전에 원문 인자의 현재 DWORD를 한 번 읽는다.
    registry_.Construct(fields.registration,token,parent,type);
    fields.particles.clear();fields.total=0;fields.lastTime=fields.elapsed=0;fields.first=false;
    fields.previousX=fields.previousY=0;
    if (!hooks_.reserve(kParticleCount*kParticleBytes)) throw std::bad_alloc();
    fields.particles.assign(kParticleCount,FieryTailParticle{});
    auto& palette=state_.CurrentPalette(); // 마나와 빔은 같은 현재 전역을 사용하고 복사본을 남기지 않는다.
    if (!palette) {
        if (!hooks_.createPalette || !hooks_.buildPalette) throw std::logic_error("Fiery Tail 첫 공유 색 표 경계 누락");
        if (!hooks_.reserve(kPaletteBytes)) throw std::bad_alloc();
        palette=hooks_.createPalette();if (!palette) throw std::bad_alloc();
        hooks_.buildPalette(palette);
    }
    fields.maximumLife=streak ? 2 : kMaximumLife;fields.palette=palette;fields.offset=streak ? -8 : 0;fields.registration.zOrder=streak ? -20 : kDepth;
}
// 실제 free는 개수/포인터 필드를 다시 쓰지 않는다. 호스트 컨테이너의 저장소만 반납한다.
void RawFieryTailLifetime::Destroy(FieryTailFrameFields& fields,std::uint32_t flags,
    const std::function<void(FieryTailRelease)>& release) const {
    if (!release) throw std::invalid_argument("Fiery Tail 반납 경계 누락");
    if (!fields.particles.empty()) { release(FieryTailRelease::Particles);std::vector<FieryTailParticle>().swap(fields.particles); }
    registry_.Destroy(fields.registration);
    if (flags&1U) release(FieryTailRelease::Object);
}
}
