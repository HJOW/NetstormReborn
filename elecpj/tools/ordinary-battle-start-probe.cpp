// 실제 CPP 일반 시작 공개 API를 명시 입력/효과로 실행하고 전체 입력·결과를 JSONL로 관측한다.
#include "o/RawOrdinaryBattleStart.h"
#include <array>
#include <algorithm> // 명시 getter 입력의 마지막 현재 주소를 고정한다.
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <stdexcept>
#include <string>
#include <vector>

namespace { // GUI/소켓/게임 없이 같은 실제 CPP 본문을 호출하는 콘솔 장치다.
// UTF-8 문자열과 제어 문자만 JSON 값으로 보호한다.
std::string Quote(const std::string& value) {std::ostringstream out;out<<'"';for(const unsigned char byte:value){if(byte=='"'||byte=='\\')out<<'\\'<<char(byte);else if(byte<32)out<<"\\u"<<std::hex<<std::setw(4)<<std::setfill('0')<<unsigned(byte);else out<<char(byte);}out<<'"';return out.str();} // 원문 각 BYTE를 순서대로 기록한다.
// 실제 BYTE 전체를 고정 소문자 hex로 기록한다.
std::string Hex(std::span<const std::uint8_t> value) {std::ostringstream out;out<<std::hex<<std::setfill('0');for(const auto byte:value)out<<std::setw(2)<<unsigned(byte);return out.str();} // 인접 padding도 생략하지 않는다.
// 현재 double의 실제 비트를 플랫폼 독립 little endian으로 보존한다.
std::string DoubleBits(double value) {std::array<std::uint8_t,8> bytes{};const auto bits=std::bit_cast<std::uint64_t>(value);for(unsigned i=0;i<8;++i)bytes[i]=std::uint8_t(bits>>(8*i));return Hex(bytes);} // 유한성/음수 영을 문자열 반올림으로 바꾸지 않는다.
// 원문 DWORD 입력 하나만 명시한 표에 작성한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) {for(unsigned i=0;i<4;++i)bytes[at+i]=std::uint8_t(value>>(8*i));} // 낮은 BYTE부터 네 칸만 쓴다.
// 입력 장치의 주어진 한 사례이며 실제 전역과 관측 장부를 함께 보유한다.
struct Scene {
    std::array<std::uint8_t,1620> players{};std::array<std::uint8_t,87> options{};std::array<std::uint8_t,64> cores{}; // 현재 실제 표·각8BYTE Core 여덟 개다.
    std::array<std::uint8_t,8> targets{};std::array<std::uint8_t,1620> otherPlayers{};std::array<std::uint8_t,87> otherOptions{}; // getter 순서와 외부 span 교체 입력이다.
    bool server{},battle{true};std::uint32_t templateOwner{1},battleOwner{2},spellCount{17};double deadline{-4.5}; // CPP가 참조로 빌리는 현재 전역이다.
    unsigned mode{},coreCalls{},badCoreCall{},playerSize{1620},optionSize{87};std::string missing,throwAt; // 명시 효과/실패 입력과 현재 getter 횟수다.
    std::vector<std::string> events; // 실제 공개 본문이 호출한 순서만 기록한다.
    // 동일한 명시 seed에서 padding까지 초기화한 뒤 유효한 현재 ID/flags/팀을 설정한다.
    explicit Scene(unsigned id) {
        for(std::size_t i=0;i<players.size();++i)players[i]=std::uint8_t(i*37+id*19); // 원문 쓰기가 아닌 검사 입력의 전체 stale BYTE다.
        for(std::size_t i=0;i<options.size();++i)options[i]=std::uint8_t(i*13+id); // 지정 옵션 이외의 보존 BYTE를 구별한다.
        for(std::size_t i=0;i<cores.size();++i)cores[i]=std::uint8_t(i*23+id); // 최종 getter가 돌려준 주소의 WORD만 바뀌어야 한다.
        for(unsigned owner=0;owner<9;++owner){Put(players,owner*180+0x2c,owner?1000+owner:0);Put(players,owner*180+0x50,owner?1:0);Put(players,owner*180+0x54,0);Put(players,owner*180+0x60,owner%3?1:0);options[0x3e+owner]=owner==4?1:0;options[0x46+owner]=std::uint8_t(owner/3);} // 현재 조회 조건만 명시하고 나머지 필드는 보존한다.
        targets.fill(0);cores[0]=9;cores[1]=0;options[8]=0;
        switch(id){
        case 0:missing="broadcast";break;
        case 1:server=true;break;
        case 2:server=true;options[8]=1;break;
        case 3:battle=false;options[8]=1;break;
        case 4:cores[0]=0xbc;cores[1]=0x7f;break;
        case 5:cores[0]=0xff;cores[1]=0xff;break;
        case 6:for(unsigned i=0;i<8;++i){targets[i]=std::uint8_t(i);cores[i*8]=std::uint8_t(i+1);cores[i*8+1]=0;}cores[24]=cores[25]=0xff;break; // 마지막 읽기65535+1의 WORD 감김과 별도 쓰기 주소다.
        case 7:mode=1;break;
        case 8:server=true;mode=2;Put(players,180+0x60,0);Put(players,360+0x60,0);break;
        case 9:server=true;options[8]=1;mode=4;break;
        case 10:server=true;mode=8;break;
        case 11:options[8]=1;missing="log";break;
        case 12:badCoreCall=3;break;
        case 13:throwAt="writeCore";break;
        case 14:playerSize=1619;break;
        case 15:optionSize=86;break;
        case 16:server=true;missing="alliance";break;
        case 17:server=true;battle=false;options[8]=0xff;break;
        case 18:server=true;options[8]=1;mode=16;break;
        case 19:server=true;options[8]=1;mode=32;break;
        case 20:mode=64;break;
        case 21:missing="core";break;
        case 22:missing="touchFort";break;
        case 23:missing="game";options[8]=1;break;
        case 24:server=true;options[8]=1;mode=128;break;
        default:throw std::invalid_argument("관측 입력 번호");
        }
    }
    // 현재 전체 물리/전역을 생략 없이 기록한다.
    std::string State() const {std::ostringstream out;out<<"{\"players\":"<<Quote(Hex(players))<<",\"options\":"<<Quote(Hex(options))<<",\"cores\":"<<Quote(Hex(cores))<<",\"server\":"<<(server?"true":"false")<<",\"battle\":"<<(battle?"true":"false")<<",\"templateOwner\":"<<templateOwner<<",\"battleOwner\":"<<battleOwner<<",\"spellCount\":"<<spellCount<<",\"deadline\":"<<Quote(DoubleBits(deadline))<<"}";return out.str();}
    // 해당 선택 효과의 진입을 기록하고 명시한 장치 실패만 발생시킨다.
    void Event(const std::string& kind,const std::string& value="") {events.push_back(kind+value);if(throwAt==kind)throw std::runtime_error("hook:"+kind);}
};
// 원래 CPP의 값 span/함수 사본과 참조 전역을 외부 변화와 함께 대조한다.
void Run(unsigned id) {
    Scene s(id);const auto input=s.State();std::string error="none";netstorm::o::OrdinaryBattleStartGlobals globals{std::span(s.players).first(s.playerSize),std::span(s.options).first(s.optionSize),s.server,s.battle,s.templateOwner,s.battleOwner,s.spellCount,s.deadline};netstorm::o::OrdinaryBattleStartHooks hooks;
    hooks.core=[&]()->std::span<std::uint8_t>{const auto call=++s.coreCalls;const auto index=s.targets[std::min<unsigned>(call-1,7)];s.Event("core",":"+std::to_string(index));if((s.mode&64)&&call==1)hooks.writeCore={};return std::span(s.cores).subspan(index*8,(s.badCoreCall==call)?1:8);};
    hooks.writeCore=[&](auto owner){s.Event("writeCore",":"+std::to_string(owner));if(s.mode&1)s.templateOwner=3;if(s.mode&32){globals.players=s.otherPlayers;globals.options=s.otherOptions;}};
    hooks.touchFort=[&](auto owner){s.Event("touchFort",":"+std::to_string(owner));if(s.mode&1)s.battleOwner=4;};
    hooks.status=[&](auto kind,auto owner,auto value){s.Event("status",":"+std::to_string(kind)+":"+std::to_string(owner)+":"+std::to_string(value));if(s.mode&1){s.server=true;s.options[8]=1;}};
    hooks.broadcastPlayer=[&](auto owner){s.Event("broadcast",":"+std::to_string(owner));if((s.mode&2)&&owner==1){Put(s.players,360+0x2c,0);s.options[8]=1;s.server=false;}};
    hooks.log=[&](auto kind,auto text){s.Event("log",":"+std::to_string(kind)+":"+std::string(text));if(s.mode&4){s.battle=false;s.spellCount=999;}};
    hooks.gameSeconds=[&]{s.Event("game");if(s.mode&4)s.spellCount=777;return 17.25;};
    hooks.queueAlliance=[&](auto packed){s.Event("alliance",":"+std::to_string(packed));if(s.mode&8){Put(s.players,360+0x50,0);s.options[0x46+3]=99;}if(s.mode&16){const auto owner=packed>>16,target=packed&0xffff;Put(s.players,owner*180+0x54,1U<<target);}};
    if(s.missing=="core")hooks.core={};if(s.missing=="touchFort")hooks.touchFort={};if(s.missing=="broadcast")hooks.broadcastPlayer={};if(s.missing=="log")hooks.log={};if(s.missing=="alliance")hooks.queueAlliance={};if(s.missing=="game")hooks.gameSeconds={};
    try{netstorm::o::RawOrdinaryBattleStart ordinary(globals,hooks);ordinary.Run();if(s.mode&128)ordinary.Run();}catch(const std::invalid_argument&){error="type";}catch(const std::out_of_range&){error="range";}catch(const std::logic_error&){error="logic";}catch(const std::runtime_error& failure){error=failure.what();}
    std::cout<<"{\"id\":"<<id<<",\"input\":"<<input<<",\"targets\":"<<Quote(Hex(s.targets))<<",\"mode\":"<<s.mode<<",\"badCoreCall\":"<<s.badCoreCall<<",\"playerSize\":"<<s.playerSize<<",\"optionSize\":"<<s.optionSize<<",\"missing\":"<<Quote(s.missing)<<",\"throwAt\":"<<Quote(s.throwAt)<<",\"result\":"<<s.State()<<",\"error\":"<<Quote(error)<<",\"events\":[";
    for(std::size_t i=0;i<s.events.size();++i){if(i)std::cout<<',';std::cout<<Quote(s.events[i]);} // 원래 호출 순서와 줄바꿈을 JSON으로 보존한다.
    std::cout<<"]}\n";
}
}
// 25개 고정 입력의 실제 공개 Run/예외·부분 결과만 관측한다.
int main(){try{for(unsigned id=0;id<25;++id)Run(id);}catch(const std::exception& error){std::cerr<<error.what();return 1;}return 0;} // 각 입력은 독립 실제 표/참조다.
