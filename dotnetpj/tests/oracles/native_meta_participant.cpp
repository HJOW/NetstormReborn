// 실제 cpppj 참가자 갱신을 독립 상태와 호출 순서로 관측한다.
#include "client/NativeMetaDisplay.h"
#include <array>
#include <bit>
#include <cmath>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>
// 이번 검사에 필요한 참가자 물리와 투영·FTOL만 제공한다.
namespace netstorm::client {
// 현재 입력의 참가자 원본 기록이다.
std::array<std::uint8_t,460> participant{};
// 현재 입력의 장기 투영 상태다.
MetaProjectionState actualProjection{};
// 같은 참가자 기록 물리를 제공한다.
std::span<std::uint8_t> ClientChallengeGlobals::Participant(std::uint32_t) { return participant; }
// 같은 장기 투영 상태를 제공한다.
MetaProjectionState& ClientChallengeGlobals::Projection() { return actualProjection; }
// 이번 실행이 다른 전투 경로를 사용하면 실패한다.
std::span<std::uint8_t> ClientChallengeGlobals::Battle(std::uint32_t) { throw std::logic_error("검사 범위 밖 Battle"); }
// 이번 실행이 배열 반납 경로를 사용하면 실패한다.
void ClientChallengeGlobals::ClearArray(std::span<std::uint8_t>) { throw std::logic_error("검사 범위 밖 ClearArray"); }
// 원본 FTOL 결과의 하위 DWORD를 제공한다.
std::int32_t CameraFtolLow(double x) { if (!std::isfinite(x)||x < -9223372036854775808.0||x >= 9223372036854775808.0) return 0; return std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(static_cast<std::int64_t>(x))); }
}
namespace netstorm::o { // 이번 입력이 선택하지 않는 존 정리 경계다.
// 참가자 갱신이 존 정리를 잘못 호출하면 실패한다.
void ClearMetaZoneMarker(std::span<std::uint8_t>,std::uint32_t,const MetaZoneMarkerHooks&) { throw std::logic_error("검사 범위 밖 Zone"); }
}
// 현재 비정렬 원문 DWORD만 저장한다.
void put(std::span<std::uint8_t> b,std::size_t at,std::uint32_t n) {
 // 낮은 자리부터 네 바이트를 저장한다.
 for(int j=0;j<4;j++) b[at+j]=static_cast<std::uint8_t>(n>>(8*j));
}
// 원본 배열을 낮은 바이트부터 16진 출력한다.
void hex(std::span<const std::uint8_t> b) {
 // 원본 순서의 각 바이트를 두 자리로 출력한다.
 for(auto v:b) std::cout<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(v);std::cout<<std::dec;
}
// 서로 다른 관문·마스크·자리·문맥의 현재 바이트와 모든 선택 효과를 기록한다.
int main() {
 using namespace netstorm::client;
 // 각 입력은 별도의 현재 객체와 화면 노드로 실행한다.
 for(int i=0;i<1728;i++) {
  const int gate=i%6, mask=(i/6)%8, seat=(i/48)%9, style=(i/432)%4;
  participant.fill(0);std::array<std::uint8_t,50> raw{};GumpCreateNode label;
  label.flags=0x80;label.serial=77;label.x=3.5f;label.y=-2.5f;label.baseWidth=21;label.baseHeight=11;label.textContext.fill(0xa5a5a5a5);
  std::uint32_t flags=gate==1?0:1; if(style==1) flags|=0x1000; if(style==2) flags|=0x100; if(style==3) flags|=4;
  put(participant,0x64,flags);put(participant,0xb8,gate==2?0:50);put(participant,0x9c,std::bit_cast<std::uint32_t>(float(i%13-6)*.5f));put(participant,0xa0,std::bit_cast<std::uint32_t>(float(i%11-5)*.25f));
  put(participant,0xa4,seat==8?0:1);put(participant,0xa8,seat);put(participant,0xc4,27);put(participant,0xc8,19);put(participant,0xd0,77);put(participant,0xd4,72);
  const char name[]="Oracle";
  // NUL을 포함한 현재 참가자 이름만 기록한다.
  for(int j=0;j<7;j++)participant[0xd8+j]=name[j];
  raw[0x0b]=gate==3?1:(i/48)%2?4:0;raw[0x28]=gate==4?8:0;raw[0x22]=(i/96)%2?7:3;
  RawCameraViewState renderer{};renderer.pixels={i%11-5,i%13-6};renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.f),std::bit_cast<std::uint32_t>(11.f)};
  ScreenRect rect{0,0,640,480};int width=1024,height=768;MetaProjectionView view{renderer,rect,width,height};
  ClientChallengeGlobals challenge;actualProjection=MetaProjectionState{};actualProjection.camera.height=float(i%9-4)*.25f;
  std::uint32_t known=gate==0?0:1,owner=7,metadata=(i/192)%2,screen=i%2?16:0,capacity=100,parent=88,own=5,normal=7,notice=1,color=42;
  NativeMetaDisplayGlobals g{challenge,known,owner,metadata,screen,capacity,parent,own,normal,notice,color,view};
  std::vector<std::string> events;NativeMetaDisplayHooks h;
  h.raw=[&](std::uint32_t sid)->std::span<std::uint8_t>{events.push_back("R"+std::to_string(sid));return raw;};
  h.unpop=[&](std::uint32_t sid,std::uint32_t){events.push_back("U"+std::to_string(sid));};
  h.setKind=[&](std::uint32_t sid,std::uint32_t kind){events.push_back("K"+std::to_string(sid));raw[12]=std::uint8_t(kind);raw[13]=std::uint8_t(kind>>8);};
  h.assertion=[&](auto expression,auto,std::uint32_t line){events.push_back("!"+std::to_string(line)+":"+std::string(expression));};
  h.paintOwner=[&](std::uint32_t sid,std::uint32_t n){events.push_back("O"+std::to_string(sid)+":"+std::to_string(n));raw[0x22]=std::uint8_t(n);};
  h.move=[&](std::uint32_t sid,float x,float y,std::uint32_t){events.push_back("M"+std::to_string(sid)+":"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y)));};
  h.gump=[&](std::uint32_t id)->GumpCreateNode& {events.push_back("G"+std::to_string(id));return label;};
  h.push=[&](std::uint32_t id){events.push_back("P"+std::to_string(id));};
  h.replaceText=[&](std::uint32_t id,auto,std::uint32_t){events.push_back("T"+std::to_string(id));};
  h.appendText=[&](std::uint32_t id,auto text,const auto&,std::int32_t,std::uint32_t){events.push_back("A"+std::to_string(id)+":"+std::string(text));};
  h.parseName=[&](std::uint32_t id,auto text){events.push_back("N"+std::to_string(id)+":"+std::string(text));};
  h.fit=[&](std::uint32_t id,std::int32_t,std::int32_t){events.push_back("F"+std::to_string(id));};
  h.scroll=[&](std::uint32_t id,std::int32_t){events.push_back("S"+std::to_string(id));};
  h.translate=[&](auto text){events.push_back("L");return std::string(text=="BATTLEMASTER\n"?"BM":text);};
  h.attach=[&](std::uint32_t id,float x,float y,std::uint32_t p,std::uint32_t m){events.push_back("V"+std::to_string(id)+":"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+":"+std::to_string(p)+":"+std::to_string(m));};
  UpdateMetaParticipant(2,std::uint8_t(mask),g,h);std::cout<<"P"<<i<<"\t";hex(raw);std::cout<<"\t";hex(participant);std::cout<<"\t"<<label.flags;
  // 글자 문맥을 원본 순서대로 출력한다.
  for(auto n:label.textContext)std::cout<<","<<n;
  std::cout<<"\t";if(events.empty())std::cout<<"-";else {
   // 실제 효과를 선택된 호출 순서로 출력한다.
   for(std::size_t k=0;k<events.size();k++){if(k)std::cout<<";";std::cout<<events[k];}
  }std::cout<<"\n";
 }
}
