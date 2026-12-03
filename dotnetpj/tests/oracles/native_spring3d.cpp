// cpppj의 실제 NativeSpring3d를 독립 입력 1024개로 호출해 비교 자료를 만든다.
#include "client/NativeSpring3d.h"
#include <array>
#include <bit>
#include <cstdint>
#include <iomanip>
#include <iostream>

// 비정렬 필드에 현재 단정도 입력의 원래 비트를 저장한다.
void PutFloat(std::array<std::uint8_t, 0x5c>& bytes, std::size_t offset, float value) {
    auto bits = std::bit_cast<std::uint32_t>(value);
    // 네 바이트를 낮은 자리부터 저장한다.
    for (std::size_t i = 0; i < 4; ++i) bytes[offset + i] = static_cast<std::uint8_t>(bits >> (i * 8));
}

// 저장소 루트의 개발자 명령 환경에서 이 파일과 cpppj/src/client/NativeSpring3d.cpp를 빌드한다.
int main() {
    constexpr std::array<std::uint32_t, 4> flags{4, 8, 12, 28};
    // 각 입력을 독립 필드와 시계로 실행해 순서에 따른 공유 상태를 없앤다.
    for (int serial = 0; serial < 1024; ++serial) {
        int i = serial % 512; bool speed = serial >= 512;
        std::array<std::uint8_t, 0x5c> bytes; bytes.fill(0xa5);
        double now = 10.0; std::uint32_t fast = i & 1; float camera = static_cast<float>((i % 9) - 4);
        netstorm::client::NativeSpring3d spring(bytes, {now, fast, camera}); spring.Initialize();
        PutFloat(bytes, 0x0c, static_cast<float>((i % 13) - 6) * 0.25f);
        PutFloat(bytes, 0x10, static_cast<float>((i % 11) - 5) * 0.5f);
        PutFloat(bytes, 0x14, static_cast<float>((i % 7) - 3));
        spring.Target(static_cast<float>((i % 19) - 9) * 0.2f,
            static_cast<float>((i % 17) - 8) * 0.25f, static_cast<float>((i % 15) - 7), flags[i % 4]);
        // 두 번째 묶음은 큰 초기 속도와 가속으로 속도 제한 경로를 실행한다.
        if (speed) {
            PutFloat(bytes, 0x20, .5f);
            PutFloat(bytes, 0x3c, static_cast<float>((i % 21) - 10) * 2.0f);
            PutFloat(bytes, 0x40, static_cast<float>((i % 17) - 8) * 3.0f);
            PutFloat(bytes, 0x30, static_cast<float>((i % 5) - 2));
            PutFloat(bytes, 0x34, static_cast<float>((i % 7) - 3));
        }
        now = 10.0 + static_cast<double>(i % 150) / (speed ? 60.0 : 300.0);
        bool advanced = spring.Advance();
        std::cout << 'S' << serial << '\t' << (advanced ? 1 : 0) << '\t';
        // 원본 저장 폭과 미작성 바이트를 포함한 전체 필드를 기록한다.
        for (auto byte : bytes) std::cout << std::hex << std::setfill('0') << std::setw(2) << static_cast<unsigned>(byte);
        std::cout << std::dec << '\n';
    }
}
