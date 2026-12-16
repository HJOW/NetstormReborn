// 실제 배치에서 관측한 바이트·float32 비트로 Windows CRT 건설 기록을 출력한다.
#include <bit>
#include <cstdint>
#include <cstdio>
#include <cstdlib>

// 이름과 x·y·인자·방향·경과시간의 16진수 비트를 받아 원문 서식으로 출력한다.
int main(int argc, char** argv) {
    if (argc != 7) return 2;
    std::uint32_t values[5]{};
    for (int i = 0; i < 5; ++i) { // 전달된 비트 전체를 숫자로 읽는다.
        char* end = nullptr;
        const auto number = std::strtoul(argv[i + 2], &end, 16);
        if (!*argv[i + 2] || *end || number > UINT32_MAX) return 3;
        values[i] = static_cast<std::uint32_t>(number);
    }
    std::printf("%s (%f, %f) canon=%d rotation=%d delta=%f\n", argv[1],
        static_cast<double>(std::bit_cast<float>(values[0])), static_cast<double>(std::bit_cast<float>(values[1])),
        std::bit_cast<std::int32_t>(values[2]), std::bit_cast<std::int32_t>(values[3]),
        static_cast<double>(std::bit_cast<float>(values[4])));
}
