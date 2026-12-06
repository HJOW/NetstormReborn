// 공개 CPP 메타67h 수신의 전체 이전/현재 CS와 packet·callback 부분 효과를 창 없이 관측한다.
#include "client/NativeMetaBattleOptions.h"
#include <algorithm>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
namespace { // 입력·외부 효과만 구성하고 제품 수신 결과를 재계산하지 않는다.
using Owner=netstorm::client::ClientChallengeGlobals; // 실제 장기 CS owner다.
// 전체 BYTE와 빈 span을 구별해 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto value:bytes)out<<std::setw(2)<<unsigned(value);return out.str(); } // 원문 순서의 물리 전체다.
// 진단/trace의 UTF-8 BYTE도 같은 표기로 보존한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 독립 입력의 지정 little endian 폭만 기록한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,unsigned width=4) { for(unsigned byte=0;byte<width;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 인접 데이터는 보존한다.
// 미선택 전체 CS를 식별하고 선택할 전투/자기 참가자만 명시한다.
void Seed(Owner& owner,unsigned tag) { auto bytes=owner.Bytes();for(std::size_t at=0;at<bytes.size();++at)bytes[at]=static_cast<std::uint8_t>(at*11+tag);for(unsigned battle=0;battle<10;++battle)owner.Battle(battle)[0]=1;for(unsigned index=0;index<40;++index){auto own=owner.Participant(index);own[0x64]=0;Put(own,0xa4,1);} } // 별도 성공/Ready 값은 만들지 않는다.
// 한 독립 사례의 두 실제 CS/겹친 packet과 선택 콜백 순서를 보존한다.
void Run(const std::string& name) {
    Owner owner;std::span<std::uint8_t> first;std::vector<std::uint8_t> input(215);std::span<std::uint8_t> packet=input;unsigned ownIndex=1,count=8,battle=1;std::string trace,error;
    if(name!="no-cs"&&name!="packet-short"){owner.Prepare([]{});Seed(owner,0x35);first=owner.Bytes();}
    if(name.starts_with("count-"))count=static_cast<unsigned>(std::stoul(name.substr(6)));if(name=="too-long")count=161;if(name=="battle-nine")battle=9;if(name=="battle-ten")battle=10;if(name=="owner39")ownIndex=39;if(name=="owner40")ownIndex=40;
    for(std::size_t at=0;at<input.size();++at)input[at]=static_cast<std::uint8_t>(at*13+7); // packet 원문의 읽지 않은 꼬리도 식별한다.
    if(name=="overlap-forward")packet=owner.Battle(1).subspan(0x50,80);if(name=="overlap-backward")packet=owner.Battle(1).subspan(0x5b,80);if(name.starts_with("overlap-"))count=16;
    packet[0]=1;packet[1]=0x67;Put(packet,2,7+count,2);packet[4]=static_cast<std::uint8_t>(battle);Put(packet,5,count,2);
    if(!first.empty()){auto own=owner.Participant(std::min(ownIndex,39U));Put(own,0xa4,battle);if(name=="invalid-battle"||name=="missing-log")owner.Battle(1)[0]=0;if(name=="master"||name=="master-other"){own[0x64]=4;if(name=="master-other")Put(own,0xa4,2);}if(name=="no-own")Put(own,0xa4,0);}
    if(name=="packet-short")packet=packet.first(4);if(name=="source-short-dword")packet=packet.first(12);if(name=="source-short-byte"){Put(packet,5,7,2);packet=packet.first(13);}
    const auto original=owner.Current();netstorm::client::NativeMetaBattleOptionsHooks hooks;
    hooks.owner=[&]{trace+="owner;";if(name=="owner-switch"){owner.Current()=0;owner.Prepare([]{});Seed(owner,0x62);Put(owner.Participant(1),0xa4,2);}return ownIndex;};
    hooks.log=[&](auto text){trace+="log:"+std::string(text)+";";};
    hooks.guySound=[&]{trace+="sound;";if(name=="sound-switch"){owner.Current()=0;owner.Prepare([]{});Seed(owner,0x62);Put(owner.Participant(1),0xa4,0);}if(name=="sound-packet"){packet[4]=2;Put(packet,5,3,2);}if(name=="sound-own")Put(owner.Participant(ownIndex),0xa4,2);if(name=="sound-owner-index")ownIndex=2;if(name=="sound-grow")Put(packet,5,203,2);if(name=="sound-overflow")Put(packet,5,207,2);if(name=="sound-invalidates")owner.Battle(1)[0]=0;if(name=="sound-throw")throw std::runtime_error("observer sound stop");};
    hooks.refreshInfo=[&]{trace+="refresh:"+std::to_string(owner.Current()==original)+";";if(name=="refresh-throw")throw std::runtime_error("observer refresh stop");};
    if(name=="missing-owner")hooks.owner={};if(name=="missing-sound")hooks.guySound={};if(name=="missing-refresh")hooks.refreshInfo={};if(name=="missing-log")hooks.log={};
    try{netstorm::client::ReceiveNativeMetaBattleOptions(owner,packet,hooks);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}
    std::span<const std::uint8_t> current;if(owner.Current())current=owner.Bytes();std::cout<<"case\t"<<name<<'\t'<<Hex(error)<<'\t'<<Hex(trace)<<'\t'<<(owner.Current()!=original)<<'\t'<<Hex(packet)<<'\t'<<Hex(first)<<'\t'<<Hex(current)<<'\n';
}
}
// 매 사례는 독립 owner이며 게임·음향·소켓·파일/원본 자료를 실행하지 않는다.
int main() { try {for(const auto name:{"normal","count-0","count-1","count-2","count-3","count-4","count-5","count-7","count-159","count-160","too-long","invalid-battle","battle-nine","battle-ten","no-cs","packet-short","source-short-dword","source-short-byte","owner39","owner40","master","master-other","no-own","owner-switch","sound-switch","sound-packet","sound-own","sound-owner-index","sound-grow","sound-overflow","sound-invalidates","sound-throw","refresh-throw","missing-owner","missing-sound","missing-refresh","missing-log","overlap-forward","overlap-backward"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
