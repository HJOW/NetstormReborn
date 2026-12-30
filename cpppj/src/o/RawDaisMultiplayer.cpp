// 현재 이름/랭크를 직접 읽고 원문에서 선택된 효과만 요구한다.
#include "o/RawDaisMultiplayer.h"
#include <algorithm>
#include <array>
#include <bit>
#include <cstdio>
#include <stdexcept>

namespace netstorm::o { // PATCH10.78 희생 후반의 문자열/효과 순서를 공유한다.
namespace { // 원문 지역 버퍼와 도달한 장치의 누락만 확인한다.
template<class F> const F& Need(const F& function) { if (!function) throw std::logic_error("멀티 희생 후반의 선택 장치 미연결");return function; } // 미선택 분기의 장치를 선행 요구하지 않는다.
std::span<std::uint8_t> Core(const LocalRankAdvanceHooks& hooks) { const auto bytes=Need(hooks.core)();if (bytes.size()<5) throw std::out_of_range("랭크 상승의 실제 Core BYTE 부족");return bytes; } // 각 원문 getter 호출을 별도로 보존한다.
// owner 플레이어 기록에서 NUL 앞까지의 이름을 문자열로 돌려주며 범위를 벗어나거나 NUL이 없으면 예외이다.
std::string Name(std::span<const std::uint8_t> players,std::uint32_t owner) {
    if (owner>8 || players.size()!=9*180) throw std::out_of_range("희생 안내의 실제9 Player 범위");const auto bytes=players.subspan(owner*180+12,32);const auto end=std::find(bytes.begin(),bytes.end(),0);if (end==bytes.end()) throw std::length_error("희생 안내 Player 이름의 NUL 누락");return {reinterpret_cast<const char*>(bytes.data()),static_cast<std::size_t>(end-bytes.begin())}; // 원래32BYTE 이름의 첫NUL 앞만 쓴다.
}
constexpr std::array<const char*,9> kColors{"~q","~l","~r","~w","~u","~s","~y","~d","~a"}; //004cef50의 owner0 기본과1..8 원문 색이다.
}
// 희생 안내 종류에 맞는 Tell 이름과 인자(색, 플레이어 이름 등) 문자열을 만든다.
std::string DaisSacrificeTell(const DaisChat& notice,std::span<const std::uint8_t> players) {
    if (notice.kind==DaisChat::Kind::Stormpower) return "SacrificeForStormpower";if (notice.kind==DaisChat::Kind::Upgrade) return "AltarUpgrade";
    const auto killer=Name(players,notice.currentOwner);std::array<char,256> output{};int length{};
    if (notice.kind==DaisChat::Kind::LocalPriestDead) length=std::snprintf(output.data(),output.size(),"MultiplayerPriestDead(%s,%s,%d)",kColors.at(notice.currentOwner),killer.c_str(),std::bit_cast<std::int32_t>(notice.status));
    else if (notice.kind==DaisChat::Kind::OtherPriestDead) { const auto victim=Name(players,notice.originalOwner);length=std::snprintf(output.data(),output.size(),"MultiplayerOtherPriestDead(%s,%s,%s,%s)",kColors.at(notice.originalOwner),victim.c_str(),kColors.at(notice.currentOwner),killer.c_str()); }
    else throw std::invalid_argument("희생 안내의 알려지지 않은 요청");
    if (length<0 || static_cast<std::size_t>(length)>=output.size()) throw std::length_error("희생 안내 원문256BYTE 초과");return {output.data(),static_cast<std::size_t>(length)};
}
// 로컬 플레이어의 랭크를 최대값 안에서 하나 올리고, 필요하면 기술을 지우고 기본 기술 세 개를 다시 준다.
void AdvanceLocalRank(OriginalEdition edition,std::uint32_t argument,const LocalRankAdvanceHooks& hooks) {
    if (edition!=OriginalEdition::Patch1078) throw std::invalid_argument("랭크 상승의 실제 PATCH10.78 계약");const auto before=Core(hooks)[4];const auto maximum=Need(hooks.maximumRank)();
    const auto next=maximum<static_cast<std::int32_t>(before)+1 ? static_cast<std::uint8_t>(Need(hooks.maximumRank)()):static_cast<std::uint8_t>(Core(hooks)[4]+1U);Core(hooks)[4]=next;Need(hooks.refreshRank)();
    if (argument) return;Need(hooks.clearTechnology)();
    for (std::uint32_t index=0;index<3;++index) Need(hooks.ensureBaseTechnology)(index); // templeProduct·Archer·기본 TYPE 세 개의 원래 호출 순서다.
    Need(hooks.ensureThemeTechnology)(Need(hooks.subscriber)()%3U);Need(hooks.tell)("NewRank("+std::to_string(static_cast<unsigned>(Core(hooks)[4])+1U)+")");Need(hooks.snapshot)();Need(hooks.saveReconnect)();
}
}
