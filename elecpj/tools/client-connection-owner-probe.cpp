// 실제 CPP Client 연결 owner와 Composite Source의 공개 수명만 console에서 관측한다.
#include "client/ClientConnectionGlobals.h"
#include "client/ClientPacketSources.h"
#include "client/CompositeMissionTransport.h"
#include "o/PacketExecutionLedger.h"
#include <array>
#include <iostream>
#include <memory>
namespace { // 실제 Native 표의 존재만 정규화하며 token 수치를 대신 추론하지 않는다.
// 현재 세 표의 모든 칸이 원문 정리로 비었는지 읽는다.
bool Empty(netstorm::client::ClientConnectionGlobals& registry) { const auto table=registry.Cleanup();for(const auto values:{table.transceivers,table.buffers,table.pending})for(const auto token:values)if(token)return false;return true; } // 같은 실제 세 span을 순서대로 조회한다.
}
// InternalMission은 실제 CPP 내부 끝만 사용하므로 TCP/UDP·게임 창을 열지 않는다.
int Run() {
    using namespace netstorm::client; // 같은 제품 클래스의 공개 API만 호출한다.
    const auto registry=std::make_shared<ClientConnectionGlobals>();const auto other=std::make_shared<ClientConnectionGlobals>();const auto ledger=registry->ExecutionLedger();const auto delay=registry->PacketDelays();const auto sources=registry->PacketSources(); // 실제 서로 다른 owner 형식의 동일성만 조회한다.
    std::cout<<"identity\t"<<(ledger==registry->ExecutionLedger())<<'\t'<<(delay==registry->PacketDelays())<<'\t'<<(sources==registry->PacketSources())<<'\t'<<ledger->Read().count<<'\n';
    ledger->Open(3,netstorm::o::PacketExecutionChannel::Meta,false,false);delay->SelectLag(2);std::cout<<"lag\t";for(const auto value:delay->distribution)std::cout<<int(value)<<',';std::cout<<'\t'<<(other->ExecutionLedger()!=ledger)<<'\n'; // 실제 선택 분포/다른 Client 장부를 비교한다.
    std::array<std::uint8_t,1620> players{};bool server=true;netstorm::o::PacketDispatchHooks hooks;hooks.now=[] { return 1U; };hooks.record=[](auto&,auto,auto){};hooks.terminate=[](auto& node){node.flags|=0x40;};hooks.close=[](auto&){};hooks.release=[](auto&){};auto source=CompositeMissionTransport::Create(CompositeTransportRole::InternalMission,players,server,hooks,registry,std::make_shared<int>(1));source->Dispatch().Version(0x27,1,0);source->Dispatch().Register(0x27,[](auto,auto&,auto){});source->Serve(6799);std::array<std::uint8_t,20> address{};source->Connect(address,0);const auto node=source->Connection(9);if(!node)return 2;
    std::cout<<"source-before\t"<<bool(sources->Resolve(*node))<<'\n';sources->Publish(source);auto selected=sources->Resolve(*node);if(!selected)return 3;WeakNativeBattleSource pending(*selected);std::cout<<"source-published\t"<<(selected->device==source)<<'\t'<<(selected->network.composite==source)<<'\t'<<!selected->meta<<'\t'<<(pending.Lock().device==source)<<'\n';
    registry->ShutdownDevices();std::cout<<"shutdown\t"<<Empty(*registry)<<'\t'<<ledger->Read().count<<'\t'<<(registry->PacketDelays()==delay)<<'\n';
    return 0;
}
// 선택된 실제 제품 오류는 본문을 stderr에 남겨 창 없는 실패로 반환한다.
int main() { try { return Run(); }catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
