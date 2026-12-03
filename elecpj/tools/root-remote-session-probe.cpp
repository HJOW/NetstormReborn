// 실제 원격 세션의 BSS/출력/행·IAC와 TCP EOF를 정규화 없이 관측한다.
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
// 포인터 padding 대신 실제 현재 필드/전체 두 버퍼를 독립 논리 순서로 관측한다.
void Dump(RemoteCommandSession& session) { const auto& s=session.State();std::cout<<session.Active()<<'\t'<<s.negotiation<<','<<s.subnegotiation<<','<<unsigned(s.command)<<','<<s.lineLength<<','<<s.outputLength<<','<<s.masking<<','<<unsigned(s.maskCharacter)<<','<<s.userData<<'\t'<<Hex(s.output)<<'\t'<<Hex(s.line); }
// 소켓을 열지 않는 초기 값/출력 signed 관문·겹침 복사의9사례다.
void Pure(unsigned mode) { RemoteCommandSession session;auto& s=session.State();std::string status="ok",result;try{if(mode==1){session.Print(std::string("one\0tail",8));session.Print("end");}if(mode==2||mode==3){const std::vector<std::uint8_t> input(mode==2?4800:4801,0x6d);result=std::to_string(session.Write(input));}if(mode==4){s.outputLength=4799;result=std::to_string(session.Write(std::array<std::uint8_t,2>{1,2}));}if(mode==5||mode==6){s.outputLength=mode==5?0xffffffffU:0x80000000U;result=std::to_string(session.Write(mode==5?std::span<const std::uint8_t>(std::array<std::uint8_t,1>{7}):std::span<const std::uint8_t>{}));}if(mode==7)session.Print(std::string("\xff\x80",2));if(mode==8){s.output[0]=1;s.output[1]=2;s.output[2]=3;s.outputLength=2;s.userData=~std::uintptr_t{};result=std::to_string(session.Write(std::span(s.output).first(3)));}}catch(const std::out_of_range&){status="range";}std::cout<<"pure\t"<<mode<<'\t'<<status<<'\t'<<result<<'\t';Dump(session);std::cout<<'\t'<<session.Handle()<<"\t\t\n"; }
// 같은 실제 입력을 공개 Start 뒤 작성하고 원문 한 번의 Poll에 전달한다.
std::vector<std::uint8_t> Input(unsigned mode) { if(mode==1)return{97,8,66,13,10,0};if(mode==3)return{255,255,13};if(mode==4)return{255,251,1,88,13};if(mode==5)return{65,255,0,240,66,13};if(mode==6)return{255,0,250,65,13};if(mode==7)return{250,65,13};if(mode==8)return{255,65,13};if(mode==9)return{88,89,90,13};if(mode==10)return{88,13};if(mode==11||mode==12||mode==17)return{88};if(mode==13||mode==19||mode==20)return{};if(mode==14||mode==15)return{98,121,101,13};if(mode==16)return{};return{104,105,13}; }
// 실제21개 TCP 연결/세션을 독립 소유하고 current callback 재진입도 그대로 관측한다.
void Tcp(unsigned mode) {
    SocketDevice listener;if(!listener.Listen(0))throw std::runtime_error("CPP 원격 listen 실패");const auto local=listener.LocalAddress();const auto port=(unsigned(local[2])<<8)|local[3];SocketDevice peer;AddressCodec codec;if(!peer.ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(port)+",c")))throw std::runtime_error("CPP 원격 connect 실패");auto socket=Accept(listener);auto* current=socket.get();listener.Close();RemoteCommandSession session;std::string events;auto handler=std::make_shared<RemoteCommandHandler>([&](auto event,auto& selected,auto line){events+=std::to_string(static_cast<unsigned>(event))+'\t'+Hex(line)+'\n';if(event==RemoteCommandEvent::Line&&mode==15)selected.End();return !(event==RemoteCommandEvent::Line&&(mode==14||mode==15));});auto& s=session.State();if(mode==18){s.negotiation=1;s.subnegotiation=2;s.command=77;s.masking=9;s.maskCharacter=35;s.userData=~std::uintptr_t{};s.output.fill(0x6d);s.line.fill(0x3c);s.lineLength=159;s.outputLength=4799;}session.Start(std::move(socket),handler);
    if(mode==2){s.masking=2;s.maskCharacter=35;}if(mode==5)s.subnegotiation=1;if(mode==7)s.negotiation=2;if(mode==8)s.negotiation=1;if(mode==9||mode==10){s.line.fill(65);s.lineLength=mode==9?158:159;}if(mode==11)s.lineLength=0x80000000U;if(mode==12)s.outputLength=4799;if(mode==13)s.outputLength=4801;if(mode==17)s.negotiation=3;const auto input=Input(mode);if(!input.empty()){if(peer.Send(input)!=static_cast<std::int32_t>(input.size()))throw std::runtime_error("CPP 원격 입력 Send 실패");Ready(*current,input.size());}
    std::string status="ok",result;try{if(mode==16){peer.Close();NetworkSocketSets sets;sets.read.Add(current->Handle());SocketDevice::Select(current->Handle()+1,sets,2);result=session.Poll()?"1":"0";}else if(mode==19)result=session.FlushComplete()?"1":"0";else if(mode==20){session.End();session.End();result="1";}else result=session.Poll()?"1":"0";}catch(const std::out_of_range&){status="range";}catch(const std::logic_error&){status="failure";}
    std::cout<<"tcp\t"<<mode<<'\t'<<status<<'\t'<<result<<'\t';Dump(session);std::cout<<"\t-\t"<<HexText(events)<<'\t';if(session.Active())session.End();if(mode!=16)std::cout<<Hex(Receive(peer));std::cout<<'\n'; // snapshot 뒤 정리 통지는 기대 이벤트에 합산하지 않는다.
}
}
// 게임/GUI/외부 서버 없이 순수9·실제 TCP21사례만 실행한다.
int main() try {for(unsigned mode=0;mode<9;++mode)Pure(mode);for(unsigned mode=0;mode<21;++mode)Tcp(mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
