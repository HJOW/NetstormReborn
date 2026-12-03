// 실제 CPP 이동 receiver를 통해 검증/기존 소속·버전·master와 전체 바이트를 관측한다. 게임/GUI/소켓을 열지 않는다.
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 현재 CPP 실행 입력과 독립 출력만 제공한다.
using namespace netstorm::root; // 실제 owner를 그대로 구성한다.
using namespace netstorm::root::challenge_detail; // 제품의 비정렬 폭/문자열을 사용한다.
// 바이트 전체를 ASCII hex로 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(const auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);return text.str(); }
// 로그 원문도 TSV 열 안에서 손실 없이 보존한다.
std::string HexText(const std::string& text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 같은 owner/프로세스 물리와 진단 출력을 보관한다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::ostringstream log; // 현재 표/설정과 출력이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[](auto,auto&,auto,auto){},.log=[](auto,auto){},.assertion=[this](auto expression,auto,auto line){log<<"assert:"<<line<<':'<<expression<<'\n';}}}; // 생성은 실제 OS 소켓을 열지 않는다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{.log=[this](auto level,auto text){log<<level<<':'<<text;}}}; // 실제 CCh/등록 receiver다.
    std::uint32_t challenge=store.Create(); // 제품 생성자/최초 geometry를 사용한다.
    // 기존 두 전투와 참가자1·master2·참가자3의 독립 기준 입력이다.
    Scene() { Put(store.Bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.InstallPacketObservers();auto player=Player(1);Put(player,0,1);Put(player,4,42);PutText(player,0x26,"Sample");Put(player,0x64,1);Put(player,0xb0,10,2);Put(player,0xb2,71,2);Put(player,0xb4,78,2);
        for(unsigned battle=1;battle<=2;++battle){auto record=Battle(battle);Put(record,0,1);Put(record,4,battle);Put(record,0x18,0xffffffff);Put(record,0x1c,256);Put(record,0x40,3,1);record[0x41]=11;record[0x42]=22;record[0x43]=33;} // 실효 버전과 옵션3BYTE를 독립 입력으로 쓴다.
        for(unsigned member=2;member<=3;++member){auto record=Player(member);Put(record,0,member);Put(record,4,40+member);Put(record,0x64,member==2?5:3);Put(record,0xb2,71,2);Put(record,0xb4,78,2);Put(record,0xa4,1);Put(record,0xa8,member-2);Put(Battle(1),0x20+(member-2)*4,member);} // 기존 두 명의 소속/자리가 일치한다.
    }
    // 공개 실제 CCh 참가자 view다.
    std::span<std::uint8_t> Player(unsigned member) { return store.Bytes(challenge).subspan(0xd78+member*188,188); }
    // 공개 실제 CCh 전투 view다.
    std::span<std::uint8_t> Battle(unsigned battle) { return store.Bytes(challenge).subspan(8+battle*344,344); }
};
// 요청 검증의 모든 거부·빈/기존 전투 이동·scratch 별칭을 독립 CPP 실행으로 관측한다.
void Run(unsigned mode) {
    Scene scene;std::array<std::uint8_t,14> local{};auto input=mode==15?scene.runtime.SharedPacket().first(14):std::span<std::uint8_t>(local);std::fill(input.begin(),input.end(),std::uint8_t{});Header(input,0x1e,14);Put(input,4,0x80000000);Put(input,8,0x3fa00000);Put(input,12,mode==0||mode==10||mode==15?0:1,1);Put(input,13,7,1);auto player=scene.Player(1),battle=scene.Battle(1);
    if(mode==1)Put(input,12,10,1);if(mode==2)Put(input,13,8,1);if(mode==3)Put(battle,0,0);if(mode==4)Put(battle,0x148,42);if(mode==5)Put(input,13,0,1);
    if(mode==6)for(unsigned slot=0;slot<8;++slot)Put(battle,0x20+slot*4,2); // 빈칸이 전혀 없어도 기존 소속을 보존한다.
    if(mode==7||mode==14||mode==16)Put(player,0x64,0x401);if(mode==8)Put(battle,0x18,100);if(mode==14){Put(player,0xb0,1,2);Put(player,0xb2,1,2);}if(mode==16)scene.options.badVersionNoBattle="Local build only\n";
    if(mode==10||mode==11||mode==12||mode==15){Put(player,0xa4,1);Put(player,0xa8,2);Put(battle,0x28,1);if(mode==11)Put(input,12,2,1);if(mode==12)Put(input,13,6,1);if(mode==15){Put(player,0x64,5);Put(scene.Player(2),0x64,1);}} // 이전 참가자를 실제 명단2번에 배치한다.
    if(mode==13){Put(input,12,2,1);Put(player,0x64,0x801);} // BADDIAG는 빈 전투의 master가 되지 않는다.
    if(mode==17){Put(input,12,2,1);Put(player,0xb2,0,2);Put(player,0xb4,65535,2);} // 빈 전투는 실효 버전 제한을 적용하지 않는다.
    std::string result="ok";
    try{scene.transport.PacketHandlers().InvokeDirect(0x1e,257,nullptr,input);}catch(const std::out_of_range&){result="range";}catch(const std::exception& error){std::cerr<<error.what()<<'\n';throw;}
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(scene.store.Bytes(scene.challenge))<<'\t'<<Hex(scene.runtime.SharedPacket())<<'\t'<<Hex(input)<<'\t'<<HexText(scene.log.str())<<'\n';
}
}

//18개 입력은 각각 독립 현재 CPP owner에서 실행한다.
int main() try {for(unsigned mode=0;mode<18;++mode)Run(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
