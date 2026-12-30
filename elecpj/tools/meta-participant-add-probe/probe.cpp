// 실제 CPP 20h 수신의 참가자·전투 물리와 하위 호출 순서를 기록한다.
#include "client/NativeMetaParticipantCreate.h"
#include "client/ClientChallengeGlobals.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
using namespace netstorm::client;
// 선택 DWORD를 원문 순서로 기록한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value){for(unsigned i=0;i<4;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(i*8));}
// 전체 기록의 BYTE를 순서대로 표기한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str();}
// 같은 CS에서 진단과 좌석·채팅 순서를 관측한다.
void Run(const char* name,bool battle,bool duplicate,bool shortPacket){ClientChallengeGlobals cs;cs.Prepare([]{});auto p=cs.Participant(2),b=cs.Battle(1);b[0]=1;Put(b,4,99);if(duplicate){p[0x64]=1;Put(b,0x3c,77);}std::vector<std::uint8_t> packet(shortPacket?52:56);packet[4]=2;Put(packet,5,123);std::string trace,error;NativeMetaParticipantAddHooks h;
 h.assertion=[&](auto expression,auto,auto line){trace+="A:"+std::string(expression)+":"+std::to_string(line)+";";};h.construct=[&](auto r,auto){trace+="C;";r[0x64]=1;Put(r,0xa4,battle?1:0);Put(r,0xa8,1);r[0xb2]=3;r[0xb4]=9;};h.battle=[&](auto id){trace+="B:"+std::to_string(id)+";";};h.seat=[&](auto,auto id,auto slot){trace+="S:"+std::to_string(id)+":"+std::to_string(slot)+";";return std::array<float,2>{1.25f,-2.5f};};h.chat=[&](auto id,auto,auto flags){trace+="H:"+std::to_string(id)+":"+std::to_string(flags)+";";};h.update=[&](auto id,auto mask){trace+="U:"+std::to_string(id)+":"+std::to_string(mask)+";";};h.refreshInfo=[&]{trace+="R;";};try{ReceiveNativeMetaParticipantAdd(cs,packet,h);}catch(const std::out_of_range&){error="range";}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\t'<<Hex(p)<<'\t'<<Hex(b)<<'\n';}
// 전투 유무, 중복, 짧은 패킷 조건으로 참가자 추가 수신을 실행해 기록과 호출 순서를 출력한다.
int main(){Run("no-battle",false,false,false);Run("battle",true,false,false);Run("duplicate",true,true,false);Run("short",false,false,true);}
