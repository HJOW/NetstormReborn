// 실제 TCP 전투에서 읽은 TypeNames와 내부 TYPE 이름으로 C++ 변환표를 생성한다.
#include "o/RawFortTypeNamesLoad.h"
#include <array>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <span>
#include <stdexcept>
#include <string>
#include <vector>

// 원본 복원 함수의 짧은 이름이다.
namespace o = netstorm::o;
// 입력 16진수의 한 자리를 바이트로 바꾼다.
unsigned digit(char value) {
    if (value >= '0' && value <= '9') return static_cast<unsigned>(value - '0');
    if (value >= 'a' && value <= 'f') return static_cast<unsigned>(value - 'a' + 10);
    throw std::runtime_error("TypeNames 16진수 입력 오류");
}
// 실제로 관측한 바이트열을 복원한다. 빈 내부 이름은 별도 표기다.
std::vector<std::uint8_t> decode(const std::string& encoded) {
    if (encoded == "-") return {};
    if (encoded.size() % 2) throw std::runtime_error("TypeNames 16진수 폭 오류");
    std::vector<std::uint8_t> result(encoded.size() / 2);
    // 각 바이트의 앞뒤 16진수를 순서대로 결합한다.
    for (std::size_t index = 0; index < result.size(); ++index) result[index] = static_cast<std::uint8_t>(digit(encoded[index * 2]) * 16 + digit(encoded[index * 2 + 1]));
    return result;
}
// stream의 지정 DWORD를 리틀 엔디언으로 기록한다.
void put(std::span<std::uint8_t> bytes, std::size_t at, std::uint32_t value) {
    for (std::size_t index = 0; index < 4; ++index) bytes[at + index] = static_cast<std::uint8_t>(value >> (8 * index)); // 네 바이트를 쓴다.
}
// stream의 지정 DWORD를 리틀 엔디언으로 읽는다.
std::uint32_t read(std::span<const std::uint8_t> bytes, std::size_t at) {
    std::uint32_t value{};
    for (std::size_t index = 0; index < 4; ++index) value |= std::uint32_t(bytes[at + index]) << (8 * index); // 네 바이트를 조합한다.
    return value;
}
// 각 Client의 실제 섹션과 TYPE 목록으로 변환표·stream 위치를 독립 계산한다.
int main() {
    try {
        std::string sample, encoded; unsigned client{}, slot{}, count{};
        // 매 관측마다 별도 변환표와 stream·현재 전역을 준비한다.
        while (std::cin >> sample >> client >> slot >> encoded >> count) {
            auto buffer = decode(encoded); if (slot < 1 || slot > 8 || buffer.empty() || count > 255 || buffer.size() != 1 + std::size_t(buffer[0]) * 4) throw std::runtime_error("TypeNames 입력 범위 오류");
            std::vector<std::vector<std::uint8_t>> names;
            // 내부 이름은 실제 ANSI 바이트에 NUL 하나를 붙여 원문 getter에 제공한다.
            for (unsigned index = 0; index < count; ++index) { if (!(std::cin >> encoded)) throw std::runtime_error("TYPE 이름 누락"); auto name = decode(encoded); name.push_back(0); names.push_back(std::move(name)); }
            std::array<std::uint8_t, 16> fields{}; std::array<std::uint8_t, 255> table{};
            put(fields, 0, 1); put(fields, 8, static_cast<std::uint32_t>(buffer.size())); put(fields, 12, static_cast<std::uint32_t>(buffer.size()));
            std::uint32_t depth{}, conversion{}; o::FortTypeNamesLoadHooks hooks;
            hooks.manager = [slot](auto value) { if (value != static_cast<int>(slot)) throw std::runtime_error("slot"); return 1U; };
            hooks.select = [](auto manager, auto name, auto writable) { if (manager != 1 || name != "TypeNames" || writable != 1) throw std::runtime_error("select"); return 1U; };
            hooks.stream = [&](auto token) -> std::span<std::uint8_t> { if (token != 1) throw std::runtime_error("stream"); return fields; };
            hooks.buffer = [&](auto token) -> std::span<const std::uint8_t> { if (token != 1) throw std::runtime_error("buffer"); return buffer; };
            hooks.allocate = [](auto length) { if (length != 255) throw std::runtime_error("allocate"); return 1U; };
            hooks.conversionBuffer = [&](auto token) -> std::span<std::uint8_t> { if (token != 1) throw std::runtime_error("conversion"); return table; };
            hooks.typeCount = [&]() { return static_cast<std::int32_t>(names.size()); };
            hooks.typeName = [&](auto index) -> std::span<const std::uint8_t> { return names.at(static_cast<std::size_t>(index)); };
            hooks.loadingDepthChanged = [](auto) {}; // 같은 깊이 통지는 외부 표시 없이 허용한다.
            o::LoadFortTypeNames(static_cast<std::int32_t>(slot), {depth, conversion}, hooks);
            std::cout << sample << '\t' << client << '\t' << slot << '\t' << read(fields, 4) << '\t' << read(fields, 8) << '\t' << depth << '\t' << conversion << '\t';
            // 실제 255바이트 할당 전체를 비교 가능하게 출력한다.
            for (auto byte : table) std::cout << std::hex << std::setw(2) << std::setfill('0') << static_cast<unsigned>(byte);
            std::cout << std::dec << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("TypeNames 입력 오류");
        return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
