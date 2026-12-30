// 실제 CS 선별과 OS TCP의 원본 입력 보존·유한 기한을 함께 검증한다.
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN // Winsock1과 충돌하는 창 헤더를 제외한다.
#endif
#include <winsock2.h>
#include "TestSupport.h"
#include "client/LocalTcpTransport.h"
#include "client/NativeLoginPacketReceivers.h"
#include "client/ClientChallengeGlobals.h"
#include <array>
#include <chrono>
#include <thread>
#include <stdexcept>

namespace { // fixture/게임 자료 없이 현재 CS와 자기 루프백 소켓만 만든다.
using namespace netstorm;
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for (unsigned i=0;i<4;++i) bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i)); } // 원문 비정렬 DWORD를 낮은 BYTE부터 쓴다.
struct BarrierCs { // 메타7ch를 통과한 master2·상대8의 실제 좌석 물리다.
    client::ClientChallengeGlobals state; // 독립 owner는 실제21328BYTE를 보관한다.
    BarrierCs() { state.Prepare({});Put(state.Participant(2),0x64,0x2007);Put(state.Participant(2),0xa4,7);Put(state.Participant(2),0xa8,1);Put(state.Battle(7),0x3c,2);Put(state.Battle(7),0x54,8);Put(state.Participant(8),0x64,3);Put(state.Participant(8),0xa4,7);Put(state.Participant(8),0xa8,7); } // 참가자와 전투 슬롯을 서로 일치시킨다.
};
struct BarrierTcp { // 독립 OS peer가 전송한 바이트를 실제 제품 분배기로 받는다.
    WSADATA wsa{};SOCKET peer{INVALID_SOCKET}; // 이 검사만 소유하는 Winsock 참조와 peer다.
    std::array<std::uint8_t,1620> players{};bool server{};unsigned received{},observed{},recorded{}; // 송수신 owner보다 오래 사는 현재 입력과 경계 계수다.
    std::unique_ptr<client::LocalTcpTransport> wire; // 실제 listener/accepted 노드를 소유한다.
    // Winsock을 시작해 패킷 훅을 연결한 TCP 수신측을 빈 임시 포트에 연다.
    BarrierTcp() {
        if (WSAStartup(MAKEWORD(2,2),&wsa)) throw std::runtime_error("검사 Winsock 시작 실패");
        o::PacketDispatchHooks hooks;hooks.now=[] { return 1U; };hooks.record=[this](auto&,auto,auto) { ++recorded; };hooks.terminate=[](auto& connection) { connection.flags|=0x40U; };hooks.close=[](auto&) {};hooks.release=[](auto&) {};
        wire=std::make_unique<client::LocalTcpTransport>(players,server,std::move(hooks));auto& dispatch=wire->Dispatch();dispatch.Version(0x44,1,0);dispatch.RequireLength(0x44,8);dispatch.ObservePacket(0x44,[this](auto,auto) { ++observed; });dispatch.Register(0x44,[this](auto,auto&,auto packet) { CHECK(packet.size()==8 && packet[4]==0x91 && packet[7]==0x94);++received; });
        for (unsigned attempt=0;attempt<3;++attempt) { // 빈 임시 포트 확보와 listener 사이의 외부 충돌만 최대3회 재시도한다.
            const auto probe=socket(AF_INET,SOCK_STREAM,IPPROTO_TCP);sockaddr_in address{};address.sin_family=AF_INET;address.sin_addr.s_addr=htonl(INADDR_LOOPBACK);int size=sizeof(address);
            if (probe==INVALID_SOCKET || bind(probe,reinterpret_cast<sockaddr*>(&address),size) || getsockname(probe,reinterpret_cast<sockaddr*>(&address),&size)) throw std::runtime_error("검사 임시 TCP 포트 확보 실패");closesocket(probe);
            try { wire->Listen(ntohs(address.sin_port),"127.0.0.1");break; }catch (const std::runtime_error&) { if (attempt==2) throw; }
        }
        peer=socket(AF_INET,SOCK_STREAM,IPPROTO_TCP);sockaddr_in address{};address.sin_family=AF_INET;address.sin_addr.s_addr=htonl(INADDR_LOOPBACK);address.sin_port=htons(static_cast<u_short>(wire->ListeningPort()));
        if (peer==INVALID_SOCKET || connect(peer,reinterpret_cast<sockaddr*>(&address),sizeof(address))) throw std::runtime_error("검사 TCP peer 접속 실패");wire->Poll();observed=recorded=0;
    }
    ~BarrierTcp() { if (peer!=INVALID_SOCKET) closesocket(peer);wire.reset();WSACleanup(); } // 제품 노드부터 정리한 뒤 현재 WSA 참조를 반납한다.
    void Send() { const std::array<unsigned char,8> bytes{1,0x44,8,0,0x91,0x92,0x93,0x94};if (send(peer,reinterpret_cast<const char*>(bytes.data()),8,0)!=8) throw std::runtime_error("검사 TCP 바이트 송신 실패"); } // 응답/ACK를 합성하지 않는 실제 OS 송신이다.
    void UntilReceived() { const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(2);while (!received && std::chrono::steady_clock::now()<end) { wire->Poll();std::this_thread::sleep_for(std::chrono::milliseconds(1)); } } // 제품 수신만 유한 반복한다.
};
}
TEST_CASE(NativeMetaLoginBarrier_SelectsOnlyReadyMasterAndMatchedPeer) { // CS 읽기 조건이 광범위한 비서버 패킷 억제가 되어서는 안 된다.
    BarrierCs scene;const std::array<std::uint8_t,4> frame{1,0x27,4,0};CHECK(client::PauseNativeMetaLoginFrame(scene.state,2,8,frame));CHECK(!client::PauseNativeMetaLoginFrame(scene.state,2,9,frame));CHECK(!client::PauseNativeMetaLoginFrame(scene.state,2,7,frame));
    Put(scene.state.Participant(2),0x64,0x2005);CHECK(!client::PauseNativeMetaLoginFrame(scene.state,2,8,frame));Put(scene.state.Participant(2),0x64,0x2007);Put(scene.state.Participant(8),0xa8,6);CHECK(!client::PauseNativeMetaLoginFrame(scene.state,2,8,frame));
}
TEST_CASE(NativeMetaLoginBarrier_CompleteFlatAggregateOnly) { // 잘못된 길이/중첩을 장벽이 삼키지 않고 기존 검증에 넘긴다.
    BarrierCs scene;std::array<std::uint8_t,12> frame{0xff,4,12,0,1,0x44,4,0,1,0x27,4,0};CHECK(client::PauseNativeMetaLoginFrame(scene.state,2,8,frame));frame[10]=5;CHECK(!client::PauseNativeMetaLoginFrame(scene.state,2,8,frame));frame[10]=4;frame[5]=4;CHECK(!client::PauseNativeMetaLoginFrame(scene.state,2,8,frame));frame[5]=0x44;frame[9]=0x45;CHECK(!client::PauseNativeMetaLoginFrame(scene.state,2,8,frame));
}
TEST_CASE(NativeMetaLoginBarrier_TcpPreservesBytesAndDefersEffectsExactlyOnce) { // 허용될 때까지 observer/기록/수신을 모두 보류한 뒤 같은8BYTE를 한 번 전달한다.
    // 수신 장벽이 있는 동안 보류한 8바이트가 해제 뒤 정확히 한 번 전달되는지 확인한다.
    BarrierTcp scene;bool waiting=true;scene.wire->SetReceiveBarrier([&](const auto&,auto) { return waiting; });scene.Send();for (unsigned i=0;i<5;++i) scene.wire->Poll();CHECK(scene.received==0 && scene.observed==0 && scene.recorded==0);waiting=false;scene.UntilReceived();CHECK(scene.received==1 && scene.observed==1 && scene.recorded==1);scene.wire->Poll();CHECK(scene.received==1);
}
TEST_CASE(NativeMetaLoginBarrier_TcpExpiresWithoutRenewingOrFakingSuccess) { // 상태가 영원히 바뀌지 않아도 원래 분배기가 실제 프레임을 처리해야 한다.
    BarrierTcp scene;scene.wire->SetReceiveBarrier([](const auto&,auto) { return true; },std::chrono::milliseconds(1));scene.Send();scene.UntilReceived();CHECK(scene.received==1 && scene.observed==1 && scene.recorded==1);
}
TEST_CASE(NativeMetaLoginBarrier_TcpDefaultDoesNotWait) { // 메타 장벽을 설치하지 않은 기존 LAN/Edit 조건은 추가 대기 없이 전달한다.
    BarrierTcp scene;scene.Send();scene.UntilReceived();CHECK(scene.received==1 && scene.observed==1 && scene.recorded==1);
}
