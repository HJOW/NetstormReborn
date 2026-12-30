// 원본 생산 아이콘의 비활성 및 선행 출력 색표다.
#pragma once
#include "client/Renderer.h"
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ProductionColorMaps 형식이 있다.
namespace netstorm::client {
struct ProductionColorMaps { ColorMap disabled{},underlay{}; }; // 556038/556338의 실제256바이트다.
ProductionColorMaps BuildProductionColorMaps(std::span<const std::uint32_t,256> logical); // 전체43c010의 해당 두 출력을 계산한다.
}
