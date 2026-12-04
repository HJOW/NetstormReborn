// 표준 입력의 같은 패킷과 실패 장치를 CPP1Dh 공개 본문에 전달하고 부분 쓰기를 관측한다.
#include "o/RawChallengeLoginReply.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>
namespace { // 원문 본문을 다시 구현하지 않고 실제 전체 상태와 callback 순서만 출력한다.
// 입력16진수의 각 BYTE를 그대로 보유한다.
std::vector<std::uint8_t> Bytes(const std::string& text) { std::vector<std::uint8_t> bytes;for(std::size_t at=0;at<text.size();at+=2)bytes.push_back(static_cast<std::uint8_t>(std::stoul(text.substr(at,2),nullptr,16)));return bytes; } // 각 쌍을 독립 BYTE로 읽는다.
// 같은 current144BYTE를 꼬리까지 출력한다.
std::string Block(const netstorm::o::LocalMissionStateBlock& current) { std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto word:current)for(unsigned byte=0;byte<4;++byte)out<<std::setw(2)<<unsigned(static_cast<std::uint8_t>(word>>(byte*8)));return out.str(); } // x86 BYTE 순서를 고정한다.
// 선택된 장치의 실패 후에도 이미 쓴 원문 필드/trace를 남긴다.
void Run(const std::string& name,const std::string& hex) {
    netstorm::o::LocalMissionStateBlock old{},phase{},immediate{},current{},next{};current.fill(0xa5a5a5a5U);std::uint32_t subscriber=0x12345678U;std::string trace;bool failed=false;const auto packet=Bytes(hex);
    netstorm::o::ChallengeLoginReplyHooks hooks;
    hooks.log=[&](auto text){trace+="log:"+std::string(text);if(name=="log-failure")throw 1;};
    hooks.version=[&](auto major,auto minor){trace+="version:"+std::to_string(major)+":"+std::to_string(minor)+";";if(name=="version-failure")throw 1;return name!="denied";};
    hooks.run=[&]{trace+="run:"+std::to_string(current[0])+":"+std::to_string(current[14])+";";if(name=="run-failure")throw 1;};
    try{netstorm::o::ReceiveChallengeLoginReply(packet,{old,phase,immediate,current,next},subscriber,hooks);}catch(...){failed=true;}
    std::ostringstream encoded;encoded<<std::hex<<std::setfill('0');for(unsigned char byte:trace)encoded<<std::setw(2)<<unsigned(byte); // 줄바꿈을 포함한 실제 로그도 그대로 보존한다.
    std::cout<<name<<'\t'<<hex<<'\t'<<failed<<'\t'<<subscriber<<'\t'<<Block(current)<<'\t'<<encoded.str()<<'\n';
}
}
// 창·게임·네트워크 없이 독립 입력 행마다 원문만 실행한다.
int main() { std::string line;while(std::getline(std::cin,line)){const auto at=line.find('\t');if(at==line.npos)return 2;Run(line.substr(0,at),line.substr(at+1));}return 0; } // 각 행의 실제 출력을 그대로 fixture로 쓴다.
