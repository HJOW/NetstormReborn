// 실제 C++ LocalTcpTransport의 MOD 정책/원본 진입/복제/반납을 자기 loopback TCP로 관측한다.
#define WIN32_LEAN_AND_MEAN // WinSock 헤더 충돌을 피한다.
#define NOMINMAX // 표준 함수의 Windows 매크로 치환을 피한다.
#include <winsock2.h>
#include <windows.h>
#include "client/LocalTcpTransport.h"
#include "client/ModLanAdmission.h"
#include "platform/Json.h"
#include <algorithm>
#include <array>
#include <bit>
#include <chrono>
#include <filesystem>
#include <fstream>
#include <functional>
#include <iostream>
#include <iterator>
#include <thread>
// 원래 검사 helper의 실제 경계 실패는 관측 실패로 전달한다.
#define CHECK(value) do { if(!(value))throw std::runtime_error("CPP TCP 정책 관측 조건 실패: " #value); } while(false)
namespace { // 게임/외부 서버/사용자 저장은 사용하지 않는다.
using namespace netstorm::client;using namespace netstorm::client::modding;using namespace netstorm::platform;using namespace netstorm::platform::modding; // 실제 제품 owner와 입장 형식이다.
Json vectors; // 명시 공통 독립 입력만 한 번 읽는다.
// 고정 hex BYTE만 구성 입력으로 변환한다.
std::vector<std::uint8_t> Bytes(std::string_view hex) { std::vector<std::uint8_t> result;for(std::size_t at=0;at<hex.size();at+=2)result.push_back(static_cast<std::uint8_t>(std::stoul(std::string(hex.substr(at,2)),nullptr,16)));return result; } // 짝수 입력 한 쌍마다 한 BYTE다.
// 실제 구성 decoder로 받은 원래 전투/seed 입력이다.
ModLanOffer Offer(bool empty=false) { return{DecodeModLanConfig(Bytes(vectors["cases"].Items()[empty?0:1]["wireHex"].AsString())),42,12345}; }
// 정규 본문 한 항목만 바꾸고 실제 CNG digest로 확정한다.
ModLanOffer Other(unsigned kind) { if(!kind)return Offer(true);auto value=Offer();auto wire=EncodeModLanConfig(value.config);const auto version=value.config.packages[0].version;const auto target=kind==1?std::vector<std::uint8_t>(version.begin(),version.end()):Bytes(kind==2?value.config.packages[0].sha256:value.config.runtimeSha256);const auto found=std::search(wire.begin(),wire.end()-32,target.begin(),target.end());CHECK(found!=wire.end()-32);if(kind==1)*found='2';else std::fill(found,found+32,static_cast<std::uint8_t>(0x11));const auto digest=Bytes(ModLanSha256({reinterpret_cast<const char*>(wire.data()),wire.size()-32}));std::copy(digest.begin(),digest.end(),wire.end()-32);value.config=DecodeModLanConfig(wire);return value; }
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
// 실제 client의 고정 효과/소유권과 장부만 읽고 OS port/주소/token 숫자는 정규화한다.
void Snapshot(std::string_view name,Endpoint& side) {
    const auto state=side.tcp->Registry()->Cleanup();const auto& ledger=side.ledger->Read();CHECK(ledger.count==1);const auto& node=ledger.nodes[0];
    std::cout<<"tcp\t"<<name<<'\t'<<side.connects<<','<<side.received<<','<<side.closed<<','<<side.released<<','<<side.terminated<<','<<side.accepted<<','<<side.rejected<<','<<side.acceptedSeed<<','<<side.nestedReceives<<'\t'<<bool(state.buffers[9])<<','<<bool(side.tcp->Connection(9))<<'\t'<<side.tcp->LastModAdmissionError()<<'\t'<<node.admissionRequired<<','<<node.admissionReady<<','<<node.rejected<<','<<node.closed<<','<<node.nativeConnect<<','<<node.connectPacketStored<<','<<node.queued<<','<<node.dispatched<<'\n';
}
// 실제 두 끝을 만들고 명시 조건까지 Poll한 뒤 자기 장치만 반납한다.
void Run(unsigned mode) {
    Endpoint server(true),client(false);server.Policy(Offer(mode==8));if(mode!=8)client.Policy(mode>=1&&mode<=4?Other(mode-1):Offer(),{true,false,mode>=1&&mode<=4});
    if(mode==5||mode==6)client.sourceReady=false;if(mode==7)client.probeCallbacks=true;std::uint32_t fresh=0;
    if(mode==9) { client.Policy(Other(2));client.onRejected=[&]{CHECK(client.tcp->Registry()->Cleanup().buffers[9]==0);auto packet=Initial();client.tcp->Registry()->StoreConnectPacket(9,packet,client.tcp->Dispatch());fresh=client.tcp->Registry()->Cleanup().buffers[9];}; }
    server.Listen();auto packet=Initial();CHECK(client.tcp->Connect("127.0.0.1",server.tcp->ListeningPort(),9,packet));
    if((mode>=1&&mode<=4)||mode==9)Poll(client,server,[&]{return client.rejected&&server.rejected;});
    else if(mode==5){Poll(client,server,[&]{return client.tcp->Status(9)==1&&client.offerCalls>0;});client.now=15000;client.tcp->Poll();}
    else if(mode==6){server.tcp->Poll();client.tcp->Poll();client.tcp->RebindHooks(client.Hooks());client.sourceReady=true;client.closeOnAccept=true;Poll(client,server,[&]{return client.accepted==1;});}
    else Poll(client,server,[&]{return server.received==1;});
    Snapshot(std::to_string(mode),client);if(fresh)client.tcp->Registry()->DiscardConnectPacket(9,fresh);
}
}
// 실제 원본 테스트 helper와 같은10가지 OS/정책 경계를 실행한다.
int main(int argc,char** argv) { if(argc!=2)throw std::runtime_error("저장소 경로 필요");std::ifstream file(std::filesystem::path(argv[1])/"shared/modding/lan-v1/conformance/config-vectors.json",std::ios::binary);const std::string raw{std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};const auto value=Json::Parse(raw);CHECK(value);vectors=*value;for(unsigned mode=0;mode<10;++mode)Run(mode); } // 독립 새 owner마다 자기 실제 TCP만 만든다.
