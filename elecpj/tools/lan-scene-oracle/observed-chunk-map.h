// 실제 ChunkMap의 현재 256칸 전체를 읽기 전용 원문으로 기록한다.
#pragma once
#include <string>
namespace netstorm::o { class ChunkMap; }
namespace netstorm::observation {
std::string DumpObservedChunkMap(const o::ChunkMap& map); // 현재 차원·모드·모든 칸을 원래 물리 순서로 기록한다.
}
