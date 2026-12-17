// 실제 CPP 메타 이탈의 객체 순서·현재 기록·배열 반납을 독립 관측한다.
#include "client/NativeMetaDisplay.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <stdexcept>
#include <string>

using namespace netstorm::client;
// 현재 물리의 DWORD만 원문 순서로 쓴다.
static void Put(std::span<std::uint8_t> data,std::size_t at,std::uint32_t value){for(std::size_t i=0;i<4;++i)data[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 선택 기록의 모든 바이트를 보존한다.
static std::string Hex(std::span<const std::uint8_t> data){std::ostringstream out;for(auto byte:data)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str();}
// 독립 CS와 51존에 실제 배열을 만들고 선택 삭제의 부분 효과를 기록한다.
static void Observe(const std::string& name){
 ClientChallengeGlobals challenge;challenge.Prepare([]{});std::array<std::uint8_t,7344> zones{};Put(zones,0,1);Put(zones,76,10);Put(zones,144,1);Put(zones,144+76,11);
 auto first=challenge.Participant(1),second=challenge.Participant(2),battle=challenge.Battle(1);Put(first,0xb8,20);Put(second,0xb8,21);Put(battle,0x20,30);const auto a=challenge.AllocateArray(3),b=challenge.AllocateArray(4);Put(first,0xbc,a);Put(first,0xc0,b);Put(first,0xc4,71);Put(first,0xc8,72);
 std::string trace,error;NativeMetaDisplayHooks hooks;hooks.destroy=[&](auto sid,auto flags){trace+=std::to_string(sid)+":"+std::to_string(flags)+";";if(name=="mutate"&&sid==20){Put(challenge.Participant(1),0xb8,999);Put(challenge.Participant(1),0xc4,111);}if(name=="failure"&&sid==21)throw std::runtime_error("stop");};
 try{LeaveMetaDisplay(challenge,zones,hooks);}catch(const std::runtime_error&){error="stop";}auto alive=[&](auto token){try{static_cast<void>(challenge.ArrayBytes(token));return 1;}catch(const std::exception&){return 0;}};
 std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\t'<<alive(a)<<alive(b)<<'\t'<<Hex(std::span(zones).first(288))<<'\t'<<Hex(first)<<'\t'<<Hex(second)<<'\t'<<Hex(battle)<<'\n';
}
// 정상·현재 기록 변경·중도 실패의 독립 효과를 비교한다.
int main(){Observe("normal");Observe("mutate");Observe("failure");}
