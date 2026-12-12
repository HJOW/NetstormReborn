// 실제 TCP 전투에서 관측한 항목 있는 Deck 스트림과 게임 난수를 C++ 읽기 부모에 전달한다.
#include "o/RawFortDeckLoad.h"
#include "o/RawDeckRestore.h"
#include "o/RawProductionDeck.h"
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
// 비정렬 DWORD를 리틀 엔디언으로 읽는다.
std::uint32_t read(std::span<const std::uint8_t> bytes, std::size_t at) {
    std::uint32_t value{};
    for (std::size_t index = 0; index < 4; ++index) value |= std::uint32_t(bytes[at + index]) << (8 * index); // 네 바이트를 조합한다.
    return value;
}
// 현재 필드의 DWORD만 기록한다.
void put(std::span<std::uint8_t> bytes, std::size_t at, std::uint32_t value) {
    for (std::size_t index = 0; index < 4; ++index) bytes[at + index] = static_cast<std::uint8_t>(value >> (8 * index)); // 낮은 바이트부터 쓴다.
}
// 입력 16진수의 한 자리를 바이트로 바꾼다.
unsigned digit(char value) {
    if (value >= '0' && value <= '9') return static_cast<unsigned>(value - '0');
    if (value >= 'a' && value <= 'f') return static_cast<unsigned>(value - 'a' + 10);
    throw std::runtime_error("Deck 16진수 입력 오류");
}
// 실제 관측 입력마다 독립 Deck·난수·스트림을 구성한다.
int main() {
    try {
        std::string sample, encoded, encodedConversion; unsigned client{}, slot{}; std::uint32_t state{};
        // 입력된 각 Client의 저장 바이트와 직전 난수만 사용한다.
        while (std::cin >> sample >> client >> slot >> state >> encoded >> encodedConversion) {
            if (slot < 1 || slot > 8 || encoded.size() < 2 || encoded.size() % 2 != 0) throw std::runtime_error("관측 Deck 입력 크기 오류");
            std::vector<std::uint8_t> buffer(encoded.size() / 2);
            // 관측된 저장 바이트를 그대로 복원한다.
            for (std::size_t index = 0; index < buffer.size(); ++index) buffer[index] = static_cast<std::uint8_t>(digit(encoded[index * 2]) * 16 + digit(encoded[index * 2 + 1]));
            if (buffer.size() != 1 + std::size_t(buffer[0]) * 4) throw std::runtime_error("관측 Deck 항목 수 오류");
            std::array<std::uint8_t, 255> table{}; const bool hasConversion = encodedConversion != "-";
            if (hasConversion && encodedConversion.size() != table.size() * 2) throw std::runtime_error("관측 변환표 입력 크기 오류");
            // 관측된 실제 변환표만 독립 변환 장치의 입력으로 복사한다.
            if (hasConversion) for (std::size_t index = 0; index < table.size(); ++index) table[index] = static_cast<std::uint8_t>(digit(encodedConversion[index * 2]) * 16 + digit(encodedConversion[index * 2 + 1]));
            std::array<std::uint8_t, 16> fields{}; std::array<std::uint8_t, o::kProductionDeckBytes> deck{};
            put(fields, 0, 1); put(fields, 8, static_cast<std::uint32_t>(buffer.size())); put(fields, 12, static_cast<std::uint32_t>(buffer.size()));
            std::uint32_t depth{}, conversion{}, full{}; o::GameRandom random(state); std::vector<std::uint32_t> accesses;
            o::FortDeckLoadHooks hooks;
            hooks.manager = [slot](auto value) { if (value != static_cast<int>(slot)) throw std::runtime_error("slot"); return 1U; };
            hooks.deck = [slot](auto value) { if (value != slot) throw std::runtime_error("owner"); return 1U; };
            hooks.select = [](auto manager, auto name, auto writable) { if (manager != 1 || name != "Deck" || writable != 1) throw std::runtime_error("select"); return 1U; };
            hooks.clear = [&](auto token) { if (token != 1) throw std::runtime_error("clear"); put(deck, 332, 0); put(deck, 336, 0); put(deck, 340, 0); };
            hooks.open = [&](auto token, auto seed) { if (token != 1) throw std::runtime_error("open"); o::OpenRestoredDeck(deck, random, seed); };
            hooks.access = [&](auto token, const auto& operation) {
                if (token != 1) throw std::runtime_error("access"); o::MemStreamHooks memory;
                memory.buffer = [&](auto address) -> std::span<std::uint8_t> { if (address != 1) throw std::runtime_error("buffer"); return buffer; };
                const auto before = read(fields, 4); operation(fields, memory); accesses.push_back(before); accesses.push_back(read(fields, 4));
            };
            hooks.prepareTypeNames = [&](auto selected) { if (selected != static_cast<int>(slot)) throw std::runtime_error("TypeNames slot"); if (hasConversion) conversion = 1; };
            hooks.conversionBuffer = [&](auto token) -> std::span<const std::uint8_t> { if (token != 1 || !hasConversion) throw std::runtime_error("변환표 token"); return table; };
            hooks.releaseConversion = [&](auto token) { if (token != 1 || !hasConversion) throw std::runtime_error("변환표 해제"); };
            hooks.append = [&](auto token, auto type, auto chance, auto power, auto remaining) {
                if (token != 1) throw std::runtime_error("append"); o::AppendRestoredDeckEntry(deck, type, chance, power, remaining, {});
            };
            hooks.refresh = [](auto) {}; // 세 Client의 실제 재계산 전 결과와 비교하므로 외부 재계산은 호출만 기록한다.
            o::LoadFortDeck(static_cast<std::int32_t>(slot), {depth, conversion, full}, hooks);
            std::cout << sample << '\t' << client << '\t' << slot << '\t' << random.State() << '\t' << read(fields, 4) << '\t' << depth << '\t';
            // 미사용 영역을 포함한 실제 Deck 352바이트를 모두 출력한다.
            for (auto byte : deck) std::cout << std::hex << std::setw(2) << std::setfill('0') << static_cast<unsigned>(byte);
            std::cout << std::dec << '\t' << accesses.size() / 2;
            for (auto value : accesses) std::cout << '\t' << value; // 접근 전후 위치를 원래 순서로 출력한다.
            std::cout << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("Deck 부모 입력 오류");
        return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
