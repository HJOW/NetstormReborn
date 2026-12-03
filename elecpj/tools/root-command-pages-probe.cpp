// 실제 CPP 명령 페이지의 BYTE 섹션/겹침 치환·현재 파일/OS 시각/존을 관측한다.
#include "root/CommandPages.h"
#include "platform/PortableStartup.h"
#include <ctime>
#include <iomanip>
#include <limits>
#include <iostream>
#include <sstream>

namespace { // 독립 입력과 실제 파일/stdout 관측만 제공한다.
using namespace netstorm; // 같은 실제 CCh 상태·사용자 파일 장치다.
// 모든 문자열 BYTE와 NUL을 TSV 필드에 보존한다.
std::string Hex(std::string_view bytes) { std::ostringstream output;for(unsigned char byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// 실제 binary 파일을 만들며 입력 단계에 텍스트 개행 변환을 섞지 않는다.
void Write(const std::filesystem::path& file,std::string_view bytes) { std::filesystem::create_directories(file.parent_path());std::ofstream output(file,std::ios::binary|std::ios::trunc);output.write(bytes.data(),static_cast<std::streamsize>(bytes.size()));if(!output)throw std::runtime_error("CPP pages 입력 작성 실패"); }
// 원문 부분 섹션의 성공/실패 접두를 직접 관측한다.
void Sections() {
    const std::array<std::pair<std::string,std::string>,15> cases{{{"[A]hello[END]tail","A"},{"prefix[A]one[END][A]two[END]","A"},{"[A]tail","A"},{"0123456789[END]rest","Missing"},{"abc","Missing"},{"","A"},{"[END]tail",""},{"x[]empty[END]",""},{"[A][END]","A"},{"[a]case[END]","A"},{std::string("[A]a\0[END]tail",14),"A"},{"[A]한글[END]","A"},{"[A]a[END]",std::string("A\0ignored",9)},{"0123456789","X"},{"[A]x[END]y[END]","A"}}};
    for(std::size_t index=0;index<cases.size();++index){const auto& [source,name]=cases[index];std::string result,status="ok";try{result=root::CommandPages::Section(source,name);}catch(const std::out_of_range&){status="range";}std::cout<<"section\t"<<index<<'\t'<<Hex(source)<<'\t'<<Hex(name)<<'\t'<<status<<'\t'<<Hex(result)<<'\n';} // 모든 입력은 같은 실제 static 본문에 전달한다.
}
// tag/value와 limit의 실제 BYTE/정수 폭을 보관한다.
struct Replacement { std::string page,tag,value;std::int32_t limit=-1; }; // 현재 원문 입력 사본이다.
// 겹침/firstNUL/미재검색·limit0/음수와 signed 정수 치환을 관측한다.
void Replacements() {
    const std::array<Replacement,17> cases{{{"{X}-{X}-{X}","{X}","A"},{"{X}-{X}-{X}","{X}","A",0},{"{X}-{X}-{X}","{X}","A",1},{"{X}-{X}-{X}","{X}","A",2},{"{X}-{X}","{X}","A",-2},{"aaaa","aa","b"},{"xaaaa","aa",""},{"aaaa","aa","bbb"},{"aba","a","aa"},{"nothing","absent","new"},{"empty","","new"},{std::string("a\0tail",6),"a","b"},{"{X}x{X}",std::string("{X}\0ignored",11),std::string("yes\0ignored",11)},{"한글{X}유닛{X}","{X}","한국어"},{"aaaaa","aaa","Z"},{"[A][A]","[A]","[A]X"},{"abc","abc",""}}};
    for(std::size_t index=0;index<cases.size();++index){const auto& item=cases[index];auto page=item.page;std::string status="ok";try{root::CommandPages::Replace(page,item.tag,item.value,item.limit);}catch(const std::invalid_argument&){status="invalid";}catch(const std::out_of_range&){status="range";}std::cout<<"replace\t"<<index<<'\t'<<Hex(item.page)<<'\t'<<Hex(item.tag)<<'\t'<<Hex(item.value)<<'\t'<<item.limit<<'\t'<<status<<'\t'<<Hex(page)<<'\n';} // 실제 mutable page의 전체 tail도 출력한다.
    for(const auto value:std::array<std::int32_t,4>{0,-1,std::numeric_limits<std::int32_t>::min(),std::numeric_limits<std::int32_t>::max()}){std::string page="{N}/{N}/{N}";root::CommandPages::ReplaceInteger(page,"{N}",value,1);std::cout<<"integer\t"<<value<<'\t'<<Hex(page)<<'\n';} // signed %d와 limit1의 두 교체를 관측한다.
}
// 실제 파일 재읽기/첫NUL/CRLF와 현재 OS 달력/존 치환을 관측한다.
void Files(const std::filesystem::path& base) {
    const auto module=platform::CurrentExecutableFile().parent_path();Write(module/L"server"/L"Admin.server","BUNDLED-A");Write(module/L"server"/L"Update.server","BUNDLED-U");Write(module/L"server"/L"Guild.server","BUNDLED-G");
    for(unsigned mode=0;mode<6;++mode){const auto directory=base/std::to_wstring(mode),working=directory/L"cwd",user=directory/L"user";std::filesystem::create_directories(working);root::ConnectionState state{};root::SharedFileStorage storage(working,directory/L"data",platform::UserDataRoot(user));root::CommandPages pages(state,storage);
        if(mode!=3){Write(working/L"Admin.server",mode==1?std::string("pre\0tail",8):mode==2?std::string("prefix\x1a""tail",11):"A\r\n");Write(working/L"Update.server",mode==2?"한글":std::string(35,'B'));Write(working/L"Guild.server","G");}if(mode==4)Write(user/L"Saves"/L"Admin.server","");const auto first=pages.Load();std::cout<<"load\t"<<mode<<'\t'<<Hex(first)<<'\n';if(mode==5){Write(working/L"Admin.server","new");std::cout<<"reload\t"<<Hex(pages.Load())<<'\n';}
    } // 각 요청은 같은 실제 파일 장치를 사용하며 누락.server는 모듈 옆 불변 입력만 읽는다.
    root::ConnectionState state{};state.challenges[0]=42;state.challenges[2]=7;state.challenges[50]=1;root::SharedFileStorage storage(base/L"cwd",base/L"data",platform::UserDataRoot(base/L"user"));root::CommandPages pages(state,storage);std::string page="{TIME}|{ZONELIST}|{TIME}";const auto before=::_time32(nullptr);pages.Expand(page);const auto after=::_time32(nullptr);std::cout<<"expand\t"<<before<<'\t'<<after<<'\t'<<Hex(page)<<'\n'; // OS 시각 입력 구간만 기록하고 결과 문자열은 정규화하지 않는다.
    for(const auto stamp:std::array<__time32_t,2>{before,after}){std::tm local{};if(::_localtime32_s(&local,&stamp))throw std::runtime_error("CPP pages 독립 달력 입력 실패");std::cout<<"calendar\t"<<stamp<<'\t'<<local.tm_wday<<'\t'<<local.tm_mon<<'\t'<<local.tm_mday<<'\t'<<local.tm_hour<<'\t'<<local.tm_min<<'\t'<<local.tm_sec<<'\n';} // 다른 OS 시간대에서도 같은 실제 달력 입력만 공급하도록 독립 localtime 필드를 기록한다.
}
}
// 실제 UTF-16 임시 경로를 받아 게임/GUI/네트워크 없이 관측한다.
int wmain(int argc,wchar_t** argv) try {if(argc!=2)throw std::invalid_argument("CPP pages 임시 루트 필요");Sections();Replacements();Files(std::filesystem::path(argv[1]));}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
