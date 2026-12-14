// 제품 C++ 판독 함수의 전체 상태와 실패 위치를 독립 입력으로 관측한다.
#include "client/RawBuildReplay.h"
#include <array>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>

namespace { // 각 사례는 실제 FILE과 별도 상태를 사용한다.
using namespace netstorm::client;
// 상태의 각 바이트를 훼손 없이 16진수로 표시한다.
std::string Hex(const void* data, std::size_t length) {
    const auto* bytes=static_cast<const unsigned char*>(data); std::ostringstream out;
    // 실제 상태의 모든 바이트를 순서대로 출력한다.
    for(std::size_t i=0;i<length;++i) out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(bytes[i]);
    return out.str();
}
// 지정 입력을 임시 FILE에 넣고 정상·예외 후 실제 상태를 출력한다.
void Run(const std::string& name, const std::string& input) {
    FILE* file=nullptr; if(tmpfile_s(&file)!=0 || !file) throw std::runtime_error("임시 파일 생성 실패");
    if(std::fwrite(input.data(),1,input.size(),file)!=input.size()) throw std::runtime_error("임시 파일 쓰기 실패"); std::rewind(file);
    BuildReplayState state; std::memset(&state,0xa5,sizeof state); int assertions=0, nowCalls=0; BuildReplayHooks hooks;
    hooks.now=[&] { ++nowCalls; return 123.5; }; hooks.assertion=[&](auto,auto,auto) { ++assertions; };
    std::string result="ok"; try { ReadBuildReplay(file,state,hooks); } catch(const std::out_of_range&) { result="range"; } catch(...) { result="error"; }
    std::fclose(file);
    std::cout<<name<<'\t'<<result<<'\t'<<assertions<<'\t'<<nowCalls<<'\t'<<state.current<<'\t'<<state.count<<'\t'<<Hex(&state.previousTime,sizeof state.previousTime)<<'\t'<<Hex(state.events.data(),sizeof state.events)<<'\n';
}
}
// 빈 파일, 완전·부분 행과 최대 행·초과 행을 실제 제품 함수에 공급한다.
int main() {
    try {
        std::vector<std::pair<std::string,std::string>> cases={
            {"empty",""},{"valid","gun (1.25, -2.5) canon=-3 rotation=257 delta=0.5\n"},
            {"two","RLlabel (0, 0) canon=0 rotation=0 delta=1\nwind (12, 7) canon=19 rotation=3 delta=2.5\n"},
            {"name","alpha"},{"partial-x","alpha (1.5,"},{"partial-y","alpha (1.5, -2.25) canon="},
            {"partial-canon","alpha (1, 2) canon=-3 rotation="},{"partial-rotation","alpha (1, 2) canon=-3 rotation=4 delta="},
            {"bad-name","abcdefghijklmnopqrst (1, 2) canon=3 rotation=4 delta=5\n"},
            {"bad-comma","alpha (1 2) canon=3 rotation=4 delta=5"},{"exponent","alpha (1e+2, -0.125) canon=+12 rotation=-5 delta=1e-3"},
            {"whitespace","  alpha\t( 1 ,\n 2 ) canon=3 rotation=4 delta=5\r\n"},
            {"prefix","alpha (1, 2) canon=3 rotation=4 delta=5\nnext (6,"},
            {"nonfinite","alpha (inf, -inf) canon=3 rotation=4 delta=nan"},
            {"hex","alpha (0x1.8p+2, -0x1p-1) canon=3 rotation=4 delta=0x1p+0"},
            {"broken-exponent","alpha (1e+, 2) canon=3 rotation=4 delta=5"},
            {"broken-hex","alpha (0x1p+, 2) canon=3 rotation=4 delta=5"},
            {"nan-payload","alpha (nan(foo), 2) canon=3 rotation=4 delta=5"},
            {"large-integer","alpha (1, 2) canon=4294967297 rotation=-2147483649 delta=5"},
            {"float-midpoint","alpha (1.000000059604644775390625, 1.000000059604644775390626) canon=3 rotation=4 delta=1.000000178813934326171875"},
            {"float-limits","alpha (7.006492321624085354618647916449580656401e-46, 3.40282356779733661637539395458142568448e38) canon=3 rotation=4 delta=-0"},
            {"signed-nan","alpha (-nan, +inf) canon=0 rotation=0 delta=nan"},
            {"integer-overflow","alpha (1, 2) canon=999999999999999999999 rotation=-999999999999999999999 delta=5"},
            {"hex-no-exponent","alpha (0x12, 0x.8) canon=0 rotation=0 delta=1"},
            {"negative-zero","alpha (-0.0, -1e-9999) canon=0 rotation=0 delta=1e9999"},
            {"unterminated-nan","alpha (nan(foo, 2) canon=0 rotation=0 delta=5"},
        };
        // 원문 배열 한계에 도달하는 완전한 200행을 생성한다.
        std::string lines; for(int i=0;i<200;++i) lines+="x (1, 2) canon=3 rotation=4 delta=5\n";
        cases.emplace_back("limit",lines); cases.emplace_back("overflow",lines+"z");
        // 각 사례는 다른 FILE과 초기 상태로 독립 실행한다.
        for(const auto& [name,input]:cases) Run(name,input);
        return 0;
    } catch(const std::exception& error) { std::cerr<<error.what()<<'\n'; return 1; }
}
