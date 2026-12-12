// 관측된 전역 난수 상태에서 C++의 실제 덱 Open(0)을 독립적으로 실행한다.
#include "o/RawDeckDraw.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

// 제품 C++의 원본 복원 형식이다.
namespace o = netstorm::o;

// 입력별 독립적인 합성 Deck을 빌려 Open 효과와 게임 난수 상태를 출력한다.
int main() {
    try {
        std::string sample; unsigned client{}, region{}; std::uint32_t state{};
        // 각 실제 호출의 클라이언트·다음 영역·직전 상태를 읽는다.
        while (std::cin >> sample >> client >> region >> state) {
            std::array<std::uint8_t, o::kProductionDeckBytes> deck{};
            o::GameRandom random(state);
            o::RawDeckDraw(deck, random, {}).Open(0);
            const auto seed = std::uint32_t(deck[0x158]) | (std::uint32_t(deck[0x159]) << 8) | (std::uint32_t(deck[0x15a]) << 16) | (std::uint32_t(deck[0x15b]) << 24);
            std::cout << sample << '\t' << client << '\t' << region << '\t' << state << '\t' << random.State() << '\t' << seed << '\t' << unsigned(deck[0x15c]) << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("Deck 관측 입력 오류");
        return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
