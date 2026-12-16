// 실제 cpppj 전투 메뉴 다섯 분기의 장치 호출을 독립 관측한다.
#include "client/NativeBattleInfoMenus.h"
#include <array>
#include <iostream>
#include <string>
#include <vector>
// 출력 구분자를 침범하지 않도록 줄바꿈을 가시 문자로 변환한다.
std::string clean(std::string_view value){std::string out(value);for(auto& c:out)if(c=='\n')c='|';return out;} // 제목 속 개행만 바꾼다.
// 다섯 시나리오의 실제 메뉴 효과 순서를 별도 행으로 기록한다.
int main(){using namespace netstorm::client;for(int scenario=0;scenario<5;++scenario){ // 각 시나리오는 독립 자료와 장치로 시작한다.
 HudBattleInfoNode node{};node.mode=1;node.settings[1][1]=1;std::array<std::uint8_t,87> options{};options[1]=1;std::vector<netstorm::o::RiftTypeRecord> types(77);types[70].theme=3;types[71].theme=0;types[72].theme=1;types[73].theme=2;types[74].theme=9;types[75].flags2=0x100;std::string trace;NativeBattleInfoMenuHooks h;
 h.beginFancy=[&]{trace+="F;";};h.beginVertical=[&]{trace+="V;";};h.attach=[&]{trace+="A;";};h.title=[&](auto text){trace+="T:"+clean(text)+";";};h.item=[&](auto text,auto command,auto parameter,auto enabled){trace+="I:"+clean(text)+":"+std::to_string(command)+":"+std::to_string(parameter)+":"+std::to_string(enabled)+";";};h.translate=[](auto text){return std::string(text);};h.read=[](auto address){return address==0x5429e0||address==0x5429e4||address==0x542b7c||address==0x542b80?address:0U;};h.take=[]{return 77U;};h.submenu=[&](auto text,auto child){trace+="S:"+clean(text)+":"+std::to_string(child)+";";};
 h.choice=[](auto index,auto value){return BattleOptionMenuText{std::to_string(index)+":"+std::to_string(value),static_cast<std::uint64_t>(index*100+value)};};h.value=[](auto bytes,auto index){return BattleOptionMenuText{"",static_cast<std::uint64_t>(index*100+bytes[index])};};h.typeCount=[&]{return static_cast<int>(types.size());};h.type=[&](auto type)->const netstorm::o::RiftTypeRecord&{return types.at(type);};h.types=[&]{return std::span<const netstorm::o::RiftTypeRecord>(types);};h.globallyExcluded=[](auto type){return type==76;};h.knowledge=[](auto type){KnowledgeRecord result;result.type=type;result.description=std::to_string(type);return result;};h.description=[](auto type){return std::to_string(type);};
 if(scenario==0)BuildBattleSortMenu(node,h);if(scenario==1)BuildBattleOptionsMenu(node,options,h);if(scenario==2)BuildBattleOptionMenu(options,1,h);if(scenario==3)BuildBattleRemoveMenu(73,h);if(scenario==4)BuildBattleExcludeMenu(h);std::cout<<scenario<<'\t'<<trace<<'\n';
 }}
