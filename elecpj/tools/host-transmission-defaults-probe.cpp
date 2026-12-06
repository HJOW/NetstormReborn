// CPP 장기 저장소의 기본 전송 등록·값 복사·실제 첫 Host 인계를 창 없이 관측한다.
#include "client/RawProcessHostStorage.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력/관측만 구성하고 실제 공개 장치/Host API를 호출한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 공개 제품 타입 별칭이다.
// 선택되면 기록 뒤 실패하는 실제 외부 함수 서명이다. 초기 결합에서 성공 효과를 합성하지 않는다.
template<class F>struct Forbidden;
// 반환/인자 타입을 유지하며 외부 호출이 조기에 일어나면 첫 오류를 전파한다.
template<class R,class... A>struct Forbidden<std::function<R(A...)>>{static std::function<R(A...)> Make(unsigned& calls){return [&calls](A...)->R{++calls;throw std::runtime_error("unselected transmission device");};}};
// 진단 원문 UTF-8 BYTE를 그대로 보존한다.
std::string Hex(std::string_view bytes){if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();}
}
// 실제 연결/Kernel/시각을 사용하되 Frame·프로세스·파일·화면·소켓을 시작하지 않는다.
int main(){try{
    for(const auto name:{"valid","missingData","missingFull","missingPacket","missingTransmit","missingAssertion","repeat","hostFirst","copy","retry","devices"}){const std::string mode=name;o::SidPool pool(o::OriginalEdition::Patch1078,32768);std::vector<o::RiftTypeRecord> types(188);c::RawProcessHostStorage owner(pool,types,{});unsigned calls{};o::ProcessFormTransmission canonical;canonical.writeData=Forbidden<decltype(canonical.writeData)>::Make(calls);canonical.writeFullData=Forbidden<decltype(canonical.writeFullData)>::Make(calls);canonical.packet=Forbidden<decltype(canonical.packet)>::Make(calls);canonical.transmit=Forbidden<decltype(canonical.transmit)>::Make(calls);const auto canonicalAssertion=Forbidden<std::function<void(std::string_view,std::string_view,std::uint32_t)>>::Make(calls);auto table=canonical;auto assertion=canonicalAssertion;std::string first,retry,devices,host,rebind;const auto capture=[](auto&& action,std::string& error){try{action();}catch(const std::exception& e){error=e.what();}};o::SquidProcessHost* previous{}; // 각 실패와 같은 실제 Host 정체성을 따로 기록한다.
        if(mode=="hostFirst")previous=&owner.Host();if(mode=="missingData")table.writeData={};if(mode=="missingFull"||mode=="retry")table.writeFullData={};if(mode=="missingPacket")table.packet={};if(mode=="missingTransmit")table.transmit={};if(mode=="missingAssertion")assertion={};
        capture([&]{owner.BindFormTransmissionDefaults(table,assertion);if(mode=="repeat")owner.BindFormTransmissionDefaults(table,assertion);},first);
        if(mode=="retry")capture([&]{owner.BindFormTransmissionDefaults(canonical,canonicalAssertion);},retry);
        if(mode=="copy"){table.writeData={};table.writeFullData={};table.packet={};table.transmit={};assertion={};} // 외부 그릇의 변경이 이미 보관한 callable을 바꾸면 안 된다.
        std::shared_ptr<o::Kernel> kernel;std::shared_ptr<o::FrameTime> clock;if(mode=="devices"){kernel=std::make_shared<o::Kernel>();clock=std::make_shared<o::FrameTime>();clock->game=17.5;capture([&]{owner.BindDevices(kernel,clock);},devices);} // 먼저 기본 장치를 저장해도 독립 Kernel/Host를 만들지 않아야 이 실제 결합이 성공한다.
        o::SquidProcessHost* current{};capture([&]{current=&owner.Host();},host);const bool same=current && (previous?previous==current:current==&owner.Host());if(current)capture([&]{current->BindDefaultFormTransmission(canonical,canonicalAssertion);},rebind);
        std::cout<<"case\t"<<mode<<'\t'<<Hex(first)<<'\t'<<Hex(retry)<<'\t'<<Hex(devices)<<'\t'<<Hex(host)<<'\t'<<Hex(rebind)<<'\t'<<owner.HasDevices()<<'\t'<<same<<'\t'<<(kernel?owner.UsesKernel(kernel.get()):false)<<'\t'<<owner.State().Now()<<'\t'<<calls<<'\n'; // 실패/현재 실제 장치·안정된 Host·시각과 선택 횟수 전체를 보존한다.
    }
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
