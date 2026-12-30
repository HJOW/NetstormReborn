// 실제 세 Client 초기 풀에서 추출한 서버 객체와 양쪽 다음 SID의 좌표를 cpppj 해시 본문으로 대조한다.
#include "o/SquidHash.h"
#include <array>
#include <bit>
#include <cstdint>
#include <fstream>
#include <iostream>

// 입력의 float32 비트를 그대로 사용하며 각 좌표의 실제 C++ 버킷 번호를 한 줄씩 출력한다.
int main(int argc, char** argv) {
    if (argc != 2) return 2;
    std::ifstream input(argv[1]); std::array<std::uint32_t, 15> values{}; std::size_t count = 0;
    // 첫 열이 없는 정상 EOF만 허용하고 부분 행은 거부한다.
    while (input >> values[0]) {
        // 첫 열 뒤의 나머지 열을 모두 읽으며, 중간에 끊긴 행이면 3으로 끝낸다.
        for (std::size_t index = 1; index < values.size(); ++index) if (!(input >> values[index])) return 3;
        const auto bucket = [&](std::size_t offset) { return netstorm::o::SquidHash::BucketIndex(static_cast<int>(values[offset]), std::bit_cast<float>(values[offset + 1]), std::bit_cast<float>(values[offset + 2])); };
        const auto parent = bucket(6), first = bucket(9), second = bucket(12);
        // 입력 필드를 보존해 다른 순서의 결과가 우연히 통과하지 않게 한다.
        for (const auto value : values) std::cout << value << '\t';
        std::cout << parent << '\t' << first << '\t' << second << '\n'; ++count;
    }
    if (!input.eof() || count == 0) return 4;
    return 0;
}
