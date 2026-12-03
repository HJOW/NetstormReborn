// 실제 CPP41h 채팅24사례와 TCP3peer의 논리/원시 송신·제자리 수정을 관측한다.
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

namespace { // 제품 본문을 대체하지 않는 독립 입력/현재 callback 관측이다.
using namespace netstorm::root; // 같은 실제 표/옵션/소유자다.
using namespace netstorm::root::challenge_detail; // 원문 비정렬 필드/packet 생성자다.
// 실제 BYTE와 로그를 TSV 필드로 직렬화한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream output;for(auto byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// UTF-8/CP1252 로그와 개행을 보존한다.
std::string HexText(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 OS accept 준비에만 유한 기한을 적용한다.
std::unique_ptr<SocketDevice> Accept(SocketDevice& listener) { std::unique_ptr<SocketDevice> socket;const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){const auto result=listener.Accept(socket);if(result<0)throw std::runtime_error("CPP chat accept 실패");if(result)return socket;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP chat accept 시간 초과"); }
// 실제 TCP의 EOF까지 전체 접두를 수집하며 packet 경계를 가정하지 않는다.
std::vector<std::uint8_t> Receive(SocketDevice& socket) { std::vector<std::uint8_t> output;std::array<std::uint8_t,4096> buffer{};const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){const auto count=socket.Receive(buffer);if(count<0)return output;if(count)output.insert(output.end(),buffer.begin(),buffer.begin()+count);else std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP chat EOF 시간 초과"); }
// 같은 현재 참가자와 실제 세 TCP 소유권을 보관한다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::vector<std::string> events;std::vector<std::unique_ptr<SocketDevice>> peers;std::vector<std::uint32_t> tokens; // 현재 전역과 독립 peer/전송 token이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[this](bool sending,auto& node,auto bytes,auto length){if(sending)events.push_back("wire\t"+std::to_string(node.sender)+'\t'+Hex(bytes.first(length)));},.log=[this](auto level,auto text){Log(level,text);},.assertion=[this](auto expression,auto,auto line){events.push_back("assert\t"+std::to_string(line)+'\t'+HexText(expression));},.exit=[this](auto code){events.push_back("exit\t"+std::to_string(code));}}}; // 기록/진단 이외 실제 송신 본문은 대체하지 않는다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime{state,transport,store,options,messages,clock,random,{.log=[this](auto level,auto text){Log(level,text);}}};std::uint32_t challenge=store.Create(); // 같은 현재 CCh 실행 부모다.
    // 세 참가자의 실제 TCP만 명시 loopback으로 연결한다.
    Scene() { Put(store.Bytes(challenge),0,1);Put(store.Bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;options.multiLineLimit=6;options.spamTime=2;options.spamCount=3;runtime.InstallPacketObservers();SocketDevice listener;if(!listener.Listen(0))throw std::runtime_error("CPP chat listen 실패");const auto local=listener.LocalAddress();const auto port=(unsigned(local[2])<<8)|local[3];AddressCodec codec;
        for(unsigned id=1;id<=3;++id){auto peer=std::make_unique<SocketDevice>();if(!peer->ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(port)+",c")))throw std::runtime_error("CPP chat connect 실패");const auto token=transport.AdoptTransferredStream(Accept(listener));tokens.push_back(token);peers.push_back(std::move(peer));transport.Connection(token).sender=256+id;transport.SetBuffered(token,true);Put(store.Bytes(challenge),0x2ad8+id*4,token);auto player=Player(id);Put(player,0,id);Put(player,4,id==1?42:id==2?77:99);PutText(player,0x26,id==1?"Source":id==2?"Other":"Observer");Put(player,0x64,1);} // 원문의 활성/연결 상태는 각 사례에서 별도로 바꾼다.
        listener.Close();
    }
    // 같은188BYTE 현재 참가자를 빌린다.
    std::span<std::uint8_t> Player(unsigned id) { return store.Bytes(challenge).subspan(0xd78+id*188,188); }
    // 현재 level과 완성한 로그를 보존한다.
    void Log(std::int32_t level,std::string_view text) { events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text)); }
};
// 수신 입구·명령·줄/빈도·현재 대상/감시자의 실제24사례다.
void Run(unsigned mode) {
    Scene s;std::string message=mode==1?"prefix .test suffix":mode==2?".test1":mode==3||mode==11?"one\ntwo\nthree":mode==4?"한글~4a~4b":"hello";auto input=Packet(0x41,128,128);Put(input,0,3,1);Put(input,5,1,1);Put(input,6,42);Put(input,10,7,2);Put(input,12,static_cast<std::uint32_t>(message.size()+1),2);Put(input,14,2,1);PutText(input,15,"Source");PutText(input,22,message);const auto targets=22+message.size()+1;Put(input,targets,mode==7?123456:77);Put(input,targets+4,mode==15?77:mode==16?99:42);
    if(mode==0){Put(input,14,1,1);Put(input,targets,0);}if(mode==3)s.options.multiLineLimit=1;if(mode==5)s.options.spamCount=1;if(mode==6)s.options.spamTime=0;if(mode==8)Put(s.Player(1),0x74,1,1);if(mode==9||mode==16)Put(s.Player(3),0x75,mode==16?2:1,1);if(mode==10)Put(s.Player(2),0x64,0);if(mode==11){Put(s.Player(1),0x75,1,1);s.options.multiLineLimit=0;s.options.spamCount=1;Put(s.Player(1),0x70,4);}if(mode==12){Put(input,10,0,2);Put(input,12,6,2);PutText(input,15,"hello");Put(input,21,77);Put(input,25,42);}if(mode==13)Put(input,10,0xfff0,2);if(mode==14)Put(input,12,65535,2);if(mode==17)s.state.exitRequested=true;if(mode==18)s.state.modeFlags=0;if(mode==20)s.state.challengeStateCount=100;if(mode==21)Put(s.Player(0),4,77);if(mode==22){Put(s.Player(1),0x75,2,1);s.options.spamCount=1;}if(mode==23){Put(input,10,0xffff,2);Put(input,12,8,2);Put(input,14,1,1);Put(input,22,77);}
    std::string result="ok";try{s.transport.PacketHandlers().InvokeDirect(0x41,mode==19?0xffffff00U:mode==20?13057U:257U,nullptr,input);}catch(const std::out_of_range&){result="range";}catch(const std::logic_error&){result="failure";}s.store.BindNetwork().sendChallenge(s.challenge);std::string events;for(const auto& event:s.events)events+=event+'\n'; // 실제 flush 완료 뒤 snapshot을 만들고 물리를 정규화하지 않는다.
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(s.store.Bytes(s.challenge))<<'\t'<<Hex(s.runtime.SharedPacket())<<'\t'<<Hex(input)<<'\t'<<HexText(events);for(const auto token:s.tokens)s.transport.Close(token);for(auto& peer:s.peers)std::cout<<'\t'<<Hex(Receive(*peer));std::cout<<'\n'; // 실제 EOF까지의 세 채널을 따로 보존한다.
}
}
// 게임/GUI 없이 실제 loopback24사례만 실행한다.
int main() try {for(unsigned mode=0;mode<24;++mode)Run(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
