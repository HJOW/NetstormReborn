// 실제 C++ BattleInfo 입력의 결과와 효과를 관측한다.
#include "client/NativeBattleInfoInput.h"
#include "client/RawCursorPosition.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

// 관측기가 사용하지 않는 카메라가 호출되면 즉시 실패한다.
std::array<std::uint32_t,2> netstorm::client::RawCursorPosition::CameraFromPixels(std::int32_t, std::int32_t) { throw std::logic_error("관측기에서 사용하지 않는 카메라"); }
// 서로 다른 실제 입력에서 노드와 전투 물리를 초기화하고 결과를 기록한다.
int main() {
 using namespace netstorm::client;
 for (std::uint32_t scenario=0; scenario<9; ++scenario) { // 메뉴·순환·직접 설정·추가·제거·권한·관문을 각각 관측한다.
  HudBattleInfoNode node{}; node.battle=1; node.title=9; node.changed=scenario==6?0:1; node.mode=2; node.x=3; node.y=4;
  std::array<std::uint8_t,0x59+87> battle{}; battle[0]=scenario==7?0:1;
  std::string trace; const auto add=[&](const std::string& value) { if (!trace.empty()) trace+=';'; trace+=value; };
  NativeBattleInfoInputHooks h; h.metamap=[] { return 1U; }; h.battle=[&](auto) { return std::span<std::uint8_t>(battle); };
  h.command=[](auto address) { switch(address) { case 0x54278c:return 1U;case 0x542b80:return 2U;case 0x542b7c:return 3U;case 0x5429e0:return 4U;default:return 5U; } }; h.serial=[](auto) { return 19U; };
  h.guySound=[&] { add("sound"); };h.push=[&](auto) { add("push");node.x=7; };h.attach=[&](auto token,auto x,auto y,auto,auto) { add("attach:"+std::to_string(token)+":"+std::to_string(static_cast<int>(x))+":"+std::to_string(static_cast<int>(y))); };
  h.data=[&](auto id,auto options,auto count) { add("data:"+std::to_string(id)+":"+std::to_string(options.size())+":"+std::to_string(count)); };h.sortMenu=[&](auto&) { add("sort"); };h.optionsMenu=[&](auto&,auto) { add("options"); };h.optionMenu=[&](auto&,auto,auto index) { add("option:"+std::to_string(index)); };h.excludeMenu=[&](auto&,auto) { add("exclude"); };h.removeMenu=[&](auto type) { add("remove:"+std::to_string(type)); };
  const std::array<std::array<std::uint32_t,3>,9> inputs{{{{1,19,24}},{{1,19,1}},{{3,0,65538}},{{4,0,7}},{{5,0,7}},{{2,0,5}},{{4,0,8}},{{1,19,24}},{{1,19,27}}}};
  const auto input=inputs[scenario];const auto result=HandleNativeBattleInfo(2,node,input[0],input[1],input[2],h);
  std::cout << scenario << '\t' << result << '\t' << trace << '\t' << node.mode << '\t';
  for (std::size_t i=0x59;i<battle.size();++i) { if (i!=0x59) std::cout << ',';std::cout << static_cast<unsigned>(battle[i]); } // 같은 87BYTE를 전부 기록한다.
  std::cout << '\n';
 }
}
