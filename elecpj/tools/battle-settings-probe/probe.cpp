// 원본 전투 종류별 현재 설정 쌍을 독립적으로 관측한다.
#include "client/HudNsInfoMeta.h"
#include <cstdint>
#include <iostream>

// 지정하지 않은 값의 보존도 확인하려고 모든 쌍을 같은 값으로 채운다.
int main() {
    for (const std::uint32_t kind : {0U,1U,2U,3U,4U,99U}) { // 기본 분기와 모든 명시 분기를 각각 관측한다.
        netstorm::client::HudBattleInfoNode node{};
        for (auto& row : node.settings) row = {77U,77U}; // 기존 값은 원본 쓰기가 없을 때 유지된다.
        netstorm::client::PrepareMetaBattleSettings(node,kind);
        std::cout << kind;
        for (const auto& row : node.settings) std::cout << '\t' << row[0] << ',' << row[1]; // 원래 22쌍을 순서대로 출력한다.
        std::cout << '\n';
    }
}

// 이 관측기는 카메라를 사용하지 않으며 잘못 호출되면 즉시 중단한다.
#include "client/RawCursorPosition.h"
#include <stdexcept>
std::array<std::uint32_t,2> netstorm::client::RawCursorPosition::CameraFromPixels(std::int32_t, std::int32_t) { throw std::logic_error("관측기에서 사용하지 않는 카메라"); }
