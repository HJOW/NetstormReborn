// 실제 CPP 관리 파일 공통 추출과 bad_alloc 삽입 실패를 관측한다. 게임/GUI/파일/소켓을 열지 않는다.
#include "root/SharedFilesDetail.h"
#include <array>
#include <cstdlib>
#include <iomanip>
#include <iostream>
#include <new>
#include <sstream>

// 명시 삽입 한 번에만 적용하는 실제 호스트 할당 실패/시도 횟수다.
bool failSharedAllocation=false;unsigned sharedAllocationAttempts=0;
// 원문 vector::push_back이 실제 bad_alloc을 받도록 명시 검사 구간만 실패시킨다.
void* operator new(std::size_t size) { if(failSharedAllocation){++sharedAllocationAttempts;throw std::bad_alloc();}if(auto* bytes=std::malloc(size?size:1))return bytes;throw std::bad_alloc(); }
// 실제 host 할당의 정상 반납이다. 사용자 callback을 호출하지 않는다.
void operator delete(void* bytes) noexcept { std::free(bytes); }
// MSVC sized delete도 같은 실제 host 반납을 사용한다.
void operator delete(void* bytes,std::size_t) noexcept { std::free(bytes); }

namespace { // 같은 header 본문에 독립 stream/값만 공급한다.
using namespace netstorm::root::shared_files_detail; // 실제 이식 대상의 inline 본문이다.
// raw BYTE/NUL과 전체 출력 상태를 TSV로 보존한다.
std::string Hex(std::string_view bytes) { std::ostringstream output;for(unsigned char byte:bytes)output<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(byte);return output.str(); }
// fail/eof에 가려지지 않는 실제 streambuf 현재 소비 위치다.
std::int64_t Position(std::istringstream& input) { return static_cast<std::int64_t>(input.rdbuf()->pubseekoff(0,std::ios::cur,std::ios::in)); }
// 같은 출력 참조의 실패 전 값과 연속 입력/stream 상태를 관측한다.
void Integers() {
    const std::array<std::string,22> cases{"12 34 -56","+12","-0","2147483647","-2147483648","2147483648","-2147483649","9223372036854775807","9223372036854775808","-9223372036854775808","-9223372036854775809","999999999999999999999999","12x34"," +abc","-",""," \t\r\n","0x10",std::string("0\0 2",4),"12\n+004","+ 2",std::string("\xff""12",3)};
    for(std::size_t index=0;index<cases.size();++index){std::istringstream input(cases[index]);std::int32_t value=0x55aa;for(unsigned step=0;step<4;++step){const auto ok=ReadInteger(input,value);std::cout<<"integer\t"<<index<<'\t'<<Hex(cases[index])<<'\t'<<step<<'\t'<<ok<<'\t'<<value<<'\t'<<input.eof()<<'\t'<<input.fail()<<'\t'<<Position(input)<<'\n';}} // 실제 같은 value/stream을 재사용한다.
}
// char 추출의 독립 용량/원문 입력이다.
struct CharsInput { std::string source;std::size_t capacity; }; // 현재 실제 BYTE/size_t 인자를 보관한다.
// 공백/EOF/NUL/UTF-8·지역 경계의 연속 추출과 필수 입력을 관측한다.
void Chars() {
    const std::array<CharsInput,12> cases{{{"abc def",4},{std::string("abc\0def",7),8},{std::string("\0abc",4),8},{"",4},{" \t\r\n",4},{"abcd",4},{std::string("\xff\x80",2),3},{"한글 name",7},{"한글",6},{"x",0},{"",0},{"one two",32}}};
    for(std::size_t index=0;index<cases.size();++index){std::istringstream input(cases[index].source);for(unsigned step=0;step<3;++step){std::string value,status="none";try{const auto result=ReadChars(input,cases[index].capacity);if(result){status="ok";value=*result;}}catch(const std::out_of_range&){status="range";}std::cout<<"chars\t"<<index<<'\t'<<Hex(cases[index].source)<<'\t'<<cases[index].capacity<<'\t'<<step<<'\t'<<status<<'\t'<<Hex(value)<<'\t'<<input.eof()<<'\t'<<input.fail()<<'\t'<<Position(input)<<'\n';}} // range 상태 뒤에도 같은 stream을 다시 호출한다.
    for(const auto& source:std::array<std::string,5>{"17","2147483648","bad","one",std::string("x\0tail",6)}){for(const bool chars:std::array<bool,2>{false,true}){std::istringstream input(source);std::string value,status="ok";try{value=chars?RequiredChars(input,4):std::to_string(RequiredInteger(input));}catch(const std::out_of_range&){status="range";}std::cout<<"required\t"<<chars<<'\t'<<Hex(source)<<'\t'<<status<<'\t'<<Hex(value)<<'\t'<<input.eof()<<'\t'<<input.fail()<<'\t'<<Position(input)<<'\n';}} // 필수 입력은 임의0/빈 문자열로 성공하지 않는다.
}
// 현재 숫자 표를 순서 있는 signed DWORD 행으로 직렬화한다.
std::string Numbers(const std::vector<std::uint32_t>& values) { std::string output;for(auto value:values){if(!output.empty())output+=',';output+=std::to_string(std::bit_cast<std::int32_t>(value));}return output; }
// 중복/정상 append와 실제 bad_alloc의 현재 표/시도 횟수를 관측한다.
void Inserts() { for(unsigned mode=0;mode<5;++mode){std::vector<std::uint32_t> values;if(mode==1||mode==3)values={1,2};const auto before=Numbers(values);sharedAllocationAttempts=0;failSharedAllocation=mode>=2;const auto result=Insert(values,mode==4?0xffffffffU:1U);failSharedAllocation=false;std::cout<<"insert\t"<<mode<<'\t'<<before<<'\t'<<(mode==4?-1:1)<<'\t'<<result<<'\t'<<Numbers(values)<<'\t'<<sharedAllocationAttempts<<'\n';} }
}
// 순수 stream/숫자 표만 사용하며 실패 실행은 fixture로 저장하지 않는다.
int main() try {Integers();Chars();Inserts();}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
