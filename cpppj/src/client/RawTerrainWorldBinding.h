// 초기 지형 도장의 실제 생성·소유자·공간·지역 쓰기를 같은 raw 월드에 연결한다.
#pragma once
#include "client/RawSurfaceWorld.h"
#include "o/RawSquidRegion.h"
#include "o/RawTerrainStamp.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 MakeTerrainStampWorldHooks 함수가 있다.
namespace netstorm::client {
// 원본 ChunkMap 조회와 두 지형 assertion은 호출자가 공급한다. 나머지 네 훅은 실제 월드 몸체로 교체한다.
// world/state/진단 대상은 반환한 훅과 RawTerrainStamp보다 오래 살아야 한다.
o::TerrainStampHooks MakeTerrainStampWorldHooks(RawSurfaceWorld& world,const o::TerrainStampState& state,
    std::function<void(o::SquidRegionAssert)> regionDiagnostic,o::TerrainStampHooks effects);
}
