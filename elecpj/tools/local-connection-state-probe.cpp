// 사용: local-connection-oracle <읽기 전용 게임 자료> <새 검사 사용자 루트>. 실제 Client를1프레임 초기화한 뒤36/38을 관측한다.
#include "client/ClientMain.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientGameplayGlobals.h"
#include "client/MetaConnectionRuntime.h"
#include "client/ClientConnectionGlobals.h"
#include "client/ClientPacketSources.h"
#include "client/LocalUdpTransport.h"
#include "o/ConfigInterface.h"
#include "platform/Utf8Path.h"
#include <algorithm>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 현재 선택한 몸체의 결과만 직렬화한다.
// 실제 물리 BYTE를 두 자리16진수로 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();} // 각 BYTE의 순서를 보존한다.
// 같은144BYTE의 미작성 꼬리까지 관측한다.
std::string Block(const netstorm::o::LocalMissionStateBlock& block){return Hex({reinterpret_cast<const std::uint8_t*>(block.data()),sizeof(block)});}
// 선택한 주소/port를 현재36의 실제 저장소에 쓴다.
void Address(netstorm::o::LocalMissionStateStorage state,std::string_view text,std::uint32_t port){auto bytes=std::span<std::uint8_t>(reinterpret_cast<std::uint8_t*>(state.current.data()),sizeof(state.current));std::copy(text.begin(),text.end(),bytes.begin()+8);bytes[8+text.size()]=0;state.current[12]=port;}
// 독립 실제 Client와 같은 Meta Runtime으로 원문을 실행한다.
void Run(int id,netstorm::client::Client& client){using namespace netstorm::client;auto state=client.LocalStateGlobals()->State();int error=0;std::string trace,result; // 앞서 자연 시작한 같은 Client의 장기 물리만 빌린다.
    for(std::size_t b=0;b<5;++b){auto* block=std::array{&state.old,&state.phase,&state.immediate,&state.current,&state.next}[b];for(std::size_t i=0;i<36;++i)(*block)[i]=0x11110000U+static_cast<std::uint32_t>(b*256+i);} // 다섯 블록/각 DWORD를 구별해 미작성 꼬리를 검출한다.
    const auto selected=id>=10?38U:36U;state.current[0]=id==0?0U:selected;Address(state,"8.8.8.8:5",99); // 공개 주소는 실제 CPP LAN 정책이 접속 전에 거부한다.
    if(id==2){auto bytes=std::span<std::uint8_t>(reinterpret_cast<std::uint8_t*>(state.current.data()),sizeof(state.current));std::fill(bytes.begin()+8,bytes.end(),0x41);}if(id==3)Address(state,"",0);if(id==7)Address(state,std::string(90,'8'),0x38383838U);if(id==8)Address(state,"tcp,8.8.8.8:5,c",99); // 주소 NUL/지역80BYTE와 실제 접두 분기다.
    // Native 안내/요청 진입의 현재/다음/즉시 값만 기록한다.
    const auto mark=[&](const std::string& name){if(!trace.empty())trace+=';';trace+=name+":"+std::to_string(state.current[0])+":"+std::to_string(state.next[0])+":"+std::to_string(state.immediate[0]);};
    auto runtime=std::make_shared<MetaConnectionRuntime>(client,[&](auto text){mark("progress"+std::string(text));if(id==4||id==9)throw 1;if(id==6)Address(state,"8.8.4.4:9",0xffffffffU);},[&](auto value){mark("request"+std::to_string(value));},[](){},[](auto){},[](){},client.GameplayGlobals()->BattleOptionsOwner(),[](){},[](auto,bool){},[](auto){});client.ConnectionGlobals()->PacketSources()->Publish(runtime);auto network=runtime->SharedNetwork();if((id==5||id==9)&&!network.udp->Open(0))throw std::runtime_error("CPP 자기 UDP bind 실패");std::array<std::uint8_t,20> local{};if(selected==38)local=network.udp->LocalAddress(); // 입력 주소를 현재 OS에서 실측하며 기대 family를 합성하지 않는다.
    try{result=runtime->Run(selected)==netstorm::o::LocalMissionParentResult::Commit?"Commit":"ReturnWithoutCommit";}catch(int){error=1;}catch(const std::out_of_range&){error=2;}catch(const std::logic_error&){error=3;}
    std::cout<<id<<'\t'<<error<<'\t'<<result<<'\t'<<Hex(local)<<'\t'<<Block(state.current)<<'\t'<<Block(state.next)<<'\t'<<Block(state.immediate)<<'\t'<<trace<<'\t'<<network.udp->IsOpen(12)<<'\n';
}
}
// 지정한 새 사용자 경로만 사용하며 원본 자료를 수정하거나 실행하지 않는다.
int main(int argc,char** argv){if(argc!=3)return 2;try{
    netstorm::client::ClientOptions options;options.gameDirectory=netstorm::platform::PathFromUtf8(argv[1]);options.noAudio=true;options.forceModsOff=true;options.forceWindow=true;options.frameLimit=1;options.settings="sound=0;music=0;autoDemo=0;language=0;intro=1;welcomeGiven=1";options.userData.emplace(netstorm::platform::PathFromUtf8(argv[2])); // 원본 자료는 읽고 자동 파일은 자기 사용자 경로에만 쓴다.
    std::filesystem::create_directories(options.userData->Cache());std::filesystem::create_directories(options.userData->OptionsFile().parent_path());netstorm::client::Client client(std::move(options));if(client.Run()!=0)throw std::runtime_error("CPP 자연 시작 실패");if(!client.PlayerRecords()->Initialized())client.PlayerRecords()->Initialize([](auto,auto){});client.Configuration().Configuration().AppendSection("END");client.Configuration().Configuration().Set("rootServerBasePort","1"); // 선택 테스트는 자기 호스트의1번 포트/거부되는 공개 주소만 사용한다.
    for(int id=0;id<=10;++id)Run(id,client);return 0; // 초기화한 같은 실제 물리를 빌리며 각 Runtime을 먼저 반납한다.
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 3;}}
