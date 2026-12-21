// 생산 Deck 저장소의 살아 있는 블록만 읽으며 할당·반납·재계산을 수행하지 않는다.
#include "observed-production-deck.h"
#include <array>
#include <cstdint>
#include <functional>
#include <map>
#include <memory>
#include <span>
#include <sstream>
#include <stdexcept>
#include <vector>
// 비공개 블록 표를 읽기 위해 표준 헤더를 먼저 포함한 뒤 접근 지정만 연다(관측 전용 TU이며 제품 소스/라이브러리는 바꾸지 않는다).
#define private public
#include "o/RawProductionDeck.h"
#undef private
#include "client/ClientPlayerRecords.h"
namespace netstorm::observation {
// 토큰 오름차순의 `block\t토큰\t소문자 hex(352바이트)` 행을 쓴다. 블록이 없으면 `blocks\t0`만 남는다.
std::string DumpObservedProductionDeck(const std::shared_ptr<client::ClientPlayerRecords>& records) {
    if(!records) throw std::runtime_error("생산 Deck 관측의 실제 Player 기록 미초기화");
    const auto& storage=records->ProductionDeckMemory();if(!storage) throw std::runtime_error("생산 Deck 관측의 실제 저장소 없음");
    constexpr char digits[]="0123456789abcdef";std::ostringstream out;
    out << "netstorm_production_deck\t1\nblocks\t" << storage->blocks_.size() << '\n';
    for(const auto& [token,bytes]:storage->blocks_) { // std::map이라 토큰 순서가 고정된다.
        out << "block\t" << token << '\t';
        for(const auto byte:bytes) out << digits[byte>>4] << digits[byte&15];
        out << '\n';
    }
    return out.str();
}
}
