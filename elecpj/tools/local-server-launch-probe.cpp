// 사용: local-server-launch-oracle. 복원 State37을 직접 호출해 여섯 후보/부분 쓰기/실패 순서를 출력한다.
#include "client/NativeLocalServerLaunch.h"
#include <iomanip>
#include <iostream>
#include <sstream>
using namespace netstorm; // 복원 Client와 현재 State 타입만 빌린다.
namespace { // 도구의 관측만 처리한다.
// 현재144BYTE 전체를 little endian 순서로 관측한다.
std::string Hex(const o::LocalMissionStateBlock& block){std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto value:block)for(unsigned byte=0;byte<4;++byte)out<<std::setw(2)<<((value>>(byte*8))&255);return out.str();} // 각 DWORD의 네 BYTE를 출력한다.
// 주어진 독립 입력을 실제 복원 함수에 실행한다.
void Run(int id){
    std::array<o::LocalMissionStateBlock,5> blocks{}; // 독립 사례의 다섯 실제 State 블록이다.
    for(std::size_t b=0;b<5;++b){ // 각 블록을 구별해 다른 State의 보존도 관측한다.
        for(std::size_t i=0;i<36;++i)blocks[b][i]=0x11110000U+static_cast<std::uint32_t>(b*256+i); // 각 DWORD에 다른 초기값을 넣어 미작성 꼬리를 검출한다.
    }
    o::LocalMissionStateStorage state{blocks[0],blocks[1],blocks[2],blocks[3],blocks[4]};state.current[0]=id==14?36:37;int event=0,error=0,index=0;std::string trace,result;const int found=id<=6?id-1:id==16||id==17?0:2,fail=id>=7&&id<=13?id-6:0; // 선택 파일 출처와 실패 위치다.
    // 장치 호출 직전 현재/다음 값을 남겨 앞선 실패34 쓰기를 구별한다.
    const auto mark=[&](const std::string& name){if(!trace.empty())trace+=';';trace+=name+":"+std::to_string(state.current[0])+":"+std::to_string(state.next[0]);if(++event==fail)throw 1;};
    client::NativeLocalServerLaunchHooks hooks;hooks.progress=[&](){mark("progress");if(id==15)state.current[0]=999;};hooks.closeDiscovery=[&](){mark("close");};hooks.executable=[&](){mark("executable");return std::string("R 테스트.exe");};hooks.format=[&](auto prefix,auto executable){const auto candidate=std::string(prefix)+std::string(executable);mark("format"+candidate);return candidate;};hooks.exists=[&](auto candidate){mark("exists"+std::string(candidate));return index++==found?(id==16?0xffffffffU:2U):0U;};hooks.launch=[&](auto program,auto arguments,auto wait){mark("launch"+std::string(program)+","+std::string(arguments)+","+std::to_string(wait));};if(id==17)hooks.launch={}; // 원문 void 실행의 반환 성공을 합성하지 않는다.
    try{result=client::InstallNativeLocalServerLaunch(state,hooks)==o::LocalMissionParentResult::Commit?"Commit":"ReturnWithoutCommit";}catch(int){error=1;}catch(const std::logic_error&){error=3;}std::cout<<id<<'\t'<<error<<'\t'<<result<<'\t'<<Hex(state.current)<<'\t'<<Hex(state.next)<<'\t'<<trace<<'\n';
}
}
// 실제 함수 결과18행을 표준 출력으로 보낸다.
int main(){for(int id=0;id<18;++id)Run(id);return 0;} // 사례마다 새 물리를 사용해 다른 입력의 잔량을 섞지 않는다.
