// 실제 C++ NSInfo 루트 입력의 선택 순서·원래 인자·패킷 효과를 독립 관측한다.
#include "client/NativeNsInfoInput.h"
#include <array>
#include <cstdint>
#include <cstdio>
#include <functional>
#include <span>
#include <stdexcept>
#include <string>
#include <string_view>
using namespace netstorm::client;

// 단일 입력마다 별도 참가자와 패킷을 소유하고 실제 호출 순서를 기록한다.
static void Observe(std::string_view mode,std::uint32_t event,std::uint32_t second) {
    std::array<std::uint8_t,256> person{};person[0x64]=(mode=="inactive" || mode=="inactiveHigh") ? 0 : 1;
    person[4]=0x78;person[5]=0x56;person[6]=0x34;person[7]=0x12;person[0xb8]=0x10;person[0xb9]=0x32;person[0xba]=0x54;person[0xbb]=0x76;
    std::array<std::uint8_t,12> packet{};packet.fill(0xaa);std::string trace;
    const auto add=[&](std::string value) { if(!trace.empty())trace+=';';trace+=value; };
    NativeNsInfoInputHooks hooks;
    hooks.command=[&](auto address) { add("cmd:"+std::to_string(address));if(address==0x542790)return 0x02000101U;if(address==0x54278c)return 0x02000102U;return 0x02000103U; };
    hooks.roster=[&](auto row) { add("roster:"+std::to_string(row));return mode=="rosterwrap" ? 0xffffffffU : row+1; };
    hooks.participant=[&](auto index)->std::span<const std::uint8_t> { add("participant:"+std::to_string(index));return mode=="short" ? std::span<const std::uint8_t>(person.data(),1) : std::span<const std::uint8_t>(person); };
    hooks.mouse=[&] { add("mouse");return ScreenPoint{12,-3}; };
    hooks.menu=[&](auto index,auto point) { add("menu:"+std::to_string(index)+":"+std::to_string(point.x)+":"+std::to_string(point.y)); };
    hooks.center=[&](auto sid) { add("center:"+std::to_string(sid)); };
    hooks.status=[&](const auto& fill) { add("status");if(mode=="mutate")person[4]=0x42;fill(packet);add("send"); };
    hooks.kickoffSound=[&] { add("sound");if(mode=="throw")throw std::runtime_error("sound failure"); };
    hooks.base=[&](auto original,auto first,auto last) { add("base:"+std::to_string(original)+":"+std::to_string(first)+":"+std::to_string(last));return 7U; };
    if(mode=="missing")hooks.center={};
    std::string outcome;
    try{outcome="ok:"+std::to_string(HandleNativeNsInfo(event,9,second,hooks));}catch(const std::exception& error){outcome="error:"+std::string(error.what());}
    std::string hex;constexpr char digits[]="0123456789abcdef";for(const auto byte:packet){hex+=digits[byte>>4];hex+=digits[byte&15];} // 실제 선택 효과 뒤의 모든 패킷 바이트다.
    std::printf("%.*s\t%u\t%u\t%s\t%s\t%s\n",static_cast<int>(mode.size()),mode.data(),event,second,outcome.c_str(),trace.c_str(),hex.c_str());
}

// 원문 분기·부호·미선택 장치·실패까지 서로 독립된 입력으로 수집한다.
int main(){
 Observe("menu",0x92000101U,2);Observe("center",0x02000102U,2);Observe("kick",0x02000103U,2);
 Observe("inactive",0x02000101U,2);Observe("inactiveHigh",0x92000101U,2);Observe("mutate",0x02000103U,2);Observe("zero",0x02000101U,0);Observe("negative",0x02000102U,0xffffffffU);
 Observe("unknown",0x02000999U,3);Observe("rosterwrap",0x02000101U,2);Observe("short",0x02000101U,2);Observe("missing",0x02000102U,2);Observe("throw",0x02000103U,2);
}
