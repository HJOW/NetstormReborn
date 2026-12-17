// 실제 CPP 항해 실패 수신의 기록과 선택된 효과 순서를 관측한다.
#include "client/NativeMetaSailError.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
using namespace netstorm::client;
// 지정한 네 바이트만 원문 순서로 기록한다.
void Put(std::span<std::uint8_t> bytes,size_t at,std::uint32_t value){/* DWORD의 각 바이트를 낮은 자리부터 쓴다. */for(size_t i=0;i<4;i++)bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 전체 참가자 물리를 비교 가능한 16진수로 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;/* 원문 배열을 건너뛰지 않고 직렬화한다. */for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str();}
// 독립 수신마다 첫 자기 기록과 실제 안내·표시 경계를 기록한다.
void Observe(const char* name,int code,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto a=cs.Participant(2),b=cs.Participant(3);Put(a,0,2);Put(a,4,101);Put(a,0xb8,11);Put(b,0,3);Put(b,4,101);Put(b,0xb8,12);std::uint32_t subscriber=mode==1?999:101;if(mode==5){subscriber=0;Put(cs.Participant(0),0,8);Put(cs.Participant(0),0xb8,80);}std::array<std::uint8_t,8> packet{};packet[6]=static_cast<std::uint8_t>(code);std::string trace,error="-";NativeMetaSailErrorHooks h;
 h.translate=[&](auto text){trace+="T"+std::string(text)+";";if(mode==2){Put(a,0,22);Put(a,0xb8,33);subscriber=999;}return "x:"+std::string(text);};h.note=[&](auto sid,auto text){trace+="N"+std::to_string(sid)+":"+std::string(text)+";";if(mode==3)Put(a,0,44);};h.tell=[&](auto section){trace+="L"+std::string(section)+";";if(mode==4){Put(a,0,55);subscriber=999;}};h.update=[&](auto id,auto flags){trace+="U"+std::to_string(id)+":"+std::to_string(flags)+";";};
 try{ReceiveNativeMetaSailError(cs,packet,subscriber,h);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}std::cout<<name<<'\t'<<error<<'\t'<<(trace.empty()?"-":trace)<<'\t'<<subscriber<<'\t'<<Hex(cs.Participant(0))<<':'<<Hex(a)<<':'<<Hex(b)<<'\n';}
// 각 코드와 누락·중복·가상 효과 중 현재 기록 변경을 대조한다.
int main(){Observe("none",0,0);Observe("kick",1,0);Observe("battle",2,0);Observe("slot",3,0);Observe("begun",4,0);Observe("pirates",5,0);Observe("version",6,0);Observe("diags",7,0);Observe("unknown",255,0);Observe("missing-note",1,1);Observe("missing-tell",5,1);Observe("translate-change",1,2);Observe("note-change",1,3);Observe("tell-change",5,4);Observe("zero-first",1,5);}
