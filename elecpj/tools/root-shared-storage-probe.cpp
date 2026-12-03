// 실제 CPP 관리 파일 경로/텍스트 stream/저장 바이트를 독립 임시 루트에서 관측한다.
#include "root/SharedFiles.h"
#include "platform/Utf8Path.h"
#include "platform/PortableStartup.h"
#include <algorithm>
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 설치/원본 파일을 열거나 바꾸지 않는 독립 입력과 stdout 관측이다.
using namespace netstorm; // 같은 실제 사용자 루트/관리 저장소를 사용한다.
// BYTE/경로 보고를 TSV로 직렬화한다.
std::string Hex(std::string_view bytes) { std::ostringstream text;for(unsigned char byte:bytes)text<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return text.str(); }
// 실제 binary 입력 파일을 만들며 CRT 텍스트 개행 변환을 섞지 않는다.
void Write(const std::filesystem::path& file,std::string_view bytes) { std::filesystem::create_directories(file.parent_path());std::ofstream out(file,std::ios::binary|std::ios::trunc);out.write(bytes.data(),static_cast<std::streamsize>(bytes.size()));if(!out)throw std::runtime_error("CPP storage 입력 작성 실패"); }
// 실제 저장된 전체 파일 바이트를 binary로 읽는다.
std::string Read(const std::filesystem::path& file) { std::ifstream input(file,std::ios::binary);return {std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()}; }
// 출력 경로는 독립 루트에 대한 상대 표기만 보고한다. 파일 선택/접근은 실제 경로 그대로 수행한다.
std::string Relative(const std::filesystem::path& file,const std::filesystem::path& root) { const auto text=file.lexically_normal().lexically_relative(root).generic_u8string();return {reinterpret_cast<const char*>(text.data()),text.size()}; }
// 현재 관리 파일 선택/저장·실제 stream을 하나의 독립 임시 루트에서 검사한다.
void Run(const std::filesystem::path& root) {
    const auto working=root/L"cwd",data=root/L"data",user=root/L"user";std::filesystem::create_directories(working);std::filesystem::create_directories(data);root::SharedFileStorage storage(working,data,platform::UserDataRoot(user));std::cout<<"constructor\t"<<std::filesystem::exists(user)<<'\n';
    Write(working/L"list.txt","working");Write(data/L"news.txt","data");std::cout<<"select\tworking\t"<<Relative(storage.WorkingFile(L"list.txt"),root)<<"\nselect\tdata\t"<<Relative(storage.DataFile("news.txt"),root)<<'\n';Write(user/L"Saves"/L"news.txt","user");std::cout<<"select\tuser\t"<<Relative(storage.DataFile("news.txt"),root)<<'\n';storage.DataDirectory(root/L"other");std::cout<<"select\tchanged\t"<<Relative(storage.DataFile("new.txt"),root)<<"\nselect\tnested\t"<<Relative(storage.WorkingFile(L"sub/list.txt"),root)<<'\n';Write(user/L"Saves"/L"list.txt","override");std::cout<<"select\tleaf\t"<<Relative(storage.WorkingFile(L"sub/list.txt"),root)<<'\n';
    const std::array<std::string,9> invalid{"","../x","sub/x","./x","C:\\x",".","..","x/","ok.txt"};
    for(std::size_t index=0;index<invalid.size();++index){std::string select="ok",write="ok";try{static_cast<void>(storage.DataFile(invalid[index]));}catch(const std::invalid_argument&){select="invalid";}try{static_cast<void>(storage.WritableFile(invalid[index]));}catch(const std::invalid_argument&){write="invalid";}std::cout<<"name\t"<<index<<'\t'<<select<<'\t'<<write<<'\n';} // 실제 leaf/점 이름 관문을 각각 관측한다.
    const std::array<std::uint32_t,6> subscribers{0xffffffff,0,0x80000000,0x7fffffff,55,55};storage.SaveBlacklist(subscribers);storage.SaveSubscribers("chatlist.txt",subscribers);std::cout<<"saved\tblacklist.txt\t"<<Hex(Read(user/L"Saves"/L"blacklist.txt"))<<"\nsaved\tchatlist.txt\t"<<Hex(Read(user/L"Saves"/L"chatlist.txt"))<<'\n';
    std::array<std::array<char,16>,2> addresses{};std::copy_n("127.000.000.001",15,addresses[0].begin());std::copy_n("***.001.002.003",15,addresses[1].begin());storage.SaveAddresses(addresses);std::cout<<"saved\tipbanlist.txt\t"<<Hex(Read(user/L"Saves"/L"ipbanlist.txt"))<<'\n';addresses[1].fill('X');std::string addressResult="ok";try{storage.SaveAddresses(addresses);}catch(const std::out_of_range&){addressResult="range";}std::cout<<"invalid-address\t"<<addressResult<<'\t'<<Hex(Read(user/L"Saves"/L"ipbanlist.txt"))<<'\n';
    const std::array<std::string,9> samples{"abc",std::string("abc\0tail",8),"x\r\ny\rZ\r",std::string("\x1a""tail",5),std::string(29,'A'),std::string(30,'B'),std::string(58,'C'),"",std::string("\xff\x80\r\n",4)};
    for(std::size_t index=0;index<samples.size();++index){Write(working/L"input.txt",samples[index]);auto input=storage.OpenWorking("input.txt");unsigned step{};while(!input.eof()&&!input.fail()){std::array<char,33> buffer{};input.get(buffer.data(),30,'\0');std::cout<<"text\t"<<index<<'\t'<<step++<<'\t'<<Hex(buffer.data())<<'\t'<<input.eof()<<'\t'<<input.fail()<<'\n';}if(input.is_open())input.close();} // 원문 CommandPages와 같은29BYTE get/NUL delimiter 미소비 관문이다.
    auto missing=storage.OpenWorking("missing.txt");std::cout<<"missing\t"<<missing.is_open()<<'\t'<<missing.eof()<<'\t'<<missing.fail()<<'\n';
    const auto module=platform::CurrentExecutableFile().parent_path();Write(module/L"server"/L"Admin.server","bundled\r\n");auto fallback=storage.OpenWorking("Admin.server");std::array<char,33> buffer{};fallback.get(buffer.data(),30,'\0');std::cout<<"server\t"<<Hex(buffer.data())<<'\n';
}
}
// UTF-16 인자를 실제 Windows 경로로 전달하며 게임/GUI는 열지 않는다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP storage 임시 루트 필요");Run(std::filesystem::path(argv[1]));}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
