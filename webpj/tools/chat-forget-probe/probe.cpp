// 실제 C++ 채팅 기록 제거의 전체4800BYTE와 호출을 관측한다.
#include "client/RawChatChannels.h"
#include <array>
#include <iomanip>
#include <iostream>
using namespace netstorm;
// 모든 바이트를 순서대로 출력한다.
void Emit(const std::array<std::uint8_t,4800>& bytes,unsigned effects){std::cout<<effects<<'\t';for(auto b:bytes)std::cout<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(b);std::cout<<std::dec<<'\n';}
// 기록 100칸의 subscriber 값을 채우고 Forget(123)과 Forget(0) 뒤의 결과를 차례로 출력한다.
int main(){std::array<std::uint8_t,4800> data;data.fill(0xa5);auto put=[&](unsigned i,unsigned value){for(unsigned j=0;j<4;++j)data[i*48+44+j]=static_cast<std::uint8_t>(value>>(8*j));};for(unsigned i=0;i<100;++i)put(i,9);for(unsigned i:{0,3,99})put(i,0);for(unsigned i:{1,50})put(i,123);unsigned effects=0;client::RawChatChannels channels(o::OriginalEdition::Patch1078,data,[]{return 123;},[&](auto,auto){++effects;});channels.Forget(123);Emit(data,effects);channels.Forget(0);Emit(data,effects);}
