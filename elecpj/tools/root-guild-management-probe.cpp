// 실제 CPP 길드/요청 관리48사례와 현재 표/반환·사용자 저장 BYTE를 관측한다.
#include "root/SharedFiles.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 실제 공개 API에 독립 입력/파일 장치만 공급한다.
using namespace netstorm; // 같은 현재 길드/요청 표와 실제 사용자 파일이다.
// 모든 raw BYTE/NUL을 TSV로 보존한다.
std::string Hex(std::string_view bytes) { std::ostringstream output;for(unsigned char byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// 논리 표의 DWORD를 little endian으로 출력한다.
void Put(std::string& output,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)output+=static_cast<char>(value>>(byte*8)); }
// std::string 전체를 독립 길이/BYTE로 출력한다.
void Text(std::string& output,std::string_view value) { Put(output,static_cast<std::uint32_t>(value.size()));output+=value; }
// 현재 길드/요청의 모든 논리 필드/순서를 출력한다.
std::string State(const root::SharedFileTables& tables) { std::string output;Put(output,static_cast<std::uint32_t>(tables.guilds.size()));for(const auto& guild:tables.guilds){Put(output,guild.recruiting);Text(output,guild.name);Text(output,guild.password);Put(output,static_cast<std::uint32_t>(guild.members.size()));for(auto member:guild.members)Put(output,member);}Put(output,static_cast<std::uint32_t>(tables.guildRequests.size()));for(const auto& request:tables.guildRequests){Text(output,request.guild);Text(output,request.playerName);Put(output,request.subscriber);Put(output,request.approved);}return output; }
// 실제 전체 사용자 파일 BYTE를 읽는다.
std::string Read(const std::filesystem::path& file) { std::ifstream input(file,std::ios::binary);return {std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()}; }
// 두 실제 저장 파일의 존재와 전체 결과를 출력한다.
std::string Saved(const std::filesystem::path& user) { std::string output;for(const auto name:std::array<std::wstring_view,2>{L"guild.txt",L"guildreq.txt"}){const auto path=user/L"Saves"/name;const bool present=std::filesystem::exists(path);Put(output,present);if(present)Text(output,Read(path));}return output; }
// optional0도 실제 성공 값으로 보고한다.
std::string Index(std::optional<std::size_t> index) { return index?std::to_string(*index):"none"; }
// 같은 현재 표와 실제 writer로 공개 API 한 단위를 실행한다.
void Run(const std::filesystem::path& base,unsigned mode) {
    const auto directory=base/std::to_wstring(mode),user=directory/L"user";root::SharedFileTables tables;tables.guilds={{1,"First","p1",{0,42,42}},{2,"Second","p2",{77}}};tables.guildRequests={{"First","Zero",88,0},{"Second","One",88,2},{"First","Two",99,0},{"First","Three",88,1}};root::ChallengeMessages messages{};root::SharedFileStorage storage(directory/L"cwd",directory/L"data",platform::UserDataRoot(user));root::SharedFiles files(tables,messages,storage,[](auto,auto){});if(mode==39)tables.guilds[0].name="";if(mode==40)tables.guilds.clear();if(mode==41)tables.guildRequests[0].approved=1;if(mode==44)tables.guildRequests.resize(1);if(mode==45)tables.guilds[0].recruiting=0;if(mode==46)tables.guilds[0].password="";std::string result,status="ok";
    try{switch(mode){
    case 0:result=Index(files.GuildIndex("First"));break;case 1:result=Index(files.GuildIndex(std::string("First\0tail",10)));break;case 2:result=Index(files.GuildIndex("first"));break;case 3:result=Index(files.GuildIndex("Missing"));break;
    case 4:result=std::to_string(files.CreateGuild("New","p",42));break;case 5:result=std::to_string(files.CreateGuild("First","other",88));break;case 6:result=std::to_string(files.CreateGuild("","p",88,root::GuildNameSource::OriginalEmptyLiteral));break;case 7:result=std::to_string(files.CreateGuild("","p",88));break;case 8:result=std::to_string(files.CreateGuild("New",std::string("p\0tail",6),88));break;case 9:result=std::to_string(files.CreateGuild(std::string(33,'L'),"p",88));break;
    case 10:files.RemoveGuild(0);break;case 11:files.RemoveGuild(2);break;case 12:files.AddGuildMember(0,42);break;case 13:files.AddGuildMember(1,0xffffffffU);break;case 14:files.AddGuildMember(99,42);break;case 15:files.LeaveGuild(0,42);break;case 16:files.LeaveGuild(1,77);break;case 17:files.LeaveGuild(0,88);break;case 18:files.LeaveGuild(99,42);break;case 19:files.ToggleGuildRecruiting(0);break;case 20:files.ToggleGuildRecruiting(1);break;case 21:files.SetGuildPassword(0,std::string("new\0tail",8));break;case 22:files.SetGuildPassword(99,"new");break;
    case 23:result=Index(files.GuildLogin("Second","p2",42));break;case 24:result=Index(files.GuildLogin("First","p1",88));break;case 25:result=Index(files.GuildLogin("First","wrong",77));break;case 26:result=Index(files.GuildLogin("First","p1",77));break;case 27:result=Index(files.GuildLogin("Missing","p1",42));break;
    case 28:result=std::to_string(files.RequestGuildJoin("Missing","Player",88));break;case 29:result=std::to_string(files.RequestGuildJoin("Second","Player",88));break;case 30:result=std::to_string(files.RequestGuildJoin("First","Player",42));break;case 31:result=std::to_string(files.RequestGuildJoin("First","Player",88));break;case 32:result=std::to_string(files.RequestGuildJoin("First",std::string("한글\0tail",11),123));break;case 33:result=std::to_string(files.ApproveGuildRequest("First",88));break;case 34:result=std::to_string(files.ApproveGuildRequest("Missing",88));break;case 35:files.RemoveGuildRequest(1);break;case 36:files.RemoveGuildRequest(99);break;case 37:files.RemoveGuildRequestsFor(88);break;case 38:files.RemoveGuildRequestsFor(0);break;
    case 39:result=std::to_string(files.CreateGuild("","p",88,root::GuildNameSource::OriginalEmptyLiteral));break;case 40:{const auto first=files.CreateGuild("","p",88);const auto second=files.CreateGuild("","p",99);result=std::to_string(first)+','+std::to_string(second);break;}case 41:result=std::to_string(files.ApproveGuildRequest("First",88));break;case 42:result=Index(files.GuildLogin(std::string("First\0tail",10),std::string("p1\0tail",7),42));break;case 43:result=std::to_string(files.RequestGuildJoin(std::string("First\0tail",10),std::string("P\0tail",6),123));break;case 44:files.RemoveGuildRequestsFor(88);break;case 45:result=std::to_string(files.RequestGuildJoin("First","Player",42));break;case 46:result=Index(files.GuildLogin("First","",77));break;case 47:files.SetGuildPassword(0,std::string("\xff\x80\0tail",7));break;
    default:throw std::logic_error("CPP guild 관리 미등록 사례");}}catch(const std::out_of_range&){status="range";}
    std::cout<<mode<<'\t'<<status<<'\t'<<result<<'\t'<<Hex(State(tables))<<'\t'<<Hex(Saved(user))<<'\n';
}
}
// 실제 UTF-16 임시 경로만 사용하고 원본/게임/GUI/네트워크는 열지 않는다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP guild 관리 임시 루트 필요");for(unsigned mode=0;mode<48;++mode)Run(std::filesystem::path(argv[1]),mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
