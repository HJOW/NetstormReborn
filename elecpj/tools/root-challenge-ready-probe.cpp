// 실제 CPP 준비 receiver의 직접 처리 범위를 관측한다. StartBattle/SailOut 선택은 후속 통합에서 검사한다.
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 게임/GUI/소켓 없이 현재 CPP 물리와 로그를 관측한다.
using namespace netstorm::root; // 실제 같은 owner/함수 표를 구성한다.
using namespace netstorm::root::challenge_detail; // 원문 BYTE/WORD/DWORD 작성기를 사용한다.
// 전체 BYTE를 ASCII hex로 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(const auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);return text.str(); }
// 로그의 빈 줄/경로도 TSV 열 안에서 원문 바이트로 보존한다.
std::string HexText(const std::string& text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 같은 CCh의 master1·참가자2와 진단/로그 장치다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::ostringstream log; // 실제 프로세스 물리와 출력이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[](auto,auto&,auto,auto){},.log=[](auto,auto){},.assertion=[this](auto expression,auto,auto line){log<<"assert:"<<line<<':'<<expression<<'\n';}}}; // 필수 장치만 주입하며 소켓은 열지 않는다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{.log=[this](auto level,auto text){log<<level<<':'<<text;}}}; // 같은 실제 물리/등록 receiver다.
    std::uint32_t challenge=store.Create(); // 실제 생성자와 최초 geometry를 사용한다.
    // 이름/번호/소속이 일치하는 실제 두 참가자를 준비한다.
    Scene() { Put(store.Bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.InstallPacketObservers();auto battle=Battle(1);Put(battle,0,1);Put(battle,4,1);for(unsigned member=1;member<=2;++member){auto player=Player(member);Put(player,0,member);Put(player,4,41+member);PutText(player,0x26,member==1?"Alice":"Bob");Put(player,0x64,member==1?5:3);Put(player,0xa4,1);Put(player,0xa8,member-1);Put(battle,0x20+(member-1)*4,member);} }
    // 공개 실제 참가자 물리 view다.
    std::span<std::uint8_t> Player(unsigned participant) { return store.Bytes(challenge).subspan(0xd78+participant*188,188); }
    // 공개 실제 전투 물리 view다.
    std::span<std::uint8_t> Battle(unsigned battle) { return store.Bytes(challenge).subspan(8+battle*344,344); }
};
// 미발견/0번/잘못된 전투·현재 flags/공유 입력/늦은 범위 실패를 실제 receiver로 관측한다.
void Run(unsigned mode) {
    Scene scene;std::array<std::uint8_t,12> storage{};auto input=mode==9?scene.runtime.SharedPacket().first(12):std::span<std::uint8_t>(storage);std::fill(input.begin(),input.end(),std::uint8_t{});Header(input,0x1f,12);Put(input,4,42);const auto caller=mode==10||mode==12?40U:1U;
    if(mode==0||mode==12)Put(input,4,999);if(mode==1||mode==13)Put(input,4,0);if(mode==2)Put(scene.Player(1),0xa4,10);if(mode==3)Put(input,8,0x4002);if(mode==4||mode==10)Put(input,8,2);if(mode==5)Put(input,8,0x10);
    if(mode==6){Put(input,8,0x12);Put(scene.Player(2),0x64,1);} // 첫 다른 미준비에서 멈추므로 StartBattle은 선택하지 않는다.
    if(mode==7||mode==8||mode==11){Put(input,4,43);Put(input,8,mode==7?0xffffffff:2);Put(scene.Player(1),0x64,1);} // 비master 요청의 flags 보존이다.
    if(mode==9)Put(input,8,0x4000);if(mode==11)Put(scene.Player(2),0xa4,0);if(mode==13){Put(input,8,0xffffffff);Put(scene.Player(1),0x64,1);} // 0번의 비활성 일치도 그대로 처리한다.
    std::string result="ok";
    try{scene.transport.PacketHandlers().InvokeDirect(0x1f,256+caller,nullptr,input);}catch(const std::out_of_range&){result="range";}catch(const std::exception& error){std::cerr<<error.what()<<'\n';throw;}
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(scene.store.Bytes(scene.challenge))<<'\t'<<Hex(scene.runtime.SharedPacket())<<'\t'<<Hex(input)<<'\t'<<HexText(scene.log.str())<<'\n';
}
}

//14사례는 준비 본문의 직접 처리 범위이며 실제 전투 시작/퇴장은 별도 통합 대상이다.
int main() try {for(unsigned mode=0;mode<14;++mode)Run(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
