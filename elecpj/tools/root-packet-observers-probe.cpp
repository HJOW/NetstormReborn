// 현재 cpppj 관찰기를 직접 링크해 Electron 비교용 TSV를 stdout에 쓴다. 게임/소켓/GUI를 실행하지 않는다.
#include "root/PacketRegistration.h"
#include <algorithm>
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <stdexcept>
#include <vector>

namespace { // 관측 입력 작성과 독립 C++ 실행 결과 출력만 담당한다.
// 송신 길이가 동적인32종이다. 이 타입만 모든 짧은 물리 길이를 별도로 관측한다.
constexpr std::array<unsigned,32> dynamicTypes{0x0b,0x0c,0x0f,0x16,0x1a,0x1c,0x20,0x21,0x26,0x27,0x2a,0x2b,0x30,0x31,0x3f,0x41,0x55,0x56,0x57,0x5f,0x62,0x67,0x85,0x69,0x70,0x71,0x72,0x75,0x7a,0x7b,0x7d,0x81};
// 한 독립 입력을 실제 CPP 함수에 보내고 오류·전체 BYTE·진단 순서를 출력한다.
void Run(unsigned type,unsigned mode,unsigned size,unsigned sending) {
    std::vector<std::uint8_t> packet(size); // 함수가 직접 고치는 실제 물리 버퍼다.
    for(unsigned index=0;index<size;++index) packet[index]=static_cast<std::uint8_t>(mode==0?0:mode==1||mode==3?255:index*37+type*11+mode*19); // 0/ff/상위BYTE/진단 뒤 변경을 위한 고정 입력이다.
    std::ostringstream trace;std::string result="ok"; // 진단과 부분 실패를 독립 열로 보존한다.
    try {
        netstorm::root::ObservePacketFields(static_cast<std::uint8_t>(type),packet,sending,[&](auto expression,auto file,auto line) {
            trace<<expression<<'|'<<file<<'|'<<line<<';'; // 원문 진단의 식/파일/줄을 순서대로 쓴다.
            if(mode==3)std::fill(packet.begin(),packet.end(),std::uint8_t{2}); // 복귀 뒤 원문 필드 재조회 여부를 실제 CPP 결과로 판정한다.
        });
    }catch(const std::out_of_range&){result="range";}catch(const std::logic_error&){result="logic";}
    std::ostringstream hex; // 후행 BYTE와 실패 앞의 부분 효과까지 전체 버퍼로 대조한다.
    for(const auto value:packet)hex<<std::hex<<std::setfill('0')<<std::setw(2)<<static_cast<unsigned>(value); // BYTE를 부호 확장하지 않는다.
    std::cout<<type<<'\t'<<mode<<'\t'<<size<<'\t'<<sending<<'\t'<<result<<'\t'<<hex.str()<<'\t'<<trace.str()<<'\n';
}
}
// 실제 CPP 함수의138타입/4입력·수신 관문과32종의0..64 물리 경계를 한 번씩 출력한다.
int main() {
    std::cout<<"type\tmode\tsize\tsending\tresult\tbytes\ttrace\n";
    for(unsigned type=0;type<138;++type){ // 빈/폐기 관찰기도 NULL/수신과 별개인 실제 몸체 결과를 관측한다.
        for(unsigned mode=0;mode<4;++mode)Run(type,mode,64,1); // 정상·sentinel·상위BYTE·진단 변경이다.
        Run(type,1,0,0); // 수신은 빈 물리를 읽지 않는다.
    }
    for(const auto type:dynamicTypes){ // 선택된 필드의 짧은 물리/정상 경계만 CPP에서 직접 실행한다.
        for(unsigned size=0;size<=64;++size)Run(type,2,size,1); // 처음 범위 실패 이전의 효과도 출력한다.
    }
}
