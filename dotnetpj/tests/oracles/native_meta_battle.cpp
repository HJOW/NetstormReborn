// 실제 cpppj 전투 섬 갱신만 독립 입력과 원본 비트로 관측한다.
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
// 불필요한 Client 생명주기는 제외하고 선택된 실제 물리와 FTOL 경계만 제공한다.
namespace netstorm::client {
// 독립 입력의 실제 전투 레코드다.
std::array<std::uint8_t,292> battle{};
// 독립 입력의 현재 투영 전역이다.
MetaProjectionState actualProjection{};
// 선택한 입력의 같은 전투 바이트를 제공한다.
std::span<std::uint8_t> ClientChallengeGlobals::Battle(std::uint32_t) { return battle; }
// 선택한 입력의 같은 투영 상태를 제공한다.
MetaProjectionState& ClientChallengeGlobals::Projection() { return actualProjection; }
// 이번 단일 전투 실행이 참가자 조회를 잘못 호출하면 실패한다.
std::span<std::uint8_t> ClientChallengeGlobals::Participant(std::uint32_t) { throw std::logic_error("검사 범위 밖 Participant"); }
// 이번 단일 전투 실행이 배열 해제를 잘못 호출하면 실패한다.
void ClientChallengeGlobals::ClearArray(std::span<std::uint8_t>) { throw std::logic_error("검사 범위 밖 ClearArray"); }
// 원본 FTOL 결과의 하위 DWORD를 제공한다.
std::int32_t CameraFtolLow(double x) {
 if (!std::isfinite(x)||x < -9223372036854775808.0||x >= 9223372036854775808.0) return 0;
 return std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(static_cast<std::int64_t>(x)));
}
}
namespace netstorm::o { // 이번 입력이 선택하지 않는 존 정리 경계를 표시한다.
// 단일 전투 실행이 존 정리를 잘못 호출하면 실패한다.
void ClearMetaZoneMarker(std::span<std::uint8_t>,std::uint32_t,const MetaZoneMarkerHooks&) { throw std::logic_error("검사 범위 밖 Zone"); }
}
// 같은 배열의 비정렬 원문 DWORD를 기록한다.
void put(std::span<std::uint8_t> b, std::size_t at, std::uint32_t value) {
 // 낮은 바이트부터 네 바이트를 쓴다.
 for(int k=0;k<4;k++) b[at+k]=static_cast<std::uint8_t>(value>>(8*k));
}
// 모든 배열을 원래 바이트 순서 그대로 출력한다.
void hex(std::span<const std::uint8_t> b) {
 // 각 바이트를 고정 두 자리로 출력한다.
 for(auto v:b) std::cout<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(v); std::cout<<std::dec;
}
// 선택된 256개 독립 전투 기록과 현재 객체를 실제 cpppj 본체에 전달한다.
int main() {
 using namespace netstorm::client;
 // 각 입력마다 별도의 실제 전투와 대상 객체를 준비한다.
 for (int i=0;i<256;i++) {
  battle.fill(0xa5); std::array<std::uint8_t,50> raw; raw.fill(0xa5);
  battle[0]=(i%4)==0?0:1; put(battle,0x20,50); put(battle,0x10,std::bit_cast<std::uint32_t>(float(i%31-15)*.5f));put(battle,0x14,std::bit_cast<std::uint32_t>(float(i%27-13)*.25f));
  raw[0x28]=(i%4)==1?8:0;raw[0x0b]=(i%4)==2?4:0;
  RawCameraViewState renderer{};renderer.pixels={i%11-5,i%13-6}; renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.f),std::bit_cast<std::uint32_t>(11.f)};
  ScreenRect rect{0,0,640,480};int width=1024,height=768;MetaProjectionView view{renderer,rect,width,height};
  ClientChallengeGlobals challenge; actualProjection=MetaProjectionState{};actualProjection.camera.height=float(i%21-10)*.25f;
  std::uint32_t known=1,owner=0,metadata=0,screen=i%2?16:0,capacity=100,parent=0,own=0,normal=0,notice=0,color=0;
  NativeMetaDisplayGlobals g{challenge,known,owner,metadata,screen,capacity,parent,own,normal,notice,color,view};
  std::vector<std::string> events; NativeMetaDisplayHooks hooks;
  hooks.raw=[&](std::uint32_t sid)->std::span<std::uint8_t>{events.push_back("R"+std::to_string(sid));return raw;};
  hooks.unpop=[&](std::uint32_t sid,std::uint32_t){events.push_back("U"+std::to_string(sid));};
  hooks.setKind=[&](std::uint32_t sid,std::uint32_t kind){events.push_back("K"+std::to_string(sid));raw[12]=std::uint8_t(kind);raw[13]=std::uint8_t(kind>>8);};
  hooks.move=[&](std::uint32_t sid,float x,float y,std::uint32_t){events.push_back("M"+std::to_string(sid)+","+std::to_string(std::bit_cast<std::uint32_t>(x))+","+std::to_string(std::bit_cast<std::uint32_t>(y)));};
  UpdateMetaBattle(i%10,g,hooks); std::cout<<"B"<<i<<"\t";hex(raw);std::cout<<"\t";hex(battle);std::cout<<"\t";
  if(events.empty()) std::cout<<"-";else {
   // 실제 호출을 발생 순서대로 기록한다.
   for(std::size_t k=0;k<events.size();k++){if(k)std::cout<<";";std::cout<<events[k];}
  } std::cout<<"\n";
 }
}
