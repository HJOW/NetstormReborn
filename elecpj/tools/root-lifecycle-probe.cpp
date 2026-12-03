// 실제 Server 모듈을 빌려 Lifecycle의 현재 시작/종료를 관측한다.
#define WIN32_LEAN_AND_MEAN // WinSock2/Windows 선언 순서를 보존한다.
#define NOMINMAX // 표준 함수 매크로 충돌을 막는다.
#include <winsock2.h>
#include "root/Server.cpp"
#include <iostream>
#include <fstream>
#include <sstream>
#include <iomanip>
#include <chrono>
#include <thread>
// 실제 owner의 전체 형식은 위 구현에서 읽고 검사만 현재 포인터를 빌린다.
namespace {
using namespace netstorm::root; // 같은 실제 R 모듈이다.
// 명시 인스턴스화의 접근 제어 예외로 제품 선언/ABI를 바꾸지 않는다.
decltype(auto) OwnerState(Server& server);
template<auto Member> struct OwnerAccess { friend decltype(auto) OwnerState(Server& server) { return *(server.*Member); } };
template struct OwnerAccess<&Server::state_>;
}
namespace { // 실제 현재 모듈/파일과 관측 직렬화다.
using namespace netstorm::root; // 동일 R API를 사용한다.
// 실제 BYTE 전체를 UTF-8 해석 없이 관측한다.
std::string Hex(std::string_view bytes) { std::ostringstream out;for(unsigned char byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return out.str(); }
// 비교할 필드는 이름 있는 원문 전역이며 host padding/미작성 CCh 물리를 추가하지 않는다.
template<class State> std::string Snapshot(State& state) { std::ostringstream out;auto& c=state.connections;auto& n=state.network;auto& o=state.configuration->Values();
    // 현재 모든 논리 번호표·과거 카운터와 시작에서 바꾸는 옵션/프로세스 전역이다.
    for(auto value:c.transceivers)out<<value<<',';for(auto value:c.pending)out<<value<<',';for(auto value:c.challenges)out<<value<<',';
    out<<c.pendingCount<<','<<c.pendingInitialized<<','<<c.modeFlags<<','<<c.localLaunch<<','<<c.assertions<<','<<c.exitRequested<<','<<c.udpBroadcastId<<','<<c.ipxBroadcastId<<','<<c.challengeStateCount<<',';
    out<<n.mainTimeout<<','<<n.pendingTimeout<<','<<n.challengeTimeout<<','<<n.emptyExitTimeout<<','<<n.previousChallengeParticipants<<','<<n.emptySince<<','<<o.basePort<<','<<o.broadcastPort<<','<<o.challengeStatesPerProcess<<','<<o.killLowVersions<<','<<o.flushAfterTrace<<','<<o.rootServersChecksum<<',';
    for(auto value:state.lifecycleState.processHandles)out<<value<<',';out<<state.lifecycleState.unusedProcessValue<<',';for(auto value:state.store->ProcessOwners())out<<value<<',';out<<state.clockState.frameNumber<<',';return out.str(); }
// C++의 원문 실제 포트0 listener 두 개를 대기/일반 입력으로 만든다.
template<class State> void Seed(State& state) { auto& c=state.connections;c.pending[0]=state.transport->CreateServer(0,state.addresses->Parse("tcp,*:0,s"),4096);c.transceivers[200]=state.transport->CreateServer(0,state.addresses->Parse("tcp,*:0,s"),4096);c.pendingCount=7;c.pendingInitialized=1;c.assertions=77;c.modeFlags=0xff;c.udpBroadcastId=8;c.ipxBroadcastId=9;c.challengeStateCount=4;state.network={10,11,12,13,6,7};auto& o=state.configuration->Values();o.traceLevel=-1;o.basePort=9;o.broadcastPort=8;o.challengeStatesPerProcess=7;o.killLowVersions=6;state.lifecycleState.processHandles.fill(0xa501);state.lifecycleState.unusedProcessValue=0xa502;state.store->ProcessOwners().fill(0xa503); }
// 서버가 실제 원문 경로에서 읽는 새 검사 파일만 쓴다.
void Write(const std::filesystem::path& file,std::string_view bytes) { std::ofstream out(file,std::ios::binary);out.write(bytes.data(),bytes.size());if(!out)throw std::runtime_error("CPP 수명 검사 파일 쓰기 실패"); }
// 같은 모듈을 재사용하는 시작/정리·원문 실패 접두와 실제 listener 결과다.
void Run(unsigned mode) { const auto root=std::filesystem::temp_directory_path()/(L"netstorm-e1688-cpp-"+std::to_wstring(GetCurrentProcessId())+L"-"+std::to_wstring(mode));std::filesystem::create_directories(root/L"d");unsigned broadcastPort=0;if(mode==7||mode==8){SocketDevice probe;if(!probe.OpenDatagram(0))throw std::runtime_error("CPP 실제 UDP 포트 선택 실패");const auto local=probe.LocalAddress();broadcastPort=(unsigned(local[2])<<8)|local[3];}const std::string setup=std::string(mode==4?"":"clientadmin=Admin\r\n")+"rootServerBasePort=65536\r\nrootServerBroadcastPort="+std::to_string(broadcastPort)+"\r\nrootServerTraceLevel=-1\r\n"+(mode==1?"diagModeRecv=1\r\n":mode==2||mode==3||mode==7||mode==9?"rootMode=1\r\n":"diagModeXmit=1\r\n")+(mode==3?"rootServerNumChalStatesWIN32=1\r\n":"")+(mode==5?"rootServerZacketRecordFile="+std::string(80,'a')+"\r\n":"");Write(root/L"d/setup.cfg",setup+(mode==7||mode==8?"useIPAsLanProtocol=1\r\n":""));std::filesystem::create_directories(root/L"user/Saves");Write(root/L"user/Saves/rootservers.dat",std::string("MiXeD;Desc;17\r\nraw")+'\xff'+";d"+'\x80'+";-3\r\n");
    { Server server(root,netstorm::platform::UserDataRoot(root/L"user"));auto& s=OwnerState(server);Seed(s);if(mode>=7)s.connections.localLaunch=1;std::string events;const auto log=[&](auto level,std::string_view text){events+=std::to_string(level)+'\t'+Hex(text)+'\n';};const LifecycleModules modules{s.connections,s.network,s.lifecycleState,*s.configuration,*s.clock,*s.store,*s.servers,*s.sharedFiles,s.storage,*s.control,*s.directory,*s.login,*s.routing,*s.challenges,*s.remote,*s.addresses,*s.transport};Lifecycle cycle(modules,netstorm::platform::PathToUtf8(root),log);std::string result="ok";
        try { cycle.Start();if(mode==6){cycle.Shutdown();cycle.Start();} }catch(const std::out_of_range&){result="range";}catch(const std::logic_error&){result="logic";}
        const auto before=Snapshot(s);std::string nodes;for(unsigned id=1;id<=2;++id){try{nodes+=std::to_string(s.transport->SocketFlags(id))+',';}catch(const std::out_of_range&){nodes+="gone,";}}
        // 전체 등록표의 버전/길이·실제 receiver 유무를 같은 순서로 관측한다.
        std::ostringstream packets;for(unsigned type=0;type<=0x89;++type){const auto entry=s.transport->PacketHandlers().Registrations()->Registration(static_cast<std::uint8_t>(type));packets<<unsigned(entry.version)<<','<<unsigned(entry.mismatch)<<','<<entry.length<<','<<bool(entry.receive)<<';';}
        cycle.Shutdown();std::cout<<mode<<'\t'<<GetCurrentProcessId()<<'\t'<<result<<'\t'<<Hex(events)<<'\t'<<before<<'\t'<<Snapshot(s)<<'\t'<<nodes<<'\t'<<packets.str()<<'\t'<<broadcastPort<<'\n';
    }
    // 완료한 검사 전용 절대 디렉터리만 반납한다.
    if(std::filesystem::weakly_canonical(root.parent_path())!=std::filesystem::weakly_canonical(std::filesystem::temp_directory_path())||!root.filename().wstring().starts_with(L"netstorm-e1688-cpp-"))throw std::runtime_error("CPP 검사 경로 반납 범위");std::filesystem::remove_all(root);
}
}
// 게임/GUI/외부 서버 없이 실제 모듈의 열 가지 시작/실패·재시작을 관측한다.
int main() { try { for(unsigned mode=0;mode<10;++mode)Run(mode);return 0; }catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
