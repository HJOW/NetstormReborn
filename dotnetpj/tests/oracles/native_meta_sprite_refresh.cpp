// 실제 cpppj 메타/일반 Sprite 갱신의 영역·Form 순서를 독립 관측한다.
#include "client/NativeMetaSpriteRefresh.h"
#include <array>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>
// 선택한 실제 TYPE 값만 제공하고 다른 Client 장치는 사용하지 않는다.
namespace netstorm::client {
// 실제 Client에서 조회하는 전투 및 참가자 TYPE이다.
std::uint32_t battleType=109,participantType=108;
// 관측용 전투 TYPE을 빌린다.
std::uint32_t& ClientChallengeGlobals::BattleType() { return battleType; }
// 관측용 참가자 TYPE을 빌린다.
std::uint32_t& ClientChallengeGlobals::ParticipantType() { return participantType; }
// 본 관측에서 사용하지 않는 카메라 생성 의존성이다.
MetaProjectionCamera CreateMetaProjectionCamera() { return {}; }
}
// 원본 배열의 WORD와 DWORD만 같은 바이트 순서로 기록한다.
void put16(std::span<std::uint8_t> a,int n,std::uint16_t v){a[n]=std::uint8_t(v);a[n+1]=std::uint8_t(v>>8);}
// DWORD를 하위 바이트부터 기록한다.
void put32(std::span<std::uint8_t> a,int n,std::uint32_t v){
 // 네 바이트를 원본 순서로 기록한다.
 for(int k=0;k<4;k++)a[n+k]=std::uint8_t(v>>(8*k));
}
// 결과 전체 바이트를 비교 가능한 16진수로 출력한다.
void hex(std::span<const std::uint8_t> a){
 // 각 바이트를 두 자리로 보존한다.
 for(auto b:a)std::cout<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(b);std::cout<<std::dec;
}
// 배율·타입·signed 경계·권한과 두 가상 경로를 독립적으로 재생한다.
int main(){
 using namespace netstorm::client;
 // 모든 입력 조합을 독립적으로 초기화해 관측한다.
 for(int i=0;i<1920;i++){
  int mode=i%2,typeIndex=(i/2)%3,scaleIndex=(i/6)%5,rectIndex=(i/30)%4;
  bool checking=(i/120)%2,dead=(i/240)%2,metamap=(i/480)%2,boss=(i/960)%2;
  // 배율, 전투·참가자·기타 TYPE과 signed 좌표 경계 조합이다.
  constexpr std::array<std::uint32_t,5> scales{0,0x10000,0x20000,0x17fff,0x3fffffff};
  constexpr std::array<std::uint8_t,3> types{109,108,70};
  constexpr std::array<ScreenRect,4> rectangles{{{10,20,100,80},{-20,-5,20,11},{2147483600,20,2147483640,80},{-2147483640,-100,2147483600,100}}};
  std::array<std::uint8_t,50> obj;obj.fill(0xa5);obj[10]=types[typeIndex];obj[11]=dead?2:0;put16(obj,6,2);put16(obj,8,std::uint16_t(scales[scaleIndex]));put32(obj,0x1a,scales[scaleIndex]>>16);
  std::array<std::array<std::uint8_t,50>,6> forms{};
  // 표시 대상과 제외 대상 Form을 연결한다.
  for(int id=2;id<=5;id++){put16(forms[id],4,id==5?0:id+1);forms[id][10]=std::array<std::uint8_t,4>{2,52,75,9}[id-2];put32(forms[id],0x12,id==2?11:id==5?33:id);}
  ClientChallengeGlobals challenge;std::uint32_t excluded=(i/15)%2?2:7,processEnd=70;
  netstorm::o::RawCheckingFlag check(checking);NativeMetaSpriteRefreshGlobals globals{challenge,excluded,processEnd,check,metamap,boss};
  std::vector<std::string> events;NativeMetaSpriteRefreshHooks hooks;
  hooks.bounds=[&](auto){events.push_back("B");return rectangles[rectIndex];};
  hooks.dirty=[&](auto r){events.push_back("D"+std::to_string(r.left)+","+std::to_string(r.top)+","+std::to_string(r.right)+","+std::to_string(r.bottom));};
  hooks.raw=[&](std::uint32_t id)->std::span<const std::uint8_t>{events.push_back("R"+std::to_string(id));return forms.at(id);};
  hooks.redrawGump=[&](std::uint32_t id){events.push_back("G"+std::to_string(id));};
  hooks.assertion=[&](auto,auto,std::uint32_t line){events.push_back("!"+std::to_string(line));};
  if(mode)RefreshNativeSprite(obj,globals,hooks);else RefreshNativeMetaSprite(obj,globals,hooks);
  std::cout<<"R"<<i<<"\t";hex(obj);std::cout<<"\t";
  // 원본 호출 순서도 같은 행에 기록한다.
  for(std::size_t k=0;k<events.size();k++){if(k)std::cout<<";";std::cout<<events[k];}std::cout<<"\n";
 }
}
