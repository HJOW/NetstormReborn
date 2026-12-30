// 실제 대기실 TCP에서 고정 MOD 구성과 Join/명단/시작 인계를 검사한다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <winsock2.h>
#include <windows.h>
#include "TestSupport.h"
#include "client/LanBattleLobby.h"
#include "client/ModLanSnapshot.h"
#include "client/ModLanAdmission.h"
#include "client/LocalTcpTransport.h"
#include <array>
#include <bit>
#include <chrono>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <thread>

namespace { // 게임/원본/사용자 저장 없이 자기 loopback 소켓만 만든다.
using namespace netstorm::client; // 실제 대기실을 그대로 검사한다.
using namespace netstorm::client::modding; // 불변 전투 원문 사본이다.
using namespace netstorm::platform; // 고정 공통 JSON 값이다.
using namespace netstorm::platform::modding; // 검증 결과와 신뢰 실행 원문이다.
// 고정 벡터/신뢰 원문만 읽으며 사용자 entry를 실행하지 않는다.
std::string Read(const std::filesystem::path& path){std::ifstream file(path,std::ios::binary);if(!file)throw std::runtime_error("Missing lobby fixture");return {std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};}
// 공통 검증 벡터의 원문을 고정하고 네 불일치 사례만 독립적으로 바꾼다.
std::shared_ptr<const ModLanSnapshot> Frozen(int difference=-1){
    if(difference==0)return FreezeModLanSnapshot({},{});
    const auto root=std::filesystem::path(NETSTORM_MOD_LOBBY_ROOT);const auto vectors=Json::Parse(Read(root/"shared/modding/lan-v1/conformance/config-vectors.json"));CHECK(vectors.has_value());
    ModPackageResult package;package.succeeded=true;package.normalized=(*vectors)["cases"].Items()[1]["normalizedPackages"].Items()[0].AsString();package.package=*Json::Parse(package.normalized);
    if(difference==1){auto manifest=package.package["manifest"];manifest.Set("version","2.0.0");package.package.Set("manifest",std::move(manifest));package.normalized=package.package.Dump();}
    if(difference==2){auto modules=package.package["modules"];const auto entry=package.package["manifest"]["entry"].AsString();modules.Set(entry,modules[entry].AsString()+"\n// 내용 차이");package.package.Set("modules",std::move(modules));package.normalized=package.package.Dump();}
    ModRuntimeSources sources{Read(root/"cpppj/assets/modding/v0/mod-api.js"),Read(root/"cpppj/assets/modding/v0/mod-math.js")};if(difference==3)sources.math+="\n// 실행 자료 차이";
    return FreezeModLanSnapshot({std::move(package)},std::move(sources));
}
// 게임 pause와 관계없는 실제 대기실 벽시각을 공급한다.
double Now(){return std::chrono::duration<double>(std::chrono::steady_clock::now().time_since_epoch()).count();}
// 독립 Player 주소/수명과 실제 host/client 대기실 한 쌍이다.
struct Pair {
    std::shared_ptr<std::array<std::uint8_t,1620>> hostPlayers=std::make_shared<std::array<std::uint8_t,1620>>(),peerPlayers=std::make_shared<std::array<std::uint8_t,1620>>(); // 원문 Player9 폭의 독립 자료다.
    std::unique_ptr<LanBattleLobby> host,peer; // callback보다 뒤에 실제 소켓을 반납한다.
    std::uint32_t port=0; // 이 검사만 연 loopback 포트다.
    // 겹치지 않는 loopback 포트를 골라 호스트와 참가자 대기실을 여는 시험 쌍이다.
    Pair(std::shared_ptr<const ModLanSnapshot> a,std::shared_ptr<const ModLanSnapshot> b,std::uint32_t hostPort=6801,std::uint32_t peerPort=6801){
        static unsigned next=49000+static_cast<unsigned>(GetTickCount64()%1000);
        for(unsigned attempt=0;attempt<4;++attempt){ // 최초 한 번/최대3회 재시도하며 Windows의 연속 예약 구간도 건너뛴다.
            if(attempt)next+=251;if(next>64000)next=39000; // 인접100포트를 모두 시도하다 같은 OS 예약 구간에서 소진하지 않는다.
            host=std::make_unique<LanBattleLobby>(*hostPlayers,hostPlayers,Now,a);port=++next;
            try{host->Host(111,"Host",port,hostPort,42);break;}catch(const std::runtime_error&){if(attempt==3)throw;}
        }
        peer=std::make_unique<LanBattleLobby>(*peerPlayers,peerPlayers,Now,std::move(b));peer->Join(222,"Peer","127.0.0.1",port,peerPort);
    }
    template<class F> void Wait(F done){for(unsigned step=0;step<5000;++step){host->Poll();peer->Poll();if(done())return;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("Lobby MOD wait expired");} // 실제 대기만 최대 약5초 수행한다.
};
// 잘못된 명단 ID만 바꿀 수 있도록 독립적으로 정수 폭을 작성한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,std::size_t width=4){for(std::size_t n=0;n<width;++n)bytes[at+n]=static_cast<std::uint8_t>(value>>(n*8));} // 지정 little endian 필드만 쓴다.
// 정상 Welcome 뒤 다른 전투의 Roster/Start를 보내는 독립 실제 TCP 상대다.
struct ControlServer {
    std::array<std::uint8_t,1620> players{}; // 대기실 전용 원문 Player9 자료다.
    bool server=true,wrongRoster=false; // 실제 권한과 잘못된 명단을 보낼 시점이다.
    std::uint32_t port=0,token=0; // 현재 listener와 실제 Join을 받은 노드다.
    std::uint32_t advertisedPort=6801; // 최초 서버 제어의 포트0 거부도 독립 상대에서 검사한다.
    unsigned acknowledgments=0; // 잘못된 Start에 ACK가 생기는지 관찰한다.
    std::shared_ptr<const ModLanSnapshot> mods=Frozen(); // client와 같은 고정 구성을 제시한다.
    std::unique_ptr<LocalTcpTransport> tcp; // callback 관찰 값보다 먼저 소멸한다.
    // 명단을 일부러 틀리게 보낼 수 있는 제어 서버를 실제 TCP로 연다.
    explicit ControlServer(bool badRoster):wrongRoster(badRoster){
        netstorm::o::PacketDispatchHooks hooks;hooks.now=[]{return 1U;};hooks.record=[](auto&,auto,auto){};hooks.terminate=[this](auto& connection){tcp->Close(std::bit_cast<std::int32_t>(connection.sender));};hooks.close=[](auto&){};hooks.release=[](auto&){};
        tcp=std::make_unique<LocalTcpTransport>(players,server,std::move(hooks));auto policy=std::make_shared<ModLanAdmissionPolicy>();policy->rules={false,false,true};policy->offer=[this](bool)->std::optional<ModLanOffer>{return ModLanOffer{mods->config,42,0};};tcp->SetModAdmission(std::move(policy));
        tcp->Dispatch().Version(0x87,1,0);tcp->Dispatch().RequireLength(0x87,0xffff);tcp->Dispatch().Register(0x87,[this](auto,auto& connection,auto packet){
            CHECK(packet.size()>=11);if(packet[8]==1){token=tcp->Registry()->TokenFor(connection);Send(2,wrongRoster?43:42,advertisedPort);}else if(packet[8]==4)++acknowledgments;
        }); // 실제 Join 뒤에만 명단을 보내며 ACK는 별도로 센다.
        static unsigned next=51000+static_cast<unsigned>(GetTickCount64()%1000);
        for(unsigned attempt=0;attempt<100;++attempt){try{tcp->Listen(port=++next,"127.0.0.1");break;}catch(const std::runtime_error&){if(attempt==99)throw;}} // 점유된 포트만 새 후보로 건너뛴다.
    }
    // 원문 Zone의 나머지 필드는 유효하게 유지하고 전투 ID 하나만 지정한다.
    void Send(std::uint8_t command,std::uint32_t battle,std::uint32_t gamePort=6801){
        std::vector<std::uint8_t> packet(11+157);packet[0]=1;packet[1]=0x87;Put(packet,2,static_cast<std::uint32_t>(packet.size()),2);packet[4]='N';packet[5]='R';packet[6]='L';packet[7]='1';packet[8]=command;Put(packet,9,gamePort,2);
        auto zone=std::span<std::uint8_t>(packet).subspan(11);zone[0]=1;zone[1]=0x1a;Put(zone,2,157,2);Put(zone,4,0xb8000112U);Put(zone,10,battle);zone[14]=2;
        for(unsigned n=0;n<2;++n){const auto at=15+n*71;zone[at]=static_cast<std::uint8_t>(n);Put(zone,at+1,n?222:111);zone[at+9]=n?'P':'H';} // 고유 슬롯/ID/비어 있지 않은 이름을 작성한다.
        tcp->Registry()->SendDirect(token,packet);
    }
    template<class F> void Wait(LanBattleLobby& peer,F done){for(unsigned step=0;step<5000;++step){tcp->Poll();peer.Poll();tcp->Flush();if(done())return;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("Control lobby wait expired");} // 실제 TCP 결과만 기다린다.
};
// 독립 상대의 가변 제어를 작성하며 제품의 Envelope encoder를 재사용하지 않는다.
std::vector<std::uint8_t> Control(std::uint8_t command,std::uint32_t port,std::span<const std::uint8_t> payload){
    std::vector<std::uint8_t> packet(11+payload.size());packet[0]=1;packet[1]=0x87;Put(packet,2,static_cast<std::uint32_t>(packet.size()),2);packet[4]='N';packet[5]='R';packet[6]='L';packet[7]='1';packet[8]=command;Put(packet,9,port,2);std::copy(payload.begin(),payload.end(),packet.begin()+11);return packet;
}
} // namespace

// 합의한 ID와 로컬 고정 원문은 대기실을 닫아도 다음 요청에서 유지된다.
TEST_CASE(ModLanLobby_MatchingSourcesAndBattleSurviveTakeBattle){
    const auto a=Frozen(),b=Frozen();Pair pair(a,b);pair.Wait([&]{return pair.host->Participants().size()==2&&pair.peer->Participants().size()==2;});pair.host->Start();
    std::optional<LanLobbyBattle> host,peer;pair.Wait([&]{if(!host)host=pair.host->TakeBattle();if(!peer)peer=pair.peer->TakeBattle();return host&&peer;});
    CHECK(host->mods==a&&peer->mods==b&&host->battleId==42&&peer->battleId==42);CHECK(host->zone.size()==157&&peer->zone.empty());
    pair.host.reset();pair.peer.reset();CHECK(host->mods->packages.size()==1&&peer->mods->config.sha256==host->mods->config.sha256);CHECK(!host->mods->sources.api.empty());
}
// 네 차이는 Join/명단 등록 전에 거부하고 host는 다른 정상 참가자를 받을 수 있다.
TEST_CASE(ModLanLobby_FourMismatchesRefuseBeforeRosterAndHostCanContinue){
    const std::array<std::string_view,4> reasons{"modListMismatch","modVersionMismatch","modContentMismatch","modRuntimeMismatch"}; // 고정 분류 순서다.
    for(int kind=0;kind<4;++kind){ // 실제 TCP에서 네 독립 구성 차이를 검사한다.
        Pair pair(Frozen(),Frozen(kind));pair.Wait([&]{return !pair.host->Error().empty()&&!pair.peer->Error().empty();});
        CHECK(pair.peer->Error().starts_with(reasons[kind]));CHECK(pair.host->Participants().size()==1&&pair.peer->Participants().empty());CHECK(!pair.peer->TakeBattle());
        pair.peer.reset();pair.peer=std::make_unique<LanBattleLobby>(*pair.peerPlayers,pair.peerPlayers,Now,Frozen());pair.peer->Join(333,"Valid","127.0.0.1",pair.port,6801);
        pair.Wait([&]{return pair.host->Participants().size()==2&&pair.peer->Participants().size()==2;});CHECK(pair.host->Error().empty()&&pair.peer->Error().empty());
        pair.host->Start();std::optional<LanLobbyBattle> host,peer;pair.Wait([&]{if(!host)host=pair.host->TakeBattle();if(!peer)peer=pair.peer->TakeBattle();return host&&peer;});
    }
}
// 빈 host도 활성 상대의 구성을 확인해 모드 없는 게임으로 잘못 시작하지 않는다.
TEST_CASE(ModLanLobby_EmptyHostRefusesActivePeer){Pair pair(Frozen(0),Frozen());pair.Wait([&]{return !pair.peer->Error().empty();});CHECK(pair.peer->Error().starts_with("modListMismatch"));CHECK(pair.host->Participants().size()==1&&!pair.peer->TakeBattle());}
// 빈 구성 명시 합의와 확장 정책이 없는 기존 대기실을 모두 유지한다.
TEST_CASE(ModLanLobby_ExplicitEmptyAndLegacyCanStart){
    for(bool explicitEmpty:{false,true}){ // 기존 정책 없음과 새 빈 구성 한 쌍을 각각 검사한다.
        Pair pair(explicitEmpty?Frozen(0):nullptr,explicitEmpty?Frozen(0):nullptr);pair.Wait([&]{return pair.host->Participants().size()==2&&pair.peer->Participants().size()==2;});pair.host->Start();
        std::optional<LanLobbyBattle> host,peer;pair.Wait([&]{if(!host)host=pair.host->TakeBattle();if(!peer)peer=pair.peer->TakeBattle();return host&&peer;});
        CHECK(bool(host->mods)==explicitEmpty&&bool(peer->mods)==explicitEmpty);CHECK(host->battleId==42&&peer->battleId==42);
    }
}
// 정상 명단이 있는 host는 제3자의 거부 경고를 남긴 상태에서도 시작할 수 있다.
TEST_CASE(ModLanLobby_HostStartsExistingRosterWhileRejectionWarningRemains){
    Pair pair(Frozen(),Frozen());pair.Wait([&]{return pair.peer->Participants().size()==2;});auto players=std::make_shared<std::array<std::uint8_t,1620>>();LanBattleLobby bad(*players,players,Now,Frozen(2));bad.Join(333,"Bad","127.0.0.1",pair.port,6801);
    pair.Wait([&]{bad.Poll();return !pair.host->Error().empty()&&!bad.Error().empty();});CHECK(!pair.host->Failed()&&bad.Failed());CHECK(pair.host->Participants().size()==2);pair.host->Start();
    std::optional<LanLobbyBattle> host,peer;pair.Wait([&]{if(!host)host=pair.host->TakeBattle();if(!peer)peer=pair.peer->TakeBattle();return host&&peer;});CHECK(!pair.host->Error().empty()&&!pair.host->Failed());
}
// 유효한 입장 뒤에도 다른 Roster/Start 식별자는 ACK/전투 인계 전에 거부한다.
TEST_CASE(ModLanLobby_RosterAndStartMustMatchWelcomeBattle){
    for(bool wrongRoster:{false,true}){ // 정상 명단 후 잘못된 Start와 최초 잘못된 Roster를 각각 확인한다.
        ControlServer server(wrongRoster);auto players=std::make_shared<std::array<std::uint8_t,1620>>();LanBattleLobby peer(*players,players,Now,Frozen());peer.Join(222,"Peer","127.0.0.1",server.port,6801);
        if(!wrongRoster){server.Wait(peer,[&]{return peer.Participants().size()==2;});server.Send(3,43);}
        server.Wait(peer,[&]{return peer.Failed();});CHECK(!peer.TakeBattle()&&server.acknowledgments==0);if(wrongRoster)CHECK(peer.Participants().empty());
    }
}
// 시작 ACK 전에 끊긴 대기실은 진행 중 경고와 구별한 전체 실패로 남긴다.
TEST_CASE(ModLanLobby_DisconnectBeforeStartAckIsFatal){Pair pair(Frozen(),Frozen());pair.Wait([&]{return pair.peer->Participants().size()==2;});pair.host->Start();pair.peer->Close();pair.Wait([&]{return pair.host->Failed();});CHECK(pair.host->Starting()&&!pair.host->Error().empty()&&!pair.host->TakeBattle());}

// 별도 listen 광고 포트를 Zone에 보존하되 두 게임 요청의 대상은 host 포트다.
TEST_CASE(ModLanLobby_DifferentPeerPortsPreserveZoneAndHostTarget){
    for(bool modded:{false,true}){ // 기존 무정책과 MOD 합의에 같은 포트 규칙을 적용한다.
        for(const auto ports:std::array<std::pair<std::uint32_t,std::uint32_t>,2>{{{6801,6803},{65535,1}}}){ // 유효 범위 양끝과 일반 서로 다른 포트를 검사한다.
            Pair pair(modded?Frozen():nullptr,modded?Frozen():nullptr,ports.first,ports.second);pair.Wait([&]{return pair.peer->Participants().size()==2;});const auto address="127.0.0.1:"+std::to_string(ports.second);
            CHECK(pair.host->Participants()[1].address==address&&pair.peer->Participants()[1].address==address);pair.host->Start();std::optional<LanLobbyBattle> host,peer;pair.Wait([&]{if(!host)host=pair.host->TakeBattle();if(!peer)peer=pair.peer->TakeBattle();return host&&peer;});
            CHECK(host->gamePort==ports.first&&peer->gamePort==ports.first&&host->battleId==peer->battleId);CHECK(std::string(reinterpret_cast<const char*>(host->zone.data()+127))==address);
        }
    }
}
// 최초 포트0과 정상 명단 뒤 host 포트 변경은 ACK/시작 전에 거부한다.
TEST_CASE(ModLanLobby_ZeroOrChangedHostPortCannotStart){
    for(bool changed:{false,true}){ // 잘못된 최초 포트와 뒤늦은 변경을 구별한다.
        ControlServer server(false);if(!changed)server.advertisedPort=0;auto players=std::make_shared<std::array<std::uint8_t,1620>>();LanBattleLobby peer(*players,players,Now,Frozen());peer.Join(222,"Peer","127.0.0.1",server.port,6803);
        if(changed){server.Wait(peer,[&]{return peer.Participants().size()==2;});server.Send(3,42,6802);}
        server.Wait(peer,[&]{return peer.Failed();});CHECK(!peer.TakeBattle()&&server.acknowledgments==0);if(!changed)CHECK(peer.Participants().empty());
    }
}
// 가입 때 광고한 포트를 바꾼 첫 ACK는 host의 정상 시작 확인으로 세지 않는다.
TEST_CASE(ModLanLobby_ChangedPeerPortAckCannotCompleteHostStart){
    Pair pair(Frozen(),Frozen());pair.peer.reset();pair.peer=std::make_unique<LanBattleLobby>(*pair.peerPlayers,pair.peerPlayers,Now); // 정상 상대 대신 독립 제어 상대 한 명만 가입시킨다.
    std::array<std::uint8_t,1620> players{};bool server=false;std::unique_ptr<LocalTcpTransport> tcp;netstorm::o::PacketDispatchHooks hooks;hooks.now=[]{return 1U;};hooks.record=[](auto&,auto,auto){};hooks.terminate=[&](auto& connection){tcp->Close(std::bit_cast<std::int32_t>(connection.sender));};hooks.close=[](auto&){};hooks.release=[](auto&){};
    tcp=std::make_unique<LocalTcpTransport>(players,server,std::move(hooks));const auto frozen=Frozen();auto policy=std::make_shared<ModLanAdmissionPolicy>();policy->rules={false,false,true};policy->offer=[frozen](bool)->std::optional<ModLanOffer>{return ModLanOffer{frozen->config,42,0};};tcp->SetModAdmission(std::move(policy));
    tcp->Dispatch().Register(1,[&](auto,auto& connection,auto){std::array<std::uint8_t,36> payload{};Put(payload,0,333);payload[4]='X';auto packet=Control(1,6802,payload);tcp->Registry()->SendDirect(tcp->Registry()->TokenFor(connection),packet);});
    bool changedAck=false; // 실제 Start 수신 뒤에만 잘못된 광고 포트 ACK를 보낸다.
    tcp->Dispatch().Version(0x87,1,0);tcp->Dispatch().RequireLength(0x87,0xffff);tcp->Dispatch().Register(0x87,[&](auto,auto& connection,auto packet){if(packet.size()>=25&&packet[8]==3){auto ack=Control(4,6803,packet.subspan(21,4));tcp->Registry()->SendDirect(tcp->Registry()->TokenFor(connection),ack);changedAck=true;}});
    CHECK(tcp->Connect("127.0.0.1",pair.port,9));pair.Wait([&]{tcp->Poll();tcp->Flush();return pair.host->Participants().size()==2;});CHECK(pair.host->Participants()[1].subscriber==333);pair.host->Start();pair.Wait([&]{tcp->Poll();tcp->Flush();return pair.host->Failed();});CHECK(changedAck&&!pair.host->TakeBattle());
}
