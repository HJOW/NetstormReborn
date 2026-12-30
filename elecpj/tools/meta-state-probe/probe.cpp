// 실제 C++ State19 요청·효과·현재 필드 순서를 관측한다.
#include "client/NativeMetaState.h"
#include "client/ClientChallengeGlobals.h"
#include <iostream>
#include <string>
using namespace netstorm;
// 실제 다섯 상태 블록과 장기 전역을 독립 입력으로 제공한다.
void Run(unsigned flag,unsigned server){o::LocalMissionStateBlock old{},phase{},immediate{},current{},next{};current[0]=19;current[16]=flag;current[17]=server;immediate[16]=7;char background[2]{65,66};std::uint32_t cd=8,pending=9,hud=44;bool metamap=false,boss=true,srv=true;o::PlayerWorldState player;player.templateOwner=3;player.playerKnown=1;double deadline=0;client::ClientChallengeGlobals cs;std::string trace;client::NativeMetaStateHooks h;
 h.fortPalette=[&]{trace+="palette;";return std::string("fort.pal");};h.applyPalette=[&](auto p){trace+="apply:"+std::string(p)+";";};h.cleanup=[&](auto n){trace+="cleanup:"+std::to_string(n)+";";};h.checkCd=[&]{trace+="cd;";return 4;};h.initializeRenderer=[&]{trace+="renderer;";};h.request=[&](auto n){trace+="request:"+std::to_string(n)+";";};h.selectCore=[&](auto a,auto b){trace+="core:"+std::to_string(a)+":"+std::to_string(b)+";";};h.currentFortPath=[&]{trace+="path;";return std::string("owner.fort");};h.loadFort=[&](auto owner,auto path){trace+="fort:"+std::to_string(owner)+":"+std::string(path)+";";player.templateOwner=5;};h.loadCore=[&](auto owner,auto mode){trace+="loadcore:"+std::to_string(owner)+":"+std::to_string(mode)+";";};h.hud=[&](auto a,auto b,auto c,auto d){trace+="hud:"+std::to_string(a)+":"+std::to_string(b)+":"+std::to_string(c)+":"+std::to_string(d)+";";};h.wallSeconds=[&]{trace+="wall;";return 100.25;};h.loadNewsTime=[&]{trace+="news;";};h.battleChannel=[&](auto n){trace+="channel:"+std::to_string(n)+";";};h.inputVisible=[&](auto n){trace+="input:"+std::to_string(n)+";";};
 auto result=client::InstallNativeMetaState({{old,phase,immediate,current,next},background,cd,metamap,srv,boss,pending,player,hud,deadline,cs},h);std::cout<<flag<<'\t'<<server<<'\t'<<(result==o::LocalMissionParentResult::Commit?"Commit":"Other")<<'\t'<<trace<<'\t'<<unsigned(background[0])<<','<<unsigned(background[1])<<','<<cd<<','<<metamap<<','<<srv<<','<<boss<<','<<pending<<','<<player.playerKnown<<','<<player.templateOwner<<','<<deadline<<','<<immediate[16]<<','<<current[0]<<'\n';}
// 팔레트와 정리 훅을 걸고 State19 설치를 실행해 결과와 효과 순서를 출력한다.
int main(){Run(1,0);Run(0,0xffffffffU);Run(0,2);}
