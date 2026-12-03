// 실제 CPP83h receiver와 관리자 본문의 순수21사례를 관측한다. 게임/GUI/소켓은 열지 않는다.
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 독립 초기 입력과 callback 관측만 제공한다.
using namespace netstorm::root; // 같은 현재 표/장치·옵션/난수다.
using namespace netstorm::root::challenge_detail; // 원문 실제 필드 폭/packet 생성자를 사용한다.
// 전체 BYTE와 UTF-8 이벤트를 TSV 필드로 손실 없이 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream output;for(auto byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// UTF-8 로그와 개행을 hex로 보존한다.
std::string HexText(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 mutable83h 입구가 호출하는 동일 CCh와 현재 callback 이벤트다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::vector<std::string> events; // 실제 공유 전역/교차 순서다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[](bool,auto&,auto,auto){},.log=[this](auto level,auto text){Log(level,text);},.assertion=[this](auto expression,auto,auto line){events.push_back("assert\t"+std::to_string(line)+'\t'+HexText(expression));}}}; // 실제 소켓은 생성하지 않는다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{
        .broadcastRoot=[this](auto bytes,bool extended){events.push_back("broadcast\t"+std::to_string(extended)+'\t'+Hex(bytes));},
        .schedule=[this](auto kind,double seconds){events.push_back("schedule\t"+std::to_string(kind)+'\t'+std::to_string(static_cast<std::int32_t>(seconds)));},
        .log=[this](auto level,auto text){Log(level,text);}}}; // 실제 본문/난수/이동을 그대로 사용한다.
    std::uint32_t challenge=store.Create(); // 같은 실제 CCh 소유 token이다.
    // 현재 두 참가자와 비연속0/3 전투 명단을 준비한다.
    Scene() { Put(store.Bytes(challenge),0,1);Put(store.Bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;options.clientAdmin="secret";runtime.InstallPacketObservers();auto battle=runtimeBattle();Put(battle,0,1);Put(battle,4,1);Put(battle,0x10,0x43000000);Put(battle,0x14,0x43000000);Put(battle,0x18,0xffffffff);Put(battle,0x1c,256);
        for(unsigned id=1;id<=2;++id){auto player=Player(id);Put(player,0,id);Put(player,4,id==1?42:77);PutText(player,0x26,id==1?"Sample":"Other");Put(player,0x64,id==1?7:3);Put(player,0xa4,1);Put(player,0xa8,id==1?0:3);Put(player,0xb0,10,2);Put(player,0xb2,71,2);Put(player,0xb4,78,2);Put(battle,0x20+(id==1?0:3)*4,id);} // 실제 버전/소속만 쓰고 미작성 입력을 보존한다.
    }
    // 같은 참가자/전투의 실제 물리를 빌린다.
    std::span<std::uint8_t> Player(unsigned id) { return store.Bytes(challenge).subspan(0xd78+id*188,188); }
    // 같은1번 전투의344BYTE view다.
    std::span<std::uint8_t> runtimeBattle() { return store.Bytes(challenge).subspan(8+344,344); }
    // 현재 level과 완성한 로그를 기록한다.
    void Log(std::int32_t level,std::string_view text) { events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text)); }
};
// 명령별 현재 입력과 실패 접두를 CPP의 실제 등록된83h receiver로 검사한다.
void Run(unsigned mode) {
    Scene s;auto input=Packet(0x83,176,176);Put(input,4,mode<=10?mode:mode==11||mode==12||mode==19||mode==20?9:mode==14?0:mode==15?4:mode==16?5:mode==17?6:mode==18?7:99);Put(input,8,mode==0||mode==14?77:mode==3?0xfffffffeU:mode==15?0:mode==16?10:1);Put(input,12,1);PutText(input,16,"secret");PutText(input,46,"Hello");Put(input,166,0x3f800000);Put(input,170,0xbf800000);Put(input,174,0,1);Put(input,175,0,1);
    if(mode==11)PutText(input,16,"wrong");if(mode==12)PutText(input,16,"Secret");if(mode==14)Put(s.Player(2),0,40);if(mode==17)input.resize(175);if(mode==18)PutText(input,46,std::string(123,'A'));if(mode==20){s.options.clientAdmin=std::string("secret\0ignored",14);}
    std::string result="ok";try{s.transport.PacketHandlers().InvokeDirect(0x83,mode==19?296:257,nullptr,input);}catch(const std::out_of_range&){result="range";}std::string events;for(const auto& event:s.events)events+=event+'\n'; // 현재 이벤트를 원문 순서로 보존한다.
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(s.store.Bytes(s.challenge))<<'\t'<<Hex(s.runtime.SharedPacket())<<'\t'<<s.random.State()<<'\t'<<Hex(input)<<'\t'<<HexText(events)<<'\n';
}
}
// 순수21사례만 실행하고 외부 실패는 정상 fixture로 저장하지 않는다.
int main() try {for(unsigned mode=0;mode<21;++mode)Run(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
