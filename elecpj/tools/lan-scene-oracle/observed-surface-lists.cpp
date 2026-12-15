// 현재 Client의 장기 SID 목록과 섬 원문을 읽고 다른 장치를 호출하지 않는다.
#include "observed-surface-lists.h"
#include "o/RawStateSidLists.h"
#include "o/RawIslandRuntime.h"
#include <array>
#include <sstream>
#include <stdexcept>

namespace netstorm::observation { // 읽기 전용 관측기의 이름 범위다.
// 원래 DWORD 순서와 비활성 꼬리를 포함해 전체 목록을 기록한다.
static void List(std::ostringstream& out,const char* name,const o::SquidPostPopList& list,std::size_t capacity) {
    if(list.current.storage || list.entries.size()!=capacity) throw std::logic_error("정적 SID 목록의 실제 독립 물리 누락");
    out << "list\t" << name << '\t' << list.count << '\t' << capacity;
    for(const auto value:list.entries) out << '\t' << value; // count 밖 꼬리도 잃지 않는다.
    out << '\n';
}
// 대상 물리의 현재 값만 출력하며 목록 수정·World 생성은 수행하지 않는다.
std::string DumpObservedSurfaceLists(const o::RawStateSidLists& lists,std::span<const std::uint8_t> islands) {
    if(islands.size()!=o::RawIslandStorage::kBytes) throw std::range_error("섬 관측 실제3204BYTE 누락");
    std::ostringstream out;out << "netstorm_surface_lists\t1\nregistry\t20";
    for(const auto value:lists.registeredHeaders) out << '\t' << value; // 실제 등록 20칸이다.
    out << '\n';
    List(out,"factories",lists.factories,500);List(out,"dudes",lists.dudes,30);
    List(out,"outposts",lists.outposts,100);List(out,"providers",lists.providers,256);
    List(out,"geysers",lists.geysers,100);List(out,"priests",lists.priests,16);
    List(out,"residences",lists.residences,50);List(out,"temples",lists.temples,20);
    constexpr char digits[]="0123456789abcdef";out << "islands\t" << islands.size() << '\t';
    for(const auto byte:islands) out << digits[byte>>4] << digits[byte&15]; // padding을 포함한 원래 바이트다.
    out << '\n';return out.str();
}
}
