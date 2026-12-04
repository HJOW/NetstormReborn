// 사용: local-discovery-oracle. 실제 복원 몸체의 선택한 상태/부분 쓰기/CRT/장치 순서를 TSV로 출력한다.
#include "o/RawLocalServerDiscovery.h"
#include <bit>
#include <iomanip>
#include <iostream>
#include <limits>
#include <sstream>
#include <vector>
using namespace netstorm::o; // 복원한 게임 타입과 함수만 빌린다.
namespace { // 관측 도구만의 입력/출력이며 게임 소스를 수정하지 않는다.
// 실제 물리 BYTE를 순서대로 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 각 BYTE를 두 자리로 보존한다.
// double 저장 결과의 IEEE 비트를 출력해 소수점 반올림 비교를 피한다.
std::string Bits(double value) { std::ostringstream out;out<<std::hex<<std::setfill('0')<<std::setw(16)<<std::bit_cast<std::uint64_t>(value);return out.str(); }
// 같은144BYTE를 관측하며 const cast나 복사본 State를 제품에 넘기지 않는다.
std::string StateHex(const LocalMissionStateBlock& block) { return Hex({reinterpret_cast<const std::uint8_t*>(block.data()),sizeof(block)}); }
// 독립 사례 하나를 원문 몸체로 실행한다. 실패 뒤의 부분 변경도 출력한다.
void Run(int id) {
    std::array<LocalMissionStateBlock,5> blocks{}; // 이전/phase/즉시/현재/다음의 별도 실제 물리다.
    for(std::size_t b=0;b<blocks.size();++b)for(std::size_t i=0;i<36;++i)blocks[b][i]=0x11110000U+static_cast<std::uint32_t>(b*256+i); // 미작성 꼬리와 다른 블록 보존을 검출한다.
    LocalMissionStateStorage state{blocks[0],blocks[1],blocks[2],blocks[3],blocks[4]};std::uint32_t token=0x87654321;double search=101,retry=102;LocalServerDiscoveryGlobals globals{token,search,retry};CrtRandom random(0xabcdef01); // 원문 현재 전역을 참조한다.
    int event=0,wall=0,error=0,fail=id>=20&&id<=27?id-20:id>=40&&id<=46?id-39:0;std::string trace; // 실제 호출 이전 스냅샷과 주입 실패 위치다.
    // 장치 진입 직전 현재 값과 packet을 기록하며 지정한 장치만 실패시킨다.
    const auto mark=[&](const std::string& name,std::span<const std::uint8_t> packet={}) { if(!trace.empty())trace+=';';trace+=name+":"+std::to_string(token)+":"+std::to_string(random.State())+":"+Bits(search)+":"+Bits(retry)+":"+std::to_string(state.current[0])+":"+std::to_string(state.immediate[0])+":"+std::to_string(state.next[0])+":"+Hex(packet);if(++event==fail)throw 1; };
    const std::array<double,8> seeds{12.345,-1.25,0,std::numeric_limits<double>::quiet_NaN(),std::numeric_limits<double>::infinity(),9223372036854775808.0/1000.0,-9223372036854775808.0/1000.0,4294967.297}; // ftol 유효/무효와 lowDWORD 경계다.
    LocalServerDiscoveryHooks hooks;hooks.wall=[&](){mark("wall");return id>=10&&id<=17?seeds[id-10]:100.0+0.25*wall++;};hooks.open=[&](){mark("open");};hooks.broadcast=[&](std::span<std::uint8_t> bytes){mark("broadcast",bytes);if(id==36){token=99;search=0;retry=0;}};hooks.progress=[&](){mark("progress");};hooks.palette=[&](){mark("palette");};hooks.serverWindowExists=[&](){mark("exists");return id==33||id==35||id>=40;}; // 선택한 실제 외부 경계다.
    try {
        if(id<=2){const auto packet=MakeLocalServerDiscoveryPacket(id==2?0xffffffffU:static_cast<std::uint32_t>(id),id==2?0xffffffffU:12345U);trace=Hex(packet);}
        else if(id==3){AnnounceLocalServer(12345,[&](std::span<std::uint8_t> packet){mark("announce",packet);packet[8]++;});}
        else if(id>=10&&id<=17)BeginLocalServerDiscovery(globals,random,hooks);
        else if(id>=20&&id<=27)StartLocalServerSearch(state,globals,random,hooks);
        else if((id>=30&&id<=37)||(id>=40&&id<=46)){const auto mode=id>=40?5:id-30;search=mode<=1||mode==7?0:99;retry=mode==0||mode==2||mode==3?102:98;ContinueLocalServerSearch(state,globals,random,hooks);}
        else {
            const auto which=id-50;auto packet=MakeLocalServerDiscoveryPacket(which<4||which==14?0:1,which==0?0x80000000U:which==1?0x87654321U:which==2?0xffffffffU:which==3?0x7fffffffU:12345U);std::span<const std::uint8_t> input=packet; // 명령과 값은 독립 입력이며 길이 선언은 수신 몸체에서 검사하지 않는다.
            if(which==8)input=input.first(7);if(which==9)input=input.first(8);if(which==10){auto bytes=std::span<std::uint8_t>(reinterpret_cast<std::uint8_t*>(state.current.data()),sizeof(state.current));std::copy(packet.begin(),packet.end(),bytes.begin());input=bytes.first(12);} // 같은 현재 물리를 packet으로 빌리는 alias 사례다.
            LocalServerDiscoveryReceiveHooks receive;receive.wall=hooks.wall;receive.peerAddress=[&](std::uint32_t sender){mark("peer"+std::to_string(sender));if(which==11)throw 1;return which==5?std::string(135,'A'):which==6?std::string(136,'A'):which==7?std::string("a\0b",3):std::string("127.0.0.1:45678");};receive.processState=[&](){mark("run");if(which==12)throw 1;};if(which==15)receive.processState={};ReceiveLocalServerDiscovery(state,globals,0xffffffffU,input,receive);
        }
    }catch(int){error=1;}catch(const std::out_of_range&){error=2;}catch(const std::logic_error&){error=3;}
    std::cout<<id<<'\t'<<error<<'\t'<<token<<'\t'<<random.State()<<'\t'<<Bits(search)<<'\t'<<Bits(retry)<<'\t'<<StateHex(state.current)<<'\t'<<StateHex(state.immediate)<<'\t'<<StateHex(state.next)<<'\t'<<wall<<'\t'<<trace<<'\n';
}
}
// 제품 함수의 실측 결과만 출력한다. 고정 기대값을 생성기에 넣지 않는다.
int main(){for(int id=0;id<66;++id)if(id<=3||(id>=10&&id<=17)||(id>=20&&id<=27)||(id>=30&&id<=37)||(id>=40&&id<=46)||id>=50)Run(id);return 0;} // 선택된 독립 사례를 같은 순서로 실행한다.
