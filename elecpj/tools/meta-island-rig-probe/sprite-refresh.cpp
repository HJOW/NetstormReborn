// 실제 cpppj 메타 그림 갱신의 크기·Form 순서·일반 Sprite 쓰기를 관측한다.
#include "client/NativeMetaSpriteRefresh.h"
#include <array>
#include <iostream>
#include <string>
#include <vector>
using namespace netstorm::client;

// 지정 원문 폭만 낮은 바이트부터 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,std::size_t width=4){for(std::size_t i=0;i<width;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i));}

// 서로 다른 배율·종류·진단과 동일한 Form 체인을 실제 제품 함수에 전달한다.
int main(){ClientChallengeGlobals challenge;std::uint32_t excluded=4,end=40,checking=1;bool metamap=false,boss=false;
 NativeMetaSpriteRefreshGlobals globals{challenge,excluded,end,checking,metamap,boss};
 for(int scenario=0;scenario<6;++scenario){ // 각 사례는 독립된 객체와 동일 Form 물리를 사용한다.
  std::array<std::uint8_t,50> object{},a{},b{},c{};object[10]=scenario==1?109:scenario==2?107:108;object[11]=scenario==4?2:0;Put(object,6,1,2);Put(object,8,scenario==0?0:0x8000,2);Put(object,0x1a,scenario==0?0:scenario==3?0x3fff:1);Put(a,4,2,2);a[10]=3;Put(a,0x12,17);Put(b,4,3,2);b[10]=20;Put(b,0x12,18);c[10]=4;Put(c,0x12,19);
  std::string trace;NativeMetaSpriteRefreshHooks hooks;hooks.bounds=[&](auto){trace+="bounds;";return ScreenRect{-41,-20,81,60};};hooks.dirty=[&](auto r){trace+="dirty:"+std::to_string(r.left)+","+std::to_string(r.top)+","+std::to_string(r.right)+","+std::to_string(r.bottom)+";";};hooks.raw=[&](auto id)->std::span<const std::uint8_t>{trace+="raw:"+std::to_string(id)+";";return id==1?std::span(a):id==2?std::span(b):std::span(c);};hooks.redrawGump=[&](auto id){trace+="redraw:"+std::to_string(id)+";";};hooks.assertion=[&](auto,auto,auto line){trace+="assert:"+std::to_string(line)+";";};
  if(scenario==5)RefreshNativeSprite(object,globals,hooks);else RefreshNativeMetaSprite(object,globals,hooks);
  std::cout<<scenario<<'\t'<<trace<<'\t'<<unsigned(object[0x23])<<'\n';
 }
}
