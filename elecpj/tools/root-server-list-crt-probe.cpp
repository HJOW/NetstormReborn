// 현재 MSVC CRT의 atoi/바이트 소문자 경계를 게임/GUI/파일 IO 없이 관측한다.
#include <cstdlib>
#include <cctype>
#include <iostream>
#include <string>
#include <vector>

// 서버 목록이 실제 사용하는79BYTE 숫자 캡처와 C locale 바이트 변환만 출력한다.
int main() {
    const std::vector<std::string> values{"","1","-1","2147483647","2147483648","4294967295","4294967296","-2147483648","-2147483649","-4294967296",std::string(79,'9'),"  +12tail","0x10","\xff"}; // 변환 경계와 실제 첫 비숫자 종료 입력이다.
    for(const auto& value:values)std::cout<<"atoi\t"<<value.size()<<'\t'<<std::atoi(value.c_str())<<'\n'; // 현재 CRT 결과를 순서대로 출력한다.
    for(unsigned value=0;value<256;++value)std::cout<<"lower\t"<<value<<'\t'<<std::tolower(static_cast<unsigned char>(value))<<'\n'; // ASCII/상위BYTE 전체를 관측한다.
}
