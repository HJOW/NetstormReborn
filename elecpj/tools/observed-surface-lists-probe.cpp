// 창과 네트워크 없이 실제 정적 목록과 섬 물리의 두 입력을 관측한다.
#include "observed-surface-lists.h"
#include "o/RawStateSidLists.h"
#include "o/RawIslandRuntime.h"
#include <array>
#include <cstdint>
#include <fcntl.h>
#include <io.h>
#include <iostream>

// 독립 실제 소유자의 초기값과 전체 물리의 명시 변경을 출력한다.
int main() {
    _setmode(_fileno(stdout),_O_BINARY); // 원래 LF를 보존한다.
    netstorm::o::RawStateSidLists lists;netstorm::o::RawIslandStorage islands;
    std::cout << netstorm::observation::DumpObservedSurfaceLists(lists,islands.records);
    std::array<netstorm::o::SquidPostPopList*,8> all{&lists.factories,&lists.dudes,&lists.outposts,&lists.providers,&lists.geysers,&lists.priests,&lists.residences,&lists.temples};
    for(std::size_t i=0;i<all.size();++i) { // 비활성 꼬리까지 각기 다른 DWORD를 기록한다.
        auto& list=*all[i];list.count=static_cast<std::uint32_t>(i+1);
        for(std::size_t j=0;j<list.entries.size();++j) list.entries[j]=0x90000000U+static_cast<std::uint32_t>(i*1000+j);
    }
    lists.registeredHeaders[19]=0xfedcba98U;
    for(std::size_t i=0;i<islands.records.size();++i) islands.records[i]=static_cast<std::uint8_t>(i*17U); // padding까지 원문 입력이다.
    std::cout << netstorm::observation::DumpObservedSurfaceLists(lists,islands.records);
}
