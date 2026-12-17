// CPP 실제 메타 Poll의 현재 물리와 장치 호출을 관측한다.
#include "client/NativeMetaDisplay.h"
#include <array>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
using namespace netstorm::client;
// 선택한 폭의 정수를 원문 순서로 저장한다.
void Put(std::span<std::uint8_t> b,size_t p,std::uint32_t v,size_t n=4){/* 선택한 폭을 낮은 바이트부터 쓴다. */for(size_t i=0;i<n;i++)b[p+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 물리 전체를 비교 가능한 16진수로 출력한다.
std::string Hex(std::span<const std::uint8_t> b){std::ostringstream o;/* 모든 바이트를 순서대로 직렬화한다. */for(auto x:b)o<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(x);return o.str();}
// 각 독립 입력의 현재 상태와 모든 장치 호출을 기록한다.
void Observe(const char* name,int mode){
 ClientChallengeGlobals cs;cs.Prepare([]{});cs.Projection().camera.animating=mode>=3;cs.Projection().camera.height=mode==7?22:0;
 RawCameraViewState renderer{};renderer.pixels={17,29};renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.0F),std::bit_cast<std::uint32_t>(11.0F)};ScreenRect rect{10,20,790,570};std::int32_t width=1024,height=768;MetaProjectionView view{renderer,rect,width,height};
 std::uint32_t known=mode!=0,owner=1,metadata=0,flags=(mode==2||mode==10)?16:mode==8?2:0,capacity=100,parent=1,c1=1,c2=2,c3=3,c4=4;
 NativeMetaDisplayGlobals d{cs,known,owner,metadata,flags,capacity,parent,c1,c2,c3,c4,view};std::array<std::uint8_t,7344> zones{};std::uint32_t zone=1,excluded=mode==11?5:0,end=0;bool metamap=mode!=14,boss=mode!=14;netstorm::o::RawCheckingFlag checking{};if(mode==14)checking=1;NativeMetaPollGlobals g{d,zones,zone,excluded,end,checking,metamap,boss};
 std::array<std::array<std::uint8_t,64>,5> raw{};std::array<GumpCreateNode,100> labels{};std::string trace;
 if(mode>=4){auto p=cs.Participant(2);p[0x64]=1;Put(p,0xb8,1);Put(p,0xd0,123);Put(p,0xd4,77);Put(p,0x9c,std::bit_cast<std::uint32_t>(32.5F));Put(p,0xa0,std::bit_cast<std::uint32_t>(40.25F));labels[77].serial=mode==13?122:123;labels[77].flags=2;raw[1][11]=mode==5?4:0;if(mode==5)raw[1][0x28]=8;auto b=cs.Battle(2);b[0]=1;Put(b,0x20,2);Put(b,0x10,std::bit_cast<std::uint32_t>(20.0F));Put(b,0x14,std::bit_cast<std::uint32_t>(25.0F));raw[2][11]=4;}
 if(mode>=6){Put(zones,288,2);Put(zones,288+0x4c,3);Put(zones,288+0x88,std::bit_cast<std::uint32_t>(25.0F));Put(zones,288+0x8c,std::bit_cast<std::uint32_t>(26.0F));if(mode==14)raw[3][11]=2;Put(raw[3],6,4,2);Put(raw[4],0x12,78);raw[4][10]=5;labels[78].flags=2;if(mode==9)Put(raw[4],4,4,2);}
 NativeMetaDisplayHooks h;h.denominator=[&](auto n){trace+="D"+std::to_string(n)+";";};h.dirty=[&](auto,auto){trace+="Y;";if(mode==8)cs.Projection().camera.animating=0;};h.raw=[&](auto id)->std::span<std::uint8_t>{trace+="R"+std::to_string(id)+";";return raw.at(id);};h.unpop=[&](auto id,auto){trace+="U"+std::to_string(id)+";";raw.at(id)[11]|=4;if(mode==12)cs.Projection().camera.animating=0;};h.setKind=[&](auto id,auto kind){trace+="K"+std::to_string(id)+":"+std::to_string(kind)+";";};h.paintOwner=[&](auto id,auto who){trace+="O"+std::to_string(id)+":"+std::to_string(who)+";";};h.move=[&](auto id,float x,float y,auto){trace+="M"+std::to_string(id)+":"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+";";};h.gump=[&](auto id)->GumpCreateNode&{return labels.at(id);};h.findGump=[&](auto id)->GumpCreateNode*{trace+="F"+std::to_string(id)+";";return &labels.at(id);};h.push=[&](auto id){trace+="P"+std::to_string(id)+";";};h.attach=[&](auto id,auto,auto,auto,auto){trace+="A"+std::to_string(id)+";";};h.assertion=[&](auto expression,auto file,auto line){trace+="E"+std::to_string(line)+":"+std::string(expression)+":"+std::string(file)+";";};
 std::string error="-";try{PollMetaDisplay(g,h);}catch(const std::exception& e){error=e.what();}std::cout<<name<<'\t'<<error<<'\t'<<(trace.empty()?"-":trace)<<'\t'<<labels[77].flags<<':'<<labels[78].flags<<'\t';/* 현재 각 객체의 전체 물리를 기록한다. */for(auto& r:raw)std::cout<<Hex(r)<<':';std::cout<<'\n';
}
// 조기 반환과 참가자·전투·존 및 손상 경계를 각각 관측한다.
int main(){Observe("unknown",0);Observe("still",1);Observe("screen",2);Observe("moving",3);Observe("active",4);Observe("hidden",5);Observe("zone",6);Observe("clipped",7);Observe("stopped",8);Observe("cycle",9);Observe("screen-zone",10);Observe("excluded",11);Observe("stopped-during-participant",12);Observe("bad-serial",13);Observe("dead-parent",14);}
