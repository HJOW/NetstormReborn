// 실제 cpppj NSInfo 루트 배치의 두 분기를 독립 관측한다.
#include "client/HudNsInfoMeta.h"
#include "client/RawCursorPosition.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

// 관측하지 않는 카메라 변환은 호출되면 실패한다.
std::array<std::uint32_t,2> netstorm::client::RawCursorPosition::CameraFromPixels(std::int32_t, std::int32_t) { throw std::logic_error("관측기에서 사용하지 않는 카메라"); }
// 실제 CS의 비정렬 DWORD를 낮은 바이트부터 쓴다.
void put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for (std::size_t i=0;i<4;++i) bytes[at+i]=static_cast<std::uint8_t>(value>>(i*8)); } // 네 바이트를 순서대로 저장한다.
// 원본 루트와 자식의 초기 기하·CS를 설정하고 같은 가상 효과를 관측한다.
int main() {
 using namespace netstorm::client;
 for(std::uint32_t scenario=0;scenario<2;++scenario) { // 대기실과 마스터가 있는 전투를 각각 실행한다.
  ClientChallengeGlobals cs;cs.Prepare([]{});ClientNsInfoGlobals info{};bool meta=false;std::uint32_t known=1,owner=1;auto own=cs.Participant(1);
  if(scenario) {put(own,0xa4,1);put(own,0x64,4);put(cs.Participant(2),0x64,4);put(cs.Battle(1),0x38,2);put(cs.Battle(1),0x3c,3);}
  HudNsInfoNode root{};root.baseWidth=100;root.baseHeight=80;root.background=1;root.title=2;root.upperDivider=3;root.roster=4;root.lowerDivider=5;root.battle=6;
  std::array<GumpCreateNode,6> plain{};std::array<HudPlayerInfoNode,8> players{};HudBattleInfoNode battle{};std::string trace;
  for(std::uint32_t i=0;i<8;++i) {root.players[i]=7+i;players[i].baseHeight=6;players[i].scale=1;players[i].flags=1;players[i].reserved=5;} // 같은 여덟 파생 노드를 초기화한다.
  for(std::size_t i=0;i<6;++i) {plain[i].scale=1;plain[i].flags=1;plain[i].baseHeight=i==0?80:i==1?10:i==2?2:i==4?4:6;} // 공통 노드의 높이를 설정한다.
  battle.scale=1;battle.flags=1;battle.bytes[0]=1;
  auto node=[&](std::uint32_t token)->GumpCreateNode& {if(token<=5)return plain[token-1];if(token==6)return battle;return players.at(token-7);};
  HudNsInfoMetaHooks h;h.root=[&](auto)->HudNsInfoNode&{return root;};h.node=node;h.player=[&](auto token)->HudPlayerInfoNode&{return players.at(token-7);};h.battle=[&](auto)->HudBattleInfoNode&{return battle;};
  h.push=[&](auto token){trace+="p"+std::to_string(token)+";";};h.replace=[](auto,auto){};h.header=[](auto){return std::string("header");};h.parse=[](auto,auto){};h.fitHeight=[](auto){};
  h.attach=[&](auto token,auto x,auto y,auto parent,auto){node(token).y=y;trace+="a"+std::to_string(token)+":"+std::to_string(static_cast<int>(x))+":"+std::to_string(static_cast<int>(y))+":"+std::to_string(parent)+";";};h.helpText=[](auto,auto){};h.helpWord=[](auto,auto){};h.translate=[](auto text){return std::string(text);};
  LayoutMetaNsInfo(99,{cs,info,meta,known,owner},h);std::cout<<scenario<<'\t'<<trace<<'\t';
  for(std::uint32_t token=1;token<=14;++token) {auto& value=node(token);if(token>1)std::cout<<',';std::cout<<static_cast<int>(value.baseWidth)<<':'<<static_cast<int>(value.baseHeight)<<':'<<(value.flags&1)<<':'<<static_cast<int>(value.y); } // 모든 자식의 크기·표시·Y를 기록한다.
  std::cout<<'\t'<<battle.battle<<':'<<battle.changed<<':'<<unsigned(battle.bytes[0])<<'\t';
  for(std::size_t i=0;i<8;++i) {if(i)std::cout<<',';std::cout<<players[i].player<<':'<<players[i].reserved;} // 전체 참가자 선택 상태를 기록한다.
  std::cout<<'\n';
 }
}
