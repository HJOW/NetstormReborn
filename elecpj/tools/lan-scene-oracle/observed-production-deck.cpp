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
#include "client/ClientMain.h"
#include "client/ClientSubscriberGlobals.h"
#include "client/ClientFortGlobals.h"
#include "o/RawFortBadgesGlobals.h"
namespace netstorm::observation {
// 바이트 열을 소문자 hex로 쓴다.
static void HexRow(std::ostringstream& out,const std::uint8_t* data,std::size_t size) {
    constexpr char digits[]="0123456789abcdef";
    for(std::size_t index=0;index<size;++index) out << digits[data[index]>>4] << digits[data[index]&15];
}
// 판 2: 토큰 오름차순의 `block\t토큰\t소문자 hex(352바이트)` 행 뒤에 `subscriber\tmy\tlogin\thex(64)`·`fortNames\t현재hex\tpending hex\t선택 모드`·`badges\thex(6160)`를 쓴다. 블록이 없으면 `blocks\t0`만 남는다.
std::string DumpObservedProductionDeck(const client::Client& client) {
    const auto records=client.PlayerRecords();
    if(!records) throw std::runtime_error("생산 Deck 관측의 실제 Player 기록 미초기화");
    const auto& storage=records->ProductionDeckMemory();if(!storage) throw std::runtime_error("생산 Deck 관측의 실제 저장소 없음");
    std::ostringstream out;
    out << "netstorm_production_deck\t2\nblocks\t" << storage->blocks_.size() << '\n';
    for(const auto& [token,bytes]:storage->blocks_) { // std::map이라 토큰 순서가 고정된다.
        out << "block\t" << token << '\t';
        HexRow(out,bytes.data(),bytes.size());
        out << '\n';
    }
    const auto& subscriber=client.SubscriberGlobals();if(!subscriber) throw std::runtime_error("Subscriber 관측의 실제 전역 미초기화");
    out << "subscriber\t" << subscriber->MySubscriber() << '\t' << subscriber->LoginSubscriber() << '\t';
    HexRow(out,subscriber->Handle().data(),subscriber->Handle().size());
    out << '\n';
    const auto& fort=client.FortGlobals();if(!fort) throw std::runtime_error("Fort 이름 관측의 실제 전역 미초기화");
    const auto current=fort->Current(),pending=fort->Pending(); // NUL 앞까지만 읽으며 뒤의 미작성 힙 바이트는 의미가 없다.
    out << "fortNames\t";
    HexRow(out,reinterpret_cast<const std::uint8_t*>(current.data()),current.size());
    out << '\t';
    HexRow(out,reinterpret_cast<const std::uint8_t*>(pending.data()),pending.size());
    out << '\t' << fort->SelectionMode() << '\n';
    const auto& badges=client.FortBadges();if(!badges) throw std::runtime_error("배지 장부 관측의 실제 전역 미초기화");
    out << "badges\t";
    const auto badgeRecords=static_cast<const o::RawFortBadgesGlobals&>(*badges).Records();
    HexRow(out,badgeRecords.data(),badgeRecords.size());
    out << '\n';
    return out.str();
}
}
