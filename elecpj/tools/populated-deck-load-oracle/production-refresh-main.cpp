// 실제 TCP 전투에서 관측한 공장 없는 생산 재계산 입력을 C++ 생산 부모에 전달한다.
#include "client/RawCampaignProductionBindings.h"
#include <algorithm>
#include <array>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <span>
#include <stdexcept>
#include <string>
#include <vector>

// 원본 복원 함수의 짧은 이름이다.
namespace o = netstorm::o;
namespace client = netstorm::client;
// 선택되지 않은 객체 생성·삭제 경계는 실행되면 즉시 실패한다.
[[noreturn]] void unexpected() { throw std::logic_error("빈 Factory 시험에서 선택하지 않은 경계"); }
// 입력 16진수의 한 자리를 바이트로 바꾼다.
unsigned digit(char value) {
    if (value >= '0' && value <= '9') return static_cast<unsigned>(value - '0');
    if (value >= 'a' && value <= 'f') return static_cast<unsigned>(value - 'a' + 10);
    throw std::runtime_error("생산 Deck 16진수 입력 오류");
}
// 독립 생산 장면의 미선택 공간 링크다. 실제 시험에는 Factory가 없다.
o::BridgeConnectState links() {
    o::BridgeConnectState value; value.bridgeType=82; value.islandType=94; value.stalagType=95; value.connectorType=155; value.noIslandType=157; value.battle=true; return value;
}
// 관측한 Deck과 설정으로 C++의 실제 생산 재계산을 실행한다.
int main() {
    try {
        std::string sample, encoded; unsigned clientIndex{}, owner{}, config{};
        // 각 Client 입력마다 새 동일 Pool·Player·Deck·생산 부모를 구성한다.
        while (std::cin >> sample >> clientIndex >> owner >> config >> encoded) {
            if (owner < 1 || owner > 8 || config > 1 || encoded.size() != o::kProductionDeckBytes * 2) throw std::runtime_error("생산 입력 범위 오류");
            std::array<o::RiftTypeRecord,188> types{}; std::vector<o::RiftTypeFrames> frames(types.size(),o::RiftTypeFrames({})); std::vector<o::SquidDisplayShape> shapes(types.size());
            client::RawSurfaceWorld world(o::OriginalEdition::Patch1078,types,frames,shapes,links(),97); auto core=world.Core(); core.ownerMode.battle=true; core.ownerMode.fort=false;
            std::array<std::uint8_t,9*180> records{}; o::PlayerWorldState playerState; playerState.templateOwner=owner; playerState.battleOwner=owner; playerState.playerKnown=1;
            o::RawPlayerWorld player(core.pool,core.postPop,records,playerState,{});
            o::CarrierPreDestroyState carrierState;
            o::RawCarrierPreDestroy carrier(core.pool,carrierState,{[](o::Sid,std::uint32_t) { unexpected(); },[](o::Sid,std::uint32_t) { unexpected(); },[] { unexpected(); }});
            o::ContainedCreateState createState;
            o::RawContainedCreate create(core.pool,createState,{[](std::uint32_t,std::uint32_t)->o::Sid { unexpected(); },[](o::Sid) { unexpected(); },[](o::Sid,o::Sid,std::uint32_t) { unexpected(); }});
            o::RawProductionDeck deck(player,[](std::span<std::uint8_t> bytes) { std::fill(bytes.begin(),bytes.end(),std::uint8_t{0}); },[](o::ProductionDeckAssertion) { unexpected(); });
            const auto token=deck.Get(owner); auto bytes=deck.Bytes(token);
            // 같은 실제 352바이트 입력을 보존하며 결과를 미리 계산하지 않는다.
            for (std::size_t index=0;index<bytes.size();++index) bytes[index]=static_cast<std::uint8_t>(digit(encoded[index*2])*16+digit(encoded[index*2+1]));
            if (core.bookkeeping.Factories().count != 0) throw std::runtime_error("실제 관측의 빈 Factory와 불일치");
            std::array<std::uint32_t,256> restrictions{}; o::RawTotalMade allowed(o::OriginalEdition::Patch1078,types,core.bookkeeping,restrictions,[](o::TotalMadeAssertion) { unexpected(); });
            const bool mission=false; const std::uint32_t fullDeck=0, freeTechnology=153, templeProduct=133;
            client::CampaignProductionEffects effects; effects.configInt=[config](std::string_view key) { if (key!="getTeleportTechFree") unexpected(); return static_cast<std::int32_t>(config); }; effects.modeAssertion=[] { unexpected(); };
            client::RawCampaignProductionBindings production(core,player,carrier,create,deck,allowed,carrierState,{mission,fullDeck,freeTechnology,templeProduct},effects);
            if (production.Refresh(owner)!=token) throw std::runtime_error("Deck 주소 변경");
            std::cout << sample << '\t' << clientIndex << '\t' << owner << '\t';
            // 재계산한 같은 Deck 352바이트 전체를 출력한다.
            for (auto byte:deck.Bytes(token)) std::cout << std::hex << std::setw(2) << std::setfill('0') << static_cast<unsigned>(byte);
            std::cout << std::dec << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("생산 입력 오류"); return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
