// 실제 Winsock에서 서버 선실행 UDP 공유와 TCP 충돌·실패 정리를 확인한다.
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN // Winsock1 선언과의 충돌을 막는다.
#endif
#include <winsock2.h>
#include "root/SocketDevice.h"
#include "TestSupport.h"
#include <stdexcept>

namespace { // 임의의 빈 OS 포트를 쓰며 기존 게임·서버 프로세스에 접속하지 않는다.
struct WinsockSession { // 각 검사에서 사용하는 원시 소켓의 WSA 수명을 보장한다.
    WSADATA data{}; // 현재 검사에서 요청한 Winsock 2.2의 실제 반환 정보다.
    WinsockSession() { if (WSAStartup(MAKEWORD(2,2),&data)) throw std::runtime_error("검사 Winsock 시작 실패"); } // 시작 실패를 성공으로 진행하지 않는다.
    ~WinsockSession() { WSACleanup(); } // 성공한 현재 시작 참조만 반납한다.
};
struct Datagram { // Client와 같은 UDP bind 정책을 원시 Winsock으로 독립 확인한다.
    SOCKET handle{::socket(AF_INET,SOCK_DGRAM,IPPROTO_UDP)}; // 이 검사만 소유하고 마지막에 닫는 실제 핸들이다.
    Datagram() { if (handle==INVALID_SOCKET) throw std::runtime_error("검사 UDP 소켓 생성 실패"); } // 무효 핸들로 후속 bind를 진행하지 않는다.
    ~Datagram() { closesocket(handle); } // 검사 실패에도 자기 핸들을 반납한다.
    bool Option(int name) const { const int enabled=1;return setsockopt(handle,SOL_SOCKET,name,reinterpret_cast<const char*>(&enabled),sizeof(enabled))==0; } // Client의 공유 또는 실패 검사의 배타 옵션을 bind 전에 켠다.
    bool Bind(std::uint16_t port) const { sockaddr_in address{};address.sin_family=AF_INET;address.sin_port=htons(port);return bind(handle,reinterpret_cast<const sockaddr*>(&address),sizeof(address))==0; } // 실제 wildcard 주소에 주어진 포트를 bind한다.
};
std::uint16_t Port(SOCKET handle) { // 포트0으로 열어 OS가 배정한 실제 포트를 가져온다.
    sockaddr_in address{};int length=sizeof(address);if (getsockname(handle,reinterpret_cast<sockaddr*>(&address),&length)) throw std::runtime_error("검사 로컬 포트 조회 실패");return ntohs(address.sin_port);
}
int Option(const netstorm::root::SocketDevice& device,int name) { // 제품이 실제 OS 소켓에 적용한 옵션을 읽는다.
    int value{},length=sizeof(value);if (getsockopt(static_cast<SOCKET>(device.Handle()),SOL_SOCKET,name,reinterpret_cast<char*>(&value),&length)) throw std::runtime_error("검사 소켓 옵션 조회 실패");return value;
}
}

TEST_CASE(RootSocketDevice_UdpFirstBindSharesClientPort) { // R 선bind 뒤 Client 방식의 동일 포트 bind가 성공해야 한다.
    const WinsockSession session;netstorm::root::SocketDevice server;CHECK(server.OpenDatagram(0));
    const auto port=Port(static_cast<SOCKET>(server.Handle()));CHECK(port!=0);CHECK(Option(server,SO_REUSEADDR)!=0);CHECK(Option(server,SO_BROADCAST)!=0);
    const Datagram client;CHECK(client.Option(SO_REUSEADDR));CHECK(client.Option(SO_BROADCAST));CHECK(client.Bind(port));CHECK(server.IsOpen());
}

TEST_CASE(RootSocketDevice_UdpClientFirstRemainsShared) { // Client 선bind 뒤 서버가 열리는 기존 순서도 유지한다.
    const WinsockSession session;const Datagram client;CHECK(client.Option(SO_REUSEADDR));CHECK(client.Bind(0));
    netstorm::root::SocketDevice server;CHECK(server.OpenDatagram(Port(client.handle)));CHECK(server.IsOpen());CHECK(Option(server,SO_REUSEADDR)!=0);
}

TEST_CASE(RootSocketDevice_TcpConflictRemainsError) { // UDP 변경이 TCP listener의 배타 점유와 오류 처리를 바꾸지 않아야 한다.
    const WinsockSession session;netstorm::root::SocketDevice first,second;CHECK(first.Listen(0));CHECK(Option(first,SO_REUSEADDR)==0);
    CHECK(!second.Listen(Port(static_cast<SOCKET>(first.Handle()))));CHECK(!second.IsOpen());CHECK((second.Flags()&0x2000U)!=0);CHECK((second.Flags()&0x40U)==0);
    CHECK(second.LastError()==WSAEADDRINUSE || second.LastError()==WSAEACCES);CHECK(first.IsOpen());
}

TEST_CASE(RootSocketDevice_UdpExclusiveConflictClosesFailedHandle) { // 실제 배타 소켓과의 충돌은 공유를 켜도 오류와 닫힌 핸들로 남아야 한다.
    const WinsockSession session;const Datagram exclusive;CHECK(exclusive.Option(SO_EXCLUSIVEADDRUSE));CHECK(exclusive.Bind(0));
    netstorm::root::SocketDevice server;CHECK(!server.OpenDatagram(Port(exclusive.handle)));CHECK(!server.IsOpen());CHECK((server.Flags()&0x2000U)!=0);CHECK((server.Flags()&0x40U)==0);
    CHECK(server.LastError()==WSAEADDRINUSE || server.LastError()==WSAEACCES);
}

TEST_CASE(RootSocketDevice_UdpCloseReleasesPort) { // 정상 종료 뒤 같은 포트를 배타 bind할 수 있어야 한다.
    const WinsockSession session;netstorm::root::SocketDevice server;CHECK(server.OpenDatagram(0));const auto port=Port(static_cast<SOCKET>(server.Handle()));
    server.Close();CHECK(!server.IsOpen());CHECK((server.Flags()&0x40U)==0);const Datagram next;CHECK(next.Option(SO_EXCLUSIVEADDRUSE));CHECK(next.Bind(port));
}
