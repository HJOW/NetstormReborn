// 공개 Host 기본 owner의 등록·선택·반납을 실제 CPP 객체로 관측한다.
#include "client/RawProcessHostStorage.h"
#include "o/SquidHash.h"
#include "o/RawSquidDestroy.h"
#include "../tests/FormTypeInputs.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 입력과 관찰 장치만 만들며 제품 알고리즘을 복제하지 않는다.
namespace c=netstorm::client;namespace o=netstorm::o;
// 원문 예외/효과의 UTF-8 BYTE를 한 TSV 칸으로 보존한다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char byte:text)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 선택된 외부 장치는 기록 뒤 실패하며 가짜 성공 효과를 반환하지 않는다.
template<class F>struct Forbidden;
template<class R,class... A>struct Forbidden<std::function<R(A...)>>{static std::function<R(A...)> Make(unsigned& calls){return [&calls](A...)->R{++calls;throw std::runtime_error("unselected owner device");};}};
// 첫 실제 예외만 반환하고 이미 실행된 효과를 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
}
// 창·게임 Frame·소켓 없이 공개 등록/Host API만 실행한다.
int main(){try{
    // 각 기본 장치 집합의 공개 등록 계약을 독립 입력으로 대조한다.
    for(const auto family:{"lifecycle","factory"})for(const auto mode:{"valid","missingFirst","missingSecond","missingThird","repeat","hostFirst","copy","retry","devices"}){
        o::SidPool pool(o::OriginalEdition::Patch1078,32768);auto types=netstorm::test::MakeFormTypeInputs(188);c::RawProcessHostStorage owner(pool,types,{});unsigned calls{};
        auto destroy=Forbidden<std::function<o::RawSquidDestroy&()>>::Make(calls);auto regular=Forbidden<o::RegularHandler>::Make(calls);auto assets=Forbidden<std::function<o::SquidDestroyHooks()>>::Make(calls);auto factory=Forbidden<std::function<o::SquidFactory&()>>::Make(calls);auto depth=Forbidden<std::function<std::uint32_t()>>::Make(calls);
        const auto goodDestroy=destroy;const auto goodRegular=regular;const auto goodAssets=assets;const auto goodFactory=factory;const auto goodDepth=depth;const std::string group=family,name=mode;std::string first,retry,device,host,rebind;o::SquidProcessHost* previous{};
        if(name=="hostFirst")previous=&owner.Host();if(name=="missingFirst"||name=="retry"){destroy={};factory={};}if(name=="missingSecond"){regular={};depth={};}if(name=="missingThird")assets={};
        const auto bind=[&]{if(group=="lifecycle")owner.BindLifecycleDefaults(destroy,regular,assets);else owner.BindFormFactoryDefaults(factory,depth);};
        first=Capture([&]{bind();if(name=="repeat")bind();});if(name=="retry"){destroy=goodDestroy;factory=goodFactory;retry=Capture(bind);}if(name=="copy"){destroy={};regular={};assets={};factory={};depth={};}
        std::shared_ptr<o::Kernel> kernel;std::shared_ptr<o::FrameTime> clock;if(name=="devices"){kernel=std::make_shared<o::Kernel>();clock=std::make_shared<o::FrameTime>();clock->game=17.5;device=Capture([&]{owner.BindDevices(kernel,clock);});}
        o::SquidProcessHost* current{};host=Capture([&]{current=&owner.Host();});if(current)rebind=Capture([&]{if(group=="lifecycle")current->BindDefaultLifecycle(goodDestroy,goodRegular,goodAssets);else current->BindDefaultFormFactory(goodFactory,goodDepth);});
        std::cout<<"guard\t"<<group<<'\t'<<name<<'\t'<<Hex(first)<<'\t'<<Hex(retry)<<'\t'<<Hex(device)<<'\t'<<Hex(host)<<'\t'<<Hex(rebind)<<'\t'<<owner.HasDevices()<<'\t'<<(current&&(previous?previous==current:current==&owner.Host()))<<'\t'<<(kernel?owner.UsesKernel(kernel.get()):false)<<'\t'<<owner.State().Now()<<'\t'<<calls<<'\n';
    }
    // 소비 위치마다 NoWorld·현재 대여·실제 반납·누락·다른 Pool을 구분한다.
    for(const auto action:{"factory","depth","depthValue","destroy","selected","regular","kill","killDead","killValid","killAssertThrow","assetEmit"})for(const auto mode:{"base","current","returned","empty","wrong","none","changed"}){
        o::SidPool pool(o::OriginalEdition::Patch1078,32768),other(o::OriginalEdition::Patch1078,32768);auto types=netstorm::test::MakeFormTypeInputs(188);o::SquidHash hash,otherHash;std::vector<std::uint8_t> spots(65536),otherSpots(65536);o::SquidUnpop unpop(pool,hash,spots),otherUnpop(other,otherHash,otherSpots);o::RawSquidDestroy actual(pool,unpop,types),wrong(other,otherUnpop,types);o::SquidFactory actualFactory(pool,types),wrongFactory(other,types);c::RawProcessHostStorage owner(pool,types,{});const std::string selectedAction=action,name=mode;std::string trace;
        auto runtime=std::make_shared<o::ProcessHostRuntimeBindings>();runtime->destroy=&actual;
        const auto note=[&](std::string_view text){trace+=std::string(text)+":"+std::to_string(runtime->activeCalls)+";";};
        const auto emit=[&](std::string_view source,const o::SquidDestroyEvent& event){note(std::string(source)+" emit "+std::to_string(static_cast<int>(event.effect))+"/"+std::to_string(event.sid.value)+"/"+std::to_string(event.flags));throw std::runtime_error(std::string(source)+" emit");};
        const auto assertion=[&](std::string_view source,std::string_view expression,std::string_view file,std::uint32_t line){note(std::string(source)+" assert "+std::string(expression)+"/"+std::string(file)+"/"+std::to_string(line));if(selectedAction=="killAssertThrow")throw std::runtime_error(std::string(source)+" assertion");if(selectedAction=="depthValue")owner.State().sharedRegularType=52;};
        owner.State().assertion=[&](auto expression,auto file,auto line){assertion("base",expression,file,line);};
        if(name!="none"){
            owner.BindLifecycleDefaults([&]()->o::RawSquidDestroy&{note("base destroy");if(name=="wrong")return wrong;throw std::runtime_error("base destroy");},[&](auto,auto,auto,float)->float{note("base regular");throw std::runtime_error("base regular");},[&]{note("base assets");o::SquidDestroyHooks hooks;hooks.selectedRaw=[&]{note("base selected");return 0xf123abcdU;};hooks.emit=[&](const auto& event){emit("base",event);};return hooks;});
            owner.BindFormFactoryDefaults([&]()->o::SquidFactory&{note("base factory");if(name=="wrong")return wrongFactory;if(selectedAction=="regular"||selectedAction=="depthValue"||selectedAction=="killDead"||selectedAction=="killValid")return actualFactory;throw std::runtime_error("base factory");},[&]()->std::uint32_t{note("base depth");if(selectedAction=="depthValue")return 0x10000U;throw std::runtime_error("base depth");});
        }
        if(selectedAction=="regular"||selectedAction=="depthValue"||selectedAction=="killDead"||selectedAction=="killValid")runtime->factory=&actualFactory;runtime->regular=[&](auto,auto,auto,float)->float{note("current regular");throw std::runtime_error("current regular");};runtime->asset.selectedRaw=[&]{note("current selected");return 0x81234567U;};runtime->asset.emit=[&](const auto& event){emit("current",event);};runtime->postPopDepth=[&]()->std::uint32_t{note("current depth");if(selectedAction=="depthValue")return 0x10000U;throw std::runtime_error("current depth");};runtime->assertion=[&](auto expression,auto file,auto line){assertion("current",expression,file,line);};
        std::unique_ptr<c::RawProcessHostStorage::Use> use;if(name=="current"||name=="returned"||name=="empty"||name=="changed"){if(name=="empty"){runtime->regular={};runtime->asset={};runtime->postPopDepth={};runtime->assertion={};}use=owner.Bind(runtime);if(name=="changed"){runtime->destroy=&wrong;runtime->factory=&wrongFactory;}if(name=="returned")use.reset();}
        auto& host=owner.Host();std::uint32_t result{};const auto parent=pool.Allocate();auto raw=pool.AllocatedBytes(parent);std::fill(raw.begin(),raw.end(),std::uint8_t{});raw[9]=0; // 실제 살아 있는 비자산 부모를 독립 입력으로 만든다.
        const auto failure=Capture([&]{
            if(selectedAction=="factory")host.Hooks().unpopForm(o::Sid{});
            if(selectedAction=="depth")host.AddSharedRegular(parent,0x12345678U,1.25F);
            if(selectedAction=="destroy"){const auto form=pool.Allocate();auto bytes=pool.AllocatedBytes(form);const auto table=host.FormVtable();for(unsigned i=0;i<4;++i)bytes[i]=static_cast<std::uint8_t>(table>>(i*8));host.Hooks().emit({o::SquidDestroyEffect::PostDestroy,form,{},{}});}
            if(selectedAction=="selected"){const auto hooks=host.Hooks();if(!hooks.selectedRaw)throw std::runtime_error("selectedRaw absent");result=hooks.selectedRaw();}
            if(selectedAction=="regular"){auto* process=host.AddRegular(parent,0x12345678U,1.25F,0x50);process->RunFrame();result=process->Count();}
            if(selectedAction=="depthValue"){const auto* process=host.AddSharedRegular(parent,0x12345678U,1.25F);result=pool.Slot(process->Form())[10];}
            if(selectedAction=="killDead"||selectedAction=="killValid"){auto* process=host.AddRegular(parent,1,1.25F,0x50);if(selectedAction=="killDead")pool.AllocatedBytes(process->Form())[11]|=2;host.Kill(*process,0x80000001U);}
            if(selectedAction=="assetEmit")host.Hooks().emit({o::SquidDestroyEffect::Transmit,parent,{},0xf1234567U});
            if(selectedAction=="kill"||selectedAction=="killAssertThrow"){o::RegularProcess process(1,1.25F);host.Kill(process,0x80000001U);}
        });use.reset();std::cout<<"select\t"<<selectedAction<<'\t'<<name<<'\t'<<Hex(failure)<<'\t'<<Hex(trace)<<'\t'<<result<<'\t'<<runtime->activeCalls<<'\n';
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
