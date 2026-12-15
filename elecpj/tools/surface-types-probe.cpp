// 창이나 게임을 열지 않고 독립 C++ TYPE의 초기값과 구별 가능한 입력을 관측한다.
#include "o/RiftType.h"
#include "lan-scene-oracle/observed-surface-types.h"
#include <bit>
#include <iostream>
#include <vector>
#include <fcntl.h>
#include <io.h>

// 실제 TYPE 두 개를 구성해 raw 숫자 및 문자열 관측 결과를 출력한다.
int main() {
    _setmode(_fileno(stdout), _O_BINARY); // 관측 원문의 LF가 Windows 출력 장치에서 바뀌지 않게 한다.
    std::vector<netstorm::o::RiftTypeRecord> types(2); // 빈 TYPE 하나와 명시 입력 하나다.
    auto& t = types[1];
    t.cost = std::bit_cast<float>(0x80000000U); t.range = 1.25f; t.airDamagePerSecond = -2.5f; t.damagePerSecond = 3.75f;
    t.minUsage = {4.25f,5.5f,6.75f}; t.maxUsage = {-7.25f,-8.5f,-9.75f};
    t.maxHitPoints = -1; t.zOrder = -2; t.damageEffect = -3; t.level = -4; t.techBitIndex = -5;
    t.theme = 6; t.group = 7; t.footX = 8; t.footY = 9; t.hotspotX = 10; t.hotspotY = 11;
    t.defaultFrame = 12; t.useAirDamage = 13; t.directions = 14; t.frameCount = 15;
    t.constructorAddress = 0xf0000001U; t.flags1 = 0xf0000002U; t.flags2 = 0xf0000003U; t.containerListFlags = 0xf0000004U; t.contentListFlags = 0xf0000005U;
    t.fromAsset = true; t.name = std::string("A\0B",3); t.description = "tab\tline\n"; t.kind = "kind";
    std::cout << netstorm::observation::DumpObservedSurfaceTypes(types);
}
