// cpppj 전투 옵션의 선택·금지 목록과 선택된 음향의 전후 BYTE를 독립 관측한다.
#include "o/RawBattleOptionMutation.h"
#include <array>
#include <cstdint>
#include <cstdio>
#include <stdexcept>
#include <string>
#include <string_view>
using namespace netstorm::o; // 실제 전투 옵션 구현의 관측 함수들을 사용한다.
// 하나의 입력마다 별도87BYTE 물리와 음향 장치를 사용한다.
static void Observe(std::string_view mode,int index,int value){
 std::array<std::uint8_t,87> options{};int sounds=0;std::string result="ok";
 if(mode=="cycle" || mode=="cycleThrow")options[index]=static_cast<std::uint8_t>(value);
 if(mode=="addDup" || mode=="addHigh" || mode=="remove" || mode=="removeMutate" || mode=="removeThrow" || mode=="contains") {options[0x16]=3;options[0x17]=4;options[0x18]=5;options[0x19]=6;}
 if(mode=="full"){options[0x16]=40;for(int i=0;i<40;++i)options[0x17+i]=static_cast<std::uint8_t>(i);} // 금지 목록의 각 칸을 상한까지 채운다.
 const auto sound=[&]{++sounds;if(mode=="cycleThrow" || mode=="addThrow" || mode=="removeThrow")throw std::runtime_error("sound failure");if(mode=="removeMutate")options[0x16]=9;};
 try {
  if(mode=="cycle" || mode=="cycleThrow")CycleBattleOption(options,index,sound);
  else if(mode=="set")SetBattleOptionChoice(options,index,value);
  else if(mode=="contains")result+="="+std::to_string(BattleTypeExcluded(options,value));
  else if(mode=="remove" || mode=="removeMutate" || mode=="removeThrow")result+="="+std::to_string(RemoveBattleExcludedType(options,value,sound));
  else result+="="+std::to_string(AddBattleExcludedType(options,value,sound));
 }catch(const std::exception& e){result="error:"+std::string(e.what());}
 constexpr char digits[]="0123456789abcdef";std::string hex;for(auto byte:options){hex+=digits[byte>>4];hex+=digits[byte&15];} // 각 BYTE를 두 자리 16진수로 기록한다.
 std::printf("%.*s\t%d\t%d\t%s\t%d\t%s\n",static_cast<int>(mode.size()),mode.data(),index,value,result.c_str(),sounds,hex.c_str());
}
// 모든22행의 경계와 중복·상한·음향 실패 전후를 별도 입력으로 수집한다.
int main(){for(int i=0;i<22;++i){const auto max=MaximumBattleOptionChoice(i);Observe("cycle",i,0);Observe("cycle",i,max);Observe("cycle",i,255);Observe("set",i,max);Observe("set",i,max+1);Observe("set",i,-1);} // 모든 옵션의 선택 경계를 차례로 관측한다.
 Observe("cycleThrow",0,4);Observe("add",0,7);Observe("addDup",0,5);Observe("addHigh",0,261);Observe("addThrow",0,7);Observe("full",0,255);Observe("remove",0,5);Observe("remove",0,9);Observe("removeMutate",0,5);Observe("removeThrow",0,5);Observe("contains",0,5);Observe("contains",0,261);
}
