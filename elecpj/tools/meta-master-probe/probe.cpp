// 실제 C++ 메타 전투 master와 두 단계 번역을 관측한다.
#include "client/NativeMetaConnectedState.h"
#include "client/ClientChallengeGlobals.h"
#include <iostream>
#include <string>
using namespace netstorm::client;
// 비정렬 DWORD를 원래 바이트 순서로 쓴다.
void Put(std::span<std::uint8_t> b,unsigned at,unsigned v){for(unsigned i=0;i<4;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 32비트 값을 리틀 엔디언으로 쓰는 Put 뒤에서, 참가자와 전투 기록을 바꿔 가며 master 판정을 출력한다.
int main(){ClientChallengeGlobals cs;cs.Prepare([]{});auto owner=cs.Participant(2),battle=cs.Battle(1);std::cout<<FindMetaBattleMaster(cs,2)<<'\n';Put(owner,0xa4,1);Put(battle,0x38,3);Put(battle,0x3c,4);cs.Participant(4)[0x64]=4;std::cout<<FindMetaBattleMaster(cs,2)<<'\n';cs.Participant(3)[0x64]=4;std::cout<<FindMetaBattleMaster(cs,2)<<'\n';Put(battle,0x38,0);std::cout<<FindMetaBattleMaster(cs,2)<<'\n';cs.Participant(4)[0x64]=1;std::cout<<FindMetaBattleMaster(cs,2)<<'\n';for(int code=-1;code<=6;++code){std::string calls;auto result=MetaLoginReason(code,[&](auto value){calls+=std::string(value)+";";return "<"+std::string(value)+">";});std::cout<<code<<'\t'<<calls<<'\t'<<result<<'\n';}}
