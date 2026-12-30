// 실제 CPP 참가자 표시의 물리·가상 호출·좌석 배치를 독립 입력으로 관측한다.
#include "client/NativeMetaDisplay.h"
#include <array>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>

using namespace netstorm::client;
// 지정 DWORD만 원문 순서로 저장한다.
static void Put(std::span<std::uint8_t> data,std::size_t at,std::uint32_t value) { for(std::size_t i=0;i<4;++i)data[at+i]=static_cast<std::uint8_t>(value>>(8*i)); }
// 저장 물리와 텍스트의 모든 바이트를 보존한다.
static std::string Hex(std::span<const std::uint8_t> data) { std::ostringstream out;for(auto byte:data)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str(); }
// 각 사례의 현재 CS·객체·이름표·가상 장치 호출을 같은 입력으로 관측한다.
static void Observe(const std::string& name,std::uint32_t seat,std::uint8_t mask,bool known,bool active,bool dead,bool beta,bool demo,bool battle,float cameraHeight) {
 ClientChallengeGlobals challenge;challenge.Prepare([]{});challenge.Projection().camera.height=cameraHeight;auto record=challenge.Participant(2);record[0x64]=active?5:0;record[0x65]=beta?0x10:demo?1:0;Put(record,0x9c,std::bit_cast<std::uint32_t>(32.5F));Put(record,0xa0,std::bit_cast<std::uint32_t>(40.25F));Put(record,0xa4,battle?1:0);Put(record,0xa8,seat);Put(record,0xb8,7);Put(record,0xc4,41);Put(record,0xc8,25);Put(record,0xd0,123);Put(record,0xd4,77);record[0xd8]='B';record[0xd9]='o';record[0xda]='b';record[0xdb]=0;
 std::array<std::uint8_t,50> raw{};raw[11]=dead?5:(name=="placed"||name=="unpopchanged")?0:4;raw[0x22]=2;raw[0x28]=1;raw[8]=71;raw[9]=72;raw[0x1a]=73;raw[0x23]=74;
 GumpCreateNode label{};label.serial=123;label.baseWidth=30;label.baseHeight=12;label.x=3;label.y=5;label.flags=8;
 RawCameraViewState renderer{};renderer.pixels={17,29};renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.0F),std::bit_cast<std::uint32_t>(11.0F)};ScreenRect rect{10,20,790,570};std::int32_t width=1024,screenHeight=768;MetaProjectionView view{renderer,rect,width,screenHeight};
 std::uint32_t playerKnown=known,owner=2,mode=1,flags=0,capacity=100,parent=11,ownColor=12,normalColor=13,noticeColor=14,textColor=15;NativeMetaDisplayGlobals globals{challenge,playerKnown,owner,mode,flags,capacity,parent,ownColor,normalColor,noticeColor,textColor,view};
 std::string trace;NativeMetaDisplayHooks hooks;hooks.raw=[&](auto sid)->std::span<std::uint8_t>{trace+="R"+std::to_string(sid)+";";return raw;};hooks.unpop=[&](auto,auto){trace+="U;";if(name=="unpopchanged")raw[11]|=4;};hooks.setKind=[&](auto,auto){trace+="K;";};hooks.paintOwner=[&](auto,auto){trace+="P;";};hooks.move=[&](auto,float,float,auto){trace+="M;";};hooks.assertion=[&](auto,auto,auto line){trace+="A"+std::to_string(line)+";";};hooks.gump=[&](auto)->GumpCreateNode&{trace+="G;";return label;};hooks.push=[&](auto){trace+="I;";};hooks.replaceText=[&](auto,auto,auto){trace+="T;";};hooks.appendText=[&](auto,std::string_view text,auto,auto,auto){trace+="N"+Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()})+";";};hooks.parseName=[&](auto,std::string_view text){trace+="L"+Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()})+";";};hooks.fit=[&](auto,auto,auto){trace+="F;";};hooks.scroll=[&](auto,auto){trace+="S;";};hooks.translate=[&](auto text){trace+="Q;";return std::string(text);};hooks.attach=[&](auto,float x,float y,auto parentValue,auto attachMode){trace+="D"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+":"+std::to_string(parentValue)+":"+std::to_string(attachMode)+";";};
 // 표시 갱신을 실행한 뒤 라벨의 글자 문맥 값을 쉼표로 이어 기록과 함께 출력한다.
 UpdateMetaParticipant(2,mask,globals,hooks);std::cout<<name<<'\t'<<(trace.empty()?"-":trace)<<'\t'<<label.flags<<'\t';for(auto value:label.textContext)std::cout<<value<<',';std::cout<<'\t'<<Hex(record)<<'\t'<<Hex(raw)<<'\n';
}
// 조기 반환·미전투·여덟 좌석·표시 마스크·원근 클리핑을 각각 검사한다.
int main(){Observe("unknown",0,7,false,true,false,false,false,false,0);Observe("inactive",0,7,true,false,false,false,false,false,0);Observe("dead",0,7,true,true,true,false,false,false,0);Observe("free",0,7,true,true,false,false,false,false,0);for(std::uint32_t seat=0;seat<8;++seat)Observe("seat"+std::to_string(seat),seat,7,true,true,false,seat==0,seat==1,true,0);Observe("mask",3,0,true,true,false,false,false,true,0);Observe("clip",2,7,true,true,false,false,false,true,22);Observe("placed",0,7,true,true,false,false,false,false,0);Observe("unpopchanged",0,7,true,true,false,false,false,false,0);}
