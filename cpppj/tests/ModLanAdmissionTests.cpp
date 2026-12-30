// 독립 부분 I/O와 실제 loopback TCP로 Native 로그인 전 입장을 검사한다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <winsock2.h>
#include <windows.h>
#include "TestSupport.h"
#include "client/ModLanAdmission.h"
#include "client/ModLanBattle.h"
#include "client/CampaignTransportServices.h"
#include "client/LocalTcpTransport.h"
#include "o/RawTransportPolling.h"
#include <algorithm>
#include <array>
#include <bit>
#include <chrono>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <thread>

namespace { // 검사 자신이 만든 소켓만 열며 게임/원본/사용자 저장을 열지 않는다.
using namespace netstorm::client; // 기존 TCP/registry를 그대로 사용한다.
using namespace netstorm::client::modding; // 입장 제어 상태 장치다.
using namespace netstorm::platform; // 고정 JSON 값이다.
using namespace netstorm::platform::modding; // 공통 구성/해시다.
// 고정 Python 벡터에서 유효한 구성을 읽는다.
ModLanOffer Offer(bool empty=false){if(empty)return {MakeModLanConfig({},{}),42,12345};std::ifstream file(std::filesystem::path(NETSTORM_MOD_ADMISSION_ROOT)/"shared/modding/lan-v1/conformance/config-vectors.json",std::ios::binary);const std::string raw{std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};const auto json=Json::Parse(raw);if(!json)throw std::runtime_error("Admission vectors missing");const auto hex=(*json)["cases"].Items()[1]["wireHex"].AsString();std::vector<std::uint8_t> wire;for(std::size_t at=0;at<hex.size();at+=2)wire.push_back(static_cast<std::uint8_t>(std::stoul(hex.substr(at,2),nullptr,16)));return {DecodeModLanConfig(wire),42,12345};} // ASCII hex만 변환한다.
// 독립 공통 패키지 원문과 배포 신뢰 자료로 실제 전투 사본을 만든다.
std::shared_ptr<const ModLanSnapshot> FrozenBattle(bool empty=false){
    if(empty)return FreezeModLanSnapshot({},{});const auto root=std::filesystem::path(NETSTORM_MOD_ADMISSION_ROOT);
    const auto read=[](const std::filesystem::path& path){std::ifstream file(path,std::ios::binary);if(!file)throw std::runtime_error("Missing battle fixture");return std::string(std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>());}; // 고정 자료만 읽는다.
    const auto vectors=Json::Parse(read(root/"shared/modding/lan-v1/conformance/config-vectors.json"));CHECK(vectors.has_value());ModPackageResult package;package.succeeded=true;package.normalized=(*vectors)["cases"].Items()[1]["normalizedPackages"].Items()[0].AsString();package.package=*Json::Parse(package.normalized);
    return FreezeModLanSnapshot({std::move(package)},{read(root/"cpppj/assets/modding/v0/mod-api.js"),read(root/"cpppj/assets/modding/v0/mod-math.js")});
}
// 선언 차이가 있는 정규 구성을 만들며 guest를 평가하지 않는다.
ModLanOffer Other(int kind){auto offer=Offer();if(kind==0)return Offer(true);auto wire=EncodeModLanConfig(offer.config);const auto old=offer.config.packages[0]; // 유효 digest를 다시 계산하도록 공통 본문의 값만 바꾼다.
    if(kind==1){const auto before=std::vector<std::uint8_t>{'1','.','0','.','0'};const auto found=std::search(wire.begin(),wire.end()-32,before.begin(),before.end());if(found==wire.end()-32)throw std::runtime_error("Version vector missing");*found='2';}
    // 종류에 따라 해시 32바이트를 다른 값으로 바꿔 불일치 제안을 만든다.
    else {const auto target=kind==2?old.sha256:offer.config.runtimeSha256;std::vector<std::uint8_t> bytes;for(std::size_t at=0;at<64;at+=2)bytes.push_back(static_cast<std::uint8_t>(std::stoul(target.substr(at,2),nullptr,16)));const auto found=std::search(wire.begin(),wire.end()-32,bytes.begin(),bytes.end());if(found==wire.end()-32)throw std::runtime_error("Hash vector missing");std::fill(found,found+32,0x11);}
    // 변조한 본문에서 digest를 다시 계산해 끝 32바이트에 써 넣는다.
    const auto digest=ModLanSha256({reinterpret_cast<const char*>(wire.data()),wire.size()-32});for(std::size_t at=0;at<32;++at)wire[wire.size()-32+at]=static_cast<std::uint8_t>(std::stoul(digest.substr(at*2,2),nullptr,16));offer.config=DecodeModLanConfig(wire);return offer;
}
// 실제 send/recv 한 번의 결과만 모사하며 버퍼 소유권을 섞지 않는다.
bool Transfer(ModLanAdmission& from,ModLanAdmission& to,std::size_t chunk=1){const auto out=from.Outgoing();const auto count=std::min({out.size(),to.Wanted(),chunk});if(!count)return false;const std::vector<std::uint8_t> bytes(out.begin(),out.begin()+count);from.Sent(count);to.Received(bytes);return true;}
// 제어 분할 경계를 통과하여 합의 또는 명시 거부까지 진행한다.
void Pump(ModLanAdmission& client,ModLanAdmission& server,std::size_t chunk=1){for(int step=0;step<20000;++step){const bool a=Transfer(client,server,chunk),b=Transfer(server,client,chunk);if((client.Ready()&&server.Ready())||(client.Failed()&&server.Failed()))return;if(!a&&!b)break;}} // 유한 횟수만 대기한다.
// OS 준비와 Native 통지/수신을 각각 관찰하는 실제 TCP 끝점이다.
struct Endpoint {
    std::array<std::uint8_t,1620> players{}; // 원본 Player9 폭이다.
    bool server; // 이 끝점의 현재 권한이다.
    std::uint64_t now=0; // 검사 전용 단조 네트워크 시각이다.
    unsigned connects=0,received=0,closed=0,released=0,terminated=0,accepted=0,rejected=0; // 실제 효과 개수다.
    bool sourceReady=true,closeOnAccept=false; // 준비 대기/재진입 종료를 검사한다.
    bool probeCallbacks=false; // 같은 노드의 직접 Registry 수신 재진입을 검사한다.
    unsigned offerCalls=0,nestedReceives=0; // 정책 재귀와 콜백 대여 중 Native1을 구별한다.
    std::function<void()> onRejected; // 거부 중 새 버퍼를 등록하는 재진입을 검사한다.
    std::uint32_t acceptedSeed=0; // 합의한 호스트 seed다.
    std::vector<std::string> trace; // Native 전후의 실제 순서다.
    std::shared_ptr<netstorm::o::PacketExecutionLedger> ledger=std::make_shared<netstorm::o::PacketExecutionLedger>(); // TCP 반납 뒤에도 실제 진입 계수를 검사한다.
    std::shared_ptr<LocalTcpTransport> tcp; // 다른 관찰 값보다 먼저 반납한다.
    explicit Endpoint(bool role):server(role){tcp=std::make_shared<LocalTcpTransport>(players,server,Hooks());tcp->Dispatch().Register(1,[this](auto sender,auto&,auto){++connects;trace.emplace_back("native1");tcp->Registry()->SendConnectPacket(std::bit_cast<std::int32_t>(sender));});tcp->Dispatch().Version(0x63,1,0);tcp->Dispatch().Register(0x63,[this](auto,auto&,auto packet){CHECK(packet.size()==8&&packet[4]==77);++received;trace.emplace_back("native63");});} // 보관한 초기 packet도 실제 registry에서 송신한다.
    netstorm::o::PacketDispatchHooks Hooks(){netstorm::o::PacketDispatchHooks h;h.execution=ledger;h.now=[]{return 100U;};h.record=[this](auto&,auto packet,auto){trace.push_back("record:"+std::to_string(packet[1]));};h.terminate=[this](auto& connection){++terminated;connection.flags|=0x40;};h.close=[this](auto& connection){CHECK(connection.depth==0);++closed;};h.release=[this](auto&){++released;};return h;} // 기존 효과의 관찰 장치만 공급한다.
    void Policy(ModLanOffer offer,ModLanAdmissionRules rules={}){auto policy=std::make_shared<ModLanAdmissionPolicy>();policy->offer=[this,offer](bool)->std::optional<ModLanOffer>{++offerCalls;if(probeCallbacks)ProbeReceive();return sourceReady?std::optional(offer):std::nullopt;};policy->rules=rules;policy->milliseconds=[this]{return now;};policy->accepted=[this](bool incoming,const auto& value){++accepted;acceptedSeed=value.seed;trace.emplace_back("admitted");if(probeCallbacks)ProbeReceive();if(closeOnAccept)tcp->Close(incoming?-1:9);};policy->rejected=[this](bool,auto code,auto){++rejected;trace.emplace_back(code);if(onRejected)onRejected();};tcp->SetModAdmission(policy);} // 값과 현재 준비 여부만 참조하며 World를 빌리지 않는다.
    void ProbeReceive(){const auto before=connects;auto* connection=tcp->Connection(server?-1:9);CHECK(connection);if(connection){++nestedReceives;static_cast<void>(tcp->Registry()->ReceiveDirect(tcp->Registry()->TokenFor(*connection)));CHECK(connects==before);}} // 정책 콜백의 직접 수신은 Native1을 앞당기지 못한다.
    void Listen(){static unsigned next=47000+static_cast<unsigned>(GetTickCount64()%1000);for(unsigned attempt=0;attempt<100;++attempt){try{tcp->Listen(++next,"127.0.0.1");return;}catch(const std::runtime_error&){if(tcp->LastError()!=WSAEADDRINUSE)throw;}}throw std::runtime_error("No test port");} // 자기 loopback listener만 만든다.
};
// 보관한 원본63h를 Native1에서 보내며 효과는 관찰 receiver에서 확인한다.
std::array<std::uint8_t,8> Initial(){return {1,0x63,8,0,77,0,0,0};}
// 실제 소켓을 최대 약5초만 폴링한다.
template<class F> void Poll(Endpoint& client,Endpoint& server,F done){for(unsigned step=0;step<5000;++step){server.tcp->Poll();client.tcp->Poll();server.tcp->Flush();client.tcp->Flush();if(done())return;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("TCP admission wait expired");}
} // namespace

// 한 바이트씩 송수신해도 세 단계 합의와 호스트 seed가 유지된다.
TEST_CASE(ModLanAdmission_OneByteRequestWelcomeConfirmAgreesSeed){auto host=Offer(),peer=host;peer.seed=0;ModLanAdmission client(false,peer,{},0),server(true,host,{},0);Pump(client,server);CHECK(client.Ready()&&server.Ready());CHECK(client.Accepted().seed==host.seed&&server.Accepted().seed==host.seed);CHECK(client.Outgoing().empty()&&server.Outgoing().empty());client.Tick(kModAdmissionTimeout+1);server.Tick(kModAdmissionTimeout+1);CHECK(client.Ready()&&server.Ready());}
// 서버는 확인을 기다리며 상대 flags가 로컬 전투 검사를 해제하지 못한다.
TEST_CASE(ModLanAdmission_ServerWaitsForConfirmationAndPeerCannotSkipBattleCheck){auto host=Offer();ModLanAdmission client(false,host,{},0),server(true,host,{},0);while(Transfer(client,server,4096)){}CHECK(!client.Ready()&&!server.Ready());while(Transfer(server,client,4096)){}CHECK(!client.Ready()&&!server.Ready());Pump(client,server,4096);CHECK(client.Ready()&&server.Ready());host.battleId++;ModLanAdmission bad(false,host,{false,false,false},0),strict(true,Offer(),{},0);Pump(bad,strict,4096);CHECK(bad.Failed()&&strict.Failed()&&bad.Failure().code=="modBattleMismatch");}
// 목록/버전/내용/신뢰 자료 차이를 양쪽에서 같은 원인으로 거부한다.
TEST_CASE(ModLanAdmission_FourConfigMismatchReasonsRefuseBothEnds){const std::array<std::string,4> codes{"modListMismatch","modVersionMismatch","modContentMismatch","modRuntimeMismatch"};for(int kind=0;kind<4;++kind){ModLanAdmission client(false,Other(kind),{true,false,true},0),server(true,Offer(),{},0);Pump(client,server,3);CHECK(client.Failed()&&server.Failed());CHECK(client.Failure().code==codes[kind]&&server.Failure().code==codes[kind]);}} // 각 불일치를 독립적으로 판정한다.
// 발신/수신 복구 조건의 seed 불일치를 거부하고 같은 seed는 수락한다.
TEST_CASE(ModLanAdmission_RecoverySeedMismatchRefusesAndMatchingSeedPasses){auto peer=Offer();peer.seed++;ModLanAdmission bad(false,peer,{true,true,false},0),host(true,Offer(),{},0);Pump(bad,host);CHECK(bad.Failed()&&host.Failed()&&bad.Failure().code=="modSeedMismatch");ModLanAdmission good(false,Offer(),{true,true,false},0),same(true,Offer(),{},0);Pump(good,same,7);CHECK(good.Ready()&&same.Ready());ModLanAdmission unchecked(false,peer,{},0),strict(true,Offer(),{true,true,false},0);Pump(unchecked,strict);CHECK(unchecked.Failed()&&strict.Failed()&&strict.Failure().code=="modSeedMismatch");}
// 빈 구성만 기존 프레임 접두어를 보존하며 필수 구성은 거부 ACK를 마감한다.
TEST_CASE(ModLanAdmission_LegacyPrefixIsPreservedOnlyForEmptyServer){ModLanAdmission server(true,Offer(true),{},0),required(true,Offer(),{},0);const std::array<std::uint8_t,2> prefix{1,0x63};server.Received(prefix);required.Received(prefix);CHECK(server.Ready()&&server.TakeNativePrefix()==std::vector<std::uint8_t>(prefix.begin(),prefix.end()));CHECK(server.TakeNativePrefix().empty());CHECK(!required.Ready()&&!required.Failed()&&!required.Outgoing().empty());required.Sent(required.Outgoing().size());CHECK(required.Failed()&&required.Failure().code=="modProtocolRequired");}
// 큰 선언 길이와 잘못된 확인이 입장 완료가 되지 않는다.
TEST_CASE(ModLanAdmission_OversizedHeaderAndMalformedConfirmCannotAdmit){ModLanAdmission client(false,Offer(),{},0),server(true,Offer(),{},0);std::vector<std::uint8_t> header(client.Outgoing().begin(),client.Outgoing().begin()+16);std::fill(header.begin()+12,header.end(),255);server.Received(std::span<const std::uint8_t>(header).first(2));server.Received(std::span<const std::uint8_t>(header).subspan(2));CHECK(!server.Ready()&&server.Outgoing().size()<160);server.Sent(server.Outgoing().size());CHECK(server.Failed());ModLanAdmission good(false,Offer(),{},0),other(true,Offer(),{},0);while(Transfer(good,other,4096)){}while(Transfer(other,good,4096)){}auto confirm=std::vector<std::uint8_t>(good.Outgoing().begin(),good.Outgoing().end());confirm.back()^=1;other.Received(std::span<const std::uint8_t>(confirm).first(16));other.Received(std::span<const std::uint8_t>(confirm).subspan(16));CHECK(!other.Ready());other.Sent(other.Outgoing().size());CHECK(other.Failed());}
// 실제 대기 상한과 send 결과 범위를 검사한다.
TEST_CASE(ModLanAdmission_TimeoutAndSendCountAreBounded){ModLanAdmission client(false,Offer(),{},10);bool rejected=false;try{client.Sent(0);}catch(const std::invalid_argument&){rejected=true;}CHECK(rejected);client.Tick(10+kModAdmissionTimeout-1);CHECK(!client.Failed());client.Tick(10+kModAdmissionTimeout);CHECK(client.Failed()&&client.Failure().code=="modAdmissionTimeout"&&client.Outgoing().empty());}
// 실제 TCP에서 입장 전에 Native1과 보관된63h를 보내지 않는다.
TEST_CASE(ModLanAdmission_RealTcpHoldsNative1AndInitial63UntilAgreement){Endpoint server(true),client(false);server.Policy(Offer());auto peer=Offer();peer.seed=0;client.Policy(peer);server.Listen();auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));CHECK(!client.tcp->ModAdmissionReady(9)&&client.connects==0);CHECK(!client.tcp->Send(9,initial));Poll(client,server,[&]{return server.received==1;});CHECK(client.connects==1&&server.connects==1&&client.accepted==1&&server.accepted==1);CHECK(client.acceptedSeed==12345&&client.tcp->ModAdmissionReady(9));CHECK(client.trace.front()=="admitted"&&server.trace.front()=="admitted");CHECK(client.rejected==0&&server.rejected==0);}
// 실제 네 불일치에서 Native1/63h/Native2 없이 반납한다.
TEST_CASE(ModLanAdmission_RealTcpMismatchHasNoNative1Or63AndReleases){for(int kind=0;kind<4;++kind){Endpoint server(true),client(false);server.Policy(Offer());client.Policy(Other(kind),{true,false,true});server.Listen();auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));Poll(client,server,[&]{return client.rejected&&server.rejected;});CHECK(client.connects==0&&server.connects==0&&server.received==0&&client.terminated==0&&server.terminated==0);CHECK(client.closed==1&&client.released==1&&server.closed==1&&server.released==1);CHECK(client.tcp->Registry()->Cleanup().buffers[9]==0&&client.tcp->Registry()->Cleanup().transceivers[9]==0);CHECK(!client.tcp->LastModAdmissionError().empty()&&!server.tcp->LastModAdmissionError().empty());}} // 실제 loopback에서 네 불일치를 확인한다.
// 빈 구성의 기존 상대와 정책 없는 양끝은 원래 Native 전송을 유지한다.
TEST_CASE(ModLanAdmission_RealTcpLegacyAndNoPolicyRemainNative){Endpoint server(true),client(false);server.Policy(Offer(true));server.Listen();auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));Poll(client,server,[&]{return server.received==1;});CHECK(server.accepted==1&&client.accepted==0&&server.connects==1&&client.connects==1);Endpoint oldServer(true),oldClient(false);oldServer.Listen();initial=Initial();CHECK(oldClient.tcp->Connect("127.0.0.1",oldServer.tcp->ListeningPort(),9,initial));Poll(oldClient,oldServer,[&]{return oldServer.received==1;});CHECK(oldServer.connects==1&&oldClient.connects==1&&oldServer.accepted==0&&oldClient.accepted==0);}
// OS 준비와 별개로 실제 전투 자료를 기다리고 제한 시간에 닫는다.
TEST_CASE(ModLanAdmission_RealTcpWaitsForOfferThenTimesOutWithoutNative){Endpoint server(true),client(false);server.Policy(Offer());client.Policy(Offer());client.sourceReady=false;server.Listen();auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));for(int n=0;n<20;++n){server.tcp->Poll();client.tcp->Poll();}CHECK(client.connects==0&&server.connects==0&&client.tcp->Status(9)==1&&!client.tcp->ModAdmissionReady(9));client.now=kModAdmissionTimeout;client.tcp->Poll();CHECK(client.rejected==1&&client.connects==0&&client.closed==1&&client.tcp->LastModAdmissionError()=="modAdmissionTimeout");CHECK(client.tcp->Registry()->Cleanup().buffers[9]==0);} // OS 준비1이어도 입장은 대기한다.
// hook 인계가 대기 정책을 유지하고 수락 콜백의 종료는 Native1을 막는다.
TEST_CASE(ModLanAdmission_RealTcpRebindPreservesPendingPolicyAndCloseInCallback){Endpoint server(true),client(false);server.Policy(Offer());client.Policy(Offer());client.sourceReady=false;server.Listen();auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));server.tcp->Poll();client.tcp->Poll();client.tcp->RebindHooks(client.Hooks());client.sourceReady=true;client.closeOnAccept=true;Poll(client,server,[&]{return client.accepted==1;});CHECK(client.connects==0&&client.closed==1&&client.released==1&&!client.tcp->ModAdmissionReady(9));CHECK(client.tcp->Registry()->Cleanup().buffers[9]==0);}

// Python으로 독립 생성한 네 프레임이 C++ 송신과 정확히 같은지 확인한다.
TEST_CASE(ModLanAdmission_IndependentGoldenFramesMatchExactly){
    std::ifstream file(std::filesystem::path(NETSTORM_MOD_ADMISSION_ROOT)/"shared/modding/lan-v1/conformance/admission-vectors.json",std::ios::binary);
    const std::string raw{std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};const auto json=Json::Parse(raw);CHECK(json.has_value());
    const auto matches=[&](const ModLanAdmission& state,std::string_view name){ // 별도 Python 기대값을 바이트별로 비교한다.
        const auto hex=(*json)["cases"][name].AsString();const auto bytes=state.Outgoing();CHECK(hex.size()==bytes.size()*2);
        for(std::size_t n=0;n<bytes.size();++n)CHECK(bytes[n]==std::stoul(hex.substr(n*2,2),nullptr,16)); // 모든 바이트를 순서대로 검사한다.
    };
    ModLanAdmission client(false,Offer(),{},0),server(true,Offer(),{},0);matches(client,"hello");
    while(Transfer(client,server,4096)){} // 요청 전체를 독립 수신 버퍼에 전달한다.
    matches(server,"welcome");while(Transfer(server,client,4096)){} // 수락 뒤의 확인 프레임만 남긴다.
    matches(client,"confirm");
    ModLanAdmission other(false,Other(2),{},0),refused(true,Offer(),{},0);
    while(Transfer(other,refused,4096)){} // 유효 해시가 있는 다른 내용을 선언한다.
    matches(refused,"contentReject");
}
// 토큰이 달라진 같은 슬롯의 새 복제는 옛 노드가 취소해도 보존한다.
TEST_CASE(ModLanAdmission_DiscardPacketRequiresExactOwnership){
    Endpoint endpoint(false);auto packet=Initial();const auto registry=endpoint.tcp->Registry();
    registry->StoreConnectPacket(9,packet,endpoint.tcp->Dispatch());const auto old=registry->Cleanup().buffers[9];
    registry->StoreConnectPacket(9,packet,endpoint.tcp->Dispatch());const auto fresh=registry->Cleanup().buffers[9];CHECK(old&&fresh&&old!=fresh);
    registry->DiscardConnectPacket(9,old);CHECK(registry->Cleanup().buffers[9]==fresh);
    registry->DiscardConnectPacket(9,fresh);CHECK(registry->Cleanup().buffers[9]==0);
}
// 거부 콜백이 같은 슬롯에 새 초기 패킷을 남겨도 옛 연결 close가 지우지 않는다.
TEST_CASE(ModLanAdmission_RejectCallbackPreservesReplacementPacket){
    Endpoint server(true),client(false);server.Policy(Offer());client.Policy(Other(2));server.Listen();
    std::uint32_t fresh=0; // 재진입으로 만든 새 복제의 실제 토큰이다.
    client.onRejected=[&]{CHECK(client.tcp->Registry()->Cleanup().buffers[9]==0);auto replacement=Initial();client.tcp->Registry()->StoreConnectPacket(9,replacement,client.tcp->Dispatch());fresh=client.tcp->Registry()->Cleanup().buffers[9];};
    auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));
    Poll(client,server,[&]{return client.rejected&&server.rejected;});CHECK(fresh&&client.tcp->Registry()->Cleanup().buffers[9]==fresh);
    CHECK(client.closed==1&&client.released==1&&client.connects==0);client.tcp->Registry()->DiscardConnectPacket(9,fresh);
}

// offer와 accepted 안의 같은 노드 직접 수신이 재귀/조기 Native1을 만들지 않는다.
TEST_CASE(ModLanAdmission_RealTcpPolicyCallbacksCannotReenterNative){
    Endpoint server(true),client(false);server.Policy(Offer());client.Policy(Offer());client.probeCallbacks=true;server.Listen();
    auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));
    Poll(client,server,[&]{return server.received==1;});CHECK(client.offerCalls==1&&client.nestedReceives==2&&client.connects==1);
    CHECK(client.trace.front()=="admitted"&&client.rejected==0&&server.rejected==0);
}

// 최초 송신자는 seed 미정으로 연결하고 수신자는 host 합의를 기다리며0도 유효하다.
TEST_CASE(ModLanBattle_RoleAwareOfferWaitsAndZeroSeedIsValid){
    const auto frozen=FrozenBattle();auto host=std::make_shared<ModLanBattle>(frozen,42,true),peer=std::make_shared<ModLanBattle>(frozen,42,false);const auto a=host->Policy(),b=peer->Policy();
    CHECK(!a->offer(true)&&!a->offer(false)&&!b->offer(true)&&b->offer(false).has_value());CHECK(!b->rulesFor(false).verifySeed);
    host->FreezeHostSeed(0);CHECK(host->Ready()&&a->offer(true)->seed==0&&a->rulesFor(false).verifySeed);bool failed=false;try{host->FreezeHostSeed(1);}catch(const std::logic_error&){failed=true;}CHECK(failed&&host->Seed()==0);
    b->accepted(false,*a->offer(true));CHECK(peer->Ready()&&peer->Seed()==0&&b->offer(true).has_value()&&b->rulesFor(false).verifySeed);
    auto empty=std::make_shared<ModLanBattle>(FrozenBattle(true),42,true);CHECK(!empty->Policy());
}
// 실제 새 TCP는 host 초기화 대기를 끝내고 합의 seed를 저장한 뒤 Native1/63h를 실행한다.
TEST_CASE(ModLanBattle_RealTcpDeferredHostSeedArrivesBeforeNative1){
    Endpoint server(true),client(false);auto a=std::make_shared<ModLanBattle>(FrozenBattle(),42,true),b=std::make_shared<ModLanBattle>(FrozenBattle(),42,false);server.tcp->SetModAdmission(a->Policy());client.tcp->SetModAdmission(b->Policy());server.Listen();const auto clientServices=BindTcpCampaignTransport(client.tcp),serverServices=BindTcpCampaignTransport(server.tcp);
    client.tcp->Dispatch().Register(1,[&](auto sender,auto&,auto){CHECK(b->Ready()&&b->Seed()==0x12345678U);++client.connects;client.tcp->Registry()->SendConnectPacket(std::bit_cast<std::int32_t>(sender));});
    auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));
    // 양쪽 TCP 접속이 끝날 때까지 먼저 기다린다. 그 뒤 여러 번 폴링해도 seed가 정해지기 전에는 합의가 끝나지 않아야 한다(2026-12-27: PC가 바쁘면 접속 전에 확인해 드물게 실패).
    Poll(client,server,[&]{return client.tcp->Status(9)==1&&server.tcp->Status(-1)==1;});
    for(unsigned step=0;step<20;++step){server.tcp->Poll();client.tcp->Poll();}CHECK(client.connects==0&&server.connects==0&&!b->Ready());CHECK(client.tcp->Status(9)==1&&client.tcp->AdmissionStatus(9)==0);CHECK(clientServices.status(9)==0&&serverServices.status(-1)==0&&server.tcp->Status(-1)==1); // 실제 초기화 대기만 진행한다.
    a->FreezeHostSeed(0x12345678U);Poll(client,server,[&]{return server.received==1;});CHECK(client.connects==1&&server.connects==1&&b->Seed()==a->Seed()&&client.tcp->AdmissionStatus(9)==1);CHECK(!a->TakeFailure()&&!b->TakeFailure());CHECK(clientServices.status(9)==1&&serverServices.status(-1)==1);
}
// 복구의 기존 seed/전투 ID 차이는 Native1 전에 닫으며 host 전체를 중단하지 않는다.
TEST_CASE(ModLanBattle_RealTcpKnownSeedOrBattleMismatchIsFatalOnlyOutgoing){
    for(bool badSeed:{false,true}){ // 두 복구 선언 차이를 실제 TCP에서 검사한다.
        Endpoint server(true),client(false);auto a=std::make_shared<ModLanBattle>(FrozenBattle(),42,true,55),b=std::make_shared<ModLanBattle>(FrozenBattle(),badSeed?42:43,false,badSeed?56:55,true);server.tcp->SetModAdmission(a->Policy());client.tcp->SetModAdmission(b->Policy());server.Listen();auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));
        Poll(client,server,[&]{return !client.tcp->LastModAdmissionError().empty();});const auto failure=b->TakeFailure();CHECK(failure&&*failure==(badSeed?"modSeedMismatch":"modBattleMismatch"));CHECK(!b->TakeFailure()&&!a->TakeFailure()&&a->Ready()&&!b->Ready());CHECK(client.connects==0&&server.connects==0&&server.received==0&&client.tcp->Registry()->Cleanup().buffers[9]==0);
    }
}
// 최초 선언은 유지하고 같은 원문의 로컬 오류만 재실행에서 제외한다.
TEST_CASE(ModLanBattle_LocalFaultMaskIsIndependentOfAdmissionAndNextSettings){
    const auto frozen=FrozenBattle();auto battle=std::make_shared<ModLanBattle>(frozen,42,true,5);const auto id=frozen->config.packages.front().id;const auto normalized=frozen->packages.front().normalized;const auto digest=frozen->config.sha256;
    battle->MarkFault(id,"different");battle->MarkFault("unknown.mod",normalized);CHECK(battle->Faulted().empty());battle->MarkFault(id,normalized);CHECK(battle->Faulted().contains(id)&&battle->SessionPackages().empty());CHECK(battle->Policy()->offer(true)->config.sha256==digest&&battle->Ready());
    const auto before=battle->Diagnostics().Dump();CHECK(battle->Diagnostics().Dump()==before);battle->Dispose();battle->MarkFault("unknown.mod",normalized);CHECK(!battle->Ready()&&battle->Faulted().size()==1&&battle->SessionPackages().empty());
}
// 중도에 owner가 사라진 정책은 Native1을 허용하지 않는다.
TEST_CASE(ModLanBattle_ExpiredOrDisposedContextCannotAdmit){
    auto battle=std::make_shared<ModLanBattle>(FrozenBattle(),42,true,5);const auto policy=battle->Policy();const auto offer=*policy->offer(true);battle->Dispose();CHECK(!policy->offer(true));bool failed=false;try{policy->accepted(true,offer);}catch(const std::logic_error&){failed=true;}CHECK(failed);battle.reset();failed=false;try{policy->accepted(true,offer);}catch(const std::logic_error&){failed=true;}CHECK(failed&&!policy->offer(false));
    bool missing=false;try{static_cast<void>(std::make_shared<ModLanBattle>(FrozenBattle(),42,false,std::nullopt,true));}catch(const std::invalid_argument&){missing=true;}CHECK(missing);
}

// 복구 seed만 읽은 VM은 live 입장 합의 전에는 준비되지 않으며 로컬 오류는 한 번만 통지한다.
TEST_CASE(ModLanBattle_RecoveryWaitsForLiveAgreementAndFaultObserverIsMonotone){
    const auto frozen=FrozenBattle();auto battle=std::make_shared<ModLanBattle>(frozen,42,false,0,true);const auto policy=battle->Policy();CHECK(!battle->Ready()&&battle->Seed()==0&&policy->rulesFor(false).verifySeed);
    unsigned changed=0;battle->OnFaultChanged([&]{++changed;throw std::runtime_error("observer fault");});const auto& package=frozen->packages.front();const auto id=frozen->config.packages.front().id;
    battle->MarkFault(id,"different");CHECK(changed==0);battle->MarkFault(id,package.normalized);battle->MarkFault(id,package.normalized);CHECK(changed==1&&battle->Faulted().contains(id)&&battle->SessionPackages().empty()&&!battle->Ready());
    const auto offer=*policy->offer(false);policy->accepted(false,offer);CHECK(battle->Ready()&&battle->Seed()==0&&battle->Faulted().contains(id));battle->Dispose();battle->MarkFault(id,package.normalized);CHECK(changed==1&&!battle->Ready());
}

// 실제 네 거부 뒤 transport를 반납해도 초기 복제와 Native receiver 부재가 구별돼 남는다.
TEST_CASE(PacketExecution_RealTcpFourRejectionsRetainZeroNativeAndHostAcceptsNextPeer){
    const std::array<std::string,4> codes{"modListMismatch","modVersionMismatch","modContentMismatch","modRuntimeMismatch"};
    for(int kind=0;kind<4;++kind){ // 독립 실제 소켓의 각 불일치와 그 뒤 정상 상대를 검사한다.
        Endpoint server(true),client(false);server.Policy(Offer());client.Policy(Other(kind),{true,false,true});server.Listen();auto initial=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,initial));
        Poll(client,server,[&]{return client.rejected==1&&server.rejected==1;});client.tcp.reset();
        for(const auto& ledger:{client.ledger,server.ledger}){ // 양쪽 첫 생성 세대는 닫힘 뒤에도 Native1/실제 F 진입이 모두0이다.
            const auto& snapshot=ledger->Read();CHECK(snapshot.count==1&&snapshot.dropped==0&&snapshot.invalid==0&&!snapshot.overflow);const auto& node=snapshot.nodes[0];CHECK(node.rejected&&node.closed&&!node.admissionReady&&std::string(node.rejectionCode.data())==codes[kind]);CHECK(node.nativeConnect==0&&node.queued==0&&node.dispatched==0);
        }
        CHECK(client.ledger->Read().nodes[0].connectPacketStored==1&&server.ledger->Read().nodes[0].connectPacketStored==0);
        Endpoint good(false);good.Policy(Offer());auto next=Initial();CHECK(good.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,next));Poll(good,server,[&]{return server.received==1;});
        const auto& snapshot=server.ledger->Read();CHECK(snapshot.count==2&&snapshot.nodes[0].rejected&&snapshot.nodes[0].nativeConnect==0&&snapshot.nodes[0].dispatched==0);CHECK(snapshot.nodes[1].admissionReady&&snapshot.nodes[1].nativeConnect==1&&snapshot.nodes[1].dispatchedByType[1]==1&&snapshot.nodes[1].dispatchedByType[0x63]==1);
    }
}
