// 실제 C++ OS 첫 IPv4 이름 조회의 로컬/정적 숫자 입력만 관측한다. 소켓 접속/게임은 실행하지 않는다.
#include "platform/LanIpv4Name.h"
#include <array>
#include <iostream>
#include <iomanip>
#include <sstream>
#include <string>
namespace { // 공통 이름 입력과 조회 결과 BYTE만 보유한다.
// 첫 주소의 network 순서4BYTE를 그대로 표시한다.
std::string Hex(const std::array<std::uint8_t,4>& bytes) { std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str(); } // 각 BYTE는 두 hex 문자다.
}
// 실제 gethostbyname/이름 관문을15개 입력으로 독립 실행한다.
int main() {
    std::string korean;for(unsigned count=0;count<27;++count)korean+="가"; // 원문의79BYTE 상한을 넘는 UTF-8 입력이다.
    const std::array<std::string,15> names{"",std::string(80,'a'),std::string("local\0host",10),korean,"localhost","127.0.0.1","10.1.2.3","8.8.8.8","0.0.0.0","169.254.4.9","172.15.0.1","172.16.0.1","192.168.2.3","255.255.255.255","127.0.0.2"}; // 실제 접속하지 않는 이름/숫자 문자열이다.
    for(std::size_t index=0;index<names.size();++index){std::int32_t error=123;const auto address=netstorm::platform::ResolveLanIpv4Name(names[index],error);std::cout<<"name\t"<<index<<'\t'<<(address?Hex(*address):"-")<<'\t'<<error<<'\n';} // 선행 오류 값을 같은 함수의 실제 결과로 덮는지도 관측한다.
}
