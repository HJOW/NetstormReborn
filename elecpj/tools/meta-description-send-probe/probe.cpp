// CPP 전투 설명 송신의 권한·길이·패킷 물리를 독립 관측한다.
#include "client/NativeMetaBattleDescription.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>
using namespace netstorm::client;
// DWORD의 지정 네 바이트를 원문 순서로 쓴다.
void Put(std::span<std::uint8_t> bytes,size_t at,std::uint32_t value){/* 각 바이트만 낮은 자리부터 기록한다. */for(size_t i=0;i<4;i++)bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 바이트 배열의 전체 물리를 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;/* 빠짐없이 두 자리 16진수로 표시한다. */for(auto b:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(b);return out.str();}
// 각 권한·길이 경계를 새 CS에서 관측한다.
void Observe(const char* name,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto own=cs.Participant(2),other=cs.Participant(3);Put(own,0xa4,4);own[0x64]=4;Put(other,0xa4,4);other[0x64]=4;if(mode==1)Put(own,0xa4,0);if(mode==2)own[0x64]=0;std::uint32_t owner=2;int battle=mode==3?5:mode==4?12:-1;std::string input=mode==5?std::string(60,'X'):mode==6?std::string("AB\0CD",5):"Example";std::optional<std::string_view> text=mode==7?std::nullopt:std::optional<std::string_view>{input};std::string trace,error="-";std::vector<std::uint8_t> sent;NativeMetaDescriptionSendHooks h;
 h.assertion=[&](auto expression,auto file,auto line){trace+="A"+std::to_string(line)+":"+std::string(expression)+":"+std::string(file)+";";if(mode==8)owner=3;};h.denied=[&]{trace+="D;";};h.send=[&](auto packet){trace+="S;";sent.assign(packet.begin(),packet.end());};
 if(mode==8)battle=12;try{SendNativeMetaBattleDescription(cs,owner,battle,text,0x87654321,h);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}std::cout<<name<<'\t'<<error<<'\t'<<(trace.empty()?"-":trace)<<'\t'<<owner<<'\t'<<(sent.empty()?"-":Hex(sent))<<'\n';}
// 최초 LF·강제 NUL과 후행 공백의 복사 결과를 원문 바이트로 출력한다.
void Confirm(const char* name,int mode){std::array<char,256> input{};if(mode==0){const std::string value="Title  \nNext";std::copy(value.begin(),value.end(),input.begin());}else if(mode==1)input.fill('X');else {input[0]=' ';input[1]=' ';input[2]=0;}const auto value=ConfirmNativeMetaBattleDescription(input);std::cout<<name<<"\t-\t-\t-\t"<<Hex(std::span(reinterpret_cast<const std::uint8_t*>(value.data()),value.size()))<<'\n';}
// 명시 권한 거절과 잘림·자기 전투 및 확정 입력을 각각 사용한다.
int main(){Observe("own",0);Observe("no-battle",1);Observe("not-master",2);Observe("other-battle",3);Observe("bad-battle",4);Observe("truncate",5);Observe("embedded-nul",6);Observe("no-text",7);Observe("assert-owner-change",8);Confirm("line",0);Confirm("last-null",1);Confirm("spaces",2);}
