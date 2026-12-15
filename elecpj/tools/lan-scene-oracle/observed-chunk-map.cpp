// 현재 ChunkMap의 전체 물리를 읽고 좌표 조회나 변경을 수행하지 않는다.
#include "observed-chunk-map.h"
#include "o/ChunkMap.h"
#include <sstream>
namespace netstorm::observation {
// 각 청크의 섬·side·여섯 BYTE·signed 순번을 모두 출력한다.
std::string DumpObservedChunkMap(const o::ChunkMap& map) {
    std::ostringstream out;out << "netstorm_chunk_map\t1\nmap\t" << map.Mode() << '\t' << map.XLength() << '\t' << map.YLength() << '\n';
    std::size_t index=0;
    for(const auto& item:map.Entries()) { // 유효 차원 밖의 잔존 칸까지 같은 물리 순서를 보존한다.
        out << "entry\t" << index++ << '\t' << static_cast<unsigned>(item.island) << '\t' << static_cast<unsigned>(static_cast<unsigned char>(item.side));
        for(const auto byte:item.record) out << '\t' << static_cast<unsigned>(byte); // 원래 여섯 BYTE를 각각 남긴다.
        out << '\t' << item.ordinal << '\n';
    }
    return out.str();
}
}
