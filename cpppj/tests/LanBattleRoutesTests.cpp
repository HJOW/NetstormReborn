// 광고 경로의 값 검증과 원문 복구 후보 통지/실제 로비 인계를 게임 실행 없이 검사한다.
#include "TestSupport.h"
#include "client/LanBattleRoutes.h"
#include "client/LanBattleLobby.h"
#include "o/RawBattleReconnect.h"
#include <algorithm>
#include <array>
#include <chrono>
#include <cstdint>
#include <memory>
#include <optional>
#include <stdexcept>
#include <string>
#include <thread>
#include <type_traits>
#include <utility>
#include <vector>

namespace { // Native 저장/설정/게임 RNG 없이 현재 값과 실제 제어 소켓만 검사한다.
using netstorm::client::LanBattleRoutes; // 불변 subscriber별 광고 포트 값이다.
using netstorm::client::LanBattleRoute; // 읽기 전용 목록의 원소다.
using netstorm::client::LanBattleLobby; // 게임과 별도인 실제 로비 전송이다.
using netstorm::client::LanLobbyBattle; // ACK 뒤 실제 시작 요청의 값 사본이다.
using namespace netstorm::o; // 원문 후보 선택/State 블록을 그대로 사용한다.
// 외부 caller가 목록을 통해 포트를 변경할 수 없는지 컴파일 때 확인한다.
static_assert(std::is_same_v<decltype(std::declval<const LanBattleRoutes&>().Entries()),std::span<const LanBattleRoute>>);

// 넓은 입력 포트가 절삭되거나 중복 ID가 합쳐지지 않고 거부되는지 관찰한다.
bool InvalidRoutes(std::span<const std::pair<std::uint32_t,std::uint32_t>> entries) {
    try { static_cast<void>(LanBattleRoutes(entries)); }catch(const std::invalid_argument&){return true;}return false;
}
// 실제 Player 기록의 DWORD만 little endian으로 작성한다.
void RoutePut(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) {
    for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); // 주소/이름 등 다른 필드를 건드리지 않는다.
}
// 고정 NUL 문자열 입력을 해당 Player 필드에 작성한다.
void RouteText(std::span<std::uint8_t> bytes,std::size_t at,std::string_view value) { std::copy(value.begin(),value.end(),bytes.begin()+at);bytes[at+value.size()]=0; }

// 원문 자동/수동 후보 선택에 필요한 현재 Player/State/효과만 보유한다.
struct ReconnectRouteScene {
    std::array<LocalMissionStateBlock,5> blocks{}; // 원문 old/phase/immediate/current/next의 독립 물리다.
    std::array<std::uint8_t,9*180> players{}; // saved reader 뒤에도 같은 현재 Player9를 조회한다.
    std::array<std::uint8_t,64> previous{},handle{}; // NUL을 포함한 이전/현재 실제 이름 입력이다.
    std::uint32_t abort=0,script=0,source=17,subscriber=111,restoreOwner=1,restoreSubscriber=111,serial=0; // 서로 다른 원문 전역의 현재 값이다.
    std::uint32_t nativePort=16803,takeovers=0; // 현재 로컬 설정 포트와 실제 자기 서버 인수 호출 수다.
    std::vector<std::string> trace; // 외부 효과와 정상 선택 통지의 순서를 기록한다.
    // 현재 서버2 뒤의 자동 후보3과 수동 복구 최초 후보2를 명시 입력으로 만든다.
    ReconnectRouteScene() {
        for(auto& block:blocks)block.fill(0xa5a5a5a5U); // 선택되지 않은 State DWORD도 보존 여부를 비교한다.
        RoutePut(players,180+0x2c,111);RoutePut(players,180+0x50,1);RouteText(players,180+0x30,"127.0.0.1:53011");
        RoutePut(players,360+0x2c,222);RoutePut(players,360+0x50,9);RouteText(players,360+0x30,"127.0.0.1:53022");
        RoutePut(players,540+0x2c,333);RoutePut(players,540+0x50,1);RouteText(players,540+0x30,"127.0.0.1:53033");
        RouteText(previous,0,"Saved");RouteText(handle,0,"Current");
    }
    // 원본이 쓰는 다섯 실제 블록과 현재 전역을 사본 없이 빌린다.
    BattleReconnectGlobals Globals() { return {{blocks[0],blocks[1],blocks[2],blocks[3],blocks[4]},abort,script,source,subscriber,restoreOwner,restoreSubscriber,previous,handle,serial,[this]{return std::span<const std::uint8_t>(players);}}; }
    // 저장/연결 효과의 요청만 기록하고 원문의 후보 선택이나 성공 표식을 대신 쓰지 않는다.
    BattleReconnectHooks Hooks() {
        BattleReconnectHooks hooks; // 선택되지 않은 효과도 실제 통지의 부재를 관찰할 수 있게 연결한다.
        hooks.battleFinished=[]{return false;};hooks.checking=[]{return false;};
        hooks.closeAll=[this]{trace.emplace_back("close-all");};hooks.readSaved=[this]{trace.emplace_back("read-saved");};
        hooks.takeServer=[this]{++takeovers;trace.emplace_back("take-server");};hooks.deleteSaved=[this]{trace.emplace_back("delete");};
        hooks.setHandle=[this](auto name){CHECK(name=="Saved");trace.emplace_back("handle");};hooks.log=[this](auto){trace.emplace_back("log");};
        hooks.gamePort=[this]{trace.emplace_back("native-port");return nativePort;};hooks.localSp=[]{return 750.0F;};
        hooks.assertion=[](auto,auto){CHECK(false);};hooks.serialAlive=[](auto){return false;};hooks.tellNotRestart=[]{return 99U;};
        return hooks;
    }
};

// 게임 정지와 관계없는 실제 로비 대기 시각이다.
double RouteNow() { return std::chrono::duration<double>(std::chrono::steady_clock::now().time_since_epoch()).count(); }
// MOD 없이 세 참가자가 서로 다른 광고 포트를 합의하는 실제 TCP 로비 장면이다.
struct RouteLobbyScene {
    std::array<std::shared_ptr<std::array<std::uint8_t,1620>>,3> players; // 각 로비보다 오래 사는 독립 Player9 자료다.
    std::array<std::unique_ptr<LanBattleLobby>,3> lobbies; // 실제 제어 소켓과 callback을 먼저 반납한다.
    std::uint32_t lobbyPort=0; // 이 검사에서 실제로 바인드한 제어 포트다.
    // 게임 listen 포트는 광고만 하며 게임 서버나 Native World를 실행하지 않는다.
    RouteLobbyScene() {
        for(auto& owner:players)owner=std::make_shared<std::array<std::uint8_t,1620>>(); // 주소/수명을 세 참가자별로 구별한다.
        static std::uint32_t next=52000+static_cast<std::uint32_t>(std::chrono::duration_cast<std::chrono::milliseconds>(std::chrono::steady_clock::now().time_since_epoch()).count()%1000); // 다른 검사와 겹치지 않을 실제 후보 포트다.
        for(unsigned attempt=0;attempt<100;++attempt) { // 점유된 제어 포트만 새 로비 수명으로 건너뛴다.
            lobbies[0]=std::make_unique<LanBattleLobby>(*players[0],players[0],RouteNow);
            try { lobbies[0]->Host(111,"Host",lobbyPort=++next,16799,73);break; }catch(const std::runtime_error&){if(attempt==99)throw;}
        }
        lobbies[1]=std::make_unique<LanBattleLobby>(*players[1],players[1],RouteNow);lobbies[1]->Join(222,"PeerA","127.0.0.1",lobbyPort,16801);
        lobbies[2]=std::make_unique<LanBattleLobby>(*players[2],players[2],RouteNow);lobbies[2]->Join(333,"PeerB","127.0.0.1",lobbyPort,16803);
    }
    // 원래 로비 Poll/ACK/drain의 정상 완료만 기다리며 성공 상태를 주입하지 않는다.
    template<class F> void Wait(F done) {
        for(unsigned step=0;step<5000;++step) { // 외부 상대 없이 자기 loopback 결과를 최대 약5초 기다린다.
            for(auto& lobby:lobbies) { lobby->Poll();if(lobby->Failed())throw std::runtime_error(std::string(lobby->Error())); } // 실패한 실제 제어를 통과로 숨기지 않는다.
            if(done())return;std::this_thread::sleep_for(std::chrono::milliseconds(1));
        }
        throw std::runtime_error("LAN route lobby wait expired");
    }
};
} // namespace

// 목록은 호출자 입력의 수정과 무관하며 같은 포트의 다른 subscriber도 각각 유지한다.
TEST_CASE(LanBattleRoutes_SortedIndependentValuesAndExactFallback) {
    std::array<std::pair<std::uint32_t,std::uint32_t>,3> input{{{333,16803},{111,16799},{222,16799}}}; // 원래 명단 순서와 ID 정렬 순서를 구별한다.
    const LanBattleRoutes routes(input);input[0]={444,1};const auto entries=routes.Entries(); // 생성 뒤 원문 입력 교체가 불변 경로를 바꾸지 않아야 한다.
    CHECK(entries.size()==3 && entries[0].subscriber==111 && entries[1].subscriber==222 && entries[2].subscriber==333);
    CHECK(routes.Find(111)==16799 && routes.Find(222)==16799 && routes.Find(333)==16803 && !routes.Find(444) && !routes.Find(0));
    CHECK(routes.Resolve(333,6799)==16803 && routes.Resolve(999,0xffffffffU)==0xffffffffU);
    const std::array<std::pair<std::uint32_t,std::uint32_t>,0> empty{};const LanBattleRoutes absent(empty); // 구형 전투의 자료 부재도 같은 fallback을 사용할 수 있다.
    CHECK(absent.Entries().empty() && !absent.Find(111) && absent.Resolve(111,0)==0);
}

// 넓은 입력 포트는 uint16 절삭 전 검증하고 원문8명 상한/중복 ID를 거부한다.
TEST_CASE(LanBattleRoutes_RejectsZeroDuplicateAndOutOfRangeBeforeNarrowing) {
    for(const auto item:std::array<std::pair<std::uint32_t,std::uint32_t>,4>{{{0,1},{1,0},{1,65536},{1,0xffffffffU}}}) { // 각각 독립적인 잘못된 경로다.
        const std::array bad{item};CHECK(InvalidRoutes(bad));
    }
    const std::array<std::pair<std::uint32_t,std::uint32_t>,2> duplicate{{{1,6799},{1,6801}}};CHECK(InvalidRoutes(duplicate));
    std::array<std::pair<std::uint32_t,std::uint32_t>,9> overflow{}; // 유효한 각 항목이어도 참가자 상한을 넘으면 거부한다.
    for(std::size_t index=0;index<overflow.size();++index)overflow[index]={static_cast<std::uint32_t>(index+1),6799}; // 중복/0이 아닌 상한 초과 입력이다.
    CHECK(InvalidRoutes(overflow));
    const std::array<std::pair<std::uint32_t,std::uint32_t>,1> maximum{{{0xffffffffU,65535}}};const LanBattleRoutes valid(maximum);CHECK(valid.Find(0xffffffffU)==65535);
}

// 원문 자동/수동 후보 순환은 그대로이며 정상 next7/로그 뒤 실제 선택 ID만 통지한다.
TEST_CASE(LanBattleRoutes_ReconnectSelectionNotifiesAfterNativeWritesAndLog) {
    for(const bool reload:{false,true}) { // 자동은 서버 다음3, 수동은 기존 서버2를 먼저 선택한다.
        ReconnectRouteScene scene;auto hooks=scene.Hooks();std::pair<std::uint32_t,std::uint32_t> selected{}; // 원문이 정한 실제 선택만 저장한다.
        hooks.remoteSelected=[&](auto owner,auto subscriber) { CHECK(scene.blocks[4][0]==7 && scene.blocks[4][31]==scene.nativePort && scene.blocks[4][33]==1 && scene.blocks[4][34]==750);CHECK(scene.trace.back()=="log");selected={owner,subscriber};scene.trace.emplace_back("selected"); };
        const auto originalPlayers=scene.players;CHECK(ReconnectBattle(reload,scene.Globals(),hooks));CHECK(scene.players==originalPlayers && scene.takeovers==0);
        CHECK(selected.first==(reload?2U:3U) && selected.second==(reload?222U:333U) && scene.trace.back()=="selected");
        const auto before=scene.blocks[4];const std::array<std::pair<std::uint32_t,std::uint32_t>,2> input{{{222,16801},{333,16805}}};const LanBattleRoutes routes(input); // 별도 listen 광고는 ephemeral 주소와 무관한 ID 자료다.
        scene.blocks[4][31]=routes.Resolve(selected.second,scene.blocks[4][31]);CHECK(scene.blocks[4][31]==(reload?16801U:16805U) && scene.nativePort==16803);
        for(std::size_t word=0;word<before.size();++word)if(word!=31)CHECK(scene.blocks[4][word]==before[word]); // 후보 주소/복구/SP와 인접 stale DWORD를 전부 보존한다.
    }
}

// 선택 통지가 없어도 기존 caller/fallback이 유지되고 자기 서버 인수에는 원격 통지가 없다.
TEST_CASE(LanBattleRoutes_ReconnectLegacyFallbackAndTakeoverRemainNative) {
    ReconnectRouteScene legacy;CHECK(ReconnectBattle(false,legacy.Globals(),legacy.Hooks()));CHECK(legacy.blocks[4][31]==legacy.nativePort);
    const std::array<std::pair<std::uint32_t,std::uint32_t>,1> unrelated{{{999,65535}}};const LanBattleRoutes routes(unrelated);CHECK(routes.Resolve(333,legacy.blocks[4][31])==legacy.nativePort);
    ReconnectRouteScene own;RoutePut(own.players,180+0x50,9);RoutePut(own.players,360+0x50,0);RoutePut(own.players,540+0x50,0);auto hooks=own.Hooks();unsigned notified=0; // 유효한 유일한 참가자는 실제 자기 ID다.
    hooks.remoteSelected=[&](auto,auto){++notified;};CHECK(!ReconnectBattle(false,own.Globals(),hooks));CHECK(own.takeovers==1 && own.blocks[3][0]==15 && notified==0);
}

// 후행 진단이 실패한 부분 저장은 원격 시작 성공 통지로 게시하지 않는다.
TEST_CASE(LanBattleRoutes_FailedLogDoesNotNotifySelectedTarget) {
    ReconnectRouteScene scene;auto hooks=scene.Hooks();unsigned notified=0; // 원문 next7 부분 효과와 새 통지의 경계를 구별한다.
    hooks.log=[](auto){throw std::runtime_error("선택 로그 실패");};hooks.remoteSelected=[&](auto,auto){++notified;};bool failed=false;
    try { static_cast<void>(ReconnectBattle(false,scene.Globals(),hooks)); }catch(const std::runtime_error&){failed=true;}
    CHECK(failed && notified==0 && scene.blocks[4][0]==7 && scene.blocks[4][31]==scene.nativePort);
}

// 모드 없는 실제 세 참가자 로비가 서로의 광고 포트까지 동일하게 다음 요청에 인계한다.
TEST_CASE(LanBattleRoutes_RealTcpLobbyTransfersAllPortsWithoutMods) {
    RouteLobbyScene scene;scene.Wait([&]{return std::all_of(scene.lobbies.begin(),scene.lobbies.end(),[](const auto& lobby){return lobby->Participants().size()==3;});});scene.lobbies[0]->Start();
    std::array<std::optional<LanLobbyBattle>,3> battles; // 각 실제 ACK/drain 완료 결과를 독립 소유한다.
    scene.Wait([&]{for(std::size_t index=0;index<battles.size();++index)if(!battles[index])battles[index]=scene.lobbies[index]->TakeBattle();return std::all_of(battles.begin(),battles.end(),[](const auto& battle){return battle.has_value();});}); // 정상 제어 결과만 한 번 소비한다.
    CHECK(battles[0]->zone.size()==15+3*71 && battles[1]->zone.empty() && battles[2]->zone.empty()); // 기존 원문 wire 폭을 늘리지 않는다.
    for(const auto& battle:battles) { // 자기/host 외의 다른 peer 경로도 세 참가자가 모두 보유해야 한다.
        CHECK(!battle->mods && battle->gamePort==16799 && battle->routes && battle->routes->Entries().size()==3);
        if(!battle->routes)throw std::runtime_error("Missing taken LAN routes");
        CHECK(battle->routes->Find(111)==16799 && battle->routes->Find(222)==16801 && battle->routes->Find(333)==16803);
        const auto entries=battle->routes->Entries(),baseline=battles[0]->routes->Entries(); // 서로 다른 owner가 보유한 목록도 같은 정렬 값이어야 한다.
        CHECK(entries.size()==baseline.size() && std::equal(entries.begin(),entries.end(),baseline.begin(),[](const auto& left,const auto& right){return left.subscriber==right.subscriber&&left.port==right.port;}));
    }
    for(auto& lobby:scene.lobbies)lobby.reset(); // 제어 소켓과 callback을 먼저 반납한다.
    for(auto& owner:scene.players)owner.reset(); // 원래 Player 자료를 반납해도 값 사본은 살아 있어야 한다.
    CHECK(battles[1]->routes->Resolve(333,6799)==16803 && battles[2]->routes->Resolve(222,6799)==16801);
}
