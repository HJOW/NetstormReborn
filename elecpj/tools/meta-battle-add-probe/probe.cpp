// 실제 C++ 전투섬 추가의 기록·객체·효과를 관측한다.
#include "client/NativeMetaBattleCreate.h"
#include <array>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
using namespace netstorm::client;
// 지정 DWORD만 원문 바이트 순서로 쓴다.
void Put(std::span<std::uint8_t> b,unsigned at,unsigned v){/* 선택한 네 바이트만 순서대로 쓴다. */for(unsigned i=0;i<4;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 전체 객체와 기록을 순서대로 표기한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;/* 모든 바이트를 원래 순서대로 기록한다. */for(auto b:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(b);return out.str();}
// 신규·기존·중복·짧은 입력과 callback 변이의 효과를 비교한다.
void Run(const char* name,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto record=cs.Battle(2);if(mode==2)record[0]=1;std::array<std::uint8_t,50> raw;raw.fill(0xa5);std::vector<std::uint8_t> packet(mode==3?5:20);packet[4]=2;if(packet.size()>5){packet[5]=mode==1?2:0;Put(packet,6,0x12345678);packet[10]=0xab;packet[11]=0xcd;Put(packet,12,std::bit_cast<unsigned>(3.5f));Put(packet,16,std::bit_cast<unsigned>(-7.25f));}std::string trace,error;NativeMetaBattleCreateHooks h;
 h.assertion=[&](auto e,auto,auto line){trace+="A:"+std::string(e)+":"+std::to_string(line)+";";};h.log=[&](auto text){trace+="L:"+std::string(text.substr(0,text.size()-1))+";";};h.battleType=[&]{trace+="type;";return 109;};h.create=[&](auto type,auto flags){trace+="create:"+std::to_string(type)+":"+std::to_string(flags)+";";if(mode==4){Put(record,4,9);Put(record,0x10,std::bit_cast<unsigned>(9.0f));}return 42;};h.setKind=[&](auto object,auto kind){trace+="kind:"+std::to_string(object)+":"+std::to_string(kind)+";";};h.raw=[&](auto object)->std::span<std::uint8_t>{trace+="raw:"+std::to_string(object)+";";return raw;};h.pop=[&](auto object,auto x,auto y,auto flags){trace+="pop:"+std::to_string(object)+":"+std::to_string(std::bit_cast<unsigned>(x))+":"+std::to_string(std::bit_cast<unsigned>(y))+":"+std::to_string(flags)+";";};h.animate=[&](auto object,auto delay){trace+="animate:"+std::to_string(object)+":"+std::to_string(delay)+";";};try{ReceiveNativeMetaBattleAdd(cs,packet,h);}catch(const std::out_of_range&){error="range";}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\t'<<Hex(record)<<'\t'<<Hex(raw)<<'\t'<<Hex(packet)<<'\n';}
// 지정한 모드의 초기 상태에서 전투섬 추가를 실행하고 효과 추적과 기록을 출력한다.
int main(){Run("new",0);Run("existing",1);Run("duplicate",2);Run("short",3);Run("mutate",4);}
