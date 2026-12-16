// 실제 cpppj NSInfo 목록 정렬과 출력 효과를 독립 관측한다.
#include "client/HudNsInfoMeta.h"
#include "client/RawCursorPosition.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

// 관측기가 사용하지 않는 카메라가 호출되면 즉시 실패한다.
std::array<std::uint32_t,2> netstorm::client::RawCursorPosition::CameraFromPixels(std::int32_t, std::int32_t) { throw std::logic_error("관측기에서 사용하지 않는 카메라"); }
// 두 레벨 비교와 동률 기술 순서를 다른 현재 CS에서 각각 관측한다.
int main() {
 using namespace netstorm::client;
 for (std::uint32_t scenario=0;scenario<3;++scenario) { // 미활성 관문과 활성 두 정렬을 구별한다.
  ClientChallengeGlobals challenge;challenge.Prepare([]{});ClientNsInfoGlobals info{};info.rosterOrder[0]=99;bool meta=scenario!=0;std::uint32_t known=1,owner=7;
  for (auto pair : {std::array<std::uint32_t,4>{2,3,78,7},std::array<std::uint32_t,4>{4,scenario==2?3U:1U,79,8}}) { // 각 참가자의 실제 기록에 이름과 표시 필드를 쓴다.
   auto record=challenge.Participant(pair[0]);record[0x64]=1;record[0x58]=static_cast<std::uint8_t>(pair[1]);record[0x54]=static_cast<std::uint8_t>(pair[0]);record[0x26]=static_cast<std::uint8_t>(64+pair[0]);record[0xb2]=static_cast<std::uint8_t>(pair[2]);record[0xb8]=static_cast<std::uint8_t>(pair[3]);
  }
  HudNsInfoNode node{};node.roster=12;HudNsInfoMetaHooks h;std::string trace;
  h.root=[&](auto)->HudNsInfoNode& {return node;};h.read=[](auto address){return address==0x5c78d0?5U:address==0x59afd8?6U:1U;};h.replace=[&](auto,std::string_view){trace+="replace;";};h.wrap=[&](auto,auto){trace+="wrap;";};h.weight=[](auto bytes){return bytes[0];};h.objectOwner=[](auto id){return id;};
  h.append=[&](auto,std::string_view text,const auto& context,auto row){std::string value(text);if (!value.empty() && value.back()=='\n')value.pop_back();trace+=std::to_string(row)+":"+value+":"+std::to_string(context[2])+";";};
  RefreshNsInfoRoster(1,{challenge,info,meta,known,owner},h);std::cout << scenario << '\t' << trace << '\t';
  for (std::size_t i=0;i<info.rosterOrder.size();++i) {if (i) std::cout << ',';std::cout << info.rosterOrder[i];} // 전체 정렬표와 0번 보존을 기록한다.
  std::cout << '\n';
 }
}
