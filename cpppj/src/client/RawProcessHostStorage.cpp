// 실제 단일 Kernel.Clear와 호스트 최종 소멸을 구분하며 현재 World의 함수만 짧게 빌린다.
#include "client/RawProcessHostStorage.h"
#include "o/RawGameAuxState.h"
#include "o/SquidFactory.h" // 현재 World 공장의 실제 Pool을 대여 전에 검증한다.
#include <stdexcept>
#include <utility>

namespace netstorm::client { // Client와 독립 Storage가 동일한 장기 Host 경로를 사용한다.
namespace { // 실제 Kernel.Clear의 가상 소멸 효과가 진행되는 한정 호출 수명이다.
// Kernel.Clear가 끝날 때까지 현재 Runtime 대여를 붙드는 구조체이다.
struct ClearCall {
    std::shared_ptr<o::ProcessHostRuntimeBindings> runtime; // 같은 대여를 실제 Clear 정상/예외 복귀까지 소유한다.
    std::shared_ptr<void> owner; //SID소진가상삭제/실제Clear가빌린전체owner의수명을반환까지유지한다.
    explicit ClearCall(std::shared_ptr<o::ProcessHostRuntimeBindings> value):runtime(std::move(value)),owner(runtime && runtime->pin ? runtime->pin():std::shared_ptr<void>{}) { ++runtime->activeCalls; } // 중첩 반납이 진행 중 호출을 소비하지 못하게 한다.
    ~ClearCall() { --runtime->activeCalls; } // 실제 Kernel.Clear 호출이 끝난 뒤에만 반납을 허용한다.
};
}
RawProcessHostStorage::RawProcessHostStorage(o::SidPool& pool,std::span<const o::RiftTypeRecord> types,std::shared_ptr<o::RawAuthorityState> authority,std::shared_ptr<std::uint32_t> pollType,std::shared_ptr<o::RawGameAuxState> gameAux)
    :pool_(pool),types_(types),authority_(std::move(authority)),state_{.sharedAuthority=authority_.get()},pollType_(std::move(pollType)),gameAux_(std::move(gameAux)) { // 장기 권한/타입의 원래 주소를 빌리며 CD의 독립 계약은 유지한다.
    state_.sharedPollType=pollType_.get();
    if (gameAux_) state_.currentProcessFormType=&gameAux_->ProcessFormType(); // 두 판본의 같은 장기 Form 번호를 생성/수신 위치에서 읽는다.
    if (gameAux_ && pool.Edition()==o::OriginalEdition::Patch1078) { state_.currentRegularType=&gameAux_->RegularProcessType();state_.currentSharedRegularType=&gameAux_->SharedRegularProcessType();state_.currentProcessTypeEnd=&gameAux_->ProcessTypeEnd(); }
    if (gameAux_ && pool.Edition()==o::OriginalEdition::Patch1078) { state_.currentFireAnimationType=&gameAux_->FireAnimationProcessType();state_.currentRotateAnimationType=&gameAux_->RotateAnimationProcessType(); } // 일반 생성/조회와 전체 수신의 같은 두 장기 주소다.
}
// 게임 중 Native 효과는 이 경로를 사용하지 않는다. 마지막 물리 소유권만 실제 프로세스를 반납한다.
RawProcessHostStorage::~RawProcessHostStorage() {
    if (kernel_ && host_) {
        if (!external_) kernel_->DrainOwnedForShutdown(); // 독립 Kernel의 슬롯0/덮어쓴 소유권도 Host/Pool보다 먼저 반납한다.
        else kernel_->DrainOwnedForShutdown([this](const o::BaseProcess& process) { return host_->Owns(process); }); // 다른 Storage/Client 소유자는 남긴다.
    }
    kernel_.reset();host_.reset(); // 실제 반납 뒤에만 Host를 소멸시킨다.
}
// 최초 명시 장치는 실제 같은 Client 객체를 pin하며 바인딩 이후 다른 장치로 교체하지 않는다.
void RawProcessHostStorage::BindDevices(std::shared_ptr<o::Kernel> kernel,std::shared_ptr<o::FrameTime> clock,std::shared_ptr<std::uint32_t> pollType) {
    if (!pollType) pollType=pollType_; // 명시 미지정은 기존 같은 장기 TYPE owner를 보존한다.
    if (external_ && kernel_==kernel && clock_==clock && pollType_==pollType) return; // 실제 같은 주소의 재확인은 대여/값을 변경하지 않는다.
    if (!kernel || !clock || !current_.expired() || !legacyAllocationReclaim_.expired() || (kernel_ && (kernel_!=kernel || clock_!=clock || pollType_!=pollType))) throw std::invalid_argument("ProcessHost의 같은 장기 Kernel/시각 장치 계약");
    kernel_=std::move(kernel);clock_=std::move(clock);pollType_=std::move(pollType);external_=true;state_.sharedNow=&clock_->game;state_.sharedPollType=pollType_ ? pollType_.get() : nullptr;
}
bool RawProcessHostStorage::UsesKernel(const o::Kernel* kernel) const { return kernel_ && kernel_.get()==kernel; } // 현재 실제 Kernel 주소만 비교한다.
bool RawProcessHostStorage::HasDevices() const { return external_; } // 대여를 만들거나 상태를 복사하지 않는다.
o::Kernel& RawProcessHostStorage::Kernel() { if (!kernel_) kernel_=std::make_shared<o::Kernel>(pool_.Edition()==o::OriginalEdition::Patch1078 ? o::kProcessCapacity : o::kCdProcessCapacity);return *kernel_; } // 독립 판본의 실제 capacity를 유지한다.
void RawProcessHostStorage::BindLifecycleDefaults(std::function<o::RawSquidDestroy&()> destroy,o::RegularHandler regular,std::function<o::SquidDestroyHooks()> assets) { //장기장치를보관만하며외부Kernel결합전에Host/Factory를생성하지않는다.
    if (host_ || destroy_ || !destroy || !regular || !assets) throw std::invalid_argument("장기Host기본수명장치의최초결합계약");destroy_=std::move(destroy);regular_=std::move(regular);assets_=std::move(assets);
}
void RawProcessHostStorage::BindFormFactoryDefaults(std::function<o::SquidFactory&()> factory,std::function<std::uint32_t()> depth) { //외부Kernel/시각장치가결합되기전에는실제공장도Host도만들지않는다.
    if (host_ || formFactory_ || !factory || !depth) throw std::invalid_argument("장기Host기본공장의최초장치계약");formFactory_=std::move(factory);postPopDepth_=std::move(depth);
}
void RawProcessHostStorage::BindFormTransmissionDefaults(o::ProcessFormTransmission transmit,std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion) { //Host/독립Kernel을조기구성하지않고실제장기장치만최초보관한다.
    if (host_ || formTransmission_.writeData || !transmit.writeData || !transmit.writeFullData || !transmit.packet || !transmit.transmit || !assertion) throw std::invalid_argument("장기Host기본직렬화의최초장치계약");formTransmission_=std::move(transmit);formAssertion_=std::move(assertion);
}
o::SquidProcessHost& RawProcessHostStorage::Host() {
    if (!host_) { auto host=std::make_unique<o::SquidProcessHost>(pool_,types_,Kernel(),state_,[this] { return current_.lock(); });if (formTransmission_.writeData) host->BindDefaultFormTransmission(formTransmission_,formAssertion_);if (formFactory_) host->BindDefaultFormFactory(formFactory_,postPopDepth_);if (destroy_) host->BindDefaultLifecycle(destroy_,regular_,assets_);host_=std::move(host); }return *host_;
} // 현재 World가 없어도 안정된 Host 자체를 소유할 수 있다.
o::SquidProcessState& RawProcessHostStorage::State() { return state_; } // 같은 scalar와 현재 외부 참조다.
// Pool이긴수명을유지해도종료된World주소는사용하지않고현재모듈반납을호출중금지한다.
void RawProcessHostStorage::ReclaimForAllocation(o::Sid sid) {
    if (const auto legacy=legacyAllocationReclaim_.lock()) { (*legacy)(sid);return; } // 현재 legacy World의 callable을 정상/예외 복귀까지 pin하고 다음 대여에는 보관하지 않는다.
    const auto runtime=current_.lock();if (!runtime || !runtime->asset.emit) throw std::logic_error("SID 소진 복구의 현재 World 가상 삭제 미연결");
    ClearCall call(runtime);const auto emit=runtime->asset.emit;emit({o::SquidDestroyEffect::DestroyDependent,sid,{},0});
}
// raw Kernel의 소유권은 바꾸지 않고 같은 현재 World의 회수 callable에만 단일 대여를 발급한다.
std::shared_ptr<const std::function<void(o::Sid)>> RawProcessHostStorage::BindLegacyAllocationReclaim(std::function<void(o::Sid)> reclaim) {
    if (!reclaim || !current_.expired() || !legacyAllocationReclaim_.expired()) throw std::invalid_argument("SID legacy 회수의 단일 현재 World 대여 계약");
    auto use=std::make_shared<const std::function<void(o::Sid)>>(std::move(reclaim));legacyAllocationReclaim_=use;return use;
}
std::unique_ptr<RawProcessHostStorage::Use> RawProcessHostStorage::Bind(std::shared_ptr<o::ProcessHostRuntimeBindings> runtime) {
    if (!runtime || !runtime->destroy || &runtime->destroy->Pool()!=&pool_ || !current_.expired() || !legacyAllocationReclaim_.expired()) throw std::invalid_argument("ProcessHost의 실제 현재 World 단일 대여 계약");
    if (runtime->factory && &runtime->factory->Pool()!=&pool_) throw std::invalid_argument("ProcessHost 현재 공장의 다른 Pool 대여"); // 미선택 공장 부재는 생성/수신 위치에서만 보고한다.
    static_cast<void>(Host());return std::unique_ptr<Use>(new Use(*this,std::move(runtime)));
} // 모든 거부는 기존 current를 변경하기 전에 수행한다.
RawProcessHostStorage::Use::Use(RawProcessHostStorage& owner,std::shared_ptr<o::ProcessHostRuntimeBindings> runtime):owner_(&owner),runtime_(std::move(runtime)) { owner.current_=runtime_; } // 실제 대여가 현재 처리기를 공개한다.
RawProcessHostStorage::Use::~Use() { if (owner_ && owner_->current_.lock()==runtime_) owner_->current_.reset(); } // 다른 바인딩의 현재 슬롯은 반납하지 않는다.
RawProcessHostStorage::ClearPass::ClearPass(RawProcessHostStorage* owner,std::weak_ptr<o::ProcessHostRuntimeBindings> runtime) noexcept:owner_(owner),runtime_(std::move(runtime)) {} // private 정상복귀 증빙 생성자다.
RawProcessHostStorage::Returned::Returned(std::shared_ptr<o::Kernel> kernel) noexcept:kernel_(std::move(kernel)) {} // 잔류가 소유된 같은 Kernel만 유지한다.
void RawProcessHostStorage::Use::DrainOwnedForShutdown() { if (owner_ && owner_->current_.lock()==runtime_) owner_->Host().DrainRuntimeBindings(runtime_); } // 생성 실패도 이전 Native 잔류의 다른 대여를 소멸시키지 않는다.
RawProcessHostStorage::ClearPass RawProcessHostStorage::Use::ClearForState() {
    if (!owner_ || owner_->current_.lock()!=runtime_) throw std::logic_error("현재 ProcessHost 대여 없는 Native Clear");
    ClearCall call(runtime_);owner_->Kernel().Clear();return ClearPass(owner_,runtime_);
} // 예외이면 증빙을 발급하지 않으며 이미 수행된 부분 효과는 되돌리지 않는다.
RawProcessHostStorage::Returned RawProcessHostStorage::Use::ReturnForState(ClearPass&& pass) {
    if (!owner_ || pass.owner_!=owner_ || pass.runtime_.lock()!=runtime_ || owner_->current_.lock()!=runtime_) throw std::invalid_argument("Native Clear의 같은 ProcessHost 대여 증빙 필요");
    if (runtime_->activeCalls) throw std::logic_error("진행 중 ProcessHost 효과의 현재 대여 반납 금지");
    if (!owner_->Host().HasOnlyRegularProcesses()) throw std::logic_error("Regular 이외 잔류의 현재 모듈 수명 이행 미완료");
    auto kernel=owner_->kernel_;owner_->current_.reset();owner_=nullptr;runtime_.reset();pass.owner_=nullptr;pass.runtime_.reset();return Returned(std::move(kernel));
} // 실제 현재 대여를 소비한 뒤에만 반납 증빙을 만든다. 잔류 PID에는 손대지 않는다.
}
