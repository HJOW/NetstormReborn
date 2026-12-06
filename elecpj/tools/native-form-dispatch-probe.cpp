// 공개 Form 분배기의 함수 값 보관·전체 선택 DWORD·현재 VT 분배를 실제 CPP로 관측한다.
#include "o/SquidFormDispatch.h"
#include "o/SquidHash.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력과 외부 관찰 장치만 정의한다.
namespace o=netstorm::o;
// UTF-8 오류/효과 원문을 하나의 TSV 칸으로 보존한다.
std::string Hex(std::string_view value){if(value.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char byte:value)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 첫 실제 오류를 반환하며 이미 끝난 효과를 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
// 매 사례가 실제 Pool/공통 삭제기를 소유하고 장치 호출 순서만 기록한다.
struct Input {
    o::SidPool pool{o::OriginalEdition::Patch1078,32768};std::vector<o::RiftTypeRecord> types{188};o::SquidHash hash;std::vector<std::uint8_t> spots=std::vector<std::uint8_t>(65536);o::SquidUnpop unpop{pool,hash,spots};o::RawSquidDestroy destroy{pool,unpop,types}; // 실제 물리/삭제 장치는 서로 같은 수명을 가진다.
    std::string trace;std::uint32_t selected{}; // 선택된 실제 함수 결과와 호출 순서를 보존한다.
    void Note(std::string_view value){trace+=std::string(value)+";";} // 함수가 선택된 위치에서만 효과를 기록한다.
    o::SquidDestroyHooks Assets(std::string kind,std::string prefix){o::SquidDestroyHooks hooks;hooks.emit=[this,prefix](const o::SquidDestroyEvent& event){Note(prefix+" emit "+std::to_string(static_cast<int>(event.effect))+"/"+std::to_string(event.sid.value)+"/"+std::to_string(event.flags));throw std::runtime_error(prefix+" emit");};if(kind!="raw")hooks.selected=[this,prefix]{Note(prefix+" word");return o::Sid{0x4321};};if(kind!="word")hooks.selectedRaw=[this,prefix]{Note(prefix+" raw");return prefix=="first"?0x81234567U:0xf123abcdU;};return hooks;} // typed WORD와 Native DWORD를 서로 다른 값으로 제공한다.
    o::SquidAssetDestroy Root(std::string prefix){return [this,prefix](o::Sid sid,std::uint32_t flags,const o::SquidDestroyHooks& hooks)->bool{Note(prefix+" root "+std::to_string(sid.value)+"/"+std::to_string(flags));if(hooks.selectedRaw)selected=hooks.selectedRaw();else if(hooks.selected)selected=hooks.selected().value;throw std::runtime_error(prefix+" root");};} // 실제 가상 루트 선택을 기록하고 성공 삭제를 합성하지 않는다.
};
}
// 창·게임 Frame·소켓 없이 공개 생성/SetAssets/Hooks/Destroy만 실행한다.
int main(){try{
    // 등록 거부는 장치를 선택하지 않으며 같은 PATCH 진단 유무에서도 유지한다.
    for(const bool patch:{false,true})for(const auto variant:{"ctorMissingEmit","ctorMissingSelection","ctorRaw","ctorWrongPool","setMissingEmit","setMissingSelection","setMissingDestroy"}){
        Input input,other;const std::string mode=variant;if(patch)input.destroy.BindPatchDiagnostics({});auto assets=input.Assets("both","first");if(mode=="ctorMissingEmit")assets.emit={};if(mode=="ctorMissingSelection"){assets.selected={};assets.selectedRaw={};}if(mode=="ctorRaw")assets.selected={};
        const auto error=Capture([&]{o::SquidFormDispatch dispatch(input.pool,mode=="ctorWrongPool"?other.destroy:input.destroy,assets,input.Root("first"));if(mode.starts_with("set")){auto replacement=input.Assets("both","next");auto root=input.Root("next");if(mode=="setMissingEmit")replacement.emit={};if(mode=="setMissingSelection"){replacement.selected={};replacement.selectedRaw={};}if(mode=="setMissingDestroy")root={};dispatch.SetAssets(replacement,root);}});
        std::cout<<"guard\t"<<patch<<'\t'<<mode<<'\t'<<Hex(error)<<'\t'<<Hex(input.trace)<<'\n';
    }
    // 이미 반환된 훅은 존재 여부를 유지하지만 실제 선택 함수는 교체된 현재 자산에서 읽는다.
    for(const bool patch:{false,true})for(const auto initial:{"word","raw","both"})for(const auto replacement:{"word","raw","both"})for(const bool mutate:{false,true}){
        Input input;if(patch)input.destroy.BindPatchDiagnostics({});auto assets=input.Assets(initial,"first");o::SquidFormDispatch dispatch(input.pool,input.destroy,assets,input.Root("first"));const auto old=dispatch.Hooks();if(mutate){assets.emit={};assets.selected={};assets.selectedRaw={};}std::uint32_t beforeWord{},beforeRaw{},afterWord{},afterRaw{},newWord{},newRaw{};
        const auto firstError=Capture([&]{if(old.selected)beforeWord=old.selected().value;if(old.selectedRaw)beforeRaw=old.selectedRaw();});auto next=input.Assets(replacement,"next");dispatch.SetAssets(next,input.Root("next"));if(mutate){next.emit={};next.selected={};next.selectedRaw={};}const auto current=dispatch.Hooks();const auto wordError=Capture([&]{if(old.selected)afterWord=old.selected().value;}),rawError=Capture([&]{if(old.selectedRaw)afterRaw=old.selectedRaw();}),newError=Capture([&]{if(current.selected)newWord=current.selected().value;if(current.selectedRaw)newRaw=current.selectedRaw();});
        std::cout<<"select\t"<<patch<<'\t'<<initial<<'\t'<<replacement<<'\t'<<mutate<<'\t'<<bool(old.selected)<<'\t'<<bool(old.selectedRaw)<<'\t'<<bool(current.selected)<<'\t'<<bool(current.selectedRaw)<<'\t'<<beforeWord<<'\t'<<beforeRaw<<'\t'<<afterWord<<'\t'<<afterRaw<<'\t'<<newWord<<'\t'<<newRaw<<'\t'<<Hex(firstError)<<'\t'<<Hex(wordError)<<'\t'<<Hex(rawError)<<'\t'<<Hex(newError)<<'\t'<<Hex(input.trace)<<'\n';
    }
    // 실제 Native는 VT를, 기존 typed는 TYPE를 고르며 전송/선택해제와 루트/종속 삭제 순서를 보존한다.
    for(const bool patch:{false,true})for(const auto table:{0x501dd0U,0x512110U,0x512098U,0x512188U,0x512208U,0xdeadbeefU})for(const auto type:{2U,187U})for(const auto action:{"root","rootUnbound","pre","post","release","dependent","transmit","clear","unpop"}){
        Input input;const std::string call=action;if(patch)input.destroy.BindPatchDiagnostics({});o::SquidFormDispatch dispatch(input.pool,input.destroy,input.Assets("both","first"),call=="rootUnbound"?o::SquidAssetDestroy{}:input.Root("first"));dispatch.SetAssets(input.Assets("both","next"),input.Root("next"));const auto sid=input.pool.Allocate();auto raw=input.pool.AllocatedBytes(sid);for(unsigned i=0;i<4;++i)raw[i]=static_cast<std::uint8_t>(table>>(i*8));raw[10]=static_cast<std::uint8_t>(type);raw[11]=2;bool result{};
        const auto error=Capture([&]{if(call=="root"||call=="rootUnbound"){result=dispatch.Destroy(sid,0x80000001U);return;}auto hooks=dispatch.Hooks();if(call=="unpop"){hooks.unpopForm(sid);return;}const auto effect=call=="pre"?o::SquidDestroyEffect::PreDestroy:call=="post"?o::SquidDestroyEffect::PostDestroy:call=="release"?o::SquidDestroyEffect::ReleaseDependent:call=="dependent"?o::SquidDestroyEffect::DestroyDependent:call=="transmit"?o::SquidDestroyEffect::Transmit:o::SquidDestroyEffect::ClearSelection;hooks.emit({effect,sid,{},0x80000001U});});
        std::cout<<"route\t"<<patch<<'\t'<<table<<'\t'<<type<<'\t'<<call<<'\t'<<Hex(error)<<'\t'<<Hex(input.trace)<<'\t'<<input.selected<<'\t'<<result<<'\t'<<unsigned(input.pool.Slot(sid)[11])<<'\n';
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
