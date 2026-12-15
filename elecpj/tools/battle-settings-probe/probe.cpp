// cpppj 실제 전투 설정 함수가 기존 필드를 어떻게 변경하는지 관측한다.
#include "client/HudNsInfoMeta.h"
#include <cstdint>
#include <cstdio>

// 서로 다른 기존 값으로 일곱 게임 종류의 설정 쌍을 출력한다.
int main() {
    // 정상 범위와 범위 밖 종류를 각각 관측한다.
    for (const std::uint32_t type : {0U, 1U, 2U, 3U, 4U, 5U, 0xffffffffU}) {
        netstorm::client::HudBattleInfoNode node;
        // 각 쌍을 다른 값으로 초기화해 보존된 필드를 구별한다.
        for (std::size_t i = 0; i < node.settings.size(); ++i) {
            node.settings[i][0] = 1000U + static_cast<std::uint32_t>(i) * 2;
            node.settings[i][1] = 1001U + static_cast<std::uint32_t>(i) * 2;
        }
        netstorm::client::PrepareMetaBattleSettings(node, type);
        std::printf("%u", type);
        // 원문 호출 뒤 전체 설정 쌍을 순서대로 보존한다.
        for (const auto& pair : node.settings) std::printf("\t%u,%u", pair[0], pair[1]);
        std::printf("\n");
    }
}
