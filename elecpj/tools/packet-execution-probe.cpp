// 실제 C++ 장부/분배기를 게임 창 없이 호출하고 고정 메모리 보고만 기록한다.
#include "o/RawPacketDispatch.h"
#include "client/PacketExecutionDiagnostics.h"
#include <array>
#include <iostream>
#include <stdexcept>
namespace { // 제품의 실제 공개 경계만 사용한다.
using namespace netstorm::o; // 장부/분배기의 구현을 대체하지 않는다.
// 같은 보고를 읽어도 계수에 영향이 없는 실제 C++ 직렬화다.
void Print(const char* label,const PacketExecutionLedger& ledger) { std::cout<<label<<'\t'<<netstorm::client::PacketExecutionDiagnostics(ledger).Dump()<<'\n'; }
}
// 작은 경계와 용량 초과를 서로 독립적인 실제 장부로 관측한다.
int main() {
    auto ledger=std::make_shared<PacketExecutionLedger>();Print("empty",*ledger);
    const auto first=ledger->Open(7,PacketExecutionChannel::Game,true,true);ledger->Open(7,PacketExecutionChannel::Meta,false,false);Print("open",*ledger);
    ledger->Record(first,PacketExecutionStage::NativeConnect);ledger->Record(first,PacketExecutionStage::ConnectPacketStored);ledger->Record(first,PacketExecutionStage::Queued,0x27,0x0049cb50);ledger->Record(first,PacketExecutionStage::Dispatched,0x63,0x0049d000);ledger->Record(first,PacketExecutionStage::Dispatched,0,0x1234);ledger->Record(first,PacketExecutionStage::Closed);Print("record",*ledger);
    ledger->Reject(first,std::string(70,'c'),std::string(70,'i'));ledger->Reject(first,"second","second");ledger->Ready(first);Print("admission",*ledger);
    ledger->Open(0,PacketExecutionChannel::Game,false,false);ledger->Open(8,static_cast<PacketExecutionChannel>(99),false,false);ledger->Record(0,PacketExecutionStage::Closed);ledger->Record(99,PacketExecutionStage::Closed);ledger->Record(first,static_cast<PacketExecutionStage>(99));ledger->UnboundDispatch(0x27,0x0049cb50);ledger->UnboundDispatch(138,0x5555);ledger->GuestCreate();ledger->GuestRegister();ledger->GuestStart();Print("invalid",*ledger);
    auto entries=std::make_shared<PacketExecutionLedger>();PacketDispatchHooks hooks;hooks.now=[] { return 1U; };hooks.record=[](auto&,auto,auto){};hooks.terminate=[](auto&){};hooks.close=[](auto&){};hooks.release=[](auto&){};hooks.execution=entries;
    RawPacketDispatch dispatch(OriginalEdition::Patch1078,hooks);PacketConnection connection;connection.sender=2;connection.execution={entries,entries->Open(7,PacketExecutionChannel::Lobby,true,false)};std::array<std::uint8_t,4> packet{1,0x27,4,0};
    dispatch.RegisterCanonicalDirect(0x27,0x0049cb50,[](auto,auto*,auto){});dispatch.DeliverReceiver(0x27,connection,packet);dispatch.InvokeDirect(0x27,2,&connection,packet);dispatch.InvokeDirect(0x27,2,nullptr,packet);Print("immediate",*entries);
    dispatch.Register(0x27,[](auto,auto&,auto){throw std::runtime_error("receiver fault");});try{dispatch.DeliverReceiver(0x27,connection,packet);}catch(const std::runtime_error&){}if(connection.depth)throw std::runtime_error("depth 복구 실패");dispatch.Register(0x27,{});dispatch.InvokeDirect(0x27,2,nullptr,packet);Print("exception",*entries);
    PacketExecutionLedger capacity;for(unsigned index=0;index<128;++index)capacity.Open(index+1,PacketExecutionChannel::Game,false,false);Print("capacity",capacity); // 기존 슬롯의 최초 세대 순서를 보존한다.
    capacity.Open(200,PacketExecutionChannel::Game,false,false);capacity.Record(0,PacketExecutionStage::NativeConnect);Print("overflow",capacity);
}
