// 실제 CPP 관리자 페이지의 현재 물리/파일/두 TCP 송신을 관측한다.
#include "root/LoginRequest.h"
#include "root/Configuration.h"
#include "root/ChallengeRuntime.h"
#include "root/ChallengeDetail.h"
#include "root/CommandPages.h"
#include "root/Clock.h"
#include "root/Random.h"
#include "root/AddressCodec.h"
#include "root/SocketDevice.h"
#include <chrono>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <thread>

namespace { // 원본/게임/외부 서버를 사용하지 않는 독립 실제 입력이다.
using namespace netstorm;using namespace netstorm::root;using namespace netstorm::root::challenge_detail; // 같은 실제 소유자와 비정렬 필드다.
// 명시 템플릿 인스턴스화의 접근 규칙으로 제품 private 멤버의 실제 포인터만 빌린다.
template<class Tag,typename Tag::type Member> struct Access { friend typename Tag::type Get(Tag) { return Member; } };
// 현재 참가자 조회 본문 포인터이며 호출/레이아웃을 대체하지 않는다.
struct PlayerTag { using type=std::span<std::uint8_t>(ChallengeRuntime::*)(std::uint32_t,std::uint32_t);friend type Get(PlayerTag); };
// 실제 관리자 페이지 본문 포인터다.
struct AdminTag { using type=void(ChallengeRuntime::*)(std::uint32_t,std::uint32_t,std::string_view,const std::string&,const std::string&,std::string_view);friend type Get(AdminTag); };
// 같은 생성자 hook 저장소의 현재 참조다.
struct HooksTag { using type=ChallengeRuntimeHooks ChallengeRuntime::*;friend type Get(HooksTag); };
template struct Access<PlayerTag,&ChallengeRuntime::CommandPlayer>;
template struct Access<AdminTag,&ChallengeRuntime::AdminPageCommand>;
template struct Access<HooksTag,&ChallengeRuntime::hooks_>;
// 제품의 실제 현재 조회와 물리 범위 실패를 그대로 반환한다.
std::span<std::uint8_t> Player(ChallengeRuntime& runtime,std::uint32_t challenge,std::uint32_t participant) { return (runtime.*Get(PlayerTag{}))(challenge,participant); }
// 전체 BYTE를 정규화 없이 TSV에 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { std::ostringstream output;for(auto byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// raw 문자열/NUL의 전체 길이를 보존한다.
std::string HexText(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 OS accept 준비만 유한 기한으로 조회한다.
std::unique_ptr<SocketDevice> Accept(SocketDevice& listener) { std::unique_ptr<SocketDevice> socket;const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){const auto result=listener.Accept(socket);if(result<0)throw std::runtime_error("CPP 페이지 accept 실패");if(result)return socket;std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP 페이지 accept 기한 초과"); }
// TCP 경계 가정 없이 실제 EOF까지 전체 접두를 읽는다.
std::vector<std::uint8_t> Receive(SocketDevice& socket) { std::vector<std::uint8_t> output;std::array<std::uint8_t,4096> buffer{};const auto end=std::chrono::steady_clock::now()+std::chrono::seconds(5);while(std::chrono::steady_clock::now()<end){const auto count=socket.Receive(buffer);if(count<0)return output;if(count)output.insert(output.end(),buffer.begin(),buffer.begin()+count);else std::this_thread::sleep_for(std::chrono::milliseconds(1));}throw std::runtime_error("CPP 페이지 EOF 기한 초과"); }
// 현재 파일/전송·같은 CCh의 수명을 한 사례 안에서 보존한다.
struct Scene {
    std::filesystem::path directory;ConnectionState state{};NetworkState network{};Options options{};ChallengeMessages messages{};ClockState clock{};Random random{};std::string events;std::vector<std::unique_ptr<SocketDevice>> peers;std::vector<std::uint32_t> tokens; // 실제 현재 전역/소켓과 원시 관측이다.
    SharedFileTables tables{};SharedFileStorage storage;SharedFiles files;CommandPages pages; // 사용자 파일/표와 OS 시각/존 확장 owner다.
    TransceiverTransport transport{state,network,{.now=[](){return 0U;},.captureNow=[](){return 0U;},.record=[this](bool sending,auto& node,auto bytes,auto length){if(sending)events+="wire\t"+std::to_string(node.sender)+'\t'+Hex(bytes.first(length))+'\n';},.log=[this](auto level,auto text){events+="log\t"+std::to_string(level)+'\t'+HexText(text)+'\n';},.assertion=[this](auto expression,auto,auto line){events+="assert\t"+std::to_string(line)+'\t'+HexText(expression)+'\n';}}}; // wire/진단 관찰 외 제품 송신을 대체하지 않는다.
    ChallengeStore store{state,transport};ChallengeRuntime runtime;std::uint32_t challenge; // 같은 CCh/실제 등록과 원문 미작성 입력이다.
    // 부모가 장치를 빌리기 전에 같은 owner를 구성한다.
    Scene(const std::filesystem::path& base,unsigned mode):directory(base/std::to_wstring(mode)),storage(directory/L"cwd",directory/L"data",platform::UserDataRoot(directory/L"user")),files(tables,messages,storage,[](auto,auto){}),pages(state,storage),runtime(state,transport,store,options,messages,clock,random,Hooks()),challenge(store.Create()) {
        auto bytes=store.Bytes(challenge);std::fill(bytes.begin(),bytes.end(),std::uint8_t{});Put(bytes,0,1);Put(bytes,0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.InstallPacketObservers();tables.blockedSubscribers={9};tables.markedSubscribers={9,77,77};SocketDevice listener;if(!listener.Listen(0))throw std::runtime_error("CPP 페이지 listen 실패");const auto local=listener.LocalAddress();const auto port=(unsigned(local[2])<<8)|local[3];AddressCodec codec;
        // 두 실제 TCP의 현재 token과 참가자 물리만 명시한다.
        for(unsigned id=1;id<=2;++id){auto peer=std::make_unique<SocketDevice>();if(!peer->ConnectStream(codec.Parse("tcp,127.0.0.1:"+std::to_string(port)+",c")))throw std::runtime_error("CPP 페이지 connect 실패");const auto token=transport.AdoptTransferredStream(Accept(listener));tokens.push_back(token);peers.push_back(std::move(peer));transport.Connection(token).sender=256+id;transport.SetBuffered(token,true);Put(bytes,0x2ad8+id*4,token);auto player=Player(runtime,challenge,id);Put(player,0,id);Put(player,4,id==1?0xfffffffeU:77U);PutText(player,0x26,id==1?"Source":std::string("\xff\x80{SID}",7));PutText(player,0x76,id==1?"10.0.0.1":"10.0.0.2");Put(player,0x64,1);Put(player,0xb0,65535,2);Put(player,0xb2,32768,2);Put(player,0xa4,0xffffffffU);Put(player,0xa8,0x80000000U);}listener.Close();Put(Player(runtime,challenge,1),0x75,1,1);
    }
    // 같은 실제 파일/페이지 장치를 hook에 연결하고 원문 확장 전 입력만 관찰한다.
    ChallengeRuntimeHooks Hooks() { ChallengeRuntimeHooks hooks;ConfigurationHooks config;files.Bind(config,hooks);pages.Bind(hooks);hooks.expandCommandPage=[this](auto& page){events+="expand\t"+HexText(page)+'\n';pages.Expand(page);};return hooks; }
    // 세 실제 사용자 파일을 존재/전체 raw BYTE로 기록한다.
    std::string Saved() { std::string output;for(const auto name:{L"blacklist.txt",L"chatlist.txt",L"ipbanlist.txt"}){const auto path=directory/L"user"/L"Saves"/name;output+=std::filesystem::exists(path)?'1':'0';output+=':';std::ifstream input(path,std::ios::binary);const std::string content{std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()};output+=HexText(content)+';';}return output; }
};
// 동일한 raw 템플릿은 실제 OS 시각을 확장해도 TIME를 출력하지 않아 결정적이다.
const std::string source="[PlayerList]L{LOCALZONE}:{VIEWMIN}:{VIEWMAX}|{PLAYERLIST}|{NAVMENU}[END][Player]R{IP},{ID},{NAME},{MAJOR},{MINOR},{ADMIN},{BATTLE},{SLOT},{SHUTUP},{ZONE},{SID},{MCOLOR},{ACOLOR};[END][NEXTPLAYER]N{START},{ZONE},{MAXPLAYERS},{BACK}[END][Fallback]F{ZONELIST}[END][Empty][END]";
// 권한/쌍/현재 대상·주소 감김/예외 접두의 실제38사례다.
void Run(const std::filesystem::path& base,unsigned mode) {
    Scene s(base,mode);std::string command="GETPLAYER",argument="1X1",section="Fallback",text=source;unsigned participant=1;auto caller=Player(s.runtime,s.challenge,1),target=Player(s.runtime,s.challenge,2);
    if(mode==0)Put(caller,0x75,0,1);if(mode==2)argument="1X0";if(mode==3)argument="1X40";if(mode==4)argument="0X1";if(mode==5)argument="51X1";if(mode==6)argument="-1X1";if(mode==7)argument="1X2147483645";if(mode==8)argument="1";if(mode==9)argument="1x1";if(mode==10)Put(caller,0x75,2,1);
    if(mode>=11&&mode<=18){command=mode<=12?"ADMIN":mode<=14?"SHUTUP":mode==15?"KICK":mode==16?"FORTBAN":mode==17?"IPBAN":"ADMIN";argument="1X2";}if(mode==11)Put(target,0x75,2,1);if(mode==14)Put(target,0x74,2,1);if(mode==18)Put(target,0x64,0);if(mode==19){command="SHUTUP";argument="0X2";}if(mode==20||mode==21){command="UNKNOWN";if(mode==21)section="Empty";}if(mode==22)text="";if(mode==23)argument=std::string("1\0X2",4);if(mode==24){command="KICK";argument="bad";}if(mode==25){command="FORTBAN";argument="1X2";(s.runtime.*Get(HooksTag{})).sharedFiles=nullptr;}if(mode==26||mode==27){(s.runtime.*Get(HooksTag{})).expandCommandPage={};if(mode==27)command="UNKNOWN";}if(mode==28||mode==29){participant=mode==28?40:41;argument="1X2147483645";if(mode==28)Put(Player(s.runtime,s.challenge,40),0x75,2,1);}if(mode==30)argument="1X2";if(mode==31){argument="2X1";s.state.challenges[2]=s.challenge;}if(mode==32)argument="1X-1";if(mode==33)argument="1X-2147483648";if(mode==34)argument="1X2147483647";if(mode==35)command=std::string("GETPLAYER\0tail",14);if(mode==36)argument="1XX2";if(mode==37){participant=0;Put(Player(s.runtime,s.challenge,0),0x75,2,1);}
    std::string result="ok";try{(s.runtime.*Get(AdminTag{}))(s.challenge,participant,text,command,argument,section);}catch(const std::out_of_range&){result="range";}catch(const std::logic_error&){result="failure";}try{s.store.BindNetwork().sendChallenge(s.challenge);}catch(const std::out_of_range&){s.events+="flush-range\n";} // 물리40번 권한 BYTE가 연결29 token과 겹친 뒤 실제 flush 실패도 별도로 관측한다.
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(s.store.Bytes(s.challenge))<<'\t'<<Hex(s.runtime.SharedPacket())<<'\t'<<HexText(s.events)<<'\t'<<s.Saved();for(auto token:s.tokens)s.transport.Close(token);for(auto& peer:s.peers)std::cout<<'\t'<<Hex(Receive(*peer));std::cout<<'\n'; // 각 EOF 채널을 별도로 보존한다.
}
}
// 임시 UTF-16 경로와 실제 loopback만 사용하며 별도 게임 창을 열지 않는다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP 관리자 페이지 임시 루트 필요");for(unsigned mode=0;mode<38;++mode)Run(std::filesystem::path(argv[1]),mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
