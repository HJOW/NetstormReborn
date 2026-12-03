// 실제 CPP 명령 공통 inline 숫자/쌍/현재 페이지 이동을 관측한다. 게임/GUI/파일/소켓은 열지 않는다.
#include "root/CommandDetail.h"
#include <array>
#include <iomanip>
#include <iostream>
#include <sstream>

namespace { // 같은 실제 header 본문과 페이지 치환 장치를 사용한다.
using namespace netstorm::root; // 실제 명령 페이지 static 본문이다.
using namespace netstorm::root::command_detail; // 실제 이식 대상 inline 함수다.
// 모든 BYTE/NUL을 TSV 필드로 보존한다.
std::string Hex(std::string_view bytes) { std::ostringstream output;for(unsigned char byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// 전체 BYTE 검색/첫NUL atoi·빈항목/추가X·실제 CRT 포화의 독립 입력이다.
void Pairs() { const std::array<std::string,20> cases{"","1X2","X","1x2","X5","5X","  -7X+9tail","1X2X3","-2147483648X2147483647","2147483648X-2147483649","999999999999999999999X-99999999999999999999",std::string("7\0X9",4),std::string("\0X9",3),std::string("1X2\0X3",6),std::string("1\0x2",4),"fooXbar","\t+004X -0",std::string("\xffX8",3),"0x10X3","X-9223372036854775809"};for(std::size_t index=0;index<cases.size();++index){const auto result=Pair(cases[index]);std::cout<<"pair\t"<<index<<'\t'<<Hex(cases[index])<<'\t'<<(result?std::to_string(result->first):"none")<<'\t'<<(result?std::to_string(result->second):"none")<<'\n';} }
// signed/DWORD 경계와 현재 가감산을 독립 관측한다.
void Arithmetic() { for(const auto value:std::array<std::uint32_t,6>{0,1,0x7fffffff,0x80000000,0xffffffff,0xdeadbeef})std::cout<<"signed\t"<<value<<'\t'<<Signed(value)<<'\n';const std::array<std::int32_t,6> values{0,1,-1,2147483647,(-2147483647-1),0x12345678};const std::array<std::int32_t,8> amounts{-6,6,2147483647,(-2147483647-1),0,1,-1,50};for(auto value:values)for(auto amount:amounts)std::cout<<"add\t"<<value<<'\t'<<amount<<'\t'<<Add(value,amount)<<'\n'; }
// 현재 페이지/행 BYTE와 경계값을 보관한다.
struct PageInput { std::string page,rows;std::int32_t first,last;std::uint32_t count; };
// 원문 태그 순서와 현재 문자열의 실제 치환 결과를 기록한다.
void NavigationCases() { const std::string page="{START}|{END}|{AMOUNT}|{MAXGUILDS}|{BACKSTART}|{BACKEND}|{NEXTSTART}|{NEXTEND}|{CURRENTLYOPEN}|{START}";const std::array<PageInput,9> cases{{{page,"rows",1,6,0},{page,"한글{START}",2147483645,2147483647,0xffffffffU},{page,"min",(-2147483647-1),(-2147483647+4),0x80000000U},{page,"zero",0,-1,42},{page,"back",-6,0,65535},{"no tags","ignored",1,6,10},{page,std::string("pre\0tail",8),1,6,10},{std::string("{START}\0{CURRENTLYOPEN}",23),"hidden",1,6,10},{"{CURRENTLYOPEN}{CURRENTLYOPEN}","{NEXTSTART}",0,0,0}}};for(std::size_t index=0;index<cases.size();++index){const auto& item=cases[index];auto result=item.page;Navigation(result,item.first,item.last,item.count,item.rows);std::cout<<"nav\t"<<index<<'\t'<<Hex(item.page)<<'\t'<<item.first<<'\t'<<item.last<<'\t'<<item.count<<'\t'<<Hex(item.rows)<<'\t'<<Hex(result)<<'\n';} }
}
// 실제 순수83행만 출력하며 별도 창/게임/외부 입력을 만들지 않는다.
int main() try {Pairs();Arithmetic();NavigationCases();}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
