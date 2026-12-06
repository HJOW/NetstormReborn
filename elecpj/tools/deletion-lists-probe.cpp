// 실제 공통 Root가 사용하는 Native signed 목록 제거와 typed 기존 선검사를 관측한다.
#include "o/SquidDestroyLifecycle.h"
#include "o/SquidHash.h"
#include "o/SquidUnpop.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 공개 CPP 라이브러리와 독립 현재 목록만 연결한다.
namespace o=netstorm::o; // 실제 제품 형식이다.
// 원문 UTF-8 오류/효과와 전체 물리 BYTE를 TSV에 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes){if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();}
std::string Hex(std::string_view text){return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()});} // 텍스트도 같은 BYTE 규칙이다.
// 선택된 첫 예외만 관찰하고 선행 쓰기를 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& error){return error.what();}}
// 실제 지정 DWORD를 little endian으로 입력한다.
void Put(std::span<std::uint8_t> raw,std::size_t at,std::uint32_t value){for(unsigned i=0;i<4;++i)raw[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
struct View { // 실제 두 배열·현재 count와 조회/쓰기 횟수를 소유한다.
 std::vector<std::uint32_t> a,b;std::uint32_t count{5},reads{},capacities{},storages{},writes{};std::string name,mode;std::string& trace; // 전체 inactive 꼬리까지 보존한다.
 View(o::Sid sid,std::string label,std::string variant,std::string& events):a{sid.value,9,sid.value,7,sid.value,999},b{19,sid.value,23,sid.value,29,777},name(std::move(label)),mode(std::move(variant)),trace(events){if(mode=="zero")count=0;if(mode=="negative")count=0xffffffffU;if(mode=="minNegative")count=0x80000000U;if(mode=="maxPositive")count=0x7fffffffU;if(mode=="short")a.resize(3);if(mode=="empty"){a.clear();count=2;}if(mode=="grow")count=3;if(mode=="allDuplicates")for(std::size_t i=0;i<5;++i)a[i]=sid.value;if(mode=="noDuplicate")a={8,9,10,7,6,999};} // 개수만 바꾸며 실제 파일/게임을 만들지 않는다.
 o::SquidPostPopList::CurrentBinding Binding(){return {
  [this]()->std::span<std::uint32_t>{++storages;trace+=name+"s"+std::to_string(storages)+";";if(mode=="zero"||mode=="negative"||mode=="minNegative"||mode=="storageThrows"||(mode=="secondStorageThrows"&&storages==2))throw std::runtime_error("storage stopped");return mode=="flip"&&storages%2==0?std::span(b):std::span(a);},
  [this]{++capacities;trace+=name+"c;";if(mode=="capacityThrows")throw std::runtime_error("capacity stopped");return mode=="capacityZero"?0U:static_cast<std::uint32_t>(a.size());},
  [this]{++reads;trace+=name+"r"+std::to_string(reads)+";";if(mode=="countThrows"&&reads==2)throw std::runtime_error("count stopped");if(mode=="shrink"&&reads==3)count=1;if(mode=="grow"&&reads==3)count=5;return count;},
  [this](auto value){++writes;trace+=name+"w:"+std::to_string(value)+";";if(mode=="writeThrows")throw std::runtime_error("write stopped");count=value;}
 };} // 각 위치에서 실제 현재 포인터/개수만 읽고 용량 장치도 독립 관찰한다.
 std::string State() const {std::ostringstream out;out<<count<<','<<reads<<','<<capacities<<','<<storages<<','<<writes<<':';for(auto value:a)out<<value<<',';out<<':';for(auto value:b)out<<value<<',';return out.str();} // 최종 조회는 장치를 실행하지 않는다.
};
}
// 실제 Pool/Root/장부의 목록 순서·첫 예외·전체 물리와 부분 장부를 비교한다.
int main(){try{
 for(const bool native:{false,true})for(const auto route:{"owner","provider","factory","all"})for(const auto name:{"normal","zero","negative","minNegative","maxPositive","short","empty","capacityThrows","storageThrows","secondStorageThrows","writeThrows","countThrows","shrink","grow","flip","capacityZero","allDuplicates","noDuplicate","aiSwitch","aiThrows"}){ // 각 공개 입력은 새 실제 소유자로 격리한다.
  o::SidPool pool(o::OriginalEdition::Patch1078,32768);std::vector<o::RiftTypeRecord> types(188);o::SquidHash hash;std::vector<std::uint8_t> spots(65536);o::SquidUnpop unpop(pool,hash,spots);o::RawSquidDestroy destroy(pool,unpop,types);o::SquidPostPopState book;o::SquidDeletionState state;std::string trace;const auto sid=pool.Allocate();const std::string path=route,mode=name;types[70].name="root";types[70].cost=1000;types[70].group=0;types[71].cost=750;types[71].group=0;types[70].flags1=(path=="provider"||path=="all")?0x10000000U:0;types[70].flags2=path=="provider"?0:0x200;auto raw=pool.AllocatedBytes(sid);Put(raw,0,0x501dd0);raw[10]=70;raw[11]=4;raw[34]=1;if(path=="owner")raw[40]=1;book.localOwner=1;book.TotalCost()=2000;book.LocalCounts()[70]=10;book.GlobalCounts()[70]=20;
  View owner(sid,"o",mode,trace),providers(sid,"p",mode,trace),factories(sid,"f",mode,trace);book.ownerFactories[1].BindCurrent(owner.Binding());book.Providers().BindCurrent(providers.Binding());book.Factories().BindCurrent(factories.Binding());if(native)destroy.BindPatchDiagnostics({[](auto,auto,auto){throw std::runtime_error("unselected assertion");},[&](auto level,auto text){trace+="log:"+std::to_string(level)+":"+std::string(text)+";";},{}});o::SquidDeletionHooks hooks;hooks.emit=[](auto){throw std::runtime_error("unselected effect");};hooks.forward=[](auto){throw std::runtime_error("unselected forward");};o::SquidDestroyLifecycle body(pool,types,book,state,destroy,hooks);body.BindPatchAiNotice([&](auto player,auto target,auto removed){trace+="ai:"+std::to_string(player)+":"+std::to_string(target.value)+":"+std::to_string(removed)+";";if(mode=="aiSwitch")pool.AllocatedBytes(sid)[10]=71;if(mode=="aiThrows")throw std::runtime_error("ai stopped");});const auto error=Capture([&]{destroy.Destroy(sid,0x02200010U,body.Hooks());});
  std::cout<<native<<'\t'<<path<<'\t'<<mode<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<owner.State()<<'\t'<<providers.State()<<'\t'<<factories.State()<<'\t'<<book.TotalCost()<<'\t'<<book.productionDirty<<'\t'<<book.LocalCounts()[70]<<'\t'<<book.GlobalCounts()[70]<<'\t'<<destroy.PreDepth()<<'\t'<<destroy.PostDepth()<<'\t'<<pool.FreeCount()<<'\t'<<Hex(pool.Slot(sid))<<'\n';
 }
 return 0;
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}}
