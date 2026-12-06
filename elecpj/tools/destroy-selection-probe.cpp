// 공통 삭제의 현재 typed WORD/Native DWORD 선택을 실제 CPP 삭제·부분 실패와 함께 관측한다.
#include "o/RawSquidDestroy.h"
#include "o/SquidHash.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 명시 입력/관찰만 만들고 실제 Pool/공통 삭제를 실행한다.
namespace o=netstorm::o;
// 원문 오류/효과와 실제 슬롯 전체 BYTE를 TSV 칸으로 보존한다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char byte:text)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 실제 raw 슬롯은 char 별칭으로 읽기만 하며 기대 BYTE를 생성하지 않는다.
std::string Bytes(std::span<const std::uint8_t> bytes){return Hex({reinterpret_cast<const char*>(bytes.data()),bytes.size()});}
// 첫 실제 예외를 보존하며 이미 진행된 삭제 효과는 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
}
// GUI·게임 Frame 없이 공개 RawSquidDestroy와 실제 Pool 반납을 실행한다.
int main(){try{
    // 선택 폭·우선순위·현재 전송 뒤 교체와 첫 오류를 typed/PATCH 같은 입력으로 대조한다.
    for(const bool patch:{false,true})for(const auto kind:{"word","raw","both","none"})for(unsigned valueIndex=0;valueIndex<5;++valueIndex)for(const std::uint32_t flags:{0U,0x40U,0x80000001U})for(const auto action:{"normal","queryThrow","clearThrow","transmitRebind","transmitDrop"}){
        o::SidPool pool(o::OriginalEdition::Patch1078,32768);std::vector<o::RiftTypeRecord> types(188);types[70].name="selection";o::SquidHash hash;std::vector<std::uint8_t> spots(65536);o::SquidUnpop unpop(pool,hash,spots);o::RawSquidDestroy destroy(pool,unpop,types);std::string trace;const std::string selection=kind,mode=action;const auto sid=pool.Allocate();auto raw=pool.AllocatedBytes(sid);std::fill(raw.begin(),raw.end(),std::uint8_t{});const std::uint32_t table=0x501dd0U;for(unsigned i=0;i<4;++i)raw[i]=static_cast<std::uint8_t>(table>>(8*i));raw[10]=70;raw[11]=4;const std::uint32_t values[]{0U,sid.value,0x10000U|sid.value,0xf0000000U|sid.value,0xffffffffU};const auto value=values[valueIndex];o::SquidDestroyHooks hooks;
        const auto note=[&](std::string_view text){trace+=std::string(text)+";";};
        if(patch)destroy.BindPatchDiagnostics({[&](auto expression,auto file,auto line){note("assert "+std::string(expression)+"/"+std::string(file)+"/"+std::to_string(line));},[&](auto level,auto text){note("log "+std::to_string(level)+"/"+std::string(text));},types});
        if(selection=="word"||selection=="both")hooks.selected=[&]{note("word query");if(mode=="queryThrow")throw std::runtime_error("selected failure");return o::Sid{static_cast<std::uint16_t>(selection=="both"?sid.value:value)};};
        if(selection=="raw"||selection=="both")hooks.selectedRaw=[&]{note("raw query");if(mode=="queryThrow")throw std::runtime_error("selected failure");return value;};
        hooks.emit=[&](const o::SquidDestroyEvent& event){note("emit "+std::to_string(static_cast<int>(event.effect))+"/"+std::to_string(event.sid.value)+"/"+std::to_string(event.parent.value)+"/"+std::to_string(event.flags));if(event.effect==o::SquidDestroyEffect::PreDestroy)destroy.CompletePreDestroy();if(event.effect==o::SquidDestroyEffect::PostDestroy)destroy.CompletePostDestroy();if(event.effect==o::SquidDestroyEffect::ClearSelection&&mode=="clearThrow")throw std::runtime_error("clear failure");if(event.effect==o::SquidDestroyEffect::Transmit){if(mode=="transmitRebind")hooks.selectedRaw=[&]{note("replacement query");return 0x10000U|sid.value;};if(mode=="transmitDrop"){hooks.selected={};hooks.selectedRaw={};}}}; // public pre/post 완료를 정확히 한 번 실행하며 선택/전송 외부 효과는 그대로 관측한다.
        const auto error=Capture([&]{destroy.Destroy(sid,flags,hooks);});std::cout<<"case\t"<<patch<<'\t'<<selection<<'\t'<<valueIndex<<'\t'<<flags<<'\t'<<mode<<'\t'<<sid.value<<'\t'<<value<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<Bytes(pool.Slot(sid))<<'\t'<<destroy.PreDepth()<<'\t'<<destroy.PostDepth()<<'\t'<<pool.FreeCount()<<'\t'<<pool.Deletions(false).size()<<'\n';
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
