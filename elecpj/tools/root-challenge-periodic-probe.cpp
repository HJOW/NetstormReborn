// 현재 CPP 주기 본문을 직접 링크해 난수/좌표/전체 물리를 관측한다. 게임·GUI·소켓을 열지 않는다.
#include "root/LoginRequest.h"
#include "root/Configuration.h"
#include "root/ChallengeRuntime.h"
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include <iomanip>
#include <iostream>
#include <limits>
#include <sstream>

namespace { // 독립 CPP 관측 입력/출력만 제공한다.
using namespace netstorm::root; // 실제 제품 저장소/시계/난수를 빌린다.
using namespace netstorm::root::challenge_detail; // 제품 비정렬 필드 작성기를 사용한다.
// 명시 인스턴스화의 접근 규칙으로 실제 private 멤버 포인터만 빌린다. MSVC private 심볼 이름을 유지한다.
template<class Tag,typename Tag::Type Member> struct Access { friend typename Tag::Type Get(Tag) { return Member; } };
// 각 태그는 제품 함수의 정확한 형식과 멤버 포인터 조회만 선언한다.
struct PlayerTag { using Type=std::span<std::uint8_t>(ChallengeRuntime::*)(std::uint32_t,std::uint32_t);friend Type Get(PlayerTag); };
struct BattleTag { using Type=PlayerTag::Type;friend Type Get(BattleTag); }; // 실제344BYTE 전투 조회 형식이다.
struct IdentityTag { using Type=std::array<std::uint8_t,6>(ChallengeRuntime::*)();friend Type Get(IdentityTag); }; // 실제 두 난수 identity다.
struct CoreTag { using Type=std::array<std::uint8_t,10>(ChallengeRuntime::*)();friend Type Get(CoreTag); }; // 실제26난수 core다.
struct InitializeTag { using Type=void(ChallengeRuntime::*)(std::uint32_t,std::uint32_t,std::span<const std::uint8_t,6>,const ChallengePoint&);friend Type Get(InitializeTag); }; // 지정 필드 생성자다.
struct PositionTag { using Type=ChallengePoint(ChallengeRuntime::*)(std::uint32_t,const ChallengePoint&,std::int32_t,std::int32_t);friend Type Get(PositionTag); }; // 실제 배치 계산이다.
template struct Access<PlayerTag,&ChallengeRuntime::Player>;
template struct Access<BattleTag,&ChallengeRuntime::Battle>;
template struct Access<IdentityTag,&ChallengeRuntime::RandomIdentity>;
template struct Access<CoreTag,&ChallengeRuntime::RandomCore>;
template struct Access<InitializeTag,&ChallengeRuntime::InitializeBattle>;
template struct Access<PositionTag,&ChallengeRuntime::FindPosition>;
// 제품 함수 포인터를 실제 owner/인자로 호출하며 본문/ABI를 대체하지 않는다.
template<class Tag,class... Args> decltype(auto) Call(ChallengeRuntime& runtime,Args&&... args) { return (runtime.*Get(Tag{}))(std::forward<Args>(args)...); }
// 실제 입력/출력 바이트를 ASCII hex로 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(const auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);return text.str(); }
// 같은 실제 객체들의 수명을 한 관측 사례 안에 보관한다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{}; // 제품의 현재 물리/설정/난수다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[](auto,auto&,auto,auto){},.log=[](auto,auto){},.assertion=[](auto,auto,auto){}}}; // 필수 장치를 주되 연결이 없으므로 IO/시계 캡처는 실행되지 않는다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{}}; // 동일 owner에 결선한다.
    std::uint32_t challenge=store.Create(); // 실제 CPP 생성자와 최초 좌표를 사용한다.
    // allocator의 미작성 마지막DWORD만 고정해 비교 입력을 정의한다.
    Scene() { Put(store.Bytes(challenge),0x2b7c,0xa5a5a5a5);runtime.InstallPacketObservers(); }
};
// 현재 float2의 IEEE 저장 비트와 소비 후 난수를 출력한다.
void Position(unsigned mode,std::uint32_t seed,std::int32_t limit,std::int32_t range) {
    Scene scene;scene.random.Seed(seed);
    if(mode==1||mode==2){ // 후보 거리의 fallback과 원문 미초기화 best 실패를 구별한다.
        for(unsigned battle=0;battle<10;++battle){auto bytes=Call<BattleTag>(scene.runtime,scene.challenge,battle);Put(bytes,0x10,std::bit_cast<std::uint32_t>(128.0f));Put(bytes,0x14,std::bit_cast<std::uint32_t>(128.0f));} // 비활성 전투도 거리 조회에 참여한다.
        auto player=Call<PlayerTag>(scene.runtime,scene.challenge,0);Put(player,0x10,mode==2?0x7fc00000:std::bit_cast<std::uint32_t>(128.0f));Put(player,0x14,std::bit_cast<std::uint32_t>(128.0f));
    }
    std::string result="ok";ChallengePoint point{};
    try{point=Call<PositionTag>(scene.runtime,scene.challenge,ChallengePoint{{128.0f,128.0f}},limit,range);}catch(const std::domain_error&){result="domain";}catch(const std::out_of_range&){result="range";}
    std::cout<<"position\t"<<mode<<'\t'<<seed<<'\t'<<limit<<'\t'<<range<<'\t'<<result<<'\t'<<std::bit_cast<std::uint32_t>(point[0])<<'\t'<<std::bit_cast<std::uint32_t>(point[1])<<'\t'<<scene.random.State()<<'\n';
}
// 현재 옵션/게임 시각의 Tick 결과와 전체 CCh/scratch를 관측한다.
void Tick(unsigned mode) {
    Scene scene;scene.clock.game=100;scene.options.fakePlayers=mode==0?0:mode==5?45:8;scene.options.fakeBattles=mode==2?1:mode==3?0:mode==4?100:10;
    if(mode==5)for(unsigned participant=1;participant<40;++participant)Put(Call<PlayerTag>(scene.runtime,scene.challenge,participant),0x64,1); // 빈칸 없는39명 포인터/후단 count 관문이다.
    if(mode==6||mode==7){scene.options.fakePlayers=0;scene.options.battleDeadTime=5;scene.clock.game=mode==6?5.0:5.0000000001;} // 삭제 대기는 strict less다.
    std::string result="ok";int returned=0;
    try{returned=scene.runtime.Tick(scene.challenge);}catch(const std::domain_error&){result="domain";}catch(const std::out_of_range&){result="range";}
    for(unsigned participant=1;participant<40;++participant){auto player=Call<PlayerTag>(scene.runtime,scene.challenge,participant);if(Read(player,0x64)&1U)Put(player,0x6c,0);} // 외부 CRT clock4BYTE만 정규화한다. 다른 모든 물리는 그대로다.
    std::cout<<"tick\t"<<mode<<'\t'<<result<<'\t'<<returned<<'\t'<<scene.random.State()<<'\t'<<Hex(scene.store.Bytes(scene.challenge))<<'\t'<<Hex(scene.runtime.SharedPacket())<<'\n';
}
}

// 난수4종·생성자·배치8종·실제 Tick8종을 같은 현재 CPP 본문으로 관측한다.
int main() try {
    std::cout<<std::unitbuf; // 비정상 종료의 마지막 관측 행도 즉시 stdout에 남긴다.
    for(const std::uint32_t seed:std::array<std::uint32_t,4>{0,1,0xffffffff,0x12345678}){Scene scene;scene.random.Seed(seed);const auto identity=Call<IdentityTag>(scene.runtime);const auto core=Call<CoreTag>(scene.runtime);std::cout<<"random\t"<<seed<<'\t'<<Hex(identity)<<'\t'<<Hex(core)<<'\t'<<scene.random.State()<<'\n';} // 각 사례는 독립 프로세스 초기 상태를 가진다.
    {Scene scene;auto bytes=Call<BattleTag>(scene.runtime,scene.challenge,1);for(std::size_t at=0;at<bytes.size();++at)bytes[at]=static_cast<std::uint8_t>(at*37+11); // 주변 미작성 필드 보존을 드러내는 입력이다.
    scene.clock.game=77.25;const std::array<std::uint8_t,6> identity{1,2,3,4,5,6};Call<InitializeTag>(scene.runtime,scene.challenge,1,identity,ChallengePoint{{-0.0f,1.25f}});std::cout<<"battle\t"<<Hex(bytes)<<'\n';}
    Position(0,1,0,0);Position(0,0xffffffff,0,0);Position(1,1,1000,0);Position(1,7,1000,1);Position(2,1,0,0);Position(0,1,0,std::numeric_limits<std::int32_t>::min());Position(0,1,65536,-3);Position(0,0,0,1073741824);
    for(unsigned mode=0;mode<8;++mode)Tick(mode); // 앞선 부분 생성/난수 소비를 실패 사례에서도 관측한다.
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} // 실패 실행의 원인을 남기고 fixture 생성은 거부한다.
