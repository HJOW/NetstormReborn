// 실제 Root 인사/LAN 제어24사례와 TCP2peer·UDP 송신의 현재 결과를 관측한다.
#include "root/ChallengeDetail.h"
#include "root/Clock.h"
#include "root/Random.h"
#include "root/RootControl.h"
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
// 같은 현재 R 표/실제 TCP2peer·제어와 선택 진단을 보관한다.
struct Scene {
    ConnectionState state{};NetworkState network{};Options options{};ClockState clockState{};Clock clock{clockState,[](auto,auto,auto){}};AddressCodec addresses;std::vector<std::string> events;std::vector<std::unique_ptr<SocketDevice>> peers;std::vector<std::uint32_t> tokens; // 현재 실제 전역/시계와 독립 채널이다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[this](bool sending,auto& node,auto bytes,auto length){if(sending)events.push_back("wire\t"+std::to_string(node.sender)+'\t'+Hex(bytes.first(length)));},.log=[this](auto level,auto text){events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text));},.assertion=[this](auto expression,auto file,auto line){events.push_back("assert\t"+std::to_string(line)+'\t'+HexText(expression)+'\t'+HexText(file));},.exit=[this](auto code){events.push_back("exit\t"+std::to_string(code));}}}; // OS 경계 입력/관측만 명시하며 제어/전송/종료는 실제 제품 본문이다.
    RootControl control{state,transport,options,addresses,clock,[this](auto level,auto text){events.push_back("log\t"+std::to_string(level)+'\t'+HexText(text));}}; // 같은 장기 부모와 현재 실제 옵션이다.
    // 두 실제 accepted TCP를 일반1/2 번호에 게시한다.
    Scene() { control.Install();transport.InstallTerminationReceiver();options.basePort=-2;options.broadcastPort=6799;SocketDevice listener;if(!listener.Listen(0))throw std::runtime_error("CPP Root listen 실패");const auto local=listener.LocalAddress();const auto port=(unsigned(local[2])<<8)|local[3];AddressCodec codec;for(unsigned id=1;id<=2;++id){auto peer=std::make_unique<SocketDevice>();if(!peer->ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(port)+",c")))throw std::runtime_error("CPP Root connect 실패");const auto token=transport.AdoptTransferredStream(Accept(listener));tokens.push_back(token);peers.push_back(std::move(peer));transport.Connection(token).sender=id;transport.SetBuffered(token,true);state.transceivers[id]=token;}listener.Close(); }
    // 현재 Root의 모든 번호표/카운터를 명시 DWORD 순서로 관측한다. 호스트 포인터 padding은 넣지 않는다.
    std::string State() { std::string output;const auto put=[&](std::uint32_t value){for(unsigned byte=0;byte<4;++byte)output+=static_cast<char>(value>>(byte*8));};for(auto value:state.transceivers)put(value);for(auto value:state.pending)put(value);for(auto value:state.challenges)put(value);put(state.pendingCount);put(state.pendingInitialized);put(state.modeFlags);put(state.assertions);put(state.exitRequested);put(state.udpBroadcastId);put(state.ipxBroadcastId);put(static_cast<std::uint32_t>(state.challengeStateCount));return output; }
};
// 원문 입구와 같은 현재 입력/모드/별칭을 설정한다. 진단11/12 몸체는 별도 단위다.
void Run(unsigned mode) {
    Scene s;auto packet=Packet(0x0b,12,12);Put(packet,8,0);std::uint8_t type=0x0b;std::uint32_t sender=1;auto* connection=&s.transport.Connection(s.tokens[0]);std::unique_ptr<SocketDevice> receiver;std::uint32_t udp{};
    if(mode==1)connection=nullptr;if(mode==2||mode==3){s.state.transceivers[1]=0;if(mode==2)connection=nullptr;}if(mode==4){sender=0xffffffffU;connection=nullptr;s.state.pending[1]=s.tokens[0];s.state.pendingCount=2;}if(mode==5)sender=256;if(mode==6){sender=0x80000000U;connection=nullptr;}if(mode==7||mode==9)s.state.exitRequested=true;if(mode==8||mode==9){type=0x0c;packet.clear();}
    if(mode>=10){type=0x66;packet=Packet(0x66,12,12);Put(packet,4,mode==16?1:0);Put(packet,8,0x12345678U);if(mode==11||mode==14){sender=mode==11?0xffffffffU:0xffffffe0U;s.state.transceivers[1]=0;s.state.pending[1]=s.tokens[0];s.state.pendingCount=2;s.transport.Connection(s.tokens[0]).sender=0xffffffffU;}if(mode==12)sender=0;if(mode==13)sender=256;if(mode>=15)s.state.modeFlags=2;if(mode==15)packet.resize(4);if(mode==18){s.state.modeFlags=0;packet.clear();sender=0;}if(mode==19){s.state.modeFlags=0;s.state.exitRequested=true;packet.clear();}
        if(mode>=20){receiver=std::make_unique<SocketDevice>();if(!receiver->OpenDatagram(0))throw std::runtime_error("CPP Root UDP 수신 준비 실패");const auto address=receiver->LocalAddress();s.options.broadcastPort=(unsigned(address[2])<<8)|address[3];udp=s.transport.OpenDatagram(0);s.state.udpBroadcastId=udp;s.tokens.push_back(s.state.transceivers[udp]);if(mode==22)s.state.ipxBroadcastId=256;if(mode==23)s.transport.PacketHandlers().ObservePacket(0x66,[](auto bytes,bool sending){if(sending)Put({const_cast<std::uint8_t*>(bytes.data()),bytes.size()},8,Read(bytes,8)+1U);});}
    }
    std::string result="ok";try{if(mode==20||mode==22||mode==23)s.control.Announce();else s.transport.PacketHandlers().InvokeDirect(type,sender,connection,packet);}catch(const std::out_of_range&){result="range";}catch(const std::logic_error&){result="failure";}std::string events;for(const auto& event:s.events)events+=event+'\n';std::cout<<mode<<'\t'<<result<<'\t'<<HexText(s.State())<<'\t'<<Hex(packet)<<'\t'<<HexText(events);for(auto token:s.tokens){try{s.transport.Close(token);}catch(const std::out_of_range&){}}for(auto& peer:s.peers)std::cout<<'\t'<<Hex(Receive(*peer)); // 송신 wire와 실제 두 TCP EOF를 별도로 관측한다.
    if(receiver){std::vector<std::uint8_t> bytes;std::array<std::uint8_t,8192> buffer{};std::array<std::uint8_t,20> source{};const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(2);unsigned count=0;while(count<3&&std::chrono::steady_clock::now()<end){const auto received=receiver->ReceiveDatagram(buffer,source);if(received<0)throw std::runtime_error("CPP Root UDP 수신 실패");if(received){bytes.insert(bytes.end(),buffer.begin(),buffer.begin()+received);++count;}else std::this_thread::sleep_for(std::chrono::milliseconds(1));}std::cout<<'\t'<<count<<'\t'<<Hex(bytes);}else std::cout<<"\t0\t";std::cout<<'\n';
}
}
// 실제 TCP24쌍과 네 UDP 공지만 실행하며 게임/GUI/외부 도메인을 열지 않는다.
int main() try {for(unsigned mode=0;mode<24;++mode)Run(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
