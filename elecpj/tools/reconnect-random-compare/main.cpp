// 실제 JS 원격 재입장에서 기록한 난수 입력과 반환/상태를 C++ 원본 대응 장치에 순서대로 적용한다.
#include "o/SpStore.h"
#include <cstdint>
#include <fstream>
#include <iostream>
#include <sstream>
#include <string>

// 첫 줄은 초기·최종 상태, 나머지는 호출 상한·실제 반환·호출 뒤 상태다.
int main(int argc, char** argv) {
    if (argc != 2) return 2;
    std::ifstream input(argv[1]);
    std::uint32_t initial{}, expectedFinal{};
    if (!(input >> initial >> expectedFinal)) return 3;
    netstorm::o::GameRandom random(initial);
    std::uint32_t limit{}, expectedValue{}, expectedState{};
    std::uint64_t count{};
    std::string line;
    std::getline(input, line); // 첫 줄의 남은 개행을 소비한다.
    // 모든 실제 호출을 C++ 본문으로 재생하고 각 반환과 상태를 검사한다.
    while (std::getline(input, line)) {
        std::istringstream row(line);
        if (!(row >> limit >> expectedValue >> expectedState)) return 4;
        row >> std::ws;
        if (!row.eof()) return 4;
        ++count;
        const auto actual = random.Next(limit);
        if (actual != expectedValue || random.State() != expectedState) {
            std::cerr << "mismatch " << count << "\n";
            return 1;
        }
    }
    if (!input.eof() || !count || random.State() != expectedFinal) return 4;
    std::cout << "matched " << count << " final " << random.State() << "\n";
    return 0;
}
