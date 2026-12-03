// 실제 RemoteCommandSession::Printf의 좁은 문자열/숫자 서식을 독립 관측한다.
#include "root/RemoteCommand.h"
#include <bit>
#include <cmath>
#include <iomanip>
#include <iostream>
#include <limits>
#include <sstream>

namespace { // 가짜 formatter 없이 실제 CRT/제품 Printf만 호출한다.
using namespace netstorm::root; // 같은 실제 출력 버퍼와 printf 부모다.
// raw BYTE/NUL을 TSV에서 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream output;for(auto byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// 서식별 실제 현재 출력 전체를 관측한다. 실패한 Printf는 출력을 추가하지 않는다.
void Run(unsigned mode) { RemoteCommandSession session;std::string status="ok";try {switch(mode){
case 0:session.Printf("plain %% text");break;
case 1:session.Printf("%s:%c:%d:%i:%u:%x:%X:%o","raw",65,-7,-2147483647,0xffffffffU,0xabcdefU,0xabcdefU,0777U);break;
case 2:session.Printf("[%+08d][% 8d][%-8d][%.0d]",-7,7,7,0);break;
case 3:session.Printf("[%#08x][%#.0x][%#o][%#.0o]",42U,0U,8U,0U);break;
case 4:session.Printf("[%8.3s][%-8.3s][%.*s]","abcdef","abcdef",2,"abcdef");break;
case 5:session.Printf("[%*d][%0*d][%.*d]",-8,7,8,-7,4,7);break;
case 6:session.Printf("%hhd:%hhu:%hd:%hu:%ld:%lu:%lld:%llu",257,257,65537,65537,-7L,0xffffffffUL,-9223372036854775807LL,18446744073709551615ULL);break;
case 7:session.Printf("%f|%.0f|%.0f|%.2f|%#.0f",1.25,2.5,3.5,1.005,2.0);break;
case 8:session.Printf("%+010.2f|% 10.2f|%-10.2f",-0.0,2.5,2.5);break;
case 9:session.Printf("%e|%.0e|%.2E|%#.0e",1.25,9.5,0.000123,1.0);break;
case 10:session.Printf("%g|%.2g|%.3g|%.3g|%#.4g",123456.0,99.5,0.00001234,0.0001234,12.0);break;
case 11:session.Printf("%f|%F|%e|%E|%g|%G",std::numeric_limits<double>::infinity(),-std::numeric_limits<double>::infinity(),std::numeric_limits<double>::quiet_NaN(),std::numeric_limits<double>::quiet_NaN(),-0.0,-0.0);break;
case 12:session.Printf("%a|%A|%.0a|%.2a",1.5,0.1,1.5,1.03125);break;
case 13:session.Printf("%p|%020p",reinterpret_cast<void*>(std::uintptr_t{0xabcdef}),static_cast<void*>(nullptr));break;
case 14:session.Printf("%s",static_cast<const char*>(nullptr));break;
case 15:session.Printf("%s:%c:%s","\xff\x80",0,"tail");break;
case 16:session.Printf("%1023s","x");break;
case 17:session.Printf("%1024s","x");break;
case 18:session.Printf("%.100f",std::numeric_limits<double>::denorm_min());break;
case 19:session.Printf("%.17g|%.17e|%.0f",0.1,0.1,1000000000000000128.0);break;
case 20:session.Printf("%zu:%td:%I64u",std::size_t{18446744073709551615ULL},std::ptrdiff_t{-7},18446744073709551615ULL);break;
case 21:session.Printf("%.*s|%.*f",-1,"abcdef",-1,1.25);break;
case 22:session.Printf("[%#.0g][%#.0G][%.0g]",0.0,12.0,12.0);break;
case 23:session.Printf("%.3a|%a|%a",1.9998779296875,std::numeric_limits<double>::denorm_min(),-0.0);break;
default:break;}}catch(const std::out_of_range&){status="range";}std::cout<<mode<<'\t'<<status<<'\t'<<session.State().outputLength<<'\t'<<Hex(std::span(session.State().output).first(session.State().outputLength))<<'\n'; }
}
// 실제 IEEE 경계20개와13서식을 추가 관측한다. bits/서식은 독립 입력이며 출력은 정규화하지 않는다.
void Floats() { const std::array<double,20> values{0.0,-0.0,std::numeric_limits<double>::denorm_min(),std::numeric_limits<double>::min(),std::numeric_limits<double>::max(),0.1,1.005,2.5,3.5,9.5,99.5,9999.5,0.0001,std::nextafter(0.0001,0.0),1e20,-1.03125,1.9998779296875,0.00001234,9007199254740991.0,-std::numeric_limits<double>::denorm_min()};unsigned mode=24;for(auto value:values)for(const auto* pattern:{"%f","%.0f","%.2f","%e","%.0e","%.17e","%g","%.0g","%.2g","%.17g","%a","%.0a","%.3a"}){RemoteCommandSession session;std::string status="ok";try{session.Printf(pattern,value);}catch(const std::out_of_range&){status="range";}std::cout<<mode++<<'\t'<<status<<'\t'<<session.State().outputLength<<'\t'<<Hex(std::span(session.State().output).first(session.State().outputLength))<<'\t'<<pattern<<'\t'<<std::hex<<std::bit_cast<std::uint64_t>(value)<<std::dec<<'\n';} }
// 실제 CRT24복합서식·260 IEEE 경계만 실행하며 소켓/게임/GUI는 열지 않는다.
int main() try {for(unsigned mode=0;mode<24;++mode)Run(mode);Floats();}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
