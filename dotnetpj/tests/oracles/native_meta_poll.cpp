// 실제 cpppj 주기 표시의 관문·객체·호출 순서를 독립 관측한다.
#include "client/NativeMetaDisplay.h"
#include <array>
#include <bit>
#include <cmath>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <span>
#include <stdexcept>
#include <string>
#include <vector>
// 관측에 필요한 같은 기록과 투영만 제공한다.
namespace netstorm::client {
// 현재 참가자 40개 물리다.
std::array<std::array<std::uint8_t,460>,40> participants{};
// 현재 전투 10개 물리다.
std::array<std::array<std::uint8_t,292>,10> battles{};
// 같은 Client의 장기 투영이다.
MetaProjectionState projection{};
// 선택 번호의 참가자 물리를 빌린다.
std::span<std::uint8_t> ClientChallengeGlobals::Participant(std::uint32_t index) { return participants.at(index); }
// 선택 번호의 전투 물리를 빌린다.
std::span<std::uint8_t> ClientChallengeGlobals::Battle(std::uint32_t index) { return battles.at(index); }
// 같은 장기 투영을 빌린다.
MetaProjectionState& ClientChallengeGlobals::Projection() { return projection; }
// 이번 관측이 선택하지 않는 배열 정리다.
void ClientChallengeGlobals::ClearArray(std::span<std::uint8_t>) { throw std::logic_error("범위 밖 배열 정리"); }
// 원본 FTOL의 하위 DWORD를 제공한다.
std::int32_t CameraFtolLow(double x) { if(!std::isfinite(x)||x < -9223372036854775808.0||x >= 9223372036854775808.0)return 0;return std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(static_cast<std::int64_t>(x))); }
}
// 주기 관측이 선택하지 않는 존 삭제 경계다.
namespace netstorm::o {
// 존 정리를 잘못 호출하면 실패한다.
void ClearMetaZoneMarker(std::span<std::uint8_t>,std::uint32_t,const MetaZoneMarkerHooks&) { throw std::logic_error("범위 밖 존 정리"); }
}
// 비정렬 DWORD를 원본 순서로 기록한다.
void put(std::span<std::uint8_t> b,std::size_t at,std::uint32_t n) {
 // 네 바이트를 낮은 자리부터 기록한다.
 for(int j=0;j<4;j++)b[at+j]=std::uint8_t(n>>(8*j));
}
// WORD를 낮은 바이트부터 기록한다.
void put16(std::span<std::uint8_t> b,std::size_t at,std::uint16_t n) { b[at]=std::uint8_t(n);b[at+1]=std::uint8_t(n>>8); }
// 현재 전체 바이트를 비교 가능한 16진수로 출력한다.
void hex(std::span<const std::uint8_t> b) {
 // 각 원본 바이트를 같은 순서로 출력한다.
 for(auto v:b)std::cout<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(v);std::cout<<std::dec;
}
// 관측을 stdout의 독립 TSV 행으로 기록한다.
int main() {
 using namespace netstorm::client;
 // 관문·화면 플래그·참가자·전투·존 조합을 독립 재생한다.
 for(int i=0;i<256;i++) {
  participants={};battles={};std::array<std::array<std::uint8_t,50>,100> objects{};std::array<std::uint8_t,7344> zones{};std::array<GumpCreateNode,4> labels{};
  projection=MetaProjectionState{};projection.camera.height=(i&4)?0.5f:0.0f;projection.camera.animating=(i&2)?1:0;
  // 참가자의 첫·마지막 선택 경계를 기록한다.
  for(int j=0;j<2;j++) {
   int n=j?39:1,sid=j?11:10;auto &p=participants[n];p[0x64]=j?((i&32)?1:0):1;put(p,0xb8,sid);put(p,0x9c,std::bit_cast<std::uint32_t>(float(j+3)));put(p,0xa0,std::bit_cast<std::uint32_t>(float(j+2)));put(p,0xd0,1000+j);put(p,0xd4,40+j);
   objects[sid][10]=108;objects[sid][11]=(i&16)?4:0;objects[sid][0x28]=(i&32)?8:0;labels[j].serial=1000+j;labels[j].flags=0x80;labels[j].x=float(j+3);labels[j].y=float(j+7);
  }
  // 전투의 첫·마지막 선택 경계를 기록한다.
  for(int j=0;j<2;j++) {
   int n=j?9:1,sid=j?21:20;auto &b=battles[n];b[0]=(i&64)?1:0;put(b,0x20,sid);put(b,0x10,std::bit_cast<std::uint32_t>(float(j+4)));put(b,0x14,std::bit_cast<std::uint32_t>(float(j+1)));objects[sid][10]=109;objects[sid][11]=(i&16)?4:0;objects[sid][0x28]=(i&32)?8:0;
  }
  // 원격 구역과 종속 Form의 실제 물리를 기록한다.
  for(int j=0;j<2;j++) {
   int n=j?50:2,sid=j?31:30,form=j?71:70;auto z=std::span(zones).subspan(n*144,144);put(z,0,(i&128)?n:0);put(z,0x4c,sid);put(z,0x88,std::bit_cast<std::uint32_t>(float(j+2)));put(z,0x8c,std::bit_cast<std::uint32_t>(float(j+5)));
   objects[sid][10]=161;objects[sid][11]=0;put16(objects[sid],6,form);objects[form][10]=2;put(objects[form],0x12,7+j);labels[2+j].flags=0x80;
  }
  RawCameraViewState renderer{};renderer.pixels={3,5};renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.f),std::bit_cast<std::uint32_t>(11.f)};ScreenRect rect{0,0,640,480};int width=1024,height=768;MetaProjectionView view{renderer,rect,width,height};
  ClientChallengeGlobals challenge;std::uint32_t known=(i&1)?1:0,owner=7,metadata=0,screen=((i&4)?16:0)|((i&8)?2:0),capacity=100,parent=1,own=5,normal=7,notice=1,color=42,zone=9,excluded=1,end=70;bool metamap=true,boss=false;netstorm::o::RawCheckingFlag checking(false);
  NativeMetaDisplayGlobals display{challenge,known,owner,metadata,screen,capacity,parent,own,normal,notice,color,view};NativeMetaPollGlobals g{display,zones,zone,excluded,end,checking,metamap,boss};
  std::vector<std::string> events;NativeMetaDisplayHooks h;
  h.raw=[&](auto sid)->std::span<std::uint8_t>{events.push_back("R"+std::to_string(sid));return objects.at(sid);};
  h.unpop=[&](auto sid,auto){events.push_back("U"+std::to_string(sid));objects.at(sid)[11]|=4;};
  h.setKind=[&](auto sid,auto kind){events.push_back("K"+std::to_string(sid)+":"+std::to_string(kind));put16(objects.at(sid),12,std::uint16_t(kind));};
  h.paintOwner=[&](auto sid,auto ownerValue){events.push_back("O"+std::to_string(sid)+":"+std::to_string(ownerValue));objects.at(sid)[0x22]=std::uint8_t(ownerValue);};
  h.move=[&](auto sid,float x,float y,auto){events.push_back("M"+std::to_string(sid)+":"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y)));objects.at(sid)[11]&=~4;put(objects.at(sid),14,std::bit_cast<std::uint32_t>(x));put(objects.at(sid),18,std::bit_cast<std::uint32_t>(y));};
  h.gump=[&](auto token)->GumpCreateNode&{events.push_back("G"+std::to_string(token));return labels.at(token-40);};
  h.push=[&](auto token){events.push_back("P"+std::to_string(token));};
  h.attach=[&](auto token,float x,float y,auto p,auto mode){events.push_back("A"+std::to_string(token)+":"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+":"+std::to_string(p)+":"+std::to_string(mode));};
  h.findGump=[&](auto id)->GumpCreateNode*{events.push_back("F"+std::to_string(id));return &labels.at(2+id-7);};
  h.assertion=[&](auto,auto,auto line){events.push_back("!"+std::to_string(line));};
  h.denominator=[&](auto n){events.push_back("D"+std::to_string(n));};
  h.dirty=[&](auto r,auto flags){events.push_back("V"+std::to_string(r.left)+":"+std::to_string(r.top)+":"+std::to_string(r.right)+":"+std::to_string(r.bottom)+":"+std::to_string(flags));};
  PollMetaDisplay(g,h);std::cout<<"Q"<<i<<"\t";
  // 선택한 여섯 객체의 전체 바이트를 출력한다.
  for(auto sid:{10,11,20,21,30,31})hex(objects[sid]);std::cout<<"\t";
  // 네 Gump의 현재 표시 플래그를 출력한다.
  for(auto& label:labels)std::cout<<label.flags<<",";std::cout<<"\t"<<projection.calibrated<<","<<std::bit_cast<std::uint32_t>(projection.referenceHeight)<<","<<std::bit_cast<std::uint32_t>(projection.referenceScale)<<"\t";
  // 호출된 효과의 원본 순서를 출력한다.
  if(events.empty())std::cout<<"-";else for(std::size_t k=0;k<events.size();k++){if(k)std::cout<<";";std::cout<<events[k];}std::cout<<"\n";
 }
}
