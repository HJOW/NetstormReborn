// cpppj 실제 출력 본문의 효과 순서를 텍스트로 관측한다. 게임은 실행하지 않는다.
#include "client/HudPlayerButtonDraw.h"
#include <cstdint>
#include <iostream>
#include <limits>

// 세 입력에서 노드·표면 장치를 설정하고 원래 C++ 함수를 직접 호출한다.
int main() {
    using namespace netstorm::client;
    for (int scenario = 0; scenario < 3; ++scenario) { // 비활성, 출력 중 갱신, signed 경계다.
        HudPlayerButtonNode node{};
        node.value = scenario == 1; node.pressed = scenario == 2;
        node.untouchedC0 = 3; node.entry = 0;
        const auto maximum = std::numeric_limits<std::int32_t>::max();
        const ScreenRect bounds = scenario == 1 ? ScreenRect{11,9,2,0} : scenario == 2 ? ScreenRect{maximum,0,maximum,8} : ScreenRect{0,0,10,10};
        HudPlayerButtonDrawHooks hooks;
        hooks.bounds = [&](auto) { std::cout << scenario << " bounds\n"; return bounds; };
        hooks.node = [&](auto) -> const HudPlayerButtonNode& { std::cout << scenario << " node\n"; return node; };
        hooks.read = [&](auto address) { std::cout << scenario << " read " << address << '\n'; return address == 0x5ca924 ? 4U : address == 0x5ca920 ? 5U : 6U; };
        hooks.background = [&](auto rect, auto flags, auto type, auto frame) {
            std::cout << scenario << " background " << rect.left << ' ' << rect.top << ' ' << rect.right << ' ' << rect.bottom << ' ' << flags << ' ' << type << ' ' << frame << '\n';
            if (scenario == 1) { node.value = 0; node.untouchedC0 = 8; node.entry = 1; }
        };
        hooks.fill = [&](auto rect, auto color) { std::cout << scenario << " fill " << rect.left << ' ' << rect.top << ' ' << rect.right << ' ' << rect.bottom << ' ' << color << '\n'; };
        hooks.type = [&](auto value) { std::cout << scenario << " type " << value << '\n'; return 12U; };
        hooks.firstL = [&](auto type) { std::cout << scenario << " firstL " << type << '\n'; return scenario == 2 ? -7 : -2; };
        hooks.shape = [&](auto type, auto frame, auto point) { std::cout << scenario << " shape " << type << ' ' << frame << ' ' << point.x << ' ' << point.y << '\n'; };
        DrawPlayerInfoButton(42, hooks);
    }
}
