// 사용자 직접 접속의 전체 입력 검사와 기존 원문 서버 목록 parser의 독립성을 확인한다.
#include "TestSupport.h"
#include "client/RootServerEndpoint.h"
#include <array>
#include <stdexcept>
#include <string_view>

namespace { // 실제 외부 주소에 접속하지 않는 순수 문자열 검사다.
using netstorm::client::ParseMultiplayerServerAddress;
// 잘못된 전체 입력은 DNS/소켓을 생성하기 전에 명시적으로 거부해야 한다.
bool InvalidAddress(std::string_view text,std::int32_t port=6800) {
    try { static_cast<void>(ParseMultiplayerServerAddress(text,port));return false; }
    catch (const std::invalid_argument&) { return true; }
}
}
TEST_CASE(MultiplayerServerAddress_CanonicalIPv4AndPort) { // 숫자 IPv4와 포트를 표준 문자열로 정규화한다.
    const auto endpoint=ParseMultiplayerServerAddress(" \t203.000.113.010:065535\t ",6800);
    CHECK(endpoint.host=="203.0.113.10");CHECK(endpoint.port==65535);
    CHECK(ParseMultiplayerServerAddress("127.0.0.1:1",0).port==1);
    CHECK(ParseMultiplayerServerAddress("192.168.0.94:18000",70000).port==18000);
}
TEST_CASE(MultiplayerServerAddress_CurrentDefaultPort) { // 포트 생략 시에만 현재 설정값을 읽는다.
    const auto endpoint=ParseMultiplayerServerAddress("10.0.0.17",23456);
    CHECK(endpoint.host=="10.0.0.17");CHECK(endpoint.port==23456);
    CHECK(InvalidAddress("10.0.0.17",0));CHECK(InvalidAddress("10.0.0.17",65536));CHECK(InvalidAddress("10.0.0.17",-1));
}
TEST_CASE(MultiplayerServerAddress_RejectsMalformedInput) { // 원문 첫 일치 parser와 달리 입력 전체를 검사한다.
    constexpr std::array<std::string_view,27> invalid{""," ","localhost","master.titanic.com","127.1","1.2.3","1.2.3.4.5","1..2.3","1.2.3.256","-1.2.3.4","+1.2.3.4","1.2.3.4:","1.2.3.4:0","1.2.3.4:65536","1.2.3.4:-1","1.2.3.4:+1","1.2.3.4:80x","1.2.3.4:80:90","tcp,1.2.3.4,cn","1.2.3.4;name;1","1.2.3.4\n","1.2.3.4: 80","0.0.0.0","0.1.2.3","224.0.0.1","255.255.255.255","[::1]:6800"}; // 전체 소비·숫자 범위·비유니캐스트 경계다.
    for (const auto text:invalid) CHECK(InvalidAddress(text)); // 한 건이라도 허용되면 입력 계약 위반이다.
    CHECK(InvalidAddress(std::string_view("1.2.3.4\0:6800",13)));
}
TEST_CASE(MultiplayerServerAddress_LegacyParserUnchanged) { // 기존 서버 목록의 원문 해석 계약을 보존한다.
    const auto endpoint=netstorm::client::ResolveRootServerEndpoint("host:80suffix",0,[] { return 6800; });
    CHECK(endpoint.host=="host");CHECK(endpoint.port==80);
}
