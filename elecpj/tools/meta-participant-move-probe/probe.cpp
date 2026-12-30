// 실제 C++ 22h 수신의 현재 CS·mutable 패킷·효과 순서를 관측한다.
#include "client/NativeMetaParticipantMove.h"
#include "client/ClientChallengeGlobals.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <stdexcept>
#include <vector>
using namespace netstorm::client;
// 비정렬 DWORD를 원문 순서로 쓴다.
void Put(std::span<std::uint8_t> b,unsigned at,unsigned v){for(unsigned i=0;i<4;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 원문 물리 전체를 바이트 순서로 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;for(auto b:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(b);return out.str();}
// 개별 독립 CS와 동일한 17BYTE 패킷에서 효과를 관측한다.
void Run(const char* name,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto p=cs.Participant(2),own=cs.Participant(3),b=cs.Battle(1);Put(p,4,123);p[0x64]=1;Put(p,0x9c,0x3f800000);Put(p,0xa0,0x40000000);b[0]=1;Put(b,4,11);unsigned owner=(mode==2)?2:3;if(mode==1||mode==4)Put(own,0xa4,1);if(mode==3||mode==4||mode==5){Put(p,0xa4,1);Put(p,0xa8,1);Put(b,0x3c,2);}if(mode==4)Put(b,0x40,7);std::vector<std::uint8_t> packet(17);packet[4]=2;packet[5]=(mode==2)?5:(mode==3)?9:1;Put(packet,7,0x40400000);Put(packet,11,0x40800000);packet[15]=(mode==1||mode==2||mode==4||mode==5)?1:0;packet[16]=(mode==5)?9:(mode==4)?2:1;if(mode==7)packet[6]=0x80;if(mode==8){Put(p,0x9c,0);Put(packet,7,0x80000000);Put(p,0xa0,0x40000000);Put(packet,11,0x40000000);}std::uint32_t subscriber=123,known=1;std::string trace,error;NativeMetaParticipantMoveHooks h;
 h.owner=[&]{trace+="owner;";return owner;};h.assertion=[&](auto expr,auto,auto line){trace+="A:"+std::string(expr)+":"+std::to_string(line)+";";};h.kick=[&](auto a,auto c){trace+="kick:"+std::to_string(a)+":"+std::to_string(c)+";";};h.battle=[&](auto n){trace+="battle:"+std::to_string(n)+";";};h.kickedSound=[&]{trace+="kicked;";};h.dropSound=[&]{trace+="drop;";};h.thunder=[&](auto,auto){trace+="thunder;";};h.music=[&]{trace+="music;";};h.seat=[&](auto,auto a,auto c){trace+="seat:"+std::to_string(a)+":"+std::to_string(c)+";";return std::array<float,2>{1.25f,-2.5f};};h.animate=[&](auto){trace+="animate;";if(mode==6){Put(p,0x9c,0x42c80000);packet[4]=3;}};h.resetOptions=[&](auto options){trace+="reset;";options[0]=77;};h.sendOptions=[&](auto n,auto options){trace+="send:"+std::to_string(n)+":"+std::to_string(options[0])+";";};h.chatMode=[&](auto n){trace+="chat:"+std::to_string(n)+";";};h.chatMembers=[&]{trace+="members;";};h.refreshInfo=[&]{trace+="info;";};h.update=[&](auto a,auto c){trace+="update:"+std::to_string(a)+":"+std::to_string(c)+";";};h.refreshCore=[&]{trace+="core;";};h.rebuildName=[&](auto n){trace+="name:"+std::to_string(n)+";";};try{ReceiveNativeMetaParticipantMove(cs,packet,subscriber,known,h);}catch(const std::out_of_range&){error="range";}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\t'<<Hex(p)<<'\t'<<Hex(b)<<'\t'<<Hex(packet)<<'\n';}
// 지정한 모드의 참가자·전투 기록으로 자리 이동 수신을 실행하고 효과 순서를 관측한다.
int main(){Run("idle",0);Run("join",1);Run("self",2);Run("leave",3);Run("change-slot",4);Run("bad-slot",5);Run("mutate",6);Run("sign",7);Run("zero",8);}
