// 실제 CPP 24h 전투 제거의 전체 기록·배열·참가자 진단을 관측한다.
#include "client/NativeMetaBattleRemove.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <stdexcept>
#include <vector>
using namespace netstorm::client;
// 비정렬 DWORD를 낮은 바이트부터 기록한다.
void Put(std::span<std::uint8_t> b,unsigned at,unsigned v){for(unsigned i=0;i<4;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 실제 기록 전체를 순서대로 표기한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;for(auto b:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(b);return out.str();}
// 활성·비활성·범위·부분 실패·패킷 변경을 독립 CS에서 검사한다.
void Run(const char* name,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto record=cs.Battle(2);record[0]=mode==1?0:1;Put(record,0x20,42);const auto a=cs.AllocateArray(3),b=cs.AllocateArray(4);Put(record,0x24,a);Put(record,0x28,b);Put(record,0x2c,71);Put(record,0x30,72);Put(cs.Participant(1),0xa4,2);Put(cs.Participant(2),0xa4,2);std::vector<std::uint8_t> packet{1,0x24,5,0,static_cast<std::uint8_t>(mode==2?10:2)};std::string trace,error;NativeMetaBattleRemoveHooks h;
 h.log=[&](auto text){trace+="L:"+std::string(text.substr(0,text.size()-1))+";";};h.leave=[&](auto object){trace+="leave:"+std::to_string(object)+";";if(mode==3)throw std::runtime_error("stop");};h.assertion=[&](auto expr,auto,auto line){trace+="A:"+std::string(expr)+":"+std::to_string(line)+";";if(mode==4)packet[4]=3;};try{ReceiveNativeMetaBattleRemove(cs,packet,h);}catch(const std::out_of_range&){error="range";}catch(const std::runtime_error&){error="stop";}auto alive=[&](auto token){try{static_cast<void>(cs.ArrayBytes(token));return 1;}catch(...){return 0;}};std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\t'<<alive(a)<<alive(b)<<'\t'<<Hex(record)<<'\t'<<Hex(packet)<<'\n';}
// 지정한 모드의 전투 기록을 꾸민 뒤 제거를 실행해 호출 순서와 기록 변화를 관측한다.
int main(){Run("active",0);Run("inactive",1);Run("range",2);Run("failure",3);Run("mutate",4);}
