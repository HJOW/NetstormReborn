// 건설 기록이 전달하는 float32를 실제 Windows CRT %f로 출력한다.
#include <array>
#include <bit>
#include <cstdint>
#include <cstdio>

// 각 비트 패턴을 float로 읽은 뒤 원본 fprintf처럼 double로 승격한다.
int main() {
    constexpr std::array<std::uint32_t,12> samples{0U,0x80000000U,0x3fc00000U,0xbf9e0652U,0x3f800004U,0x00000001U,0x7f7fffffU,0x00800000U,0x4b189680U,0x7f800000U,0xff800000U,0x7fc00000U};
    for (const auto bits:samples) { // 실제 float32 원문을 건드리지 않고 CRT 결과를 기록한다.
        const auto value=std::bit_cast<float>(bits);
        std::printf("%08x\t%f\n",bits,static_cast<double>(value));
    }
}
