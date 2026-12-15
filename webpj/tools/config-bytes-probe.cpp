// 창 없이 C++ 설정의 실제 BYTE 비교·복사와 실패 뒤 물리를 출력한다.
#include "o/ConfigInterface.h"
#include <array>
#include <cstdint>
#include <fcntl.h>
#include <io.h>
#include <iostream>
#include <span>
#include <stdexcept>

// 한 번의 실제 ReadStringBytes 반환 또는 범위 오류와 대상 전체를 기록한다.
static void Probe(const char* label,netstorm::o::ConfigInterface& config,const char* key,std::span<std::uint8_t> bytes) {
    std::cout << label << '\t';
    try { std::cout << (config.ReadStringBytes(key,bytes)?1:0); }
    catch(const std::out_of_range&) { std::cout << "range"; }
    for(const auto byte:bytes) std::cout << '\t' << static_cast<unsigned>(byte); // 대상 꼬리와 실패 전 부분 쓰기다.
    std::cout << '\n';
}
// 명시 설정의 누락·동일·교체와 비교/복사 부족을 재현한다.
int main() {
    _setmode(_fileno(stdout),_O_BINARY);netstorm::o::ConfigInterface config({});
    std::array<std::uint8_t,5> target{65,0,77,88,99};Probe("missing",config,"missing",target);
    config.Set("testBytes","A");Probe("equal",config,"testBytes",target);
    config.Set("testBytes","AB");Probe("replace",config,"testBytes",target);
    config.Set("testBytes","\xe2\x82\xac");Probe("cp1252",config,"testBytes",target);
    config.Set("testBytes","ABC");std::array<std::uint8_t,3> same{65,66,67};Probe("short-compare",config,"testBytes",same);
    config.Set("testBytes","ABCDE");std::array<std::uint8_t,3> partial{65,0,9};Probe("short-copy",config,"testBytes",partial);
}
