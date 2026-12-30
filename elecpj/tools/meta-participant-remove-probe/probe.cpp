// 실제 CPP 21h 참가자 제거의 전체 기록과 호출 순서를 관측한다.
#include "client/NativeMetaParticipantRemove.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
using namespace netstorm::client;
// 선택한 비정렬 DWORD만 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value){for(unsigned i=0;i<4;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(i*8));}
// 실제 기록의 모든 BYTE를 표기한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str();}
// 활성·전투·무효·범위·잘린 입력·하강 플래그의 효과를 관측한다.
void Run(const char* name,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto p=cs.Participant(2),b=cs.Battle(1);p[0x64]=(mode==2)?0:((mode==5)?0xa1:1);Put(p,4,123);Put(p,0xb8,17);b[0]=1;Put(b,4,99);if(mode==1){Put(p,0xa4,1);Put(p,0xa8,1);Put(b,0x3c,2);p[0xb2]=3;p[0xb4]=9;}std::vector<std::uint8_t> packet(mode==4?5:6);packet[4]=1;if(packet.size()>5)packet[5]=(mode==3)?40:2;std::string trace,error;NativeMetaParticipantRemoveHooks h;h.checking=true;
 h.assertion=[&](auto expr,auto,auto line){trace+="A:"+std::string(expr)+":"+std::to_string(line)+";";};h.log=[&](auto text){trace+="L:"+std::string(text.substr(0,text.size()-1))+";";};h.battle=[&](auto id){trace+="B:"+std::to_string(id)+";";};h.chat=[&](auto id){trace+="C:"+std::to_string(id)+";";};h.leave=[&](auto id,auto down){trace+="D:"+std::to_string(id)+":"+std::to_string(down)+";";};h.refreshInfo=[&]{trace+="R;";};try{ReceiveNativeMetaParticipantRemove(cs,packet,h);}catch(const std::out_of_range&){error="range";}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\t'<<Hex(p)<<'\t'<<Hex(b)<<'\n';}
// 21h 송신 진단 후 현재 개수와 수신 조기 반환을 관측한다.
void Observe(const char* name,bool sending,bool mutate){std::vector<std::uint8_t> packet{1,0x21,0,0,static_cast<std::uint8_t>(mutate?255:3)};std::string trace;ObserveNativeMetaParticipantRemove(packet,sending,[&](auto expression,auto line){trace+="A:"+std::string(expression)+":"+std::to_string(line)+";";if(mutate)packet[4]=4;});std::cout<<name<<'\t'<<trace<<'\t'<<Hex(packet)<<'\n';}
// 참가자 제거 송신 관측을 실행해 진단 뒤의 패킷과 추적을 기록한다.
int main(){Run("normal",0);Run("battle",1);Run("invalid",2);Run("illegal",3);Run("short",4);Run("up",5);Observe("receive",false,true);Observe("send",true,false);Observe("send-mutate",true,true);}
