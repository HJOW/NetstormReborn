// 실제 cpppj PlayerInfo 입력을 독립 CS·패킷과 선택 장치에 넣어 호출 순서와 부분 쓰기를 기록한다.
#include "client/NativePlayerInfoInput.h"
#include <array>
#include <cstdint>
#include <cstdio>
#include <span>
#include <stdexcept>
#include <string>
#include <string_view>
using namespace netstorm::client;
// 비정렬 DWORD를 실제 네 BYTE로 저장한다.
static void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value){/* 네 바이트를 낮은 자리부터 저장한다. */for(int i=0;i<4;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(i*8));}
// 같은 순서의 모든 BYTE를 비교 가능한 낮은16진수로 바꾼다.
static std::string Hex(std::span<const std::uint8_t> bytes){constexpr char digits[]="0123456789abcdef";std::string result;/* 각 바이트를 두 자리로 기록한다. */for(auto value:bytes){result+=digits[value>>4];result+=digits[value&15];}return result;}
// 하나의 입력마다 별도 노드·참가자·옵션·패킷을 만들고 모든 호출을 기록한다.
static void Observe(std::string_view mode,std::uint32_t event,std::uint32_t first,std::uint32_t second){
 HudPlayerInfoNode node;node.player=3;node.button=22;node.start=23;node.text=21;if(mode=="reserved")node.reserved=1;
 std::array<std::uint8_t,460> record{},alternate{};std::uint32_t participantCalls{};std::array<std::uint8_t,256> battle{};std::array<std::uint8_t,12> packet;packet.fill(0xaa);
 Put(record,4,0x12345678);Put(alternate,4,0xdeadbeef);Put(record,0x64,mode=="readyOff"?3:1);Put(record,0xa4,1);Put(record,0xa8,(mode=="slotFail" || mode=="specialSlotFail")?0xffffffffU:2U);record[0x26]='R';record[0x27]='a';record[0x28]='v';record[0x29]='e';record[0x2a]='n';/* NUL 없는 이름과 긴 이름을 각각 만든다. */if(mode=="badName")for(std::size_t i=0x26;i<record.size();++i)record[i]='A';if(mode=="longName")/* 긴 이름을 지정한 길이로 채운다. */for(std::size_t i=0x26;i<0x26+250;++i)record[i]='A';
 std::string trace;const auto add=[&](std::string text){if(!trace.empty())trace+=';';trace+=text;};NativePlayerInfoInputHooks h;
 h.command=[&](auto address){add("cmd:"+std::to_string(address));if(address==0x5427a8)return 0x0200002cU;if(address==0x542790)return 0x02000101U;if(address==0x54278c)return 0x02000102U;return 0x020000baU;};
 h.serial=[&](auto token){add("serial:"+std::to_string(token));return token+200U;};h.owner=[&]{add("owner");return (mode=="notOwner" || mode=="specialOther")?4U:3U;};h.subscriber=[&]{add("subscriber");return 0x01020304U;};
 h.buttonValue=[&](auto token){add("value:"+std::to_string(token));return mode=="readyOff"?0U:1U;};
 h.participant=[&](auto player)->std::span<std::uint8_t>{add("participant:"+std::to_string(player));++participantCalls;if(mode=="participantSwap" && participantCalls>1)return alternate;return record;};h.battle=[&](auto index)->std::span<std::uint8_t>{add("battle:"+std::to_string(index));return battle;};
 h.auxiliary=[&](auto value){add("aux:"+std::to_string(value));};h.status=[&](const auto& fill){add("status");if(mode=="statusThrow" || mode=="slotStatusThrow")throw std::runtime_error("status failure");if(mode=="specialMutate")Put(record,0xa8,3);fill(packet);add("send");};
 h.data=[&](auto index,auto options,auto length){add("data:"+std::to_string(index)+":"+std::to_string(options.size())+":"+std::to_string(length));};
 h.translate=[&](std::string_view text){add("translate:"+std::string(text));return std::string(text);};h.beginMenu=[&]{add("begin");};h.title=[&](auto text){add("title:"+std::string(text));};
 h.item=[&](auto text,auto command,auto parameter){add("item:"+std::string(text)+":"+std::to_string(command)+":"+std::to_string(parameter));};h.attachMenu=[&]{add("attach");};
 std::string outcome;try{outcome="ok:"+std::to_string(HandleNativePlayerInfo(node,event,first,second,h));}catch(const std::exception& error){outcome="error:"+std::string(error.what());}
 // 관측 행 내부의 줄바꿈을 구분 문자로 바꾼다.
 for(auto& character:trace)if(character=='\n')character='|';
 std::printf("%.*s\t%u\t%u\t%u\t%s\t%s\t%s\t%s\t%s\t%u\n",static_cast<int>(mode.size()),mode.data(),event,first,second,outcome.c_str(),trace.c_str(),Hex(packet).c_str(),Hex(std::span(record).subspan(0x64,4)).c_str(),Hex(std::span(battle).subspan(0x59,0x57)).c_str(),node.reserved);
}
// 분기·부호·실패 위치별 입력을 서로 독립적으로 실행한다.
int main(){
 constexpr std::uint32_t click=0x0200002c,left=0x02000101,right=0x02000102;
 Observe("readyOn",click,222,0);Observe("readyOff",click,222,0);Observe("start",click,223,0);Observe("reserved",click,223,0);Observe("notOwner",click,222,0);Observe("statusThrow",click,222,0);
 Observe("rankDown",left,221,303);Observe("special",left,221,103);Observe("colorDown",left,221,203);Observe("kick",left,221,403);Observe("wrong",left,999,303);
 Observe("rankUp",right,221,303);Observe("specialRight",right,221,103);Observe("colorUp",right,221,203);Observe("unknown",0x92000999,11,12);Observe("slotFail",left,221,303);Observe("slotStatusThrow",left,221,303);Observe("specialOther",left,221,103);Observe("specialMutate",left,221,103);Observe("badName",left,221,403);Observe("longName",left,221,403);Observe("participantSwap",left,221,103);Observe("specialSlotFail",left,221,103);
}
