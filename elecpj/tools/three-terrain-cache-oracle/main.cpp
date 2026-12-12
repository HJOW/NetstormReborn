// 관측된 CRT 상태를 실제 C++ FrameAt에 넣어 최초 99캐시만 대조한다.
#include "o/RawTerrainStamp.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>

// 제품 C++ 원본 복원 형식이다.
namespace o = netstorm::o;

// 여섯 독립 Client 입력을 읽어 실제 C++ 캐시와 남은 CRT 상태를 출력한다.
int main() {
    try {
        std::string sample; unsigned owner{}, x{}, y{}; std::uint32_t crtInput{}, gameInput{};
        // 각 입력은 합성 지도와 새로운 Pool·캐시로 격리한다.
        while (std::cin >> sample >> owner >> crtInput >> gameInput >> x >> y) {
            if (x >= 256 || y >= 256) throw std::runtime_error("관측 좌표 범위 오류");
            o::SidPool pool(o::OriginalEdition::Patch1078, 32768);
            std::vector<o::RiftTypeRecord> types(188);
            std::vector<o::RiftTypeFrames> frames(188, o::RiftTypeFrames({}));
            std::array<std::uint8_t, 65536> codes{}, regions{};
            std::array<std::int32_t, 256> mapping{}, aliases{};
            o::TerrainStampMap map; map.codes = codes; map.regions = regions; map.typeMapping = mapping; map.aliases = aliases; map.bounds = {0, 0, 255, 255};
            o::TerrainStampState state;
            o::GameRandom game(gameInput);
            auto crt = crtInput;
            o::TerrainStampHooks hooks;
            // FrameAt은 생성·Pop 경계를 부르지 않아야 하며 호출되면 실패한다.
            hooks.create = [](auto, auto) -> o::Sid { throw std::runtime_error("선택하지 않은 지형 생성"); };
            hooks.setOwner = [](auto, auto) { throw std::runtime_error("선택하지 않은 소유자 설정"); };
            hooks.pop = [](auto, auto, auto, auto) { throw std::runtime_error("선택하지 않은 Pop"); };
            hooks.setRegion = [](auto, auto) { throw std::runtime_error("선택하지 않은 지역 설정"); };
            hooks.chunkRegion = [](auto, auto) -> std::int8_t { throw std::runtime_error("선택하지 않은 청크 조회"); };
            hooks.assertion = [](auto) { throw std::runtime_error("선택하지 않은 지형 진단"); };
            o::RawTerrainStamp stamp(pool, types, frames, map, game, crt, state, hooks);
            static_cast<void>(stamp.FrameAt(static_cast<std::int32_t>(x), static_cast<std::int32_t>(y)));
            if (!state.variants) throw std::runtime_error("C++ 지형 캐시가 생성되지 않았습니다");
            std::cout << sample << '\t' << owner << '\t' << crtInput << '\t' << crt;
            // 실제 C++가 보유한 모든 캐시 값을 원래 순서로 기록한다.
            for (const auto value : *state.variants) std::cout << '\t' << value;
            std::cout << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("지형 입력 오류");
        return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
