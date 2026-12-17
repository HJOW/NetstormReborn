// 실제 CPP 전투 설명 수신의 부분 복사·정제·효과 순서를 관측한다.
#include "client/NativeMetaBattleDescription.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
using namespace netstorm::client;
// 지정 DWORD만 낮은 바이트부터 기록한다.
void Put(std::span<std::uint8_t> bytes,size_t at,std::uint32_t value){/* 네 바이트를 원문 순서로 쓴다. */for(size_t i=0;i<4;i++)bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 원문 전체 물리를 순서대로 보관한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;/* 각 바이트를 두 자리로 직렬화한다. */for(auto value:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(value);return out.str();}
// 독립 입력마다 현재 전투·패킷 및 표시 효과를 관측한다.
void Observe(const char* name,int length,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto battle=cs.Battle(2);battle[0]=mode==1?0:1;Put(battle,0x20,123);/* 기존 설명의 나머지 꼬리를 구별 가능하게 채운다. */for(size_t i=0;i<41;i++)battle[0xf9+i]='Q';battle[0xf9+40]=0;std::array<std::uint8_t,52> packet{};packet[4]=mode==7?12:2;packet[9]=static_cast<std::uint8_t>(length);/* 실제 입력은 제어 문자와 일반 문자를 번갈아 포함한다. */for(size_t i=0;i<41;i++)packet[10+i]=i%3==1?10:static_cast<std::uint8_t>('A'+i%26);std::string trace,error="-";NativeMetaBattleDescriptionHooks h;
 h.log=[&](auto value){std::string text(value);/* 여러 줄 진단도 TSV 안에서 같은 문자열로 보존한다. */for(auto& c:text)if(c=='\n')c='|';trace+="L"+text+";";if(mode==4)packet[4]=3;};h.refreshObject=[&](auto sid){trace+="R"+std::to_string(sid)+";";if(mode==5)packet[4]=3;};h.updateBattle=[&](auto id){trace+="U"+std::to_string(id)+";";};
 try{ReceiveNativeMetaBattleDescription(cs,mode==6?std::span<const std::uint8_t>(packet.data(),14):std::span<const std::uint8_t>(packet),h);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}std::cout<<name<<'\t'<<error<<'\t'<<(trace.empty()?"-":trace)<<'\t'<<Hex(battle)<<'\t'<<Hex(packet)<<'\n';}
// 길이·기존 꼬리·제어 문자와 부분 실패 및 가상 효과 중 번호 변경이다.
int main(){Observe("inactive",4,1);Observe("empty",0,0);Observe("one",1,0);Observe("four",4,0);Observe("five",5,0);Observe("maximum",41,0);Observe("too-long",42,0);Observe("log-change",42,4);Observe("refresh-change",5,5);Observe("truncated",6,6);Observe("bad-index",2,7);}
