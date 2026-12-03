// 같은 CPP CCh Login을 실제 이전 TCP 소켓으로 관측한다. 게임/GUI/외부 서버는 열지 않는다.
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include "root/AddressCodec.h"
#include "root/SocketDevice.h"
#include <chrono>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <thread>

namespace { // 제품 본문 대신 독립 입력/장치 반환과 stdout 관측만 제공한다.
using namespace netstorm::root; // 같은 실제 owner·옵션/시계를 사용한다.
using namespace netstorm::root::challenge_detail; // 원문 물리 폭/packet 생성자다.
// TSV의 raw BYTE와 UTF-8 로그를 손실 없이 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return text.str(); }
// 실제 로그의 줄/첫NUL도 출력 필드 경계와 구별한다.
std::string HexText(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 OS accept/EOF 준비만 유한 기한으로 기다린다.
std::unique_ptr<SocketDevice> Accept(SocketDevice& listener) { const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);std::unique_ptr<SocketDevice> socket;while(std::chrono::steady_clock::now()<end){const auto result=listener.Accept(socket);if(result<0)throw std::runtime_error("CPP login accept 실패");if(result)return socket;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP login accept 시간 초과"); }
// TCP 경계를 추정하지 않고 실제 EOF까지 수신한 전체 바이트를 모은다.
std::vector<std::uint8_t> Receive(SocketDevice& socket) { std::vector<std::uint8_t> result;std::array<std::uint8_t,4096> buffer{};const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){auto count=socket.Receive(buffer);if(count<0)return result;if(count)result.insert(result.end(),buffer.begin(),buffer.begin()+count);else std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP login EOF 시간 초과"); }
// 현재 실제 표/소켓 소유권과 callback 교차 순서를 보관한다.
struct Scene {
    unsigned mode;ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::vector<std::string> events;std::unique_ptr<SocketDevice> incoming;std::vector<std::unique_ptr<SocketDevice>> peers; // 현재 입력/전역과 별도 peer 소유권이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[this](bool sending,auto& node,auto bytes,auto length){if(sending)events.push_back("wire\t"+std::to_string(node.sender)+'\t'+Hex(bytes.first(length)));},.log=[this](auto level,auto text){Log(level,text);},.assertion=[this](auto expression,auto,auto line){events.push_back("assert\t"+std::to_string(line)+'\t'+HexText(expression));}}}; // 실제 전송 본문과 observer를 그대로 사용한다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{
        .claimSocket=[this](auto token){events.push_back("claim\t"+std::to_string(token));return std::move(incoming);},
        .blockedSubscriber=[this](auto subscriber){events.push_back("blocked\t"+std::to_string(subscriber));if(mode==21)throw std::runtime_error("selected blocked failure");return mode==5;},
        .markedSubscriber=[this](auto subscriber){events.push_back("marked\t"+std::to_string(subscriber));return true;},
        .banAndSave=[this](auto subscriber){events.push_back("ban\t"+std::to_string(subscriber));},
        .blockedAddress=[this](auto address){events.push_back("blockedAddress\t"+HexText(address));return mode==6;},
        .addressText=[this](auto address,bool flag){events.push_back("address\t"+std::to_string(Read(address,0,2))+'\t'+std::to_string(Read(address,4))+'\t'+std::to_string(flag));return std::string("tcp,127.0.0.1:6799");},
        .parseAddress=[this](const auto& text){events.push_back("parse\t"+HexText(text.value_or("<NULL>")));if(mode==18)throw std::out_of_range("selected parse failure");std::array<std::uint8_t,20> address{};Put(address,4,0x0100007f);return address;},
        .relayRoot=[this](auto zone,auto bytes){events.push_back("relay\t"+std::to_string(zone)+'\t'+Hex(bytes));if(mode==22)throw std::runtime_error("selected relay failure");},
        .guildName=[this](auto subscriber)->std::optional<std::string>{events.push_back("guild\t"+std::to_string(subscriber));return std::nullopt;},
        .log=[this](auto level,auto text){Log(level,text);}}}; // 파일/주소/Root 장치만 고정 계약 입력으로 분리한다.
    std::uint32_t challenge=store.Create();std::vector<std::uint32_t> existing; // 현재 token/기존 참가자 연결이다.
    // 사례마다 독립 실제 소켓/물리를 만들며 첫 게시 번호/토큰 순서를 고정한다.
    explicit Scene(unsigned selected):mode(selected) { Put(store.Bytes(challenge),0,1);Put(store.Bytes(challenge),4,3);Put(store.Bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=6;runtime.InstallPacketObservers();options.autoBanCheaters=1;options.badMajorVersion=6;options.badMinorVersion=0;
        SocketDevice listener;if(!listener.Listen(0))throw std::runtime_error("CPP login listen 실패");const auto local=listener.LocalAddress();const auto port=(unsigned(local[2])<<8)|local[3];AddressCodec codec;
        const auto connect=[&](){auto peer=std::make_unique<SocketDevice>();if(!peer->ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(port)+",c")))throw std::runtime_error("CPP login connect 실패");peers.push_back(std::move(peer));return Accept(listener);}; // 실제 accepted stream만 이전한다.
        if(mode>=15&&mode<=18){const auto token=transport.AdoptTransferredStream(connect());existing.push_back(token);transport.Connection(token).sender=258;transport.SetBuffered(token,true);Put(store.Bytes(challenge),0x2ad8+2*4,token);auto player=Player(2);Put(player,0,2);Put(player,4,77);PutText(player,0x26,"Other");Put(player,0x64,1);}
        incoming=connect();listener.Close();
    }
    // 같은 실제188BYTE 참가자를 빌린다.
    std::span<std::uint8_t> Player(unsigned id) { return store.Bytes(challenge).subspan(0xd78+id*188,188); }
    // callback 로그를 level/UTF-8 전체로 저장한다.
    void Log(std::int32_t level,std::string_view text) { events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text)); }
};
// 성공/거부/중간 실패24사례의 전체 상태·입력·논리/실제 wire를 출력한다.
void Run(unsigned mode) {
    Scene s(mode);auto request=Packet(0x1c,96,96);Put(request,4,10,2);Put(request,6,71,2);Put(request,8,78,2);Put(request,10,3,1);Put(request,11,0x11223344);Put(request,19,1,1);std::fill(request.begin()+20,request.begin()+36,std::uint8_t{});Put(request,36,5,1);Put(request,37,0);Put(request,41,91);Put(request,45,5,1);PutText(request,46,"Alpha");
    if(mode==1)Put(s.store.Bytes(s.challenge),0x2b78,1);if(mode==2)Put(request,45,0,1);if(mode==3)Put(request,45,23,1);if(mode==4){Put(s.Player(4),0x64,1);Put(s.Player(4),4,0x11223344);}if(mode==7||mode==8||mode==12){Put(request,4,6,2);Put(request,6,mode==8?1:0,2);s.options.killLowVersions=mode!=12;}if(mode==9)for(unsigned id=1;id<40;++id){Put(s.Player(id),0x64,1);Put(s.Player(id),4,id);}
    if(mode==10){const std::array<std::uint8_t,11> name{1,'/',':','@','[','_','`','z','{',255,0};Copy(request,46,name);Put(request,45,11,1);}if(mode==11)Put(request,30,141,1);if(mode==13)s.options.mod=std::string("MOD\0ignored",11);
    if(mode==14)for(unsigned id:std::array<unsigned,2>{0,2}){auto battle=s.store.Bytes(s.challenge).subspan(8+id*344,344);Put(battle,0,1);Put(battle,4,id);PutText(battle,0xe1,"Ready");}if(mode==16||mode==17){s.options.useIPReplace=1;s.options.ipFind="find";if(mode==16)s.options.ipReplace="tcp,10.0.0.1:6799";}if(mode==19||mode==23){s.messages.news=mode==19?"Current news":"";s.messages.newsChecksum=0x12345678;}if(mode==20)Put(request,37,0x1f00);
    std::string result="ok";try{s.runtime.Login(s.challenge,3,request);}catch(const std::out_of_range&){result="range";}catch(const std::runtime_error&){result="failure";}
    s.store.BindNetwork().sendChallenge(s.challenge);std::string events;for(const auto& event:s.events)events+=event+'\n'; // 실제 공개 Pump 장치로 flush 뒤 논리 송신 순서와 현재 상태를 함께 관측한다.
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(s.store.Bytes(s.challenge))<<'\t'<<Hex(s.runtime.SharedPacket())<<'\t'<<Hex(request)<<'\t'<<HexText(events);
    std::vector<std::uint32_t> tokens=s.existing;for(unsigned id=1;id<40;++id){const auto token=Read(s.store.Bytes(s.challenge),0x2ad8+id*4);if(token&&std::find(tokens.begin(),tokens.end(),token)==tokens.end())tokens.push_back(token);}for(auto token:tokens)s.transport.Close(token); // 관측 뒤 소켓만 닫고 snapshot CCh/이벤트를 수정하지 않는다.
    for(auto& peer:s.peers)std::cout<<'\t'<<Hex(Receive(*peer));std::cout<<'\n'; // 원시 TCP 채널은 각 EOF까지 독립 수집한다.
}
}
// 창을 만들지 않는 실제 로컬 TCP24사례만 실행한다.
int main() try { for(unsigned mode=0;mode<24;++mode)Run(mode); }catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
