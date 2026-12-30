// 실제 cpppj BattleInfo 출력과 자식 기하를 독립 관측한다.
#include "client/HudNsInfoMeta.h"
#include "client/RawCursorPosition.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

// 관측하지 않는 카메라 변환은 호출 시 실패한다.
std::array<std::uint32_t,2> netstorm::client::RawCursorPosition::CameraFromPixels(std::int32_t,std::int32_t){throw std::logic_error("관측기에서 사용하지 않는 카메라");}
// 배치 본문의 비활성과 활성 전투를 각각 현재 CS로 실행한다.
int main(){
 using namespace netstorm::client;
 for(std::uint32_t scenario=0;scenario<2;++scenario){ // 비활성 및 차이가 한 개인 전투 설정을 관측한다.
  ClientChallengeGlobals cs;cs.Prepare([]{});ClientNsInfoGlobals info{};bool meta=true;std::uint32_t known=1,owner=1;HudBattleInfoNode panel{};panel.title=1;panel.summary=2;panel.body=3;panel.battle=scenario;panel.mode=1;panel.baseWidth=100;panel.baseHeight=80;
  auto record=cs.Battle(1);record[0]=1;auto options=record.subspan(0x59);PrepareMetaBattleSettings(panel,0);
  for(std::size_t i=1;i<22;++i) options[i]=static_cast<std::uint8_t>(panel.settings[i][0]); // 기본 선택과 같은 값은 변경 목록에 나타나지 않는다.
  options[1]=0;options[0x16]=1;options[0x17]=5;
  std::array<GumpCreateNode,3> nodes{};nodes[0].baseHeight=0;nodes[1].baseHeight=4;nodes[2].baseHeight=8;for(auto& node:nodes)node.scale=1; // 실제 세 자식의 현재 기하다.
  std::array<std::uint32_t,3> flags{0x18,0,0x18};std::string trace;
  HudNsInfoMetaHooks h;h.battle=[&](auto)->HudBattleInfoNode&{return panel;};h.node=[&](auto token)->GumpCreateNode&{return nodes.at(token-1);};h.textFlags=[&](auto token)->std::uint32_t&{return flags.at(token-1);};
  h.push=[&](auto token){trace+="p"+std::to_string(token)+";";};h.replace=[&](auto token,auto){trace+="r"+std::to_string(token)+";";};h.scrollable=[&](auto token,auto value){trace+="s"+std::to_string(token)+":"+std::to_string(value)+";";};h.slider=[&](auto token,auto value){trace+="l"+std::to_string(token)+":"+std::to_string(value)+";";};
  // 패널 배치 결과의 줄바꿈을 '|'로 바꿔 파싱 호출 추적에 남긴다.
  h.parse=[&](auto token,std::string_view text){std::string out(text);for(char& c:out)if(c=='\n')c='|';trace+="t"+std::to_string(token)+":"+out+";";};h.translate=[](auto text){return std::string(text);};h.description=[](auto type){return "U"+std::to_string(type);};h.requestTop=[&](auto token){trace+="q"+std::to_string(token)+";";};
  h.attach=[&](auto token,auto x,auto y,auto parent,auto){nodes.at(token-1).y=y;trace+="a"+std::to_string(token)+":"+std::to_string(static_cast<int>(x))+":"+std::to_string(static_cast<int>(y))+":"+std::to_string(parent)+";";};
  LayoutMetaBattleInfo(9,{cs,info,meta,known,owner},h);std::cout<<scenario<<'\t'<<trace<<'\t'<<flags[0]<<':'<<flags[2]<<':'<<unsigned(panel.bytes[0])<<'\t';
  for(std::size_t i=0;i<3;++i){if(i)std::cout<<',';const auto& node=nodes[i];std::cout<<static_cast<int>(node.baseWidth)<<':'<<static_cast<int>(node.baseHeight)<<':'<<static_cast<int>(node.y);} // 세 현재 자식의 기하를 기록한다.
  std::cout<<'\n';
 }
}
