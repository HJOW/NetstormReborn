// 실제 CPP 관리 표/뉴스·blacklist 감시와 사용자 파일/sscanf 정수 정책을 관측한다.
#define WIN32_LEAN_AND_MEAN // 실제 FILETIME 장치에 필요한 Windows 선언만 포함한다.
#define NOMINMAX // 원문/표준 라이브러리의 min/max 이름을 보존한다.
#define _CRT_SECURE_NO_WARNINGS // 원문과 같은 sscanf API를 그대로 관측한다.
#include <windows.h>
#include "root/SharedFiles.h"
#include <algorithm>
#include <array>
#include <chrono>
#include <cstdio>
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 독립 임시 파일과 공개 현재 API만 사용한다.
using namespace netstorm; // 같은 실제 관리 표/뉴스/사용자 파일 장치다.
// raw BYTE/NUL을 TSV 필드로 보존한다.
std::string Hex(std::string_view bytes) { std::ostringstream output;for(unsigned char byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// 논리 표 비교의 little endian DWORD다.
void Put(std::string& output,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)output+=static_cast<char>(value>>(byte*8)); }
// std::string 전체를 길이/바이트로 보존한다.
void Text(std::string& output,std::string_view value) { Put(output,static_cast<std::uint32_t>(value.size()));output+=value; }
// 현재 숫자 표 순서를 독립 비교용으로 직렬화한다.
void Numbers(std::string& output,const std::vector<std::uint32_t>& values) { Put(output,static_cast<std::uint32_t>(values.size()));for(auto value:values)Put(output,value); }
// 모든 현재 논리 표/뉴스를 원천 구조의 필드 순서로 직렬화한다.
std::string State(const root::SharedFileTables& tables,const root::ChallengeMessages& messages) { std::string output;Numbers(output,tables.blockedSubscribers);Numbers(output,tables.markedSubscribers);Put(output,static_cast<std::uint32_t>(tables.blockedAddresses.size()));for(const auto& entry:tables.blockedAddresses)output.append(entry.data(),entry.size());Put(output,static_cast<std::uint32_t>(tables.guilds.size()));for(const auto& guild:tables.guilds){Put(output,guild.recruiting);Text(output,guild.name);Text(output,guild.password);Numbers(output,guild.members);}Put(output,static_cast<std::uint32_t>(tables.guildRequests.size()));for(const auto& entry:tables.guildRequests){Text(output,entry.guild);Text(output,entry.playerName);Put(output,entry.subscriber);Put(output,entry.approved);}Text(output,tables.filter);Put(output,static_cast<std::uint32_t>(tables.newsTime));Put(output,static_cast<std::uint32_t>(tables.blacklistTime));Put(output,messages.news.has_value());if(messages.news)Text(output,*messages.news);Put(output,messages.newsChecksum);return output; }
// 실제 binary 파일을 읽고 저장 결과의 CRLF/embeddedNUL을 그대로 보존한다.
std::string Read(const std::filesystem::path& path) { std::ifstream input(path,std::ios::binary);return {std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()}; }
// 입력 파일/디렉터리에 명시 OS mtime 초를 부여한다.
void Stamp(const std::filesystem::path& path,std::int64_t seconds=1700000000) { const auto handle=::CreateFileW(path.c_str(),FILE_WRITE_ATTRIBUTES,FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,nullptr,OPEN_EXISTING,FILE_FLAG_BACKUP_SEMANTICS,nullptr);if(handle==INVALID_HANDLE_VALUE)throw std::runtime_error("CPP shared mtime 파일 열기 실패");const auto ticks=static_cast<std::uint64_t>(seconds+11644473600LL)*10000000ULL;const FILETIME time{static_cast<DWORD>(ticks),static_cast<DWORD>(ticks>>32)};const auto written=::SetFileTime(handle,nullptr,nullptr,&time);::CloseHandle(handle);if(!written)throw std::runtime_error("CPP shared 실제 FILETIME 설정 실패"); }
// 실제 입력 파일만 작성한다. 설치/원본 파일은 접근하지 않는다.
void Write(const std::filesystem::path& path,std::string_view bytes,std::int64_t seconds=1700000000) { std::filesystem::create_directories(path.parent_path());std::ofstream output(path,std::ios::binary|std::ios::trunc);output.write(bytes.data(),static_cast<std::streamsize>(bytes.size()));output.close();if(!output)throw std::runtime_error("CPP shared 입력 작성 실패");Stamp(path,seconds); }
// 같은 현재 owner와 파일/로그 소유권이다.
struct Scene {
    std::filesystem::path directory,working,data,user;root::SharedFileTables tables;root::ChallengeMessages messages;std::string events;root::SharedFileStorage storage;root::SharedFiles files; // 실제 표/뉴스/파일/로그를 같은 수명에 둔다.
    // 누락 로그 경로만 명시하며 그 외에는 현재 level/문자열 전체를 기록한다.
    Scene(const std::filesystem::path& base,unsigned mode):directory(base/std::to_wstring(mode)),working(directory/L"cwd"),data(directory/L"data"),user(directory/L"user"),storage(working,data,platform::UserDataRoot(user)),files(tables,messages,storage,mode==24||mode==25?std::function<void(std::int32_t,std::string_view)>{}:[this](auto level,auto text){events+=std::to_string(level)+':'+std::string(text);}) { std::filesystem::create_directories(working);std::filesystem::create_directories(data);tables.blockedSubscribers={9};tables.markedSubscribers={8};std::array<char,16> address{};std::copy_n("001.002.003.004",15,address.begin());tables.blockedAddresses={address};tables.guilds={{1,"Old","keep",{42}}};tables.guildRequests={{"Old","Kept",77,3}};tables.filter="old";tables.newsTime=10;tables.blacklistTime=20;messages.news=std::string("old\0tail",8);messages.newsChecksum=0xaabbccdd; }
    // 현재 Reload의 정상 독립 입력 여섯 파일이다.
    void Defaults() { Write(working/L"blacklist.txt","1 -1 1 2 bad 3");Write(working/L"ipbanlist.txt","1.2.3.4 1.2.3.9 5.6.7.8");Write(working/L"chatlist.txt","8 7 -1");Write(working/L"guild.txt","1 1 A pass 1 42");Write(working/L"guildreq.txt","1 A P 77 2");Write(working/L"filter.txt","one two one"); }
    // 실제 사용자 저장 파일의 존재/전체 BYTE를 독립 출력한다.
    std::string Saved() { std::string output;for(const auto name:std::array<std::wstring_view,3>{L"blacklist.txt",L"chatlist.txt",L"ipbanlist.txt"}){const auto path=user/L"Saves"/name;const bool present=std::filesystem::exists(path);Put(output,present);if(present)Text(output,Read(path));}return output; }
};
// 원문 sscanf %d의 실제 CRT overflow/선두 정수 정책을 별도로 관측한다.
void Scans() { for(const auto& input:std::array<std::string,12>{"2147483648","-2147483649","9223372036854775808","999999999999999999999999","123abc","+7","bad 42","0x10","-9223372036854775808","-9223372036854775809","4294967296","-4294967296"}){int value=77;const auto status=std::sscanf(input.c_str()," %d",&value);std::cout<<"scan\t"<<Hex(input)<<'\t'<<status<<'\t'<<value<<'\n';} }
// Reload/조회/저장·실제 OS mtime/전체 읽기의29사례를 실행한다.
void Run(const std::filesystem::path& base,unsigned mode) {
    Scene s(base,mode);if(mode>=1&&mode<=5)s.Defaults();if(mode==3)Write(s.working/L"filter.txt",std::string(32,'F'));if(mode==4)Write(s.working/L"ipbanlist.txt","5.6.7.8 toolong.1");if(mode==5)Write(s.working/L"guild.txt","2 1 Good pass 0 1 Broken");
    if(mode==11||mode==12||mode==14||mode==20||mode==21){Write(s.data/L"news.txt",mode==14?"":std::string("new\0tail",8),mode==20||mode==21?0:1700000000);if(mode==12)s.tables.newsTime=1700000000;if(mode==21)s.tables.newsTime=0;}if(mode==15||mode==19){const auto directory=s.data/(mode==15?L"news.txt":L"blacklist.txt");std::filesystem::create_directories(directory);Stamp(directory);}
    if(mode==16||mode==17||mode==22||mode==25||mode==26){const auto text=mode==16?std::string("2147483648\n-2147483649\n9223372036854775808\n999999999999999999999999\n123abc\n+7\nbad 42\n0x10\n"):mode==26?std::string("77\0\n88\n99",9):"42\n43\n";Write(s.data/L"blacklist.txt",text,mode==22?0:1700000000);if(mode==17)s.tables.blacklistTime=1700000000;}if(mode==27)Write(s.working/L"ipbanlist.txt",std::string("5.6.7.8\0tail 9.1.2.3",20));
    std::string status="ok",result;try{if(mode<=5||mode==27){s.files.Reload();if(mode==2)s.files.Reload();}else if(mode==6||mode==7)s.files.BanAndSave(mode==6?77:9);else if(mode==8){s.files.MarkSubscriber(77,true);s.files.MarkSubscriber(8,false);s.files.SaveMarkedSubscribers();}else if(mode==9){s.files.BanAddressAndSave("5.6.7.8");s.files.BanAddressAndSave("1.2.3.9");}else if(mode==10){for(const auto value:std::array<std::string_view,4>{"001.002.999.999","1.2.3.4","***.002.003.004",""})result+=s.files.BlockedAddress(value)?'1':'0';}else if(mode==11||mode==12||mode==13||mode==14||mode==15||mode==20||mode==21||mode==24)s.files.CheckNews();else if(mode==16||mode==17||mode==18||mode==19||mode==22||mode==25||mode==26)s.files.CheckBlacklist();else if(mode==23){root::ConfigurationHooks config;root::ChallengeRuntimeHooks challenge;s.files.Bind(config,challenge);config.reloadModeration();result+=challenge.sharedFiles==&s.files?'1':'0';result+=challenge.blockedSubscriber(9)?'1':'0';result+=challenge.markedSubscriber(8)?'1':'0';result+=challenge.guildName(42).has_value()?'1':'0';}else if(mode==28)static_cast<void>(s.files.BlockedAddress("abcdefghijklmnop"));}catch(const std::out_of_range&){status="range";}catch(const std::logic_error&){status="failure";}
    std::cout<<"case\t"<<mode<<'\t'<<status<<'\t'<<result<<'\t'<<Hex(State(s.tables,s.messages))<<'\t'<<Hex(s.events)<<'\t'<<Hex(s.Saved())<<'\n';
}
}
// 실제 UTF-16 임시 경로를 받아 원본/게임/GUI/네트워크 없이 실행한다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP shared files 임시 루트 필요");Scans();for(unsigned mode=0;mode<29;++mode)Run(std::filesystem::path(argv[1]),mode);}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
