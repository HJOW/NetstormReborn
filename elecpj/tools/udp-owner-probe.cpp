// 실제 CPP UDP의 현재12·수신 버퍼·오류 통지·Registry 반납을 게임 창 없이 수집한다.
#define WIN32_LEAN_AND_MEAN // Winsock 헤더 중복 선언을 막는다.
#define NOMINMAX // 표준 함수의 매크로 충돌을 막는다.
#include <winsock2.h>
#include "client/LocalUdpTransport.cpp"
#include "o/PacketRegistrationTable.h"
#include <iostream>
#include <sstream>
#include <iomanip>
#include <functional>
#include <algorithm>
namespace { // 제품 파일은 고치지 않고 같은 실제 private 소켓의 주소만 관측한다.
using netstorm::client::LocalUdpTransport; // 실제 CPP owner를 그대로 실행한다.
decltype(auto) CurrentUdp(); // 현재12의 실제 Node를 빌리는 접근 포인터다.
template<auto Member> struct UdpAccess { friend decltype(auto) CurrentUdp() { return Member; } }; // 함수 본문을 복제하지 않는다.
template struct UdpAccess<&LocalUdpTransport::Current>;
// 실제 바이트를 고정 hex로 쓰며 머신마다 다른 송신 포트만 정규화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str(); } // 모든 BYTE를 순서대로 쓴다.
// 실제 송신자 IPv4는 유지하고 임의 OS 포트 숫자만 지운다.
std::string Address(const netstorm::o::PacketConnection& connection) { auto bytes=connection.address;bytes[2]=bytes[3]=0;return Hex(bytes); }
// 외부 송신 소켓은 모든 정상/예외 복귀에서 반납한다.
struct Sender { SOCKET value{::socket(AF_INET,SOCK_DGRAM,IPPROTO_UDP)};~Sender(){if(value!=INVALID_SOCKET)closesocket(value);} }; // 한 실제 OS 데이터그램 소켓만 소유한다.
// 현재 소켓의 실제 bind 포트를 loopback 목적지로 바꾼다. 별도 성공/주소를 주입하지 않는다.
sockaddr_in Target(LocalUdpTransport& owner) { const auto* node=std::invoke(CurrentUdp(),owner);sockaddr_in target{};int size=sizeof(target);if(!node||getsockname(static_cast<SOCKET>(node->socket),reinterpret_cast<sockaddr*>(&target),&size))throw std::runtime_error("UDP 실제 bind 주소 조회 실패");target.sin_addr.s_addr=htonl(INADDR_LOOPBACK);return target; }
// 실제 수신자 주소로 한 데이터그램을 보내고 OS 완료만 확인한다.
void Send(Sender& sender,const sockaddr_in& target,std::span<const std::uint8_t> bytes) { if(sender.value==INVALID_SOCKET||sendto(sender.value,reinterpret_cast<const char*>(bytes.data()),static_cast<int>(bytes.size()),0,reinterpret_cast<const sockaddr*>(&target),sizeof(target))!=static_cast<int>(bytes.size()))throw std::runtime_error("UDP 실제 루프백 송신 실패"); }
// 바이트/효과가 도착할 때만 실제 Poll 성공을 확인하며 미도착을 성공으로 만들지 않는다.
void Receive(LocalUdpTransport& owner) { for(unsigned attempt=0;attempt<2000;++attempt){if(owner.Poll()||!owner.Connection(12))return;Sleep(1);}throw std::runtime_error("UDP 실제 수신 기한 초과"); } // 같은 실제 현재12만 반복한다.
// public 현재 객체/표/시계/오류와 앞선 효과를 고정 TSV 한 행으로 쓴다.
void Snapshot(std::string_view name,LocalUdpTransport& owner,unsigned now,std::string_view events) { const auto* node=owner.Connection(12);std::cout<<"udp\t"<<name<<'\t';if(node)std::cout<<node->flags<<','<<node->sender<<','<<node->received<<','<<node->heartbeat<<','<<node->depth<<','<<Address(*node);else std::cout<<'-';std::cout<<'\t'<<(owner.Registry()->Cleanup().transceivers[12]?1:0)<<'\t'<<now<<'\t'<<owner.LastError()<<'\t'<<(events.empty()?"-":events)<<'\n'; }
// 독립 owner마다 같은 현재 시계/등록표를 만들고 선택한 원문 경계만 실행한다.
void Run(std::string_view mode) {
    std::array<std::uint8_t,1620> players{};bool server=false;unsigned now=100;std::string events;LocalUdpTransport* current=nullptr;
    auto registry=std::make_shared<netstorm::o::RawConnectionRegistry>();auto table=std::make_shared<netstorm::o::PacketRegistrationTable>(netstorm::o::OriginalEdition::Patch1078);
    netstorm::o::PacketDispatchHooks hooks;hooks.now=[&]{return ++now;};hooks.record=[&](auto&,auto packet,auto length){events+="record:"+Hex(packet.first(length))+";";};hooks.sent=[&](auto&,auto packet,auto length){events+="sent:"+Hex(packet.first(std::min<std::size_t>(length,8)))+":"+std::to_string(length)+";";};hooks.terminate=[&](auto&){events+="terminate;";};hooks.close=[&](auto& node){events+="close:"+std::to_string(node.depth)+":"+std::to_string(node.flags)+";";};hooks.release=[&](auto& node){events+="release:"+std::to_string(node.depth)+":"+std::to_string(node.flags)+";";};
    LocalUdpTransport owner(players,server,hooks,registry,table);current=&owner;
    // 같은 외부 등록표를 공유하는 분배기의 실제 등록 API만 사용한다.
    netstorm::o::RawPacketDispatch registrations(netstorm::o::OriginalEdition::Patch1078,hooks,table);registrations.RequireLength(0x41,0xffff);registrations.Version(0x41,1,0);
    registrations.ObservePacket(0x41,[&](auto bytes,auto sending){events+="observer:"+std::to_string(sending)+";";if(bytes.size()>4)bytes[4]=99;});
    registrations.Register(0x41,[&](auto sender,auto& node,auto bytes){events+="receive:"+std::to_string(sender)+":"+std::to_string(node.depth)+":"+Hex(bytes)+";";});
    registrations.Register(2,[&](auto,auto& node,auto bytes){events+="failure:"+std::to_string(node.depth)+":"+std::to_string(node.flags)+":"+Address(node)+":"+Hex(bytes)+";";current->Close();});
    if(mode=="ctor"){Snapshot(mode,owner,now,events);return;}if(!owner.Open(0))throw std::runtime_error("UDP 실제 Open 실패");
    if(mode=="open"){Snapshot(mode,owner,now,events);return;}Sender sender;const auto target=Target(owner);
    std::vector<std::uint8_t> packet{1,0x41,7,0,9,8,7};
    if(mode=="valid"||mode=="short"||mode=="bad"||mode=="limit"||mode=="oversize"||mode=="retired"){
        if(mode=="short")packet={0xaa,0xbb};if(mode=="bad")packet={0x83,0x41,6,0,42};if(mode=="limit"||mode=="oversize"){packet.assign(mode=="limit"?4096:4097,0);packet[0]=0xa5;packet[1]=0x41;packet[2]=0;packet[3]=16;}if(mode=="retired")packet={1,0x7f,4,0};Send(sender,target,packet);Receive(owner);
    }else if(mode=="send")owner.SendMutable(packet);
    else if(mode=="broadcast"||mode=="broadcast-large"||mode=="broadcast-oversize"){if(mode!="broadcast"){packet.assign(mode=="broadcast-large"?4097:65535,0);packet[0]=1;packet[1]=0x41;packet[2]=static_cast<std::uint8_t>(packet.size());packet[3]=static_cast<std::uint8_t>(packet.size()>>8);}const auto sent=owner.Broadcast(packet,ntohs(target.sin_port));events+="result:"+std::to_string(sent)+";";}
    else if(mode=="held"){auto* node=owner.Connection(12);node->depth=1;owner.Close();events+="held:"+std::to_string(node->flags)+":"+std::to_string(node->depth)+";";node->depth=0;owner.BeginPoll();owner.EndPoll();}
    Snapshot(mode,owner,now,events);
}
}
// 모든 실제 owner/송신자를 반납한 뒤 도구가 소유한 Winsock 참조도 반납한다.
int main(){WSADATA data{};if(WSAStartup(MAKEWORD(2,2),&data))return 1;try{for(const auto mode:{"ctor","open","valid","short","bad","limit","oversize","retired","send","held","broadcast","broadcast-large","broadcast-oversize"})Run(mode);WSACleanup();return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';WSACleanup();return 1;}} // 열세 독립 경계를 순서대로 수집한다.
