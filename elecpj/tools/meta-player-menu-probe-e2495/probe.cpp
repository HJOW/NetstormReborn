// 실제 cpppj 참가자 메뉴 분기와 신뢰도를 독립 관측한다.
#include "client/NativeMetaPlayerMenu.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <string>

// 현재 참가자 CS의 비정렬 DWORD를 쓴다.
void put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value){for(std::size_t i=0;i<4;++i)bytes[at+i]=static_cast<std::uint8_t>(value>>(i*8));} // 낮은 BYTE부터 기록한다.
// 자기·타인·subscriber 0의 메뉴 효과와 신뢰도를 출력한다.
int main(){
 using namespace netstorm::client;
 for(std::uint32_t scenario=0;scenario<3;++scenario){ // 각각 별도 실제 CS와 장치를 사용한다.
  std::array<std::uint8_t,460> record{};put(record,4,scenario==2?0:7);put(record,0xa4,scenario==0?2:0);put(record,0xb8,33);record[0x26]='A';record[0x54]=4;record[0x56]=3;std::string trace;
  // 참가자 메뉴를 열어 항목 호출 추적과 신뢰도 판정을 시나리오별로 출력한다.
  NativeMetaPlayerMenuHooks h;h.subscriber=[&]{return scenario==1?9U:scenario==2?0U:7U;};h.root=[]{return 12U;};h.command=[](auto key){return key;};h.translate=[](auto text){return std::string(text);};h.beginFancy=[&]{trace+="begin;";};h.title=[&](std::string_view text){std::string value(text);for(char& c:value)if(c=='\n')c='|';trace+="title:"+value+";";};
  h.item=[&](auto text,auto command,auto parameter){trace+="item:"+std::string(text)+":"+std::to_string(command)+":"+std::to_string(parameter)+";";};h.attachCurrentObject=[&](auto object,auto x,auto y){trace+="current:"+std::to_string(object)+":"+std::to_string(x)+":"+std::to_string(y)+";";};h.playerMenu=[&](auto id){trace+="player:"+std::to_string(id)+";";return 11U;};h.attachObject=[&](auto menu,auto object,auto x,auto y,auto parent,auto mode){trace+="attach:"+std::to_string(menu)+":"+std::to_string(object)+":"+std::to_string(static_cast<int>(x))+":"+std::to_string(static_cast<int>(y))+":"+std::to_string(parent)+":"+std::to_string(mode)+";";};
  OpenMetaParticipantMenu(record,4,5,h);const bool meta=true;const auto reliability=MetaPlayerReliability(meta,1,[&](auto){return std::span<const std::uint8_t>(record);});std::cout<<scenario<<'\t'<<trace<<'\t'<<reliability<<'\n';
 }
}
