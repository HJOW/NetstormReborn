// 원격 서버 허용을 실제 TCP 수락과 로그인 관문이 같은 설정으로 해석하는지 검사한다.
#include "TestSupport.h"
#include "root/LoginRequest.h"
#include <array>
#include <stdexcept>

namespace { // 외부 통신 없이 원문 network endian IPv4 기록을 구성한다.
using namespace netstorm::root;
// family2의 고정20BYTE 주소를 반환한다. 실제 소켓이나 시스템 어댑터는 조회하지 않는다.
std::array<std::uint8_t,20> Peer(std::uint8_t a,std::uint8_t b,std::uint8_t c,std::uint8_t d) { return {2,0,0,0,a,b,c,d}; }
}
TEST_CASE(RootRemotePeer_DefaultKeepsPrivateAddressBoundary) { // 원격 허용을 지정하지 않은 서버의 수락 범위를 보존한다.
    for (const auto address:{Peer(127,0,0,1),Peer(10,0,0,17),Peer(172,16,0,1),Peer(192,168,0,94),Peer(169,254,1,2)}) CHECK(RootPeerAddressAllowed(address,false)); // 기존 다섯 LAN 범위다.
    for (const auto address:{Peer(203,0,113,20),Peer(172,15,0,1),Peer(172,32,0,1),Peer(224,0,0,1),Peer(255,255,255,255),Peer(0,0,0,0)}) CHECK(!RootPeerAddressAllowed(address,false)); // 범위 밖 주소는 기본 거부다.
}
TEST_CASE(RootRemotePeer_ExplicitAllowsUnicastWithoutRestoringDiagnosticSend) { // 명시 원격 수락에서도 비유니캐스트/다른 주소 family는 거부한다.
    CHECK(RootPeerAddressAllowed(Peer(203,0,113,20),true));CHECK(RootPeerAddressAllowed(Peer(198,51,100,2),true));
    for (const auto address:{Peer(0,0,0,0),Peer(224,0,0,1),Peer(255,255,255,255)}) CHECK(!RootPeerAddressAllowed(address,true)); // wildcard·multicast·broadcast는 대상이 아니다.
    auto ipv6=Peer(203,0,113,20);ipv6[0]=23;CHECK(!RootPeerAddressAllowed(ipv6,true));
}
TEST_CASE(RootRemotePeer_LoginKeepsOriginalSubnetUnlessExplicitlyEnabled) { // 기본1Ch는 같은 첫 두 IPv4 바이트 또는 정확한 loopback 예외만 유지한다.
    ConnectionState state;unsigned localReads{};const auto local=[&] { ++localReads;return Peer(192,168,0,94); }; // 실제 helper가 로컬 조회를 선택한 횟수다.
    CHECK(RootLoginPeerAllowed(state,Peer(192,168,20,1),local));CHECK(RootLoginPeerAllowed(state,Peer(127,0,0,1),local));
    CHECK(!RootLoginPeerAllowed(state,Peer(10,0,0,17),local));CHECK(!RootLoginPeerAllowed(state,Peer(203,0,113,20),local));CHECK(localReads==4);
    state.allowRemoteConnections=true;CHECK(RootLoginPeerAllowed(state,Peer(203,0,113,20),local));CHECK(RootLoginPeerAllowed(state,Peer(10,0,0,17),local));CHECK(localReads==4);
    CHECK(!RootLoginPeerAllowed(state,Peer(224,0,0,1),local));state.allowRemoteConnections=false;CHECK(!RootLoginPeerAllowed(state,Peer(203,0,113,20),local));CHECK(localReads==5);
}
