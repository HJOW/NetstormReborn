// 실제 CPP 참가자 생성의 전체 기록·객체·장치 호출을 관측한다.
#include "client/NativeMetaParticipantCreate.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
using namespace netstorm::client;
// 선택 폭의 x86 필드를 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,std::size_t width=4){for(std::size_t i=0;i<width;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(i*8));}
// 모든 BYTE를 순서대로 표기한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str();}
// 원문 하위 장치는 동작과 순서를 기록하는 독립 대역이다.
void Run(const char* name,bool local,bool guild,bool skipEnter){std::vector<std::uint8_t> r(460),p(64),raw(50);p[4]=2;Put(p,5,local?123:456);Put(p,9,10,2);Put(p,11,4,2);p[13]=3;p[0x23]=skipEnter?0x41:1;p[0x35]='A';p[0x36]=' ';p[0x37]='B';p[0x38]=0;raw[11]=4;std::uint32_t marker=0,subscriber=123;std::string trace,error;GumpCreateNode node{};node.serial=42;NativeMetaParticipantCreateHooks h;
 h.guildChanged=[&](auto){trace+="G;";return guild;};h.guild=[&](auto,std::span<std::uint8_t> dest){trace+="g;";dest[0]='X';dest[1]=0;};h.refreshCore=[&]{trace+="C;";};h.status=[&](auto kind,auto id,auto enabled){trace+="S:"+std::to_string(kind)+":"+std::to_string(id)+":"+std::to_string(enabled)+";";};h.image=[&](auto image,auto){trace+="I;";Put(image,4,1);};h.participantType=[&]{trace+="T;";return 108;};h.create=[&](auto type,auto flags){trace+="O:"+std::to_string(type)+":"+std::to_string(flags)+";";return 7;};h.display.assertion=[&](auto expression,auto,auto line){trace+="A:"+std::string(expression)+":"+std::to_string(line)+";";};h.display.setKind=[&](auto,auto){trace+="K;";};h.display.raw=[&](auto)->std::span<std::uint8_t>{trace+="D;";return raw;};h.display.paintOwner=[&](auto,auto){trace+="P;";};h.display.move=[&](auto,float,float,auto){trace+="M;";};h.name.translate=[&](auto pattern){trace+="L;";return std::string(pattern);};h.name.weight=[&](auto){trace+="W;";return 7;};h.createName=[&]{trace+="N;";return 8;};h.selectable=[&](auto,auto){trace+="Q;";};h.display.replaceText=[&](auto,auto,auto){trace+="X;";};h.scrollable=[&](auto,auto){trace+="Z;";};h.reference=[&](auto,auto){trace+="F;";};h.display.gump=[&](auto)->GumpCreateNode&{trace+="J;";return node;};h.root=[&]{trace+="root;";return 9;};h.display.attach=[&](auto,float,float,auto,auto){trace+="A;";};h.enter=[&](auto,bool self){trace+=self?"E:1;":"E:0;";};h.intro=[&]{trace+="intro;";};h.noIntro=[&]{trace+="no;";return 0;};h.tell=[&](auto){trace+="tell;";};h.monitor=[&](auto){trace+="monitor;";};try{ConstructNativeMetaParticipant(r,p,marker,subscriber,h);}catch(const std::exception& e){error=e.what();}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<marker<<'\t'<<trace<<'\t'<<Hex(r)<<'\t'<<Hex(raw)<<'\n';}
// 로컬·길드·입장 생략 조건에 맞는 패킷을 만들어 참가자 생성의 기록과 장치 호출을 관측한다.
int main(){Run("remote",false,false,false);Run("local",true,false,false);Run("guild-skip",false,true,true);}
