// 실제 CPP Client Listen의 bind/재사용/오류/StopListening 수명을 자기 OS 소켓으로 관측한다.
#define WIN32_LEAN_AND_MEAN // Winsock 헤더 충돌을 피한다.
#define NOMINMAX // Windows 매크로의 표준 함수 치환을 피한다.
#include <winsock2.h>
#include "client/LocalTcpTransport.h"
#include <array>
#include <chrono>
#include <iostream>
#include <stdexcept>
#include <thread>
namespace { // 게임/원본/외부 서버는 실행하지 않는다.
using netstorm::client::LocalTcpTransport; // 실제 제품 전송 owner다.
// 검사 자신이 소유한 WSA 참조로 미사용 OS 포트를 고른 뒤 즉시 반납한다.
unsigned PickPort() { WSADATA data{};if(WSAStartup(MAKEWORD(2,2),&data))throw std::runtime_error("검사 WSA 시작 실패");const auto socket=::socket(AF_INET,SOCK_STREAM,IPPROTO_TCP);sockaddr_in address{};address.sin_family=AF_INET;address.sin_addr.s_addr=htonl(INADDR_LOOPBACK);const auto bound=::bind(socket,reinterpret_cast<const sockaddr*>(&address),sizeof(address));int length=sizeof(address);const auto queried=getsockname(socket,reinterpret_cast<sockaddr*>(&address),&length);const auto port=ntohs(address.sin_port);closesocket(socket);WSACleanup();if(bound==SOCKET_ERROR||queried==SOCKET_ERROR||!port)throw std::runtime_error("검사 OS 포트 확보 실패");return port; }
// 실제 분배 장치는 보유하되 게임 효과는 입력하지 않는다.
netstorm::o::PacketDispatchHooks Hooks() { netstorm::o::PacketDispatchHooks hooks;hooks.now=[] {return 100U;};hooks.record=[](auto&,auto,auto){};hooks.terminate=[](auto& node){node.flags|=0x40;};hooks.close=[](auto&){};hooks.release=[](auto&){};return hooks; }
// public 상태만 읽으며 실제 OS 포트 숫자는 존재 여부로 정규화한다.
void Run(unsigned mode) {
    std::array<std::uint8_t,1620> players{},peerPlayers{};bool server=true,notServer=false;LocalTcpTransport owner(players,server,Hooks()),other(players,server,Hooks()),peer(peerPlayers,notServer,Hooks());const auto port=PickPort();bool threw=false,reused=false,pending=false,peerOpen=false;
    try{switch(mode){case 0:owner.Listen(port);break;case 1:owner.Listen(port,"127.0.0.1");owner.Listen(0,"invalid");reused=owner.ListeningPort()==port;break;case 2:owner.Listen(port,"127.000.0.1");break;case 3:owner.Listen(port,"8.8.8.8");break;case 4:owner.Listen(port,"127.1");break;case 5:owner.Listen(0,"127.0.0.1");break;case 6:owner.Listen(port,"10.254.253.252");break;case 7:other.Listen(port,"127.0.0.1");owner.Listen(port,"127.0.0.1");break;case 8:{owner.Listen(port,"127.0.0.1");if(!peer.Connect("127.0.0.1",port))throw std::runtime_error("검사 실제 peer 접속 실패");for(unsigned step=0;step<5000;++step){owner.Poll();peer.Poll();if(owner.HasConnection(-1))break;std::this_thread::sleep_for(std::chrono::milliseconds(1));}owner.StopListening();pending=owner.HasConnection(-1);peerOpen=peer.IsOpen(9);if(!pending||!peerOpen)throw std::runtime_error("검사 기존 peer 소실");break;}default:throw std::runtime_error("검사 mode 범위");}}
    catch(const std::invalid_argument&){threw=true;}catch(const std::runtime_error&){if(mode!=6&&mode!=7)throw;threw=true;}
    std::cout<<"listen\t"<<mode<<'\t'<<threw<<','<<owner.IsListening()<<','<<bool(owner.ListeningPort())<<','<<owner.LastError()<<','<<reused<<','<<pending<<','<<peerOpen<<'\n';
}
}
// 독립 owner9개에서 동일한 public Listen 입력을 실행한다.
int main() { for(unsigned mode=0;mode<9;++mode)Run(mode); } // 각 owner는 자기 실제 소켓/리스너만 반납한다.
