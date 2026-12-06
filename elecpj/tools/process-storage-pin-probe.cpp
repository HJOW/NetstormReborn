// 공개 Clear/Reclaim의 전체 owner 보유와 첫 예외를 실제 CPP 장치로 관측한다.
#include "client/RawProcessHostStorage.h"
#include "o/SquidHash.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 입력·수명 관측만 정의하고 공개 제품 API를 호출한다.
namespace c=netstorm::client;namespace o=netstorm::o;
// 원문 효과/예외 BYTE를 TSV 한 칸에 보존한다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char byte:text)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 첫 실제 오류를 관측하고 부분 효과를 복원하지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
// 실제 Kernel 가상 소멸 호출과 그때 필요한 외부 장치 수명만 보유한다.
class FinalAction final:public o::BaseProcess {
public:
    FinalAction(std::shared_ptr<o::ProcessHostRuntimeBindings> runtime,std::function<void()> action):runtime_(std::move(runtime)),action_(std::move(action)){} // 소멸 때 참조할 실제 묶음의 수명을 보장한다.
    ~FinalAction() override{action_();} // Clear 또는 최종 실제 반납에서만 호출한다.
private:
    std::shared_ptr<o::ProcessHostRuntimeBindings> runtime_; // 외부 장치가 소멸 효과보다 먼저 사라지지 않게 한다.
    std::function<void()> action_; // 실제 가상 소멸 관측이다.
};
}
// GUI·게임 Frame 없이 실제 Kernel 단일 Clear와 공개 SID 소진 가상 삭제를 실행한다.
int main(){try{
    for(const auto kind:{"clear","reclaim"})for(const auto variant:{"plain","emptyPin","noPin","pinThrow","guard","replacePin","emitThrow","noEmit","noRuntime"}){
        const std::string action=kind,mode=variant;if(action=="clear"&&(mode=="emitThrow"||mode=="noEmit"||mode=="noRuntime"))continue; // CPP 소멸자의 noexcept를 어기는 외부 예외는 합성하지 않는다.
        o::SidPool pool(o::OriginalEdition::Patch1078,32768);std::vector<o::RiftTypeRecord> types(188);o::SquidHash hash;std::vector<std::uint8_t> spots(65536);o::SquidUnpop unpop(pool,hash,spots);o::RawSquidDestroy destroy(pool,unpop,types);auto resource=std::make_shared<int>(7);auto trace=std::make_shared<std::string>();unsigned pins{},effects{};c::RawProcessHostStorage owner(pool,types,{});auto runtime=std::make_shared<o::ProcessHostRuntimeBindings>();runtime->destroy=&destroy;auto* bindings=runtime.get();
        const auto note=[trace,&resource,bindings](std::string_view text){*trace+=std::string(text)+"/"+std::to_string(bindings->activeCalls)+"/"+std::to_string(resource.use_count())+";";};
        std::unique_ptr<c::RawProcessHostStorage::Use> use;if(mode!="noRuntime")use=owner.Bind(runtime);std::unique_ptr<c::RawProcessHostStorage::ClearPass> previous;if(mode=="guard")previous=std::make_unique<c::RawProcessHostStorage::ClearPass>(use->ClearForState());auto* currentUse=use.get();
        const auto effect=[note,bindings,&effects,mode,currentUse,&previous]{++effects;note("effect");if(mode=="guard"){const auto error=Capture([&]{currentUse->ReturnForState(std::move(*previous));});note("guard "+error);}if(mode=="replacePin")bindings->pin=[note]()->std::shared_ptr<void>{note("replacement pin");throw std::runtime_error("replacement pin");};if(mode=="emitThrow")throw std::runtime_error("emit failure");};
        if(action=="clear")owner.Kernel().Add(std::make_unique<FinalAction>(runtime,effect));else if(mode!="noEmit")runtime->asset.emit=[effect](const o::SquidDestroyEvent& event){if(event.effect!=o::SquidDestroyEffect::DestroyDependent||event.sid.value!=0xf123||event.parent.value||event.flags)throw std::runtime_error("unexpected reclaim input");effect();};
        if(mode!="noPin")runtime->pin=[&resource,&pins,note,mode]()->std::shared_ptr<void>{++pins;note("pin");if(mode=="pinThrow")throw std::runtime_error("pin failure");if(mode=="emptyPin")return {};return resource;};
        const auto invoke=[&]{if(action=="clear")static_cast<void>(use->ClearForState());else owner.ReclaimForAllocation(o::Sid{0xf123});};
        const auto first=Capture(invoke),second=mode=="replacePin"?Capture(invoke):std::string{};const auto observed=*trace;const auto count=owner.Kernel().Size();const auto references=resource.use_count();const auto active=runtime->activeCalls;use.reset();const auto rebind=Capture([&]{auto next=owner.Bind(runtime);});
        std::cout<<"case\t"<<action<<'\t'<<mode<<'\t'<<Hex(first)<<'\t'<<Hex(second)<<'\t'<<Hex(observed)<<'\t'<<pins<<'\t'<<effects<<'\t'<<active<<'\t'<<references<<'\t'<<count<<'\t'<<Hex(rebind)<<'\n'; // 외부 실제 shared_ptr 수와 호출 종료 뒤 재대여 결과도 독립 관측한다.
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
