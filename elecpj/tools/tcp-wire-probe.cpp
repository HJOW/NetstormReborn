// 실제 CPP TCP 보관부를 직접 호출해 부분 송신 접두/집합 프레임·폐기 검증의 바이트를 관측한다. 게임 창/OS 접속은 열지 않는다.
#define WIN32_LEAN_AND_MEAN // Windows 소켓 헤더 순서를 유지한다.
#define NOMINMAX // 표준 함수 매크로 충돌을 막는다.
#include <winsock2.h>
#include "client/LocalTcpTransport.cpp"
#include <iostream>
#include <iomanip>
#include <sstream>
#include <functional>
namespace { // 명시 인스턴스화 접근 예외로 제품 소스/ABI는 수정하지 않는다.
using netstorm::client::LocalTcpTransport; // 같은 실제 CPP 전송 형식이다.
decltype(auto) MakeNode(); // 실제 원문 Node 생성자를 한 번 호출한다.
template<class T> struct NodeAccess { friend decltype(auto) MakeNode() { return std::make_unique<T>(); } }; // private 이름만 검사 TU에서 선택한다.
template struct NodeAccess<LocalTcpTransport::Node>;
decltype(auto) Finalizer(); // 실제 Finalize 멤버 포인터다.
template<auto Member> struct FinalizeAccess { friend decltype(auto) Finalizer() { return Member; } }; // 제품 함수 몸체를 복사하지 않는다.
template struct FinalizeAccess<&LocalTcpTransport::Finalize>;
decltype(auto) Compactor(); // 실제 Compact 멤버 포인터다.
template<auto Member> struct CompactAccess { friend decltype(auto) Compactor() { return Member; } }; // 같은 부분 송신 접두 처리다.
template struct CompactAccess<&LocalTcpTransport::Compact>;
// 실제 물리 BYTE 전체를 정수 문자열로 관측한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str(); }
// 고정 헤더/증가 payload를 원문 패킷으로 만든다. 생성한 같은 입력을 JS에서도 읽는다.
std::vector<std::uint8_t> Packet(std::size_t size,std::uint8_t type=0x41) { std::vector<std::uint8_t> result(size);result[0]=1;result[1]=type;result[2]=static_cast<std::uint8_t>(size);result[3]=static_cast<std::uint8_t>(size>>8);for(std::size_t i=4;i<size;++i)result[i]=static_cast<std::uint8_t>(i);return result; }
}
// 게임 수명/Socket callback 없이 같은 원문 바이트 보관부와 실제 실패 경계를 관측한다.
int main() { try {
    std::array<std::uint8_t,1620> players{};bool server=false;std::vector<std::string> effects;
    netstorm::o::PacketDispatchHooks hooks;hooks.now=[] { return 1.0; };hooks.record=[](auto&,auto,auto){};hooks.terminate=[&](auto&) { effects.push_back("terminate"); };hooks.close=[&](auto&) { effects.push_back("close"); };hooks.release=[&](auto&) { effects.push_back("release"); };
    LocalTcpTransport transport(players,server,hooks);
    for(unsigned mode=0;mode<5;++mode) { // 실제 새 Node에 각 부분 송신/집합 입력을 독립 배치한다.
        auto node=MakeNode();effects.clear();if(mode==0){node->wire=Packet(5);node->sent=2;node->aggregate=Packet(6);}
        if(mode==1)node->aggregate=Packet(65531);
        if(mode==2)node->aggregate=Packet(65532);
        if(mode==3){node->wire=Packet(50000);const auto tail=Packet(49999);node->wire.insert(node->wire.end(),tail.begin(),tail.end());node->sent=4;node->aggregate=Packet(4,6);}
        if(mode==4){node->wire=Packet(4);node->sent=4;}
        if(mode==4)std::invoke(Compactor(),transport,*node);else std::invoke(Finalizer(),transport,*node);
        std::cout<<"wire\t"<<mode<<'\t'<<Hex(node->wire)<<'\t'<<Hex(node->aggregate)<<'\t'<<node->sent<<'\t'<<node->error<<'\t'<<node->retired<<'\t';for(const auto& effect:effects)std::cout<<effect<<',';std::cout<<'\n';
    }
    const std::vector<std::vector<std::uint8_t>> frames{Packet(4),Packet(4,0x7f),Packet(4,0x80),{255,4,8,0,1,0x80,4,0},{255,4,8,0,255,4,4,0},{255,4,7,0,1,6,4},{255,4,8,0,1,6,5,0}};
    for(std::size_t i=0;i<frames.size();++i) { // 같은 실제 RetiredFrame의 반환/오류 분류만 관측한다.
        std::string result;try{result=netstorm::client::RetiredFrame(frames[i])?"1":"0";}catch(const std::out_of_range&){result="range";}catch(const std::logic_error&){result="logic";}std::cout<<"retired\t"<<i<<'\t'<<Hex(frames[i])<<'\t'<<result<<'\n';
    }
    return 0;
} catch(const std::exception& error) { std::cerr<<error.what()<<'\n';return 1; } }
