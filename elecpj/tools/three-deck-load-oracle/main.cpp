// 실제 관측된 한 바이트 Deck 입력으로 C++ 부모·Open을 실행한다.
#include "o/RawFortDeckLoad.h"
#include "o/RawDeckDraw.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>

// 제품 C++의 원본 복원 형식이다.
namespace o = netstorm::o;
// 비정렬 DWORD를 읽는다.
std::uint32_t read(std::span<const std::uint8_t> bytes, std::size_t at) {
    std::uint32_t value{};
    for (std::size_t i=0; i<4; ++i) value |= std::uint32_t(bytes[at+i]) << (8*i); // 네 바이트를 조립한다.
    return value;
}
// 비정렬 DWORD를 쓴다.
void put(std::span<std::uint8_t> bytes, std::size_t at, std::uint32_t value) {
    for (std::size_t i=0; i<4; ++i) bytes[at+i] = static_cast<std::uint8_t>(value >> (8*i)); // 지정한 네 바이트만 바꾼다.
}
// 관측 입력별로 독립 장치와 합성 Deck 저장소를 연결한다.
int main() {
    try {
        std::string sample, bytes; unsigned client{}, slot{}; std::uint32_t state{}, position{}, end{}, capacity{};
        // 실제 선택 당시 원시 입력을 한 행씩 읽는다.
        while (std::cin >> sample >> client >> slot >> state >> position >> end >> capacity >> bytes) {
            if (slot<1 || slot>8 || bytes!="00" || position!=0 || end!=1 || capacity!=1) throw std::runtime_error("관측 Deck 입력 범위 오류");
            std::array<std::uint8_t,16> fields{}; std::array<std::uint8_t,1> buffer{}; std::array<std::uint8_t,o::kProductionDeckBytes> deck{};
            put(fields,0,1); put(fields,4,position); put(fields,8,end); put(fields,12,capacity);
            std::uint32_t depth{}, conversion{}, full{}; o::GameRandom random(state); std::vector<std::uint32_t> accesses;
            o::FortDeckLoadHooks hooks;
            hooks.manager=[slot](auto actual) { if (actual!=static_cast<int>(slot)) throw std::runtime_error("slot"); return 1U; };
            hooks.deck=[slot](auto owner) { if (owner!=slot) throw std::runtime_error("owner"); return 1U; };
            hooks.select=[](auto manager,auto name,auto writable) { if (manager!=1 || name!="Deck" || writable!=1) throw std::runtime_error("select"); return 1U; };
            hooks.clear=[&](auto token) { if (token!=1) throw std::runtime_error("clear"); put(deck,0x14c,0); put(deck,0x150,0); put(deck,0x154,0); };
            hooks.open=[&](auto token,auto seed) { if (token!=1) throw std::runtime_error("open"); o::RawDeckDraw(deck,random,{}).Open(seed); };
            hooks.access=[&](auto token,const auto& operation) { if (token!=1) throw std::runtime_error("access"); o::MemStreamHooks memory; memory.buffer=[&](auto address)->std::span<std::uint8_t> { if (address!=1) throw std::runtime_error("buffer"); return buffer; }; const auto before=read(fields,4); operation(fields,memory); accesses.push_back(before); accesses.push_back(read(fields,4)); };
            hooks.prepareTypeNames=[](auto) {}; hooks.refresh=[](auto) {}; // 선택된 외부 효과는 독립 장치로 대체하며 전체 세션 효과는 재현하지 않는다.
            o::LoadFortDeck(static_cast<std::int32_t>(slot),{depth,conversion,full},hooks);
            std::cout << sample << '\t' << client << '\t' << slot << '\t' << state << '\t' << random.State() << '\t' << read(deck,0x158) << '\t' << read(fields,4) << '\t' << depth << '\t' << accesses.size()/2;
            for (auto value:accesses) std::cout << '\t' << value; // 실제 부모가 접근한 앞뒤 위치를 순서대로 출력한다.
            std::cout << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("Deck 부모 입력 오류");
        return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
