// 재현 가능한 float32 비트 코퍼스의 Windows CRT %f를 관측한다.
#include <bit>
#include <cstdint>
#include <cstdio>

// seed에서 명시한 정수 연산으로 4096개 비트 패턴을 만들고 CRT 문자열을 남긴다.
int main() {
    std::uint32_t state=0x9731a5c7U;
    for (int index=0;index<4096;++index) { // 부호·지수·가수의 다양한 조합을 유지한다.
        state^=state<<13;state^=state>>17;state^=state<<5;
        const auto value=std::bit_cast<float>(state);
        std::printf("%08x\t%f\n",state,static_cast<double>(value));
    }
}
