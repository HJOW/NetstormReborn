// 실제 Root 진단32사례와 현재 pending·역방향 TCP/두 게임 시각을 관측한다.
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include "root/RootControl.h"
#include "root/AddressCodec.h"
#include "root/SocketDevice.h"
#include <chrono>
#include <fstream>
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
// 같은 현재 R 표/실제 TCP2peer·제어와 선택 진단을 보관한다.
struct Scene {
    unsigned mode{};bool captureEnabled{},advance{};unsigned captures{};ConnectionState state{};NetworkState network{};Options options{};ClockState clockState{};Clock clock{clockState,[](auto,auto,auto){}};AddressCodec addresses;std::vector<std::string> events;std::vector<std::unique_ptr<SocketDevice>> peers;std::vector<std::uint32_t> tokens; // 현재 실제 전역/시계와 독립 채널이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[this](){if(captureEnabled){++captures;if(advance&&captures==2)clockState.pausedGame=125.75;}return 0U;},.record=[this](bool sending,auto& node,auto bytes,auto length){if(sending)events.push_back("wire\t"+std::to_string(node.sender)+'\t'+Hex(bytes.first(length)));},.log=[this](auto level,auto text){events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text));},.assertion=[this](auto expression,auto file,auto line){events.push_back("assert\t"+std::to_string(line)+'\t'+HexText(expression)+'\t'+HexText(file));},.exit=[this](auto code){events.push_back("exit\t"+std::to_string(code));}}}; // OS 경계 입력/관측만 명시하며 제어/전송/종료는 실제 제품 본문이다.
    RootControl control{state,transport,options,addresses,clock,mode>=25&&mode<=27?std::function<void(std::int32_t,std::string_view)>{}:[this](auto level,auto text){events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text));}}; // 같은 장기 부모와 현재 실제 옵션이다.
    // 두 실제 accepted TCP를 일반1/2 번호에 게시한다.
    explicit Scene(unsigned value):mode(value) { clockState.pauseDepth=1;clockState.pausedGame=123.5;control.Install();transport.InstallTerminationReceiver();options.basePort=-2;options.broadcastPort=6799;SocketDevice listener;if(!listener.Listen(0))throw std::runtime_error("CPP Root listen 실패");const auto local=listener.LocalAddress();const auto port=(unsigned(local[2])<<8)|local[3];AddressCodec codec;for(unsigned id=1;id<=2;++id){auto peer=std::make_unique<SocketDevice>();if(!peer->ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(port)+",c")))throw std::runtime_error("CPP Root connect 실패");const auto token=transport.AdoptTransferredStream(Accept(listener));tokens.push_back(token);peers.push_back(std::move(peer));transport.Connection(token).sender=id;auto& cached=transport.Connection(token).address;cached.fill(0);Put(cached,0,2,2);Put(cached,2,6799>>8,1);Put(cached,3,6799&255,1);Put(cached,4,0x0100007f);Put(cached,16,0x54);transport.SetBuffered(token,true);state.transceivers[id]=token;}listener.Close(); }
    // 현재 Root의 모든 번호표/카운터를 명시 DWORD 순서로 관측한다. 호스트 포인터 padding은 넣지 않는다.
    std::string State() { std::string output;const auto put=[&](std::uint32_t value){for(unsigned byte=0;byte<4;++byte)output+=static_cast<char>(value>>(byte*8));};for(auto value:state.transceivers)put(value);for(auto value:state.pending)put(value);for(auto value:state.challenges)put(value);put(state.pendingCount);put(state.pendingInitialized);put(state.modeFlags);put(state.assertions);put(state.exitRequested);put(state.udpBroadcastId);put(state.ipxBroadcastId);put(static_cast<std::uint32_t>(state.challengeStateCount));return output; }
};
// 실제 진단 입력/현재 캐시만 명시하며 포트/시각은 제품 본문이 해석한다.
void Run(unsigned mode) {
    Scene s(mode);auto packet=Packet(0x11,12,12);Put(packet,4,1);Put(packet,8,0);std::uint8_t type=0x11;std::uint32_t sender=0xffffffffU;auto* connection=&s.transport.Connection(s.tokens[0]);if(mode!=0)s.state.modeFlags=1;
    const bool request=(mode>=12&&mode<=19)||mode==27||mode==30,direct=mode>=20&&mode<=23;if(!request&&!direct&&mode!=0&&mode!=3&&mode!=31){s.state.transceivers[1]=0;s.state.pending[1]=s.tokens[0];s.state.pendingCount=2;s.transport.Connection(s.tokens[0]).sender=0xffffffffU;}if(mode==2||mode==31)s.state.modeFlags=16;if(mode==3||mode==31)Put(packet,4,2);if(mode==4)Put(packet,4,0);if(mode==5)Put(packet,4,0xffffffffU);if(mode==6||mode==7||mode==24||mode==26){Put(packet,8,mode==7?65536U:0xffffffffU);s.captureEnabled=true;s.advance=mode==6||mode==7;}if(mode==8)s.state.pending[1]=0;if(mode==9)sender=0xffffffe0U;if(mode==10)sender=1;if(mode==11){s.state.exitRequested=true;s.state.modeFlags=0;packet.clear();}
    if(request){type=0x12;sender=1;if(mode==12)s.state.modeFlags=0;if(mode==14)s.state.modeFlags=16;if(mode==15){sender=0xffffffffU;connection=nullptr;s.state.transceivers[1]=0;s.state.pending[1]=s.tokens[0];s.state.pendingCount=2;s.transport.Connection(s.tokens[0]).sender=0xffffffffU;}if(mode==16)connection=nullptr;if(mode==17)s.state.exitRequested=true;if(mode==18)sender=256;if(mode==19)s.state.transceivers[1]=0;if(mode==30)packet.clear();}
    if(mode==20)s.state.modeFlags=0;if(mode==21)s.state.modeFlags=0x13;if(mode==22||mode==23)s.state.modeFlags=2;if(direct){s.captureEnabled=true;s.advance=mode==20||mode==22;}if(mode==23||mode==24){for(auto& token:s.state.transceivers)token=mode==23?s.tokens[0]:s.tokens[1];s.state.transceivers[0]=0;}if(mode==28)packet.resize(7);if(mode==29)packet.resize(11);if(mode==31){sender=7;Put(packet,8,0xffffffffU);}
    std::string status="ok",result;try{if(direct)result=std::to_string(s.control.Connect("tcp,127.0.0.1:-1,cb",mode==22?3U:512U));else s.transport.PacketHandlers().InvokeDirect(type,sender,connection,packet);}catch(const std::out_of_range&){status="range";}catch(const std::logic_error&){status="failure";}std::string events;for(const auto& event:s.events)events+=event+'\n';std::cout<<mode<<'\t'<<status<<'\t'<<result<<'\t'<<HexText(s.State())<<'\t'<<Hex(packet)<<'\t'<<HexText(events); // 현재 입력/표와 완성 로그를 먼저 관측한다.
    for(unsigned index=1;index<256;++index)if(s.state.transceivers[index]&&std::find(s.tokens.begin(),s.tokens.end(),s.state.transceivers[index])==s.tokens.end())s.tokens.push_back(s.state.transceivers[index]);for(auto token:s.tokens){try{s.transport.Close(token);}catch(const std::out_of_range&){}}for(auto& peer:s.peers)std::cout<<'\t'<<Hex(Receive(*peer));std::cout<<'\t'<<s.captures<<'\t'<<std::hex<<std::bit_cast<std::uint64_t>(s.clockState.pausedGame)<<std::dec<<'\n'; // 역방향 TCP를 실제 시작하고 원래 두 OS 채널은 EOF까지 관측한다.
}
}
// 실제 TCP/정지 Clock의 현재 값만 사용하고 게임/GUI/외부 도메인을 열지 않는다.
int main() try {AddressCodec addresses;std::ofstream measured("elecpj/out/e1687-zero-target.txt");for(const auto* suffix:{"c","cb"}){SocketDevice zero;const bool opened=zero.ConnectStream(addresses.Parse(std::string("tcp,127.0.0.1:65536,")+suffix));measured<<suffix<<'\t'<<opened<<'\t'<<zero.Flags()<<'\t'<<zero.LastError()<<'\n';}measured.close();for(unsigned mode=0;mode<32;++mode)Run(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
