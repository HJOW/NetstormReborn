// 창 없이 독립 C++ ChunkMap의 실제 최초·수정 물리를 출력한다.
#include "observed-chunk-map.h"
#include "o/ChunkMap.h"
#include <fcntl.h>
#include <io.h>
#include <iostream>
// 최초 관측과 현재 크기 밖을 포함한 명시 입력을 따로 보존한다.
int main() {
    _setmode(_fileno(stdout),_O_BINARY);
    netstorm::o::ChunkMap map;std::cout << netstorm::observation::DumpObservedChunkMap(map);
    map.Mode()=0xfedcba98U;std::size_t index=0;
    for(auto& item:map.Entries()) { // 고정 256칸 모두 서로 다른 물리를 부여한다.
        item.island=static_cast<unsigned char>(index);item.side=static_cast<char>(index);
        for(std::size_t j=0;j<item.record.size();++j) item.record[j]=static_cast<unsigned char>(index+j);
        item.ordinal=static_cast<int>(index)-128;++index;
    }
    std::cout << netstorm::observation::DumpObservedChunkMap(map);
}
