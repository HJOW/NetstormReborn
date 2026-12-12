// 실제 C++ 재시드·게임 난수 두 번·지형 캐시를 관측된 입력으로 실행한다.
#include "o/RawGameRandomSeed.h"
#include "o/RawTerrainStamp.h"
#include <array>
#include <cstdint>
#include <iostream>
#include <limits>
#include <stdexcept>
#include <string>
#include <vector>

// 제품 C++ 원본 복원 형식이다.
namespace o = netstorm::o;

// 입력된 각 Client를 독립 난수·Pool·캐시로 실행해 결과를 보존한다.
int main() {
    try {
        std::string sample; unsigned owner{}, x{}, y{}; std::uint32_t seconds{}, firstLimit{}, secondLimit{};
        // 각 관측의 초·호출 한도와 실제 첫 지형 좌표를 읽는다.
        while (std::cin >> sample >> owner >> seconds >> firstLimit >> secondLimit >> x >> y) {
            if (seconds > static_cast<std::uint32_t>(std::numeric_limits<std::int32_t>::max()) || x >= 256 || y >= 256 || !firstLimit || !secondLimit) throw std::runtime_error("관측된 재시드 입력 범위 오류");
            o::GameRandom game(0); std::uint32_t crt = 0, mode = 0;
            o::RawGameRandomSeed seed(game, crt, mode, [seconds] { return static_cast<std::int32_t>(seconds); });
            const auto resultSeed = seed.Reseed(), afterReseedCrt = crt;
            if (mode != 0 || game.State() != resultSeed) throw std::runtime_error("C++ 재시드 상태 오류");
            const auto first = game.Next(firstLimit), firstState = game.State();
            const auto second = game.Next(secondLimit), secondState = game.State();
            o::SidPool pool(o::OriginalEdition::Patch1078, 32768);
            std::vector<o::RiftTypeRecord> types(188);
            std::vector<o::RiftTypeFrames> frames(188, o::RiftTypeFrames({}));
            std::array<std::uint8_t, 65536> codes{}, regions{};
            std::array<std::int32_t, 256> mapping{}, aliases{};
            o::TerrainStampMap map; map.codes = codes; map.regions = regions; map.typeMapping = mapping; map.aliases = aliases; map.bounds = {0, 0, 255, 255};
            o::TerrainStampState state;
            o::TerrainStampHooks hooks;
            // 첫 FrameAt은 생성·소유자·Pop·지역 경계를 부르지 않는다.
            hooks.create = [](auto, auto) -> o::Sid { throw std::runtime_error("선택하지 않은 지형 생성"); };
            hooks.setOwner = [](auto, auto) { throw std::runtime_error("선택하지 않은 소유자 설정"); };
            hooks.pop = [](auto, auto, auto, auto) { throw std::runtime_error("선택하지 않은 Pop"); };
            hooks.setRegion = [](auto, auto) { throw std::runtime_error("선택하지 않은 지역 설정"); };
            hooks.chunkRegion = [](auto, auto) -> std::int8_t { throw std::runtime_error("선택하지 않은 청크 조회"); };
            hooks.assertion = [](auto) { throw std::runtime_error("선택하지 않은 지형 진단"); };
            o::RawTerrainStamp stamp(pool, types, frames, map, game, crt, state, hooks);
            static_cast<void>(stamp.FrameAt(static_cast<std::int32_t>(x), static_cast<std::int32_t>(y)));
            if (!state.variants) throw std::runtime_error("C++ 지형 캐시 누락");
            std::cout << sample << '\t' << owner << '\t' << seconds << '\t' << resultSeed << '\t' << afterReseedCrt << '\t' << first << '\t' << firstState << '\t' << second << '\t' << secondState << '\t' << crt;
            // 생성된 실제 99캐시를 원래 순서로 출력한다.
            for (const auto value : *state.variants) std::cout << '\t' << value;
            std::cout << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("재시드 입력 오류");
        return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
