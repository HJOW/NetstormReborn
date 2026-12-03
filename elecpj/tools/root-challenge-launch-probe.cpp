// 실제 CPP 퇴장/재배치와 Ready→StartBattle→종료를 관측한다. TCP 모드는 실제 루프백 두 연결을 쓰고 게임/GUI는 열지 않는다.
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

namespace { // 실제 제품 본문과 독립 입력/관측 출력만 제공한다.
using namespace netstorm::root; // 같은 실제 owner·옵션·물리를 사용한다.
using namespace netstorm::root::challenge_detail; // 원문 폭/메모리 복사를 사용한다.
// 명시 인스턴스화로 private 멤버의 원래 MSVC 심볼을 유지해 빌린다.
template<class Tag,typename Tag::Type Member> struct Access { friend typename Tag::Type Get(Tag) { return Member; } };
// 실제 SailOut 함수 포인터의 형식/조회다.
struct SailTag { using Type=void(ChallengeRuntime::*)(std::uint32_t,std::uint32_t,std::uint32_t,bool);friend Type Get(SailTag); };
// 실제 optional 참가자 선택을 받는 RepositionBattle 함수 포인터다.
struct RepositionTag { using Type=void(ChallengeRuntime::*)(std::uint32_t,std::uint32_t,std::optional<std::uint32_t>);friend Type Get(RepositionTag); };
template struct Access<SailTag,&ChallengeRuntime::SailOut>;
template struct Access<RepositionTag,&ChallengeRuntime::RepositionBattle>;
// 현재 owner에 실제 멤버 포인터를 호출하며 구현/반환을 대체하지 않는다.
template<class Tag,class... Args> decltype(auto) Call(ChallengeRuntime& runtime,Args&&... args) { return (runtime.*Get(Tag{}))(std::forward<Args>(args)...); }
// 원문 바이트 전체를 ASCII hex로 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream text;for(const auto byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);return text.str(); }
// UTF-8 로그도 줄바꿈/첫NUL을 손실 없이 보존한다.
std::string HexText(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 listener가 반환한 소켓만 받아 유한 기한에 준비 실패를 보고한다.
std::unique_ptr<SocketDevice> Accept(SocketDevice& listener) {
    const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);std::unique_ptr<SocketDevice> socket;
    while(std::chrono::steady_clock::now()<end){const auto result=listener.Accept(socket);if(result<0)throw std::runtime_error("CPP 실제 TCP accept 실패");if(result)return socket;std::this_thread::sleep_for(std::chrono::milliseconds(1));} // 준비 전 반복만 실제 OS에 양보한다.
    throw std::runtime_error("CPP 실제 TCP accept 기한 초과");
}
// 실제 EOF까지 원시 TCP 바이트를 모으고 패킷 경계를 가정하지 않는다.
std::vector<std::uint8_t> Receive(SocketDevice& socket) {
    const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);std::vector<std::uint8_t> bytes;std::array<std::uint8_t,4096> buffer{};
    while(std::chrono::steady_clock::now()<end){const auto count=socket.Receive(buffer);if(count<0)return bytes;if(count)bytes.insert(bytes.end(),buffer.begin(),buffer.begin()+count);else std::this_thread::sleep_for(std::chrono::milliseconds(1));} // 실제 수락 접두만 추가하며 EOF/실패를 정상 패킷으로 합성하지 않는다.
    throw std::runtime_error("CPP 실제 TCP EOF 기한 초과");
}
// 같은 실제 프로세스 owner·관측 순서와 선택된 루프백 peer를 보관한다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::vector<std::string> events; // 현재 표/시계/난수와 순서 기록이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[this](bool sending,auto& node,auto bytes,auto length){if(sending)events.push_back("wire\t"+std::to_string(node.sender)+'\t'+Hex(bytes.first(length)));},.log=[this](auto level,auto text){this->Log(level,text);},.assertion=[this](auto expression,auto,auto line){events.push_back("assert\t"+std::to_string(line)+'\t'+HexText(expression));},.endParticipant=[this](auto challenge,auto participant){this->runtime.EndParticipant(challenge,participant);}}}; // 네이티브 소켓은 아래 명시 TCP 모드에서만 연다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{.addressText=[this](auto address,bool mode){events.push_back("address\t"+std::to_string(Read(address,0,2))+'\t'+std::to_string(Read(address,4))+'\t'+std::to_string(mode));return std::string(Read(address,4)==0x0100000a?"tcp,10.0.0.1:6799":"tcp,127.0.0.1:6799");},.localAddress=[this](auto address){events.push_back("local\t"+std::to_string(Read(address,4)));Put(address,4,0x0100000a);},.relayRoot=[this](auto zone,auto bytes){events.push_back("relay\t"+std::to_string(zone)+'\t'+Hex(bytes));},.log=[this](auto level,auto text){this->Log(level,text);}}}; // 주소 formatter/local 장치는 고정 입력 계약으로 포트 변동만 출력에서 분리한다.
    std::uint32_t challenge=store.Create();SocketDevice listener;std::vector<std::unique_ptr<SocketDevice>> peers; // 실제 CCh 소유권/각 peer의 독립 OS 소유권이다.
    // 같은 두 참가자와 비연속 전투 자리0/3을 준비하며 TCP 선택 때만 실제 연결을 이전한다.
    explicit Scene(bool tcp=false) { Put(store.Bytes(challenge),0,1);Put(store.Bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;clock.game=100;runtime.InstallPacketObservers();transport.InstallTerminationReceiver();auto battle=Battle(1);Put(battle,0,1);Put(battle,4,1);const std::array<std::uint8_t,6> identity{1,2,3,4,5,6};Copy(battle,8,identity);Put(battle,0x10,std::bit_cast<std::uint32_t>(128.0f));Put(battle,0x14,std::bit_cast<std::uint32_t>(128.0f));Put(battle,0x18,0xffffffff);Put(battle,0x1c,256);
        for(unsigned member=1;member<=2;++member){auto player=Player(member);Put(player,0,member);Put(player,4,member==1?0xfffffffe:43);PutText(player,0x26,member==1?"ABCDEFGHIJKLMNOPQRSTUVWXYZ123456":"한글");Put(player,0x64,member==1?0x17:3);Put(player,0xa4,1);Put(player,0xa8,member==1?0:3);Put(player,0xb0,10,2);Put(player,0xb2,71,2);Put(player,0xb4,78,2);Put(battle,0x20+(member==1?0:3)*4,member);} // 두 참가자의 소속/버전·긴32BYTE/UTF-8 이름 입력이다.
        if(!tcp)return;if(!listener.Listen(0))throw std::runtime_error("CPP 실제 TCP listen 실패");const auto address=listener.LocalAddress();const auto port=(unsigned(address[2])<<8)|address[3];AddressCodec codec;
        for(unsigned member=1;member<=2;++member){auto peer=std::make_unique<SocketDevice>();const auto destination=codec.Parse("tcp,127.0.0.1:"+std::to_string(port)+",c");if(!peer->ConnectStream(destination))throw std::runtime_error("CPP 실제 TCP connect 실패");const auto token=transport.AdoptTransferredStream(Accept(listener));transport.Lifecycle().sender(token,256+member);Put(store.Bytes(challenge),0x2ad8+member*4,token);transport.SetBuffered(token,true);peers.push_back(std::move(peer));} // 실제 accepted 소켓만 같은 CCh/복합 sender로 게시한다.
        listener.Close();
    }
    // 현재 level/UTF-8 원문을 순서 기록에 추가한다.
    void Log(std::int32_t level,std::string_view text) { events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text)); }
    // 공개 실제 참가자 물리 view다.
    std::span<std::uint8_t> Player(unsigned participant) { return store.Bytes(challenge).subspan(0xd78+participant*188,188); }
    // 공개 실제 전투 물리 view다.
    std::span<std::uint8_t> Battle(unsigned battle) { return store.Bytes(challenge).subspan(8+battle*344,344); }
    // 같은 mutable12BYTE 요청을 실제 Ready receiver로 전달한다.
    void Ready(std::vector<std::uint8_t>& input,std::uint32_t subscriber,std::uint32_t flags) { input=Packet(0x1f,12,12);Put(input,4,subscriber);Put(input,8,flags);transport.PacketHandlers().InvokeDirect(0x1f,257,nullptr,input); }
};
// 순수 퇴장/재배치·Ready 결합/오류 접두18사례를 관측한다.
void Pure(unsigned mode) {
    Scene scene;std::vector<std::uint8_t> input;std::string result="ok";
    if(mode==6)Put(scene.Battle(1),0,0);if(mode==9)Put(scene.Player(1),0,2);if(mode==10){Put(scene.Player(0),0x64,1);Put(scene.Player(0),0xa4,1);Put(scene.Player(0),0xa8,6);}if(mode==11){Put(scene.Player(0),0x10,0x7fc00000);Put(scene.Battle(1),0x10,0x7fc00000);}if(mode==13)Put(scene.Player(1),0x64,0);
    try{
        if(mode==15)scene.Ready(input,43,8);else if(mode==16)scene.Ready(input,0xfffffffe,0x12);else if(mode==17)scene.Ready(input,0,0x10);
        else if(mode==2||mode==6)Call<RepositionTag>(scene.runtime,scene.challenge,1,std::optional<std::uint32_t>{});
        else if(mode==3||mode==4||mode==5||mode==10||mode==13||mode==14)Call<RepositionTag>(scene.runtime,scene.challenge,1,std::optional<std::uint32_t>{mode==3?2U:mode==4||mode==10?0U:mode==5?99U:1U});
        else Call<SailTag>(scene.runtime,scene.challenge,mode==7?40U:1U,mode==8?10U:mode==12?0U:1U,mode==1||mode==8);
    }catch(const std::out_of_range&){result="range";}
    std::string events;for(const auto& event:scene.events)events+=event+'\n'; // 이벤트 경계/빈 로그 열을 그대로 보존한다.
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(scene.store.Bytes(scene.challenge))<<'\t'<<Hex(scene.runtime.SharedPacket())<<'\t'<<scene.random.State()<<'\t'<<Hex(input)<<'\t'<<HexText(events)<<'\n';
}
// 실제 두 TCP peer의 Ready→Start→EndParticipant와 논리/원시 wire·최종 상태를 관측한다.
void Tcp() {
    Scene scene(true);std::vector<std::uint8_t> input;scene.Ready(input,0xfffffffe,0x12);
    for(const auto& event:scene.events)std::cout<<event<<'\n'; // 실제 송신/주소/Root 통지/로그의 교차 순서다.
    std::cout<<"state\t"<<Hex(scene.store.Bytes(scene.challenge))<<"\nscratch\t"<<Hex(scene.runtime.SharedPacket())<<"\nrandom\t"<<scene.random.State()<<"\ninput\t"<<Hex(input)<<'\n';
    for(std::size_t index=0;index<scene.peers.size();++index)std::cout<<"peer\t"<<index+1<<'\t'<<Hex(Receive(*scene.peers[index]))<<'\n'; // 실제 EOF까지 수신한 바이트를 독립 출력한다.
}
}

// pure는 실제 소켓을 열지 않고 tcp만 명시 루프백 두 연결을 연다. 게임/GUI는 어느 모드에서도 열지 않는다.
int main(int argc,char** argv) try {if(argc==2&&std::string_view(argv[1])=="tcp")Tcp();else for(unsigned mode=0;mode<18;++mode)Pure(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
