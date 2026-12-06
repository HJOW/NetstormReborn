// 공통 자산 Pre의 Native 현재 선택/기억점/로컬 owner와 typed 경로를 공개 API로 관측한다.
#include "o/SquidDestroyLifecycle.h"
#include "o/SquidHash.h"
#include "o/SquidUnpop.h"
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 실제 제품 본체에 독립 현재 필드와 외곽 관찰 장치만 공급한다.
namespace o=netstorm::o; // 제품 형식의 별칭이다.
// 원문 오류/효과와 전체 슬롯을 TSV 한 칸의 BYTE로 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes){if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();}
std::string Hex(std::string_view text){return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()});} // UTF-8 원문을 다른 코드페이지로 바꾸지 않는다.
// 첫 예외만 기록하며 앞선 물리/장부 쓰기는 남긴다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
// 할당 입력의 지정 폭만 little endian으로 쓴다.
void Put(std::span<std::uint8_t> raw,std::size_t at,std::uint32_t value,unsigned width=4){for(unsigned i=0;i<width;++i)raw[at+i]=static_cast<std::uint8_t>(value>>(i*8));}
}
// 게임 Frame/GUI/소켓 없이 실제 공통 Root/수명 본체의 동기 삭제를 실행한다.
int main(){try{
    // 네 선택 DWORD와 두 abstract 상태에서 각 선택/기억/현재 owner 효과의 순서를 대조한다.
    for(const bool native:{false,true})for(unsigned selection=0;selection<4;++selection)for(const unsigned extra:{0U,1U})for(const auto name:{"normal","queryThrows","querySecondThrows","queryClearsLogical","rememberThrows","rememberOpensOrdinary","clearThrows","clearNoOp","clearChangesOwner","localHigh","localThrows","suppressed","copy","noRaw","noRemember","noLocal","noPlacementKind"}){
        const std::string mode=name;o::SidPool pool(o::OriginalEdition::Patch1078,32768);std::vector<o::RiftTypeRecord> types(188);types[70].name="first";types[70].cost=50;types[70].flags2=mode=="noPlacementKind"?0:0x30000;types[71].name="second";types[71].cost=75;o::SquidHash hash;std::vector<std::uint8_t> spots(65536);o::SquidUnpop unpop(pool,hash,spots);o::RawSquidDestroy destroy(pool,unpop,types);o::SquidPostPopState book;o::SquidDeletionState state;std::string trace;unsigned queries{};std::uint32_t local=(mode=="localHigh"||mode=="noLocal")?0x10001U:1U;const auto sid=pool.Allocate();auto raw=pool.AllocatedBytes(sid);Put(raw,0,0x501dd0);raw[10]=70;raw[11]=4;raw[34]=1;raw[40]=static_cast<std::uint8_t>(extra);Put(raw,14,0x80000000U);Put(raw,18,0x7fc12345U);const std::uint32_t values[]{0U,sid.value,0x10000U|sid.value,0xffffffffU};auto selected=values[selection];state.selected=sid;book.localOwner=1;book.TotalCost()=1000;book.LocalCounts()[70]=book.LocalCounts()[71]=10;book.GlobalCounts()[70]=book.GlobalCounts()[71]=20;book.suppressed=mode=="suppressed";
        if(native)destroy.BindPatchDiagnostics({[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";},[&](auto level,auto text){trace+="log:"+std::to_string(level)+":"+std::string(text)+";";},{}});
        o::SquidDeletionHooks hooks;
        hooks.selectedRaw=[&]{++queries;trace+="query:"+std::to_string(selected)+";";if(mode=="queryThrows"||(mode=="querySecondThrows"&&queries==2))throw std::runtime_error("query stopped");if(mode=="queryClearsLogical")state.selected={};return selected;};
        hooks.localOwner=[&]{trace+="local:"+std::to_string(local)+";";if(mode=="localThrows")throw std::runtime_error("local stopped");return local;};
        hooks.rememberPlacement=[&](auto x,auto y,auto type){trace+="remember:"+std::to_string(x)+":"+std::to_string(y)+":"+std::to_string(type)+";";if(mode=="rememberThrows")throw std::runtime_error("remember stopped");if(mode=="rememberOpensOrdinary"){auto current=pool.AllocatedBytes(sid);current[40]=0;current[10]=71;current[34]=2;local=2;}};
        hooks.emit=[&](const o::SquidDeletionEvent& event){trace+="effect:"+std::to_string(static_cast<unsigned>(event.effect))+":"+std::to_string(event.sid.value)+":"+std::to_string(event.recipient)+";";if(event.effect!=o::SquidDeletionEffect::ClearSelection)throw std::runtime_error("unselected economic/sound effect");if(mode=="clearThrows")throw std::runtime_error("clear stopped");if(mode!="clearNoOp")selected=0;if(mode=="clearChangesOwner"){pool.AllocatedBytes(sid)[34]=2;local=2;}};
        hooks.forward=[&](auto){trace+="forward;";throw std::runtime_error("unselected forward");};if(mode=="noRaw")hooks.selectedRaw={};if(mode=="noRemember")hooks.rememberPlacement={};if(mode=="noLocal")hooks.localOwner={};o::SquidDestroyLifecycle body(pool,types,book,state,destroy,hooks);if(mode=="copy"){hooks.selectedRaw={};hooks.rememberPlacement={};hooks.localOwner={};hooks.emit={};hooks.forward={};}const auto api=body.Hooks();
        const auto error=Capture([&]{destroy.Destroy(sid,0x02200010U,api);});std::cout<<"case\t"<<native<<'\t'<<selection<<'\t'<<extra<<'\t'<<mode<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<bool(api.selectedRaw)<<'\t'<<selected<<'\t'<<queries<<'\t'<<local<<'\t'<<state.selected.value<<'\t'<<state.placementType<<'\t'<<std::bit_cast<std::uint32_t>(state.placementX)<<'\t'<<std::bit_cast<std::uint32_t>(state.placementY)<<'\t'<<book.pendingPlacement<<'\t'<<book.TotalCost()<<'\t'<<book.LocalCounts()[70]<<','<<book.LocalCounts()[71]<<','<<book.GlobalCounts()[70]<<','<<book.GlobalCounts()[71]<<'\t'<<destroy.PreDepth()<<'\t'<<destroy.PostDepth()<<'\t'<<pool.FreeCount()<<'\t'<<Hex(pool.Slot(sid))<<'\n';
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
