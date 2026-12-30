// 실제GameAssets의mana AST와현재TYPE를두AI몸체의같은getter에연결한다.
#pragma once
#include "client/GameAssets.h"
#include <functional>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 BindAiTypeRequiredEnergy 함수가 있다.
namespace netstorm::client {
// TYPE/AST를복사하지않고매조회현재원문을읽는다. assets/currentTypes는반환getter보다오래살아야한다.
std::function<std::string(std::uint32_t)> BindAiTypeRequiredEnergy(const GameAssets& assets,std::span<const o::RiftTypeRecord> currentTypes);
}
