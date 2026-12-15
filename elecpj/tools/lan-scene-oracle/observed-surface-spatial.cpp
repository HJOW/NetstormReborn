// EL-9-03 후보: 풀의 전체 바이트·삭제 기록·4단계 공간 해시와 spot을 읽는다.
#include "observed-surface-spatial.h"
#include "o/SidPool.h"
#include "o/SquidHash.h"
#include <sstream>
#include <stdexcept>

namespace netstorm::observation { // 실제 Client 장치를 호출하거나 변경하지 않는다.
namespace {
// 모든 BYTE를 소문자 hex로 변환하며 값이 없는 경우도 길이0으로 보존한다.
void Bytes(std::ostringstream& out,std::span<const std::uint8_t> bytes) {
    constexpr char digits[]="0123456789abcdef";
    out << bytes.size() << '\t';
    for (const auto byte:bytes) out << digits[byte >> 4] << digits[byte & 15]; // 원래 순서의 바이트를 모두 쓴다.
}
}
// 물리 크기와 목록 메타를 먼저 기록하고 모든 실제 슬롯/버킷을 별도로 보존한다.
std::string DumpObservedSurfaceSpatial(const o::SidPool& pool,const o::SquidHash& hash,std::span<const std::uint8_t> spots) {
    const auto raw=pool.Bytes(); const auto capacity=pool.Capacity(); // 새로운 풀이나 월드를 만들지 않는다.
    if (!capacity || raw.size()%capacity || raw.size()>4000000 || spots.size()!=65536) throw std::range_error("표면 공간 관측 물리 크기 오류");
    std::ostringstream out;
    out << "netstorm_surface_spatial\t1\n";
    out << "pool\t" << capacity << '\t' << raw.size()/capacity << '\t' << pool.FreeCount() << '\t' << pool.PredictableCursor()
        << '\t' << pool.FirstFree(false).value << '\t' << pool.FirstFree(true).value << '\t' << pool.Tail(false).value << '\t' << pool.Tail(true).value << '\n';
    out << "poolBytes\t"; Bytes(out,raw); out << '\n';
    for (const bool client:{false,true}) { // 서버와 클라이언트의 별도20개 장부를 순서대로 읽는다.
        const auto entries=pool.Deletions(client); out << "deletions\t" << static_cast<unsigned>(client) << '\t' << entries.size();
        for (const auto& entry:entries) out << '\t' << entry.sid << '\t' << entry.type; // SID/type의 전체 DWORD를 보존한다.
        out << '\n';
    }
    out << "hashSelected\t" << hash.Selected() << '\n';
    for (int level=0;level<4;++level) { // 네 단계의 모든 WORD를 원래 목록 순서로 보존한다.
        const auto entries=hash.Entries(level); out << "hash\t" << level << '\t' << entries.size();
        for (const auto value:entries) out << '\t' << value;
        out << '\n';
    }
    out << "spots\t"; Bytes(out,spots); out << '\n';
    return out.str();
}
}
