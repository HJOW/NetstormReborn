// 실제 C++ 지연 FIFO의 분포/순서/주소/고정 F/예외/성장을 console에서 관측한다.
#include "o/RawPacketDelay.h"
#include <array>
#include <iostream>
#include <sstream>
#include <stdexcept>
namespace { // 입력 장치만 제공하고 제품의 큐/분배 몸체를 그대로 호출한다.
using namespace netstorm::o; // 원문 진입점의 실제 형식이다.
// 원문 수신 장부에 연결한 독립적인 실제 큐/시각/난수 입력이다.
struct Scene {
    double wall=0;unsigned draws=0,walls=0;PacketConnection connection;std::shared_ptr<PacketDelayGlobals> globals=std::make_shared<PacketDelayGlobals>();std::shared_ptr<PacketExecutionLedger> ledger=std::make_shared<PacketExecutionLedger>();RawPacketDispatch dispatch;
    // 게임/OS 효과는 실행하지 않는 분배 장치다.
    PacketDispatchHooks Hooks() { PacketDispatchHooks hooks;hooks.now=[] {return 1U;};hooks.record=[](auto&,auto,auto){};hooks.terminate=[](auto&){};hooks.close=[](auto&){};hooks.release=[](auto&){};hooks.execution=ledger;return hooks; }
    // 설치는 난수/시각을 소비하지 않는다.
    Scene():dispatch(OriginalEdition::Patch1078,Hooks()) { globals->wall=[this]{++walls;return wall;};globals->random=[this]{++draws;return 0U;};connection.execution={ledger,ledger->Open(7,PacketExecutionChannel::Game,true,true)};connection.sender=2;connection.address[0]=42;PreparePacketDelay(connection,globals); }
};
// 원문 선택 분포의 같은10개 signed bucket 입력을 관측한다.
void Distribution(int lag) {
    Scene test;test.globals->SelectLag(lag);auto queue=std::make_shared<RawPacketDelayQueue>(test.globals);const std::array<unsigned,10> values{0,1,4,5,15,16,27,28,0x80000000U,0xffffffffU};unsigned index=0;test.globals->random=[&]{const auto call=test.draws++;return call%2?137U:values[index++];};test.dispatch.RegisterCanonicalDirect(0x27,0x49cb50,[](auto,auto*,auto){});std::array<std::uint8_t,4> packet{1,0x27,4,0};std::ostringstream delays;
    for(auto value:values){static_cast<void>(value);delays<<queue->Enqueue(test.connection,test.dispatch.SnapshotReceiver(0x27),test.dispatch,packet,-1,0x27)<<',';} // 각 패킷에서 bucket/추가 ms 두 난수를 소비한다.
    std::cout<<"lag\t"<<lag<<'\t'<<delays.str()<<'\t'<<test.draws<<'\t'<<test.walls<<'\n';
}
// 앞 F/주소/장부는 observer 뒤 payload/현재 표/현재 세대 변경과 무관하게 남는다.
void Flow() {
    Scene test;std::ostringstream seen;unsigned observers=0;test.dispatch.RegisterCanonicalDirect(0x27,0x49cb50,[&](auto sender,auto* node,auto packet){seen<<sender<<':'<<unsigned(packet[1])<<':'<<unsigned(node->address[0])<<':'<<node->depth<<';';});
    test.dispatch.ObservePacket(0x27,[&](auto packet,auto sending){if(sending!=1)throw std::runtime_error("observer 방향");++observers;packet[1]=0x63;if(observers==1){test.connection.sender=8;test.connection.address[0]=99;test.connection.execution={test.ledger,test.ledger->Open(8,PacketExecutionChannel::Game,false,false)};}});
    std::array<std::uint8_t,4> first{1,0x27,4,0},second=first;test.wall=1;const auto a=test.dispatch.DeliverReceiver(0x27,test.connection,first,500),b=test.dispatch.DeliverReceiver(0x27,test.connection,second,0);test.connection.address[0]=111;test.connection.sender=9;test.dispatch.RegisterCanonicalDirect(0x27,0x49d000,[](auto,auto*,auto){throw std::runtime_error("wrong G");});test.wall=1.5;const auto equal=test.connection.delayQueue->Pump(test.connection);test.wall=1.5001;const auto after=test.connection.delayQueue->Pump(test.connection);const auto state=test.ledger->Read();
    std::cout<<"flow\t"<<a<<','<<b<<','<<equal<<','<<after<<'\t'<<seen.str()<<'\t'<<unsigned(test.connection.address[0])<<','<<test.connection.depth<<','<<test.draws<<','<<test.walls<<','<<observers<<'\t'<<state.nodes[0].queued<<','<<state.nodes[0].dispatched<<','<<state.nodes[1].queued<<','<<state.nodes[1].dispatched<<'\n';
}
// 같은 선두 예외를 재시도하고 주소/depth를 복구하며 게시 수는 늘리지 않는다.
void Retry() {
    Scene test;unsigned calls=0;test.dispatch.RegisterCanonicalDirect(0x27,0x49cb50,[&](auto,auto* node,auto){if(node->address[0]!=42||node->depth!=1)throw std::logic_error("주소/depth 오류");if(++calls==1)throw std::runtime_error("first");});std::array<std::uint8_t,4> packet{1,0x27,4,0};const auto delay=test.dispatch.DeliverReceiver(0x27,test.connection,packet);test.connection.address[0]=99;test.wall=1;bool threw=false;try{test.connection.delayQueue->Pump(test.connection);}catch(const std::runtime_error&){threw=true;}const auto depth=test.connection.depth;const auto address=test.connection.address[0];const auto result=test.connection.delayQueue->Pump(test.connection);const auto& node=test.ledger->Read().nodes[0];std::cout<<"retry\t"<<delay<<','<<threw<<','<<result<<','<<calls<<'\t'<<unsigned(address)<<','<<depth<<','<<unsigned(test.connection.address[0])<<','<<test.connection.depth<<'\t'<<test.draws<<','<<test.walls<<','<<node.queued<<','<<node.dispatched<<'\n';
}
// 읽기60/감긴쓰기 상태에서 callback이150개를 더 게시해 Grow까지 수행한다.
void WrappedGrow() {
    Scene test;std::ostringstream seen;bool expanded=false;const auto enqueue=[&](unsigned value){std::array<std::uint8_t,6> bytes{1,0x27,6,0,static_cast<std::uint8_t>(value),static_cast<std::uint8_t>(value>>8)};test.dispatch.DeliverReceiver(0x27,test.connection,bytes,0);};
    test.dispatch.RegisterCanonicalDirect(0x27,0x49cb50,[&](auto,auto* node,auto packet){const auto value=unsigned(packet[4])|(unsigned(packet[5])<<8);seen<<value<<',';if(value==59)node->flags|=0x40;if(value==60&&!expanded){expanded=true;for(unsigned next=90;next<240;++next)enqueue(next);}}); // 실제 수신 callback 안에서 감긴 ring을 확장한다.
    for(unsigned value=0;value<90;++value)enqueue(value);test.wall=1;const auto first=test.connection.delayQueue->Pump(test.connection);test.connection.flags&=~0x40U;const auto second=test.connection.delayQueue->Pump(test.connection);test.wall=2;const auto third=test.connection.delayQueue->Pump(test.connection);std::cout<<"grow\t"<<first<<','<<second<<','<<third<<'\t'<<test.draws<<','<<test.walls<<','<<test.connection.depth<<'\t'<<seen.str()<<'\n'; // 현재 wall과 같은 새 deadline은 다음 pump까지 남긴다.
}
// 선언 길이가 헤더보다 짧은 원문 복사도 receiver에 그대로 전달한다.
void ShortCopy() { Scene test;unsigned size=99;test.dispatch.RegisterCanonicalDirect(0x27,0x49cb50,[&](auto,auto*,auto bytes){size=static_cast<unsigned>(bytes.size());});std::array<std::uint8_t,4> packet{1,0x27,2,0};const auto delay=test.dispatch.DeliverReceiver(0x27,test.connection,packet,0);test.wall=1;const auto result=test.connection.delayQueue->Pump(test.connection);std::cout<<"short\t"<<delay<<','<<result<<','<<size<<'\t'<<test.draws<<','<<test.walls<<'\n'; }
}
// 독립 실제 큐로 관측하고 결과 외의 파일/게임/외부 연결은 만들지 않는다.
int main() {for(int lag=0;lag<4;++lag)Distribution(lag);Flow();Retry();WrappedGrow();ShortCopy();}
