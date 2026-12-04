// 실제 CPP 복합 조정자의 역할·내부/Editor 인계·UDP12 공유를 게임 창 없이 관측한다.
#include "client/CompositeMissionTransport.h"
#include "client/LocalUdpTransport.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 제품 코드를 고치거나 기대값을 계산하지 않는 public API 관측이다.
using netstorm::client::CompositeMissionTransport; // 같은 CPP coordinator를 실행한다.
using netstorm::client::CompositeTransportRole; // 원문 역할의 고정 순서다.
// 실제 주소에서 임의 OS 포트만 정규화한다.
std::string Address(const netstorm::o::PacketConnection& node) { auto bytes=node.address;bytes[2]=bytes[3]=0;std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str(); } // 모든20BYTE를 순서대로 기록한다.
// 같은 public 상태/두 표의 존재와 실제 노드 물리를 기록한다.
void Snapshot(std::string_view name,CompositeMissionTransport& owner,unsigned now,std::string_view effects) {
    const auto network=owner.SharedNetwork();const auto table=owner.Registry()->Cleanup();std::cout<<"composite\t"<<name<<'\t'<<static_cast<int>(owner.Role())<<'\t'<<now<<'\t'<<bool(network.tcp)<<bool(network.udp)<<bool(network.lifetime)<<bool(network.composite)<<bool(network.editor)<<'\t'<<owner.SharesNetwork(network)<<'\t';
    for(auto token:table.transceivers)std::cout<<bool(token);std::cout<<'\t'; // 실제 정상 표의 존재만 정규화한다.
    for(auto token:table.pending)std::cout<<bool(token);std::cout<<'\t'<<table.pendingCount<<'\t'; // 실제 pending 수와 폭을 보존한다.
    for(const auto id:{-1,1,9,12}){const auto* node=owner.Connection(id);std::cout<<id<<':';if(node)std::cout<<node->flags<<','<<node->sender<<','<<node->received<<','<<node->heartbeat<<','<<node->depth<<','<<Address(*node);else std::cout<<'-';std::cout<<';';} // 네 관심 ID의 현재 객체만 조회한다.
    std::cout<<'\t'<<(effects.empty()?"-":effects)<<'\n';
}
// 독립 역할마다 실제 시계·수명 효과를 공급하며 게임 성공 상태를 쓰지 않는다.
void Run(CompositeTransportRole role,bool exercise) {
    std::array<std::uint8_t,1620> players{};bool server=role!=CompositeTransportRole::LanClient;unsigned now=100;std::string effects;auto registry=std::make_shared<netstorm::o::RawConnectionRegistry>();auto lifetime=std::make_shared<int>(1);
    netstorm::o::PacketDispatchHooks hooks;hooks.now=[&]{return ++now;};hooks.record=[](auto&,auto,auto){};hooks.terminate=[&](auto& node){effects+="terminate:"+std::to_string(node.sender)+";";};hooks.close=[&](auto& node){effects+="close:"+std::to_string(node.sender)+";";};hooks.release=[&](auto& node){effects+="release:"+std::to_string(node.sender)+";";};
    auto owner=CompositeMissionTransport::Create(role,players,server,hooks,registry,lifetime);const auto prefix=std::to_string(static_cast<int>(role));if(!exercise){Snapshot("ctor"+prefix,*owner,now,effects);return;}
    owner->Dispatch().Version(0x27,1,0);owner->Dispatch().Register(0x27,[](auto,auto&,auto){});owner->Serve(6778);if(role!=CompositeTransportRole::Editor){std::array<std::uint8_t,20> address{};owner->Connect(address,0);}Snapshot(prefix+"-open",*owner,now,effects);owner->Poll();Snapshot(prefix+"-poll",*owner,now,effects);
    const auto* original=owner->Connection(9);const auto table=owner->Dispatch().Registrations();owner->RebindWorld(CompositeTransportRole::LanClient,players,server,hooks,std::make_shared<int>(2));if(owner->Connection(9)!=original||owner->Dispatch().Registrations()!=table)throw std::runtime_error("동일 CPP 인계 물리 불일치");Snapshot(prefix+"-rebind",*owner,now,effects);owner->CloseRoom();Snapshot(prefix+"-close",*owner,now,effects);
}
// 실제 UDP12의 같은 전체 owner/등록표를 인계한 LAN client의 세 경계를 수집한다.
void Network() {
    std::array<std::uint8_t,1620> players{};bool server=false;unsigned now=100;std::string effects;auto registry=std::make_shared<netstorm::o::RawConnectionRegistry>();auto table=std::make_shared<netstorm::o::PacketRegistrationTable>(netstorm::o::OriginalEdition::Patch1078);auto lifetime=std::make_shared<int>(1);
    netstorm::o::PacketDispatchHooks hooks;hooks.now=[&]{return ++now;};hooks.record=[](auto&,auto,auto){};hooks.terminate=[&](auto& node){effects+="terminate:"+std::to_string(node.sender)+";";};hooks.close=[&](auto& node){effects+="close:"+std::to_string(node.sender)+";";};hooks.release=[&](auto& node){effects+="release:"+std::to_string(node.sender)+";";};
    auto tcp=std::make_shared<netstorm::client::LocalTcpTransport>(players,server,hooks,registry,table);auto udp=std::make_shared<netstorm::client::LocalUdpTransport>(players,server,hooks,registry,table);if(!udp->Open(0))throw std::runtime_error("CPP 실제 UDP bind 실패");auto owner=CompositeMissionTransport::Create(CompositeTransportRole::LanClient,players,server,hooks,registry,lifetime,{tcp,udp,lifetime});Snapshot("network-open",*owner,now,effects);const auto* original=owner->Connection(12);owner->RebindWorld(CompositeTransportRole::LanClient,players,server,hooks,std::make_shared<int>(2));if(owner->Connection(12)!=original)throw std::runtime_error("CPP UDP 인계 물리 불일치");Snapshot("network-rebind",*owner,now,effects);owner->CloseRoom();Snapshot("network-close",*owner,now,effects);
}
}
// 네 생성 역할·두 로컬 끝의4경계·UDP 인계3경계를 독립 수명으로 실행한다.
int main() { try{for(const auto role:{CompositeTransportRole::InternalMission,CompositeTransportRole::Editor,CompositeTransportRole::LanHost,CompositeTransportRole::LanClient})Run(role,false);Run(CompositeTransportRole::InternalMission,true);Run(CompositeTransportRole::Editor,true);Network();return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} } // 총15행의 실제 제품 관측이다.
