// Gump 자식의 가시성과 kill 효과를 실제 CPP 섬 Rig에서 관측한다.
#include "client/NativeIslandRig.h"
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
using namespace netstorm::client;
// 선택 폭만 원문 순서로 쓴다.
void Put(std::span<std::uint8_t> b,std::size_t at,std::uint32_t v,std::size_t width=4){for(std::size_t i=0;i<width;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 모든 바이트를 표기한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str();}
// CS와 카메라, 섬 기록을 직접 꾸며 Gump 자식의 가시성과 kill 효과를 섬 Rig로 관측한다.
int main(){ClientChallengeGlobals cs;cs.Prepare([]{});RawCameraViewState renderer;InitializeCameraView(renderer);ScreenRect viewport{0,0,800,600};std::int32_t width=800,height=600;std::uint32_t zero=0,capacity=32768,end=70,fast=0;bool metamap=true,boss=false;double now=0;std::vector<std::uint8_t> zones(51*144),raw(50),child(50);raw[10]=108;Put(raw,0xe,std::bit_cast<std::uint32_t>(2.0f));Put(raw,0x12,std::bit_cast<std::uint32_t>(3.0f));Put(raw,6,100,2);child[10]=3;Put(child,0x12,9);GumpCreateNode node{};node.flags=1;std::string trace;NativeMetaDisplayGlobals display{cs,zero,zero,zero,zero,capacity,zero,zero,zero,zero,zero,{renderer,viewport,width,height}};NativeMetaPollGlobals meta{display,zones,zero,zero,end,netstorm::o::RawCheckingFlag{},metamap,boss};NativeIslandRigGlobals globals{meta,{now,fast,cs.Projection().camera.height}};NativeIslandRigHooks h;h.object.raw=[&](auto id)->std::span<std::uint8_t>{trace+="raw:"+std::to_string(id)+";";return id==100?std::span(child):std::span(raw);};h.object.unpop=[&](auto,auto){trace+="unpop;";};h.object.move=[&](auto,float,float,auto){trace+="move;";};h.object.findGump=[&](auto id)->GumpCreateNode*{trace+="find:"+std::to_string(id)+";";return &node;};h.killGump=[&](auto id){trace+="kill:"+std::to_string(id)+";";};
 auto output=[&](const char* label,const NativeIslandRig& rig){std::cout<<label<<'\t'<<trace<<'\t'<<node.flags<<'\t'<<Hex(rig.Fields())<<'\t'<<Hex(raw)<<'\n';trace.clear();};NativeIslandRig rig(netstorm::o::Sid{7},-12.0f,0,[&]{return globals;},h);rig.Target(0,0,0,8);trace.clear();now=0.1;rig.RunFrame();output("hide",rig);cs.Projection().camera.height=-12;now=0.2;rig.RunFrame();output("show",rig);NativeIslandRig dying(netstorm::o::Sid{7},0,1,[&]{return globals;},h);output("kill-gump",dying);}
