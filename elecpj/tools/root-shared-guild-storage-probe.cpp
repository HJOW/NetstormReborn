// 실제 CPP 길드/요청 writer의 signed 필드/공백/줄바꿈 BYTE를 독립 임시 폴더에 관측한다.
#include "root/SharedFiles.h"
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 설치/원본 파일을 열거나 바꾸지 않는 실제 writer 입력이다.
using namespace netstorm; // 같은 사용자 경로와 관리 파일 writer다.
// 실제 전체 파일 BYTE를 TSV로 보존한다.
std::string Hex(std::string_view bytes) { std::ostringstream output;for(unsigned char byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// 실제 저장된 파일을 binary로 다시 읽어 텍스트 개행 변환을 제거하지 않는다.
std::string Read(const std::filesystem::path& file) { std::ifstream input(file,std::ios::binary);return {std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()}; }
// 같은 실제 사용자 Saves writer에 빈/복합/첫NUL·공백 이름을 전달한다.
void Run(const std::filesystem::path& base) {
    root::SharedFileStorage storage(base/L"cwd",base/L"data",platform::UserDataRoot(base/L"user"));std::vector<root::Guild> guilds;storage.SaveGuilds(guilds);std::cout<<"guild\t0\t"<<Hex(Read(base/L"user"/L"Saves"/L"guild.txt"))<<'\n';
    guilds.push_back({0xffffffffU,"Alpha","secret",{0,0xffffffffU,0x80000000U,0x7fffffffU,77,77}});guilds.push_back({2,"한 글","공백 암호",{42}});storage.SaveGuilds(guilds);std::cout<<"guild\t1\t"<<Hex(Read(base/L"user"/L"Saves"/L"guild.txt"))<<'\n';guilds={{1,std::string("Name\0Tail",9),"",{}}};storage.SaveGuilds(guilds);std::cout<<"guild\t2\t"<<Hex(Read(base/L"user"/L"Saves"/L"guild.txt"))<<'\n';
    std::vector<root::GuildRequest> requests;storage.SaveGuildRequests(requests);std::cout<<"request\t0\t"<<Hex(Read(base/L"user"/L"Saves"/L"guildreq.txt"))<<'\n';requests.push_back({"Alpha","Player",0xffffffffU,0xffffffffU});requests.push_back({"한 글","사제",0x80000000U,2});storage.SaveGuildRequests(requests);std::cout<<"request\t1\t"<<Hex(Read(base/L"user"/L"Saves"/L"guildreq.txt"))<<'\n';requests={{std::string("A\0later",7),std::string("P\0tail",6),0,1}};storage.SaveGuildRequests(requests);std::cout<<"request\t2\t"<<Hex(Read(base/L"user"/L"Saves"/L"guildreq.txt"))<<'\n';
}
}
// 실제 UTF-16 임시 경로만 사용하며 게임/GUI/네트워크를 열지 않는다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP guild writer 임시 루트 필요");Run(std::filesystem::path(argv[1]));}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
