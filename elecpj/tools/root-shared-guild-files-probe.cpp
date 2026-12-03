// 실제 CPP 길드/요청 로더의 현재 표/부분 실패와 사용자 우선 파일을 독립 임시 루트에서 관측한다.
#include "root/SharedFiles.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 실제 private 본문을 원래 MSVC 심볼로 빌리며 구현을 대체하지 않는다.
using namespace netstorm; // 같은 실제 관리 표/뉴스/사용자 저장소다.
// 명시 인스턴스화로 원래 접근 지정자의 함수 포인터를 유지한다.
template<class Tag,typename Tag::Type Member> struct Access { friend typename Tag::Type Get(Tag) { return Member; } };
// 같은 SharedFiles의 실제 LoadGuilds 형식이다.
struct GuildsTag { using Type=void(root::SharedFiles::*)();friend Type Get(GuildsTag); };
// 같은 SharedFiles의 실제 LoadGuildRequests 형식이다.
struct RequestsTag { using Type=void(root::SharedFiles::*)();friend Type Get(RequestsTag); };
template struct Access<GuildsTag,&root::SharedFiles::LoadGuilds>;
template struct Access<RequestsTag,&root::SharedFiles::LoadGuildRequests>;
// 현재 owner의 원래 함수를 호출한다.
template<class Tag> void Call(root::SharedFiles& files) { (files.*Get(Tag{}))(); }
// 전체 BYTE/NUL을 TSV 필드에 보존한다.
std::string Hex(std::string_view bytes) { std::ostringstream output;for(unsigned char byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// 논리 컨테이너를 비교할 독립 little endian DWORD 출력이다.
void Put(std::string& output,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)output+=static_cast<char>(value>>(byte*8)); }
// 문자열은 첫NUL 뒤까지 실제 std::string 전체를 기록한다.
void Text(std::string& output,std::string_view value) { Put(output,static_cast<std::uint32_t>(value.size()));output+=value; }
// 현재 길드의 모든 필드/회원 순서를 독립 BYTE로 직렬화한다.
std::string Guilds(const root::SharedFileTables& tables) { std::string output;Put(output,static_cast<std::uint32_t>(tables.guilds.size()));for(const auto& guild:tables.guilds){Put(output,guild.recruiting);Text(output,guild.name);Text(output,guild.password);Put(output,static_cast<std::uint32_t>(guild.members.size()));for(auto member:guild.members)Put(output,member);}return output; }
// 현재 요청 전체 필드/순서를 독립 BYTE로 직렬화한다.
std::string Requests(const root::SharedFileTables& tables) { std::string output;Put(output,static_cast<std::uint32_t>(tables.guildRequests.size()));for(const auto& request:tables.guildRequests){Text(output,request.guild);Text(output,request.playerName);Put(output,request.subscriber);Put(output,request.approved);}return output; }
// 실제 binary 입력이며 OS 텍스트 변환은 원문 OpenWorking 장치에 맡긴다.
void Write(const std::filesystem::path& file,std::string_view bytes) { std::filesystem::create_directories(file.parent_path());std::ofstream output(file,std::ios::binary|std::ios::trunc);output.write(bytes.data(),static_cast<std::streamsize>(bytes.size()));if(!output)throw std::runtime_error("CPP guild loader 입력 작성 실패"); }
// 두 실제 private 로더와 공개 조회를 같은 현재 표/장치로 검사한다.
void Run(const std::filesystem::path& base) {
    const std::array<std::string,13> guildInputs{"","","-1","0","1 1 Alpha secret 2 42 42","2 0 One pw 1 -1 2 Two pass -1","1 1 Alpha secret 3 42 broken 7","2 1 Good pass 0 1 Broken","1 1 "+std::string(32,'A')+" pass 0",std::string("1 1 A\0secret 1 42",17),"2147483648","1 -1 한글 암호 2 -2147483648 2147483647","1 1 Working pass 0"};
    const std::array<std::string,12> requestInputs{"","","-1","0","4 A Player 77 0 A Member 42 1 Missing Other 88 1 B Free 123 2","2 A One 77 1 A Dup 77 0","2 A First 77 1 B Missing","1 a Lower 77 1","1 A "+std::string(40,'P')+" 77 1","1 A X -1 -1","1 A Working 77 0","1 A MemberOfB 99 1"};
    for(unsigned kind=0;kind<2;++kind){const auto total=kind?requestInputs.size():guildInputs.size();for(std::size_t mode=0;mode<total;++mode){const auto directory=base/(std::to_wstring(kind)+L"-"+std::to_wstring(mode)),working=directory/L"cwd",user=directory/L"user";std::filesystem::create_directories(working);root::SharedFileTables tables;tables.blockedSubscribers={77};tables.guilds=kind?std::vector<root::Guild>{{1,"A","pass",{42}},{0,"B","pass",{99}}}:std::vector<root::Guild>{{1,"Sentinel","keep",{11}}};tables.guildRequests={{"Old","Keep",77,3}};root::ChallengeMessages messages{};root::SharedFileStorage storage(working,directory/L"data",platform::UserDataRoot(user));root::SharedFiles files(tables,messages,storage,[](auto,auto){});const auto& input=kind?requestInputs[mode]:guildInputs[mode];const auto name=kind?L"guildreq.txt":L"guild.txt";if(mode)Write(working/name,input);const bool hasUser=kind?mode==10:mode==12;const std::string userInput=hasUser?(kind?"1 B User 88 2":"1 0 User pass 0"):"";if(hasUser)Write(user/L"Saves"/name,userInput);std::string status="ok";try{if(kind)Call<RequestsTag>(files);else Call<GuildsTag>(files);}catch(const std::out_of_range&){status="range";}std::cout<<(kind?"requests":"guilds")<<'\t'<<mode<<'\t'<<(mode!=0)<<'\t'<<Hex(input)<<'\t'<<hasUser<<'\t'<<Hex(userInput)<<'\t'<<status<<'\t'<<Hex(Guilds(tables))<<'\t'<<Hex(Requests(tables))<<'\n';}} // 각 경우는 독립 현재 파일/표이며 완료한 접두를 그대로 보고한다.
    root::SharedFileTables tables;tables.guilds={{1,"First","p",{0,42,42}},{0,std::string("Second\0tail",11),"q",{42,77,0xffffffffU}}};root::ChallengeMessages messages{};root::SharedFileStorage storage(base/L"cwd",base/L"data",platform::UserDataRoot(base/L"user"));root::SharedFiles files(tables,messages,storage,[](auto,auto){});
    for(auto subscriber:std::array<std::uint32_t,5>{0,42,77,0xffffffffU,123}){const auto index=files.GuildFor(subscriber);const auto name=files.GuildName(subscriber);std::cout<<"lookup\t"<<subscriber<<'\t'<<(index?std::to_string(*index):"none")<<'\t'<<(name?Hex(*name):"none")<<'\n';} //0번 길드/중복 회원/첫NUL 뒤 이름도 optional string 전체로 기록한다.
}
}
// 실제 UTF-16 임시 경로만 사용하며 원본/게임/GUI/네트워크는 열지 않는다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP guild loader 임시 루트 필요");Run(std::filesystem::path(argv[1]));}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
