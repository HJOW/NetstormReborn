// 실제 CPP Root0Fh observer와 지연 큐의10.71 compact 통합 오류를 console에서 관측한다.
#include "o/RawPacketDelay.h"
#include "o/RawRootLoginReply.h"
#include <array>
#include <iostream>
// 실제 분배/큐 본문에 완성된25BYTE compact를 그대로 전달한다. 제품 파일은 변경하지 않는다.
int main() {
    using namespace netstorm::o; // 같은 CPP 제품 형식의 public 진입점이다.
    unsigned draws=0,walls=0,received=0;double wall=0;PacketDispatchHooks hooks;hooks.now=[]{return 1U;};hooks.record=[](auto&,auto,auto){};hooks.terminate=[](auto&){};hooks.close=[](auto&){};hooks.release=[](auto&){};RawPacketDispatch dispatch(OriginalEdition::Patch1078,hooks);auto globals=std::make_shared<PacketDelayGlobals>();globals->wall=[&]{++walls;return wall;};globals->random=[&]{++draws;return 0U;};PacketConnection connection;PreparePacketDelay(connection,globals);
    dispatch.ObservePacket(0x0f,[](auto packet,auto sending){ObserveRootLoginReply(packet,sending,[](auto,auto){throw std::runtime_error("선택되지 않은 진단");});});dispatch.RegisterCanonicalDirect(0x0f,0x004b4250,[&](auto,auto*,auto){++received;});std::array<std::uint8_t,25> packet{1,15,25,0,10,0,71,0,0,1,1,0,2,0,0,0,0,0,0,0,0,0,1,0,0};bool failed=false;try{dispatch.DeliverReceiver(0x0f,connection,packet);}catch(const std::out_of_range&){failed=true;}wall=1;const auto delivered=connection.delayQueue->Pump(connection);std::cout<<"compact-delay\t"<<packet.size()<<'\t'<<(unsigned(packet[2])|(unsigned(packet[3])<<8))<<'\t'<<failed<<'\t'<<received<<'\t'<<draws<<'\t'<<walls<<'\t'<<delivered<<'\t'<<connection.depth<<'\n';return failed?0:1;
}
