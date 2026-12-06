// 장기 선택 장치의 공개 최초 계약/현재 DWORD와 실제 지연 공통 삭제기를 관측한다.
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력/외부 관찰만 정의하고 실제 공개 Storage API를 사용한다.
namespace c=netstorm::client;namespace o=netstorm::o;
// UTF-8 효과/오류를 TSV 한 칸으로 보존한다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char byte:text)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 첫 실제 예외만 반환하고 현재 상태를 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
// 같은188개 TYPE/빈 프레임/셰이프로 장기 물리만 구성하며 게임 Frame은 실행하지 않는다.
std::shared_ptr<c::RawSurfaceStorage> Storage(){std::vector<o::RiftTypeRecord> types(188);for(auto& type:types)type.maxHitPoints=100;std::vector<o::RiftTypeFrames> frames;for(unsigned i=0;i<188;++i)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(188);auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes);storage->links.bridgeType=0;return storage;}
}
// GUI·게임 Frame·소켓 없이 공개 결합/조회/지연 getter만 실행한다.
int main(){try{
    // 등록 거부·값 복사·현재 값/첫 예외와 실제 prepared 반납을 같은 독립 입력으로 대조한다.
    for(const auto name:{"valid","noNative","noSelected","noClear","repeat","processesFirst","baseFirst","borrowed","copy","current","queryThrow","retry","enabled","baseBeforeEnabled","baseEnabledFirst","preparedReturn","queryRebind"}){
        const auto storage=Storage();const std::string mode=name;std::string trace;c::RawSurfaceDisplayBindings display;display.view=[&]{trace+="V;";return o::SquidDisplayView{32,64,65536,{0,0,1024,768}};};display.suppressed=[&]()->bool{trace+="unexpected suppressed;";throw std::runtime_error("unexpected suppressed");};display.invalidate=[&](auto,auto){trace+="unexpected invalidate;";throw std::runtime_error("unexpected invalidate");};storage->BindDisplayDevices(display);std::uint32_t value=0x81234567U;unsigned transport{};bool throwQuery=mode=="queryThrow";if(mode!="noNative")storage->BindTransmissionDevices({[&](auto){++transport;throw std::runtime_error("unexpected broadcast");},[&](auto)->bool{++transport;throw std::runtime_error("unexpected connected");},[&](auto,auto){++transport;throw std::runtime_error("unexpected send");}});
        c::RawSurfaceProcessDevices canonical;canonical.selected=[&]{trace+="S;";if(mode=="queryRebind"){const auto error=Capture([&]{storage->BindProcessDevices(canonical);});trace+="rebind "+error+";";}if(throwQuery)throw std::runtime_error("selected failure");return value;};canonical.clearSelection=[&]{trace+="C;";throw std::runtime_error("unexpected clear");};auto devices=canonical;
        o::RawSquidDestroy* before{};if(mode=="enabled"||mode=="baseEnabledFirst")storage->EnablePatchDestroyDiagnostics();if(mode=="baseFirst"||mode=="baseBeforeEnabled"||mode=="baseEnabledFirst")before=&storage->BaseDestroy();if(mode=="baseBeforeEnabled")storage->EnablePatchDestroyDiagnostics();if(mode=="processesFirst")static_cast<void>(storage->Processes());std::unique_ptr<c::RawSurfaceStorage::Use> use;if(mode=="borrowed")use=storage->AcquirePrepared();if(mode=="noSelected"||mode=="retry")devices.selected={};if(mode=="noClear")devices.clearSelection={};
        const auto beforeBinding=trace.size();const auto first=Capture([&]{storage->BindProcessDevices(devices);if(mode=="repeat")storage->BindProcessDevices(devices);});const auto retry=mode=="retry"?Capture([&]{storage->BindProcessDevices(canonical);}):std::string{};if(mode=="copy"){devices.selected={};devices.clearSelection={};}const auto eager=trace.substr(beforeBinding);
        std::uint32_t firstValue{},nextValue{};const auto firstQuery=Capture([&]{firstValue=storage->CurrentProcessSelection();});value=0xf123abcdU;throwQuery=false;if(mode=="preparedReturn"){auto lease=storage->AcquirePrepared();lease.reset();}const auto nextQuery=Capture([&]{nextValue=storage->CurrentProcessSelection();});use.reset();o::RawSquidDestroy* base{};const auto baseError=Capture([&]{base=&storage->BaseDestroy();});const bool same=base&&(before?before==base:base==&storage->BaseDestroy());const bool samePool=base&&&base->Pool()==&storage->pool;const bool diagnostics=base&&base->HasPatchDiagnostics();
        std::cout<<"case\t"<<mode<<'\t'<<Hex(first)<<'\t'<<Hex(retry)<<'\t'<<Hex(eager)<<'\t'<<Hex(firstQuery)<<'\t'<<firstValue<<'\t'<<Hex(nextQuery)<<'\t'<<nextValue<<'\t'<<Hex(trace)<<'\t'<<Hex(baseError)<<'\t'<<same<<'\t'<<samePool<<'\t'<<diagnostics<<'\t'<<storage->UsesNativeTransmissionDevices()<<'\t'<<storage->Borrowed()<<'\t'<<transport<<'\n';
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
