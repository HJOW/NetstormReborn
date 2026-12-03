// 실제 CPP87h 전체 길드/페이지 명령의 현재 파일/표/두 TCP 송신을 관측한다.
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
    std::string Saved() { std::string output;for(const auto name:{L"blacklist.txt",L"chatlist.txt",L"ipbanlist.txt",L"guild.txt",L"guildreq.txt"}){const auto path=directory/L"user"/L"Saves"/name;output+=std::filesystem::exists(path)?'1':'0';output+=':';std::ifstream input(path,std::ios::binary);const std::string content{std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()};output+=HexText(content)+';';}return output; }
};
// 전체 논리 길드/가입 요청을 길이/현재 순서와 함께 독립 직렬화한다.
std::string Tables(const SharedFileTables& tables) { std::string output;const auto put=[&](std::uint32_t value){for(unsigned byte=0;byte<4;++byte)output+=static_cast<char>(value>>(byte*8));};const auto text=[&](std::string_view value){put(static_cast<std::uint32_t>(value.size()));output+=value;};put(static_cast<std::uint32_t>(tables.guilds.size()));for(const auto& guild:tables.guilds){put(guild.recruiting);text(guild.name);text(guild.password);put(static_cast<std::uint32_t>(guild.members.size()));for(auto member:guild.members)put(member);}put(static_cast<std::uint32_t>(tables.guildRequests.size()));for(const auto& request:tables.guildRequests){text(request.guild);text(request.playerName);put(request.subscriber);put(request.approved);}return output; }
// 전체 명령에서 선택하는 실제 템플릿을 만들며 원문 페이지/치환 장치를 대체하지 않는다.
std::string Source() { std::string output="[PlayerList]Admin{PLAYERLIST}[END][Player]P{ID}:{NAME};[END][NEXTPLAYER]Next[END]";const auto add=[&](std::string_view name,std::string_view value){output+='['+std::string(name)+']'+std::string(value)+"[END]";};add("View","v{GUILDNAME}:{STATUS}:{ZONELIST}");add("Empty","");add("GuildViewRequest","q{START},{END},{AMOUNT},{MAXGUILDS},{BACKSTART},{BACKEND},{NEXTSTART},{NEXTEND}|{CURRENTLYOPEN}");add("GuildSingleRequest","r{ID}:{PLAYERNAME}:{SUBID};");add("GuildJoin","j{START},{END},{AMOUNT},{MAXGUILDS},{BACKSTART},{BACKEND},{NEXTSTART},{NEXTEND}|{CURRENTLYOPEN}");add("GuildView","g{ID}:{GUILDNAME}:{MEMBERS}:{SUBID};");add("GuildSubmitQuestion","s{GUILDNAME}:{SUBID}:{TIME}:{ZONELIST}");add("GuildCheckPass","p{PASSWORD}:{TIME}:{ZONELIST}");add("GuildRecruiting","rec{STATUS}");add("GuildCode1","new{GUILDNAME}");for(const auto name:{"GuildSubmitError3","GuildSubmitError1","GuildSubmitError4","GuildSubmitError2","GuildRequestOk","GuildPassWorked","GuildAdmin","GuildLoginCode1","QuitComplete","GuildErrorCode2","GuildErrorCode3"})add(name,name);return output; }
// 실제 binary 입력 파일만 작성하며 설치/원본 파일은 접근하지 않는다.
void Write(const std::filesystem::path& path,std::string_view bytes) { std::filesystem::create_directories(path.parent_path());std::ofstream output(path,std::ios::binary|std::ios::trunc);output.write(bytes.data(),static_cast<std::streamsize>(bytes.size()));output.close();if(!output)throw std::runtime_error("CPP87h 템플릿 입력 실패"); }
// 모든 상위 명령/관문·현재0번 길드/복사·실제 방송/실패 순서의50사례다.
void Run(const std::filesystem::path& base,unsigned mode) {
    Scene s(base,mode);s.tables.guilds={{1,"A","pass",{42,77,42}},{1,"B","other",{88}},{2,"C","closed",{0}},{1,"D","open",{112,119}}};s.tables.guildRequests={{"A","P",99,0},{"A",std::string("\xff\x80{SUBID}"),100,1},{"B","Other",101,0},{"A","P2",102,2},{"A","Dup",99,0}};auto caller=Player(s.runtime,s.challenge,1);Put(caller,4,42);std::string operation="GET",first="View",second="pass",section="View";unsigned participant=1;Write(s.directory/L"cwd"/L"Admin.server",Source());(s.runtime.*Get(HooksTag{})).commandTemplates=[&](){s.events+="load\n";return s.pages.Load();};
    if(mode==1||mode==2){operation="GUILD";if(mode==2)Put(caller,4,555);}if(mode==3||mode==4){operation="GUILDREQAPROVE";second="99";if(mode==4)Put(caller,4,555);}if(mode>=5&&mode<=8){operation="GUILDVIEWREQUEST";first=mode==6?"2":"1";second=mode==6?"2":mode==7?"-1":"6";if(mode==8)Put(caller,4,555);}if(mode>=9&&mode<=13){operation="GUILDSETPENDING";first=mode==10?"Missing":mode==12?"C":"A";if(mode!=11)Put(caller,4,mode==13?99:500);}if(mode==14){operation="GUILDSUBMIT";first="A{SUBID}";second="-1";}if(mode==15||mode==16){operation="GUILDJOIN";first=mode==16?"2":"1";second=mode==16?"2":"6";}if(mode==17||mode==18){operation="GUILDTOGGLEREC";if(mode==18)s.tables.guilds[0].recruiting=2;}if(mode==19){operation="GUILDSETPASS";second="new{TIME}";}if(mode==20||mode==21){operation="GUILDCHANGEIT";first="changed";if(mode==21)Put(caller,4,555);}if(mode==22||mode==23){operation="GUILDDISBAND";if(mode==23)Put(caller,4,555);}if(mode>=24&&mode<=26){operation="GUILDLOGIN";first=mode==26?"B":"A";second=mode==25?"wrong":mode==26?"other":"pass";}if(mode>=27&&mode<=29){operation="GUILDQUIT";if(mode==28)s.tables.guilds[0].members={42};if(mode==29)Put(caller,4,555);}if(mode>=30&&mode<=33){operation="GUILDNEW";first=mode==31?"A":mode==33?"":"New";if(mode!=32)Put(caller,4,500);}if(mode==34){operation="ADMIN";first="GETPLAYER";second="1X1";}if(mode==35)operation="UNKNOWN";if(mode==36)operation="get";if(mode==37)(s.runtime.*Get(HooksTag{})).commandTemplates={};if(mode==40)operation="GET";if(mode==41){operation="GUILD";(s.runtime.*Get(HooksTag{})).sharedFiles=nullptr;}if(mode==42||mode==46){operation="GUILDSUBMIT";first="NoExpand";(s.runtime.*Get(HooksTag{})).expandCommandPage={};}if(mode==43)section="Empty";if(mode==44){operation="GUILDJOIN";first="2147483648";second="2147483649";}if(mode==45){operation="GUILDVIEWREQUEST";first="1";second="6";s.tables.guilds[0].name=std::string("A\0tail",6);s.tables.guildRequests[1].guild=s.tables.guilds[0].name;}if(mode==47)(s.runtime.*Get(HooksTag{})).expandCommandPage={};if(mode==48)participant=0;if(mode==49){operation="GUILD";participant=40;}
    auto packet=Packet(0x87,274,274);PutText(packet,4,section);PutText(packet,0x22,operation);PutText(packet,0x72,first);PutText(packet,0xc2,second);if(mode==38)packet.resize(33);if(mode==39)std::fill(packet.begin()+0xc2,packet.end(),std::uint8_t{255});std::string result="ok";try{s.transport.PacketHandlers().InvokeDirect(0x87,256+participant,nullptr,packet);if(mode==40){Write(s.directory/L"user"/L"Saves"/L"Admin.server","[View]second[END]");s.transport.PacketHandlers().InvokeDirect(0x87,257,nullptr,packet);}}catch(const std::out_of_range&){result="range";}catch(const std::logic_error&){result="failure";}s.store.BindNetwork().sendChallenge(s.challenge); // 실제87h 입구·현재 sender/원문 길이 등록과 송신을 함께 사용한다.
    std::cout<<mode<<'\t'<<result<<'\t'<<Hex(s.store.Bytes(s.challenge))<<'\t'<<Hex(s.runtime.SharedPacket())<<'\t'<<HexText(s.events)<<'\t'<<s.Saved()<<'\t'<<HexText(Tables(s.tables))<<'\t'<<Hex(packet);for(auto token:s.tokens)s.transport.Close(token);for(auto& peer:s.peers)std::cout<<'\t'<<Hex(Receive(*peer));std::cout<<'\n'; // 입력 전체와 두 peer EOF를 별도로 대조한다.
}
}
// 독립 임시 UTF-16 경로/실제 loopback만 사용하고 게임 창은 열지 않는다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP87h 임시 루트 필요");for(unsigned mode=0;mode<50;++mode)Run(std::filesystem::path(argv[1]),mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
