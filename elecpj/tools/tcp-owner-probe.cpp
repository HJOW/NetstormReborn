// 실제 CPP TCP의 Adopting/현재 Registry/재배치/borrowed close와 공통 buffered 초기화를 관측한다.
// 소켓은 실제 Winsock TCP이며 스트림 접속/게임은 실행하지 않는다. 이 도구는 지정한 bookkeeping 상태만 비교한다.
#define WIN32_LEAN_AND_MEAN // WinSock 헤더 중복 선언을 막는다.
#define NOMINMAX // 표준 함수 매크로 충돌을 막는다.
#include <winsock2.h>
#include "client/LocalTcpTransport.cpp"
#include <iostream>
#include <sstream>
#include <iomanip>
#include <functional>
#include <algorithm>
namespace { // 제품 선언/ABI는 수정하지 않고 실제 private 진입점만 명시 인스턴스화 접근 예외로 빌린다.
using netstorm::client::LocalTcpTransport; // 같은 실제 CPP 전송 owner다.
decltype(auto) Adopter(); // 실제 socket/노드 등록 함수 포인터다.
template<auto Member> struct AdoptAccess { friend decltype(auto) Adopter() { return Member; } }; // 함수 몸체를 복제하지 않는다.
template struct AdoptAccess<&LocalTcpTransport::Adopt>;
// 바이트를 문자 해석 없이 고정 hex로 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str(); }
// 서로 다른 머신의 OS 포트/opaque token값은 지우고 같은 현재 슬롯의 존재만 관측한다.
template<class Values> std::string Presence(const Values& values) { std::string out;for(auto value:values)out+=value?"1,":"0,";return out; }
// 현재 살아 있는 public connection과 Registry의 상태만 기록한다. 반납 뒤 원래 pointer를 역참조하지 않는다.
void Snapshot(std::string_view name,LocalTcpTransport& owner,std::int32_t id,const netstorm::o::PacketConnection* original,unsigned now,std::string_view events) {
    const auto* current=owner.Connection(id);const auto state=owner.Registry()->Cleanup();std::cout<<"node\t"<<name<<'\t'<<(current?1:0)<<'\t';
    if(current){auto address=current->address;address[2]=address[3]=0;std::cout<<current->flags<<','<<current->sender<<','<<current->received<<','<<current->heartbeat<<','<<current->depth<<','<<Hex(address)<<','<<(current==original);}else std::cout<<'-';
    std::cout<<'\t'<<Presence(state.transceivers)<<'\t'<<Presence(state.pending)<<'\t'<<Presence(state.buffers)<<'\t'<<state.pendingCount<<'\t'<<now<<'\t'<<owner.LastError()<<'\t'<<(events.empty()?"-":events)<<'\n';
}
// 같은 실제 소켓을 새 노드로 인계하고 지정한 원문 진입점만 선택한다.
void Run(unsigned mode) {
    std::array<std::uint8_t,1620> players{};bool server=true;unsigned now=100;std::string events;LocalTcpTransport* current=nullptr;
    const auto hooks=[&](std::string label){netstorm::o::PacketDispatchHooks value;value.now=[&] { return ++now; };value.record=[](auto&,auto,auto){};value.sent=[](auto&,auto,auto){};const auto effect=[&,label](std::string_view what,auto& connection){events+=label+":"+std::string(what)+":"+std::to_string(std::bit_cast<std::int32_t>(connection.sender))+":"+std::to_string(connection.depth)+":"+std::to_string(connection.flags)+":"+std::to_string(current->IsOpen(std::bit_cast<std::int32_t>(connection.sender)))+";";};value.terminate=[effect](auto& connection){effect("terminate",connection);};value.close=[effect](auto& connection){effect("close",connection);};value.release=[effect](auto& connection){effect("release",connection);};return value;};
    LocalTcpTransport owner(players,server,hooks("first"));current=&owner;
    const bool client=mode==0||mode>=5;std::array<std::uint8_t,20> address{};address[0]=2;address[2]=0x1a;address[3]=0x7a;address[4]=127;address[7]=1;address[16]=0x10;
    const auto socket=::socket(AF_INET,SOCK_STREAM,IPPROTO_TCP);if(socket==INVALID_SOCKET)throw std::runtime_error("실제 CPP TCP socket 생성 실패");auto& node=std::invoke(Adopter(),owner,static_cast<std::uintptr_t>(socket),client?9:-1,client,client,address,client);const auto* original=&node.connection;std::int32_t id=client?9:-1;
    if(mode==2||mode==3){node.input={1,0x41,6};node.wire={1,0x41,6,0,7,8};node.sent=2;node.aggregate={1,6,4,0};if(mode==2)owner.AssignConnection(-1,1);else owner.AssignConnectionNative(-1,1,[](auto,auto,auto){throw std::runtime_error("예상 밖 Native 재배치 진단");});id=1;
        std::cout<<"buffer\t"<<(mode==2?"aggregate":"native")<<'\t'<<Hex(node.input)<<'\t'<<Hex(node.wire)<<'\t'<<node.sent<<'\t'<<Hex(node.aggregate)<<'\n';
    }
    if(mode==4){node.connection.depth=1;owner.Close(-1);Snapshot("held",owner,-1,original,now,events);node.connection.depth=0;owner.BeginPoll();owner.EndPoll();}
    if(mode==5)owner.Close(9);
    if(mode==6){std::vector<std::uint8_t> packet(65532);packet[0]=1;packet[1]=0x41;packet[2]=0xfc;packet[3]=0xff;owner.Send(9,packet);}
    if(mode==7){now=200;owner.RebindHooks(hooks("next"));owner.Close(9);}
    const std::array<std::string_view,8> names{"client","pending","assign","native","released","close","overflow","rebind"};Snapshot(names[mode],owner,id,original,now,events);
}
}
// 실제 Winsock 참조는 도구만 보유하며 모든 owner/소켓 반납 뒤 해제한다.
int main() { WSADATA data{};const auto error=WSAStartup(MAKEWORD(2,2),&data);if(error)return 1;try{for(unsigned mode=0;mode<8;++mode)Run(mode);WSACleanup();return 0;}catch(const std::exception& exception){std::cerr<<exception.what()<<'\n';WSACleanup();return 1;} } // 여덟 독립 상태의 원문 진입점을 순차 호출한다.
