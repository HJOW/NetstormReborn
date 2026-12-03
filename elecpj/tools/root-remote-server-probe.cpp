// 실제 원격 서버의 고정4세션/포트/선택·종료와 TCP 채널을 관측한다.
#define WIN32_LEAN_AND_MEAN // 실제 FIONREAD 준비 조회에 필요한 OS 선언이다.
#define NOMINMAX // 원문 표준 라이브러리 이름을 보존한다.
#include <winsock2.h>
#include "root/RemoteCommand.h"
#include "root/AddressCodec.h"
#include <chrono>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <thread>

namespace { // 독립 loopback과 현재 공개 API만 사용한다.
using namespace netstorm::root; // 실제 원격 세션/소켓과 주소 codec이다.
// 전체 BYTE/NUL을 TSV 필드에 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream output;for(auto byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// callback 이벤트/개행의 전체 raw 문자열이다.
std::string HexText(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 OS 준비 반환만 유한 기한으로 기다린다.
std::unique_ptr<SocketDevice> Accept(SocketDevice& listener) { std::unique_ptr<SocketDevice> socket;const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){const auto result=listener.Accept(socket);if(result<0)throw std::runtime_error("CPP 원격 accept 실패");if(result)return socket;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP 원격 accept 기한 초과"); }
// 이미 보낸 작은 입력 전체가 OS 큐에 도착한 뒤에만 원문 한 Poll을 호출한다.
void Ready(SocketDevice& socket,std::size_t bytes) { const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){u_long available{};if(::ioctlsocket(static_cast<SOCKET>(socket.Handle()),FIONREAD,&available)==SOCKET_ERROR)throw std::runtime_error("CPP 원격 FIONREAD 실패");if(available>=bytes)return;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP 원격 입력 도착 기한 초과"); }
// 채널의 EOF까지 실제 수신 접두를 모은다.
std::vector<std::uint8_t> Receive(SocketDevice& socket) { std::vector<std::uint8_t> output;std::array<std::uint8_t,8192> buffer{};const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){const auto count=socket.Receive(buffer);if(count<0)return output;if(count)output.insert(output.end(),buffer.begin(),buffer.begin()+count);else std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP 원격 EOF 기한 초과"); }
// 명시 인스턴스화로 검사에서 현재 listener 포인터만 빌린다. 제품 접근제어/ABI는 바꾸지 않는다.
template<class Tag,typename Tag::type Member> struct Access { friend typename Tag::type Get(Tag) { return Member; } };
// 현재 실제 listener 소유권의 참조만 선택한다.
struct ListenerTag { using type=std::unique_ptr<SocketDevice> RemoteCommandServer::*;friend type Get(ListenerTag); };
template struct Access<ListenerTag,&RemoteCommandServer::listener_>;
// 실제 현재 서버/handler·peer와 로그를 같은 수명에 둔다.
struct Scene {
    unsigned mode,incoming{};std::string events;RemoteCommandServer server;std::vector<std::unique_ptr<SocketDevice>> peers;std::shared_ptr<RemoteCommandHandler> a,b; // 고정 owner/현재 실제 peer·callback 관측이다.
    // 선택된 누락 장치만 명시하고 그 외에는 실제 로그/진단을 기록한다.
    explicit Scene(unsigned value):mode(value),server({.log=value==11?std::function<void(std::int32_t,std::string_view)>{}:[this](auto level,auto text){events+="log\t"+std::to_string(level)+'\t'+HexText(text)+'\n';if(text=="Incoming remote command connection\n")++incoming;},.assertion=value==12?std::function<void(std::string_view,std::string_view,std::uint32_t)>{}:[this](auto expression,auto file,auto line){events+="assert\t"+std::to_string(line)+'\t'+HexText(expression)+'\t'+HexText(file)+'\n';}}) {
        b=std::make_shared<RemoteCommandHandler>([this](auto event,auto& selected,auto line){return Event('B',event,selected,line);});a=std::make_shared<RemoteCommandHandler>([this](auto event,auto& selected,auto line){if(event==RemoteCommandEvent::Started&&mode==5)server.Handler(*b);return Event('A',event,selected,line);});server.Handler(*a);
    }
    // callback의 실제 세션 주소/전체160BYTE와 현재 handler 선택을 기록한다.
    bool Event(char name,RemoteCommandEvent event,RemoteCommandSession& session,std::span<std::uint8_t> line) { unsigned index=0;while(index<4&&&server.Session(index)!=&session)++index;events+=std::string(1,name)+std::to_string(static_cast<unsigned>(event))+':'+std::to_string(index)+':'+Hex(line)+'\n';if(event==RemoteCommandEvent::Started)session.Print("hi>");return !(mode==4&&event==RemoteCommandEvent::Started)&&!(mode==6&&event==RemoteCommandEvent::Line); }
    // 새 현재 listener의 실제 OS 포트를 읽는다.
    unsigned Port() { const auto address=(server.*Get(ListenerTag{}))->LocalAddress();return (unsigned(address[2])<<8)|address[3]; }
    // 실제 한 peer를 연결하고 한 번accept의 원문 순회를 준비 때까지 실행한다.
    void Connect() { const auto wanted=incoming+1;auto peer=std::make_unique<SocketDevice>();AddressCodec codec;if(!peer->ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(Port())+",c")))throw std::runtime_error("CPP 원격 서버 connect 실패");peers.push_back(std::move(peer));const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(incoming<wanted){server.Poll();if(std::chrono::steady_clock::now()>end)throw std::runtime_error("CPP 원격 서버 accept 기한 초과");std::this_thread::sleep_for(std::chrono::milliseconds(1));} }
    // 첫 Poll의 협상/인사 송신 뒤에 실제 입력 전체를 보내 한 번의 행 Poll을 실행한다.
    void Line() { constexpr std::array<std::uint8_t,4> input{97,98,99,13};if(peers[0]->Send(input)!=4)throw std::runtime_error("CPP 원격 서버 행 Send 실패");const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(true){u_long available{};if(::ioctlsocket(static_cast<SOCKET>(server.Session(0).Handle()),FIONREAD,&available)==SOCKET_ERROR)throw std::runtime_error("CPP 서버 행 FIONREAD 실패");if(available>=4)break;if(std::chrono::steady_clock::now()>end)throw std::runtime_error("CPP 서버 행 도착 기한 초과");std::this_thread::sleep_for(std::chrono::milliseconds(1));}server.Poll(); }
};
// 활성/null·첫빈4칸/5번째 거부·현재 handler/중복Open/실패 반납13사례다.
void Run(unsigned mode) {
    Scene s(mode);std::string status="ok",result;SocketDevice occupied;try{if(mode==0){result+=s.server.Active()?'1':'0';result+=s.server.Shutdown()?'1':'0';try{s.server.Poll();}catch(const std::logic_error&){result+='P';}try{s.server.Sets(nullptr,nullptr,nullptr);}catch(const std::logic_error&){result+='S';}try{static_cast<void>(s.server.Session(4));}catch(const std::out_of_range&){result+='R';}}
        else if(mode==9){if(!occupied.Listen(0))throw std::runtime_error("CPP 충돌 포트 준비 실패");const auto address=occupied.LocalAddress();result=s.server.Open((unsigned(address[2])<<8)|address[3])?"1":"0";s.server.Poll();}
        else{result=s.server.Open(0)?"1":"0";if(mode==2||mode==3||mode==4||mode==5||mode==6||mode==7||mode==8||mode==10)s.Connect();if(mode==3){s.Connect();s.Connect();s.Connect();s.Connect();}if(mode==2||mode==5||mode==6)s.Line();if(mode==7){s.Connect();s.server.Shutdown();}if(mode==8){s.server.Open(0);s.Connect();}if(mode==10){(s.server.*Get(ListenerTag{}))->Close();s.server.Shutdown();}if(mode==11){auto peer=std::make_unique<SocketDevice>();AddressCodec codec;if(!peer->ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(s.Port())+",c")))throw std::runtime_error("CPP 누락 로그 connect 실패");s.peers.push_back(std::move(peer));const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){s.server.Poll();std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP 누락 로그 선택 안 됨");}if(mode==12)s.server.Open(0);}
    }catch(const std::logic_error&){status="failure";}
    std::string sets="null";if(mode!=0&&mode!=7&&mode!=10){NetworkSocketSet read,write,error;const auto maximum=s.server.Sets(&read,&write,&error);std::uintptr_t expected{};for(unsigned index=0;index<read.count;++index)if(static_cast<std::intptr_t>(read.sockets[index])>=static_cast<std::intptr_t>(expected))expected=read.sockets[index];bool same=read.count==write.count&&read.count==error.count;for(unsigned index=0;index<read.count;++index)same=same&&read.sockets[index]==write.sockets[index]&&read.sockets[index]==error.sockets[index];sets=std::to_string(read.count)+','+std::to_string(write.count)+','+std::to_string(error.count)+','+std::to_string(maximum==expected)+','+std::to_string(same);}
    std::cout<<mode<<'\t'<<status<<'\t'<<result<<'\t'<<s.server.Active()<<'\t'<<sets<<'\t';for(unsigned index=0;index<4;++index){const auto& current=s.server.Session(index);const auto& state=current.State();if(index)std::cout<<';';std::cout<<current.Active()<<','<<state.negotiation<<','<<state.subnegotiation<<','<<unsigned(state.command)<<','<<state.lineLength<<','<<state.outputLength<<','<<state.masking<<','<<unsigned(state.maskCharacter)<<','<<state.userData<<','<<Hex(state.line);}std::cout<<'\t'<<HexText(s.events);s.server.Handler({});s.server.Shutdown();for(unsigned index=0;index<4;++index)if(s.server.Session(index).Active())s.server.Session(index).End();for(auto& peer:s.peers)std::cout<<'\t'<<Hex(Receive(*peer));std::cout<<'\n'; // 실제 EOF BYTE는 플랫폼 fd 값과 별도로 관측한다.
}
}
// 소켓은 명시 loopback만 연결하며 게임/GUI/외부 서버를 열지 않는다.
int main() try {for(unsigned mode=0;mode<13;++mode)Run(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
