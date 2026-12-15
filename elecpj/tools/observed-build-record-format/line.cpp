// 건설 기록 한 줄의 실제 Windows CRT 출력과 인자 조합을 관측한다.
#include <bit>
#include <cstdint>
#include <cstdio>

// 실제 float32 비트와 signed DWORD를 원문 fprintf와 같은 형식에 전달한다.
int main() {
    struct Row { const char* name; std::uint32_t x,y,argument,rotation,delta; };
    const Row rows[] = {
        {"RLx",0x3fc00000,0x80000000,0xffffffff,0x80000000,0x3e800000},
        {"abcdefghijklmnopqrs",0x7f7fffff,0xbf9e0652,0x7fffffff,0,0x00000001},
        {"",0xff800000,0x7f800000,0,0xffffffff,0x7fc00000},
        {"\x80\xff",0x3f800004,0x00000000,0x80000000,0x12345678,0x3fc00000},
    };
    for (const auto& row:rows) { // 각 명시 입력을 같은 원문 출력으로 작성한다.
        std::printf("%s (%f, %f) canon=%d rotation=%d delta=%f\n",row.name,
            static_cast<double>(std::bit_cast<float>(row.x)),static_cast<double>(std::bit_cast<float>(row.y)),
            std::bit_cast<std::int32_t>(row.argument),std::bit_cast<std::int32_t>(row.rotation),
            static_cast<double>(std::bit_cast<float>(row.delta)));
    }
}
