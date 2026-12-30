// 실제 cpppj PlayerInfo 배치의 빈 슬롯·마스터·다른 참가자를 독립 관측한다.
#include "client/HudNsInfoMeta.h"
#include "client/RawCursorPosition.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

// 관측하지 않는 카메라 변환은 호출 시 실패한다.
std::array<std::uint32_t,2> netstorm::client::RawCursorPosition::CameraFromPixels(std::int32_t,std::int32_t){throw std::logic_error("관측기에서 사용하지 않는 카메라");}
// 실제 CS의 비정렬 DWORD를 낮은 바이트부터 쓴다.
void put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value){for(std::size_t i=0;i<4;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(i*8));} // 각 바이트를 원래 순서로 저장한다.
// 세 참가자 상태의 실제 출력과 네 자식 기하를 기록한다.
int main(){
 using namespace netstorm::client;
 for(std::uint32_t scenario=0;scenario<3;++scenario){ // 빈 슬롯·준비 마스터·다른 참가자를 각각 비교한다.
  ClientChallengeGlobals cs;cs.Prepare([]{});ClientNsInfoGlobals info{};bool meta=true;std::uint32_t known=1,owner=1;auto own=cs.Participant(1);put(own,0x64,4|2|0x2000);put(own,0xa4,1);own[0x26]='A';put(cs.Battle(1),0x38,1);
  auto other=cs.Participant(2);put(other,0x64,2|0x2000|0x800);put(other,0xa4,1);other[0x26]='B';
  HudPlayerInfoNode panel{};panel.text=1;panel.button=2;panel.start=3;panel.master=4;panel.player=scenario==0?0:scenario==1?1:2;panel.baseWidth=100;panel.scale=1;
  GumpCreateNode text{},start{},master{};HudPlayerButtonNode button{};text.baseHeight=10;text.scale=1;text.flags=1;text.textContext[0]=7;button.baseHeight=8;button.baseWidth=10;button.scale=1;button.flags=1;start.baseHeight=4;start.baseWidth=20;start.scale=1;start.flags=1;master.baseHeight=3;master.baseWidth=15;master.scale=1;master.flags=1;
  auto node=[&](std::uint32_t token)->GumpCreateNode&{if(token==9)return panel;if(token==1)return text;if(token==2)return button;if(token==3)return start;return master;};std::uint32_t flags{};std::string trace;
  HudNsInfoMetaHooks h;h.player=[&](auto)->HudPlayerInfoNode&{return panel;};h.node=node;h.textFlags=[&](auto)->std::uint32_t&{return flags;};h.readyButton=[&](auto)->HudPlayerButtonNode&{return button;};h.read=[](auto){return 9U;};
  // 배치 결과의 호출 추적과 네 단추의 크기·플래그를 시나리오별로 출력한다.
  h.push=[&](auto token){trace+="p"+std::to_string(token)+";";};h.replace=[&](auto token,auto){trace+="r"+std::to_string(token)+";";};h.append=[&](auto token,std::string_view textValue,const auto& context,auto metadata){std::string value(textValue);for(char& c:value)if(c=='\n')c='|';trace+="n"+std::to_string(token)+":"+value+":"+std::to_string(context[2])+":"+std::to_string(metadata)+";";};
  h.enabled=[&](auto token,bool value){trace+="e"+std::to_string(token)+":"+std::to_string(value)+";";};h.value=[&](auto token,auto value){trace+="v"+std::to_string(token)+":"+std::to_string(value)+";";};h.parse=[&](auto token,std::string_view textValue){trace+="t"+std::to_string(token)+":"+std::string(textValue)+";";};h.rankPicture=[](auto){return std::string("rank");};h.appendDefault=[&](auto token,auto){trace+="d"+std::to_string(token)+";";};h.requestTop=[&](auto token){trace+="q"+std::to_string(token)+";";};h.fitContent=[&](auto token){trace+="f"+std::to_string(token)+";";};
  h.attach=[&](auto token,auto x,auto y,auto,auto){trace+="a"+std::to_string(token)+":"+std::to_string(static_cast<int>(x))+":"+std::to_string(static_cast<int>(y))+";";};
  LayoutMetaPlayerInfo(9,{cs,info,meta,known,owner},h);std::cout<<scenario<<'\t'<<trace<<'\t'<<flags<<':'<<button.entry<<':'<<button.untouchedC0<<':'<<static_cast<int>(panel.baseHeight)<<':'<<text.textContext[0]<<'\t';
  for(std::uint32_t token=1;token<=4;++token){if(token>1)std::cout<<',';auto& value=node(token);std::cout<<static_cast<int>(value.baseWidth)<<':'<<static_cast<int>(value.baseHeight)<<':'<<(value.flags&1);} // 각 실제 자식의 폭·높이·표시를 기록한다.
  std::cout<<'\n';
 }
}
