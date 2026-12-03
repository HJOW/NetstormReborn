// 실제 CPP 등록 receiver로 옵션/설명/카운터의 전체 물리·로그·실패를 관측한다. 게임/GUI/소켓을 열지 않는다.
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // CPP 실제 제어 입구와 독립 관측 입력만 제공한다.
using namespace netstorm::root; // 실제 제품 owner를 대여한다.
using namespace netstorm::root::challenge_detail; // 원문 폭/헤더를 그대로 작성한다.
// 미작성 BYTE도 누락 없이 ASCII hex로 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(const auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);return text.str(); }
// 실제 UTF-8 로그를 TSV 열 안에서 hex로 보존한다.
std::string HexText(const std::string& text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 하나의 관측 사례가 같은 실제 CCh/전송·설정·함수 표를 소유한다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::ostringstream log; // 프로세스 현재 물리와 출력이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[](auto,auto&,auto,auto){},.log=[](auto,auto){},.assertion=[this](auto expression,auto,auto line){log<<"assert:"<<line<<':'<<expression<<'\n';}}}; // 소켓 없이 필수 장치만 공급한다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{.log=[this](auto level,auto text){log<<level<<':'<<text;}}}; // 실제 등록 receiver가 같은 owner를 사용한다.
    std::uint32_t challenge=store.Create(); // 제품 생성자/최초 geometry를 사용한다.
    // 동일 입력의 미작성 tail과 현재 존·명단·옵션을 준비한다.
    Scene() { auto bytes=store.Bytes(challenge);Put(bytes,0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.InstallPacketObservers();auto player=Player(1);Put(player,0,1);Put(player,4,0xfffffffe);PutText(player,0x26,"Sample");Put(player,0x64,5);Put(player,0xa4,1);auto battle=Battle(1);Put(battle,0,1);Put(battle,4,1);Put(battle,0x20,2);Put(battle,0x24,3);std::fill(battle.begin()+0x40,battle.begin()+0x10c,std::uint8_t{17});for(unsigned member=2;member<=3;++member){auto record=Player(member);Put(record,0,member);Put(record,0x64,3);} }
    // 공개 실제 CCh 바이트의 참가자 view를 계산한다.
    std::span<std::uint8_t> Player(unsigned member) { return store.Bytes(challenge).subspan(0xd78+member*188,188); }
    // 공개 실제 CCh 바이트의 전투 view를 계산한다.
    std::span<std::uint8_t> Battle(unsigned battle) { return store.Bytes(challenge).subspan(8+battle*344,344); }
};
// 일반/거부/관리/길이·공유scratch 별칭 입력을 실제 direct receiver로 전달한다.
void Run(unsigned type,unsigned mode) {
    Scene scene;std::vector<std::uint8_t> storage(180,0xa5);std::span<std::uint8_t> input=mode==8?scene.runtime.SharedPacket().first(180):std::span<std::uint8_t>(storage);std::fill(input.begin(),input.end(),std::uint8_t{0xa5});Header(input,static_cast<std::uint8_t>(type),180);Put(input,4,1,1);auto player=scene.Player(1);
    if(type==0x67){
        const unsigned length=mode==3?0:mode==5?160:mode==6?161:3;Put(input,5,length,2);
        if(mode==0)Put(player,0xa4,0);if(mode==1)Put(input,4,2,1);if(mode==2)Put(player,0x64,1);if(mode==7)input=input.first(8); // 실제 복사 구간보다 짧은 입력을 따로 관측한다.
    }else if(type==0x71){
        const unsigned length=mode==5?0:mode==6?41:mode==7?42:3;Put(input,9,length,1);
        if(mode==0)Put(player,0xa4,0);if(mode==1)Put(input,4,2,1);if(mode==2)Put(player,0x64,1);if(mode==3)Put(player,0x74,1,1);
        if(mode==4){Put(player,0xa4,0);Put(player,0x64,1);Put(player,0x74,1,1);Put(player,0x75,1,1);Put(input,4,2,1);} // 관리자 예외는 자기0번 전투에 쓴다.
        if(mode==9)input=input.first(11); // 짧은 설명은 전체 방송 전에 실패한다.
    }else Put(input,4,mode?0xffffffff:0); // 참가자/권한을 사용하지 않는0/비영 카운터 입력이다.
    std::string result="ok";
    try{scene.transport.PacketHandlers().InvokeDirect(type,257,nullptr,input);}catch(const std::out_of_range&){result="range";}catch(const std::exception& error){std::cerr<<error.what()<<'\n';throw;}
    std::cout<<type<<'\t'<<mode<<'\t'<<result<<'\t'<<Hex(scene.store.Bytes(scene.challenge))<<'\t'<<Hex(scene.runtime.SharedPacket())<<'\t'<<Hex(input)<<'\t'<<HexText(scene.log.str())<<'\n';
}
}

//21사례는 옵션9·설명10·카운터2이며 실제 CPP 제어 본문을 거친다.
int main() try {for(unsigned mode=0;mode<9;++mode)Run(0x67,mode);for(unsigned mode=0;mode<10;++mode)Run(0x71,mode);Run(0x10,0);Run(0x10,1);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
