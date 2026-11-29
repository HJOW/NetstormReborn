// 실제 Client의 네트워크 설정과 원문 simulconnect 로그인 분기를 창/소켓 없이 검사한다.
#include "TestSupport.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientLocalStateGlobals.h"
#include "o/RawMissionLogin.h"
#include "zacket/LocalMissionTransport.h"
#include <algorithm>
#include <array>
#include <bit>
#include <cstdint>
#include <string>
#include <type_traits>
#include <utility>
#include <vector>

namespace { // 기존 Client와 같은 설정 callback만 사용하며 Run/네트워크 장치를 실행하지 않는다.
// 보호 자산은 읽기만 하고 설정 저장/Win32 창을 시작하지 않는 실제 Client 구성이다.
netstorm::client::ClientOptions NetworkOptions() {
    netstorm::client::ClientOptions options; // 원본 경로만 지정하고 실제 시작은 검사에서 별도로 선택한다.
    options.gameDirectory=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"originals";
    return options;
}
// 임시 bool이나 복제 저장소가 아니라 실제 Client 수명의 참조를 사용하는지 확인한다.
static_assert(std::is_same_v<decltype(std::declval<netstorm::client::ClientLocalStateGlobals&>().Simulconnect()),bool&>);
// 포트는 simulconnect의 bool과 별개인 원문 DWORD의 모든 비트를 유지해야 한다.
static_assert(std::is_same_v<decltype(std::declval<netstorm::client::ClientGameplayGlobals&>().GameServerPort()),std::uint32_t&>);

// Player 기록의 실제 비정렬 DWORD를 little endian으로 기록한다.
void NetworkPut(std::span<std::uint8_t> bytes,std::size_t offset,std::uint32_t value) {
    for(unsigned byte=0;byte<4;++byte) bytes[offset+byte]=static_cast<std::uint8_t>(value>>(byte*8)); // 지정한 네 BYTE 밖은 보존한다.
}
// 로그인 뒤 실제 flags를 호스트 정렬/별칭 변환 없이 관찰한다.
std::uint32_t NetworkGet(std::span<const std::uint8_t> bytes,std::size_t offset) {
    std::uint32_t result{}; // 원본의 현재 DWORD 값만 조립한다.
    for(unsigned byte=0;byte<4;++byte) result|=std::uint32_t(bytes[offset+byte])<<(byte*8); // 인접 필드를 읽지 않는다.
    return result;
}
} // namespace

// 키 누락은 현재 bool을 보존하고 새 Client는 별도의 BSS false부터 시작한다.
TEST_CASE(ClientNetworkOptions_ActualBoolAddressMissingKeyAndFreshLifetime) {
    {
        netstorm::client::Client client(NetworkOptions()); // Run 없이 생성된 실제 설정/전역 소유자다.
        auto& config=client.Configuration();const auto local=client.LocalStateGlobals(); // 모든 Set이 같은 현재 저장소를 읽는다.
        bool* const address=&local->Simulconnect(); // 설정 변경 전후 주소가 같은 실제 bool이다.
        CHECK(!*address && static_cast<bool>(config.onChanged));
        config.Configuration().AppendSection("END");
        config.SetInt("unrelatedNetworkOption",1);CHECK(!*address);
        local->Simulconnect()=true; // 키 없는 재해석이 현재 참조 값을 초기화하는지 구별하는 입력이다.
        config.SetInt("unrelatedNetworkOption",2);
        CHECK(*address && address==&client.LocalStateGlobals()->Simulconnect());
        config.SetInt("simulconnect",0);CHECK(!*address);
        config.SetInt("simulconnect",1);CHECK(*address && address==&local->Simulconnect());
    }
    netstorm::client::Client fresh(NetworkOptions()); // 앞 Client callback/전역 반납 뒤 새 실제 수명이다.
    CHECK(!fresh.LocalStateGlobals()->Simulconnect() && static_cast<bool>(fresh.Configuration().onChanged));
}

// 실제 Set의 동기 해석은 atol의 비0 의미를 반영하되 포트 DWORD와 주소를 바꾸지 않는다.
TEST_CASE(ClientNetworkOptions_SynchronousAtolAndIndependentPortBits) {
    netstorm::client::Client client(NetworkOptions());auto& config=client.Configuration(); // 검사 callback으로 대체하지 않는다.
    config.Configuration().AppendSection("END");
    auto& simul=client.LocalStateGlobals()->Simulconnect();auto& port=client.GameplayGlobals()->GameServerPort(); // 다른 원문 필드의 실제 참조다.
    const auto* const simulAddress=&simul;const auto* const portAddress=&port; // 동기 Set 뒤의 동일 저장소 식별자다.
    config.Set("gameServerPort","2147483648");CHECK(port==0x80000000U && !simul);
    const std::array<std::pair<const char*,bool>,8> cases{{{"0",false},{"1",true},{"-1",true},{"2",true},{"abc",false},{"",false},{"  +2tail",true},{"4294967296",false}}}; // 비0/문자/빈 값/32비트 감김의 독립 입력이다.
    for(const auto& [text,expected]:cases) { // 실제 onChanged가 반환되기 전에 같은 bool이 갱신되어야 한다.
        config.Set("simulconnect",text);
        CHECK(simul==expected && &client.LocalStateGlobals()->Simulconnect()==simulAddress);
        CHECK(port==0x80000000U && &client.GameplayGlobals()->GameServerPort()==portAddress);
    }
    config.SetInt("simulconnect",1);
    const std::array<std::pair<const char*,std::uint32_t>,4> ports{{{"6799",6799U},{"-1",0xffffffffU},{"2147483648",0x80000000U},{"4294967296",0U}}}; // 포트 해석에 bool 정규화를 적용하지 않는다.
    for(const auto& [text,expected]:ports) { // 포트 변경도 simulconnect의 현재 true와 실제 주소를 유지한다.
        config.Set("gameServerPort",text);
        CHECK(port==expected && simul && &port==portAddress && &simul==simulAddress);
    }
}

// Startup과 키 없는 재적재도 같은 현재 필드를 사용하며 존재하는 빈 값은 누락과 구별한다.
TEST_CASE(ClientNetworkOptions_StartupAndMissingReloadPreserveCurrentValues) {
    netstorm::client::Client client(NetworkOptions());auto& config=client.Configuration(); // 실제 보호 설정은 읽기만 한다.
    netstorm::o::ConfigInterface::StartupOptions startup; // 명시 인자가 뒤의 setup.cfg보다 우선한다.
    startup.commandLine="simulconnect=1;gameServerPort=-1";config.Startup(startup);
    auto& simul=client.LocalStateGlobals()->Simulconnect();auto& port=client.GameplayGlobals()->GameServerPort(); // Startup 이후에도 같은 장기 저장소다.
    CHECK(simul && port==0xffffffffU && static_cast<bool>(config.onChanged));
    const std::array<std::string,1> missing{"unrelatedNetworkOption=7"}; // 원본 설정을 새 정의에 다시 넣지 않는 키 누락 입력이다.
    config.Load(missing);config.SetInt("unrelatedNetworkOption",8);
    CHECK(simul && port==0xffffffffU);
    config.Set("simulconnect","");CHECK(!simul && port==0xffffffffU);
    CHECK(config.Configuration().RemoveKey("simulconnect"));
    simul=true;config.SetInt("unrelatedNetworkOption",9);CHECK(simul && port==0xffffffffU);
}

// simul=true의 기존 ID 로그인은 실제 close/재배정 분기 뒤 Reply/Ready까지 정상으로 진행한다.
TEST_CASE(ClientNetworkOptions_SimulLoginReplacesPendingAndKeepsAssignedOwner) {
    using namespace netstorm::o; // 원문 순수 로그인과 참여 처리기를 같은 Player 물리에 연결한다.
    netstorm::client::Client client(NetworkOptions());auto& config=client.Configuration(); // 옵션 변경으로 실제 bool을 켠다.
    config.Configuration().AppendSection("END");config.SetInt("simulconnect",1);
    CHECK(client.LocalStateGlobals()->Simulconnect());
    for(const std::int32_t pending:{-1,1}) { // 새 음수 연결과 이미 owner 번호인 양수 연결을 따로 검증한다.
        std::array<std::uint8_t,9*180> players{};std::array<std::uint32_t,81> allies{};std::array<std::uint8_t,9> hidden{}; // 실제 원문 Player9/동맹/숨김 물리다.
        NetworkPut(players,180+0x2c,77);NetworkPut(players,180+0x50,2);players[180+12]='P'; // 참여는 유지하되 연결bit1만 없는 기존 owner1이다.
        PlayerWorldState player;player.battleOwner=player.templateOwner=1;player.playerKnown=1; // 같은 기존 ID만 사용하며 신규 Fort를 생성하지 않는다.
        PlayerParticipationState participationState; // 아래 현재 조회가 Client bool과 실제 PlayerWorld를 직접 읽는다.
        std::vector<std::string> trace;std::vector<std::uint8_t> sent; // 실제 선택된 외부 전송 효과의 순서/패킷 종류다.
        PlayerParticipationHooks participationHooks; // 재배정은 실제 본문이 선택한 경우만 기록한다.
        participationHooks.assignConnection=[&](auto from,auto owner){trace.push_back("assign:"+std::to_string(from)+":"+std::to_string(owner));};
        participationHooks.rejectLogin=[](auto){CHECK(false);};participationHooks.disconnect=[](auto){CHECK(false);}; // 정상 기존 ID가 거부 경로를 선택하면 실패다.
        RawPlayerParticipation participation(OriginalEdition::Patch1078,players,allies,hidden,participationState,std::move(participationHooks));
        participation.BindCurrentInputs({[&]{return player.battleOwner;},[&]{return player.playerKnown;},[]{return true;},[]{return false;},[&]{return client.LocalStateGlobals()->Simulconnect();}});
        bool server=true,boss=true,mission=true,post=true,meta=false; // 이 검사는 전투섬/자원 생성 대신 이미 있는 미션 참가자의 로그인을 선택한다.
        std::uint32_t subscriber=77,fortCount=1,lastPlayer=1,predictable=0,begin=0,weather=0,resources=0,burst=0,clockStamp=0,baseClock=0; // Ready까지 필요한 같은 원문 전역이다.
        double captureEnd=150.0;std::array<std::uint8_t,10> cached{};std::span<std::uint8_t> core=std::span(players).subspan(180+0x6c,10); // 현재 Core/기한의 실제 참조다.
        std::array<std::uint8_t,6> zone{};std::array<std::uint8_t,87> options{}; // 로그인 송신이 읽는 고정 폭 입력이다.
        MissionLoginHooks hooks; // 게임 성공값을 대신 쓰지 않고 선택된 외부 송신만 관찰한다.
        hooks.disconnect=[&](auto owner){trace.push_back("close:"+std::to_string(owner));};
        hooks.send=[&](auto,std::span<std::uint8_t> packet){sent.push_back(packet[1]);trace.push_back("send:"+std::to_string(packet[1]));};
        hooks.flush=[]{};hooks.applyOptions=[](auto){};hooks.sendPlayer=[](auto,auto){};hooks.sendFortMetadata=[](auto){}; // 실제 원문이 선택한 외부 장치는 이 순수 검사에서 패킷/파일을 실행하지 않는다.
        hooks.sendFort=[](auto,auto,auto){};hooks.sendSettings=[](auto){};hooks.clock=[]{return 1000U;};hooks.wallSeconds=[]{return 100.0;};hooks.spBits=[](auto){return std::bit_cast<std::uint32_t>(100.0F);}; // 필수 시계/SP 조회만 명시 입력으로 공급한다.
        RawMissionLogin login(players,participation,{server,boss,client.LocalStateGlobals()->Simulconnect(),mission,post,meta,player,subscriber,fortCount,lastPlayer,predictable,begin,weather,resources,burst,clockStamp,baseClock,captureEnd,core,cached,zone,options},std::move(hooks));
        const std::array<std::uint8_t,1> image{0};const auto packet=netstorm::zacket::MakeLocalMissionLogin(subscriber,"P",image);PacketConnection connection; // 기존 정상 writer의 실제 로그인 패킷을 사용한다.
        login.Receive(pending,connection,packet.Bytes());
        CHECK(begin==1 && fortCount==1 && NetworkGet(players,180+0x50)==0x43U); // 실제 CheckLogin과 Ready가 같은 원문 필드를 갱신해야 한다.
        CHECK(std::find(sent.begin(),sent.end(),0x28)!=sent.end() && !sent.empty() && sent.back()==0x6e); // Reply 뒤 Ready까지 도달했으며 미연결 예외를 성공으로 세지 않는다.
        if(pending<0) CHECK(trace.size()>2 && trace[0]=="close:1" && trace[1]=="assign:-1:1"); // 이전 owner 해제 뒤 새 pending을 재배정한다.
        else CHECK(std::none_of(trace.begin(),trace.end(),[](const auto& entry){return entry.starts_with("close:")||entry.starts_with("assign:");})); // 이미 같은 번호이면 원문처럼 두 효과를 생략한다.
    }
}
