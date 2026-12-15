// EL-9-03 후보: 창 없이 실제 C++ 풀·해시의 초기/변경 관측을 만든다.
#include "observed-surface-spatial.h"
#include "o/SidPool.h"
#include "o/SquidHash.h"
#include <fcntl.h>
#include <io.h>
#include <iostream>
#include <vector>

// 삭제 장부 및 네 해시의 서로 다른 위치에 실제 입력을 쓴다.
int main() {
    _setmode(_fileno(stdout),_O_BINARY); // Windows stdout이 관측 개행을 변환하지 않게 한다.
    netstorm::o::SidPool pool(netstorm::o::OriginalEdition::Patch1078,24000);
    netstorm::o::SquidHash hash; std::vector<std::uint8_t> spots(65536); // 실제 물리와 같은 고정 크기다.
    const auto first=pool.Allocate(2), second=pool.Allocate(0); // 두 실제 자유 영역의 입력을 사용한다.
    pool.AllocatedBytes(first)[10]=173; pool.Release(first); pool.AllocatedBytes(second)[10]=174;
    hash.Select(3); hash.Cell(0,255,255)=first.value; hash.Cell(1,127,127)=second.value; hash.Cell(2,63,63)=12345; hash.Cell(3,15,15)=54321;
    spots[0]=1; spots[65535]=255;
    std::cout << netstorm::observation::DumpObservedSurfaceSpatial(pool,hash,spots);
}
