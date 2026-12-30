// 원문 희생 안내 인자와 rank 상승의 현재 조회/부분 효과를 확인한다.
#include "TestSupport.h"
#include "o/RawDaisMultiplayer.h"
#include "o/RawBattleCompletion.h" // 사망 안내 상태의 실제00448fd0을 독립 현재 입력으로 확인한다.
#include <array>
#include <algorithm>
#include <stdexcept>
#include <vector>

namespace { // 게임 계산을 기대값 생성기로 사용하지 않는 외부 장치 관측이다.
using namespace netstorm::o;
struct RankProbe { // 한 현재 Core와 원문 최대랭크/장치 호출 순서를 보관한다.
    std::array<std::uint8_t,10> bytes{};std::int32_t maximum{9};std::vector<std::string> trace; // 실제 쓰기 대상과 독립 고정 입력이다.
    // Core 조회·기술 갱신·안내 호출을 순서대로 기록하는 랭크 상승 훅을 돌려준다.
    LocalRankAdvanceHooks Hooks() {
        LocalRankAdvanceHooks h;h.core=[this] { trace.emplace_back("core");return std::span<std::uint8_t>(bytes); };h.maximumRank=[this] { trace.emplace_back("maximum");return maximum; };
        h.refreshRank=[this] { trace.emplace_back("prefix"); };h.clearTechnology=[this] { trace.emplace_back("clear"); };h.ensureBaseTechnology=[this](auto index) { trace.emplace_back("base"+std::to_string(index)); };
        h.subscriber=[this] { trace.emplace_back("subscriber");return 10U; };h.ensureThemeTechnology=[this](auto theme) { trace.emplace_back("theme"+std::to_string(theme)); };h.tell=[this](auto text) { trace.emplace_back(text); };h.snapshot=[this] { trace.emplace_back("snapshot"); };h.saveReconnect=[this] { trace.emplace_back("reconnect"); };return h;
    } // 효과를 실행할 때만 기록하며 부모의 순서를 미리 작성하지 않는다.
};
void Name(std::span<std::uint8_t> players,unsigned owner,std::string_view text) { std::copy(text.begin(),text.end(),players.begin()+owner*180+12); } // 초기0 기록의 현재 이름만 쓴다.
}
TEST_CASE(DaisMultiplayer_LocalDeathUsesKillerColorNameAndActualStatus) { // 상태는 bool 판정 결과이며 원문은 signed %d 서식이다.
    std::array<std::uint8_t,1620> players{};Name(players,2,"Winner");CHECK(DaisSacrificeTell({DaisChat::Kind::LocalPriestDead,8,2,0},players)=="MultiplayerPriestDead(~r,Winner,0)");CHECK(DaisSacrificeTell({DaisChat::Kind::LocalPriestDead,8,2,1},players)=="MultiplayerPriestDead(~r,Winner,1)");CHECK(DaisSacrificeTell({DaisChat::Kind::LocalPriestDead,8,2,0xffffffffU},players)=="MultiplayerPriestDead(~r,Winner,-1)");
}
TEST_CASE(DaisMultiplayer_ThirdPartyDeathAndExistingSimpleNotices) { // 원래 피해자/현재 다이스 owner를 뒤바꾸거나 단순 안내에서 Player를 요구하지 않는다.
    std::array<std::uint8_t,1620> players{};Name(players,8,"Victim");Name(players,2,"Winner");CHECK(DaisSacrificeTell({DaisChat::Kind::OtherPriestDead,8,2,0},players)=="MultiplayerOtherPriestDead(~a,Victim,~r,Winner)");CHECK(DaisSacrificeTell({DaisChat::Kind::Stormpower},{})=="SacrificeForStormpower");CHECK(DaisSacrificeTell({DaisChat::Kind::Upgrade},{})=="AltarUpgrade");
    std::fill_n(players.begin()+2*180+12,32,std::uint8_t{'X'});bool rejected{};try { static_cast<void>(DaisSacrificeTell({DaisChat::Kind::LocalPriestDead,8,2,0},players)); }catch (const std::length_error&) { rejected=true; }CHECK(rejected);
}
TEST_CASE(DaisMultiplayer_RankZeroRequestRebuildsThenTellsAndSaves) { // 0044fa00(0)의 원문 전체 순서와1부터 표시하는 rank를 확인한다.
    RankProbe probe;probe.bytes[4]=2;AdvanceLocalRank(OriginalEdition::Patch1078,0,probe.Hooks());CHECK(probe.bytes[4]==3);const std::vector<std::string> expected{"core","maximum","core","core","prefix","clear","base0","base1","base2","subscriber","theme1","core","NewRank(4)","snapshot","reconnect"};CHECK(probe.trace==expected);
}
TEST_CASE(DaisMultiplayer_CappedRankRequeriesMaximumAndSkipsUnselectedReset) { // 최대값 getter를 다시 읽는 분기와 비영 인수의 자연 반환이다.
    RankProbe probe;probe.bytes[4]=255;probe.maximum=8;auto hooks=probe.Hooks();hooks.clearTechnology={};hooks.ensureBaseTechnology={};hooks.ensureThemeTechnology={};hooks.subscriber={};hooks.tell={};hooks.snapshot={};hooks.saveReconnect={};AdvanceLocalRank(OriginalEdition::Patch1078,1,hooks);CHECK(probe.bytes[4]==8);const std::vector<std::string> expected{"core","maximum","maximum","core","prefix"};CHECK(probe.trace==expected);
}
TEST_CASE(DaisMultiplayer_RankRefreshEffectsRemainAndCurrentRankIsReadForTell) { // prefix 효과 뒤 현재 rank를 다시 읽고 저장한다. 누락 자식도 앞선 rank를 되돌리지 않는다.
    RankProbe probe;probe.bytes[4]=2;auto hooks=probe.Hooks();hooks.refreshRank=[&] { probe.trace.emplace_back("prefix");probe.bytes[4]=6; };AdvanceLocalRank(OriginalEdition::Patch1078,0,hooks);CHECK(std::find(probe.trace.begin(),probe.trace.end(),"NewRank(7)")!=probe.trace.end());
    RankProbe missing;missing.bytes[4]=2;auto broken=missing.Hooks();broken.clearTechnology={};bool rejected{};try { AdvanceLocalRank(OriginalEdition::Patch1078,0,broken); }catch (const std::logic_error&) { rejected=true; }CHECK(rejected && missing.bytes[4]==3 && missing.trace.back()=="prefix");
    RankProbe cd;rejected=false;try { AdvanceLocalRank(OriginalEdition::Cd1072,0,cd.Hooks()); }catch (const std::invalid_argument&) { rejected=true; }CHECK(rejected && cd.trace.empty());
}

TEST_CASE(DaisMultiplayer_StatusUsesCurrentSurvivingTeamAndMode) { // 상수1/3 대신 실제 남은 적·동맹·미션 관문에 따라0/1이 바뀐다.
    std::array<std::uint8_t,1620> players{};std::array<std::uint8_t,87> options{};std::array<std::uint32_t,81> allies{};bool battle=true,mission=false,boss=false,dead=false;std::uint32_t scriptBreak{};double loginEnd{};
    players[180+0x2c]=1;players[360+0x2c]=2;BattleCompletionHooks hooks;hooks.serverConnection=[] { return true; };hooks.priestDead=[&](auto owner) { return owner==2 && dead; };RawBattleCompletion gate({players,options,allies,battle,mission,boss,scriptBreak,loginEnd},hooks);
    CHECK(!gate.TeamFinished());dead=true;CHECK(gate.TeamFinished());mission=true;CHECK(!gate.TeamFinished());mission=false;dead=false;allies[1*9+2]=allies[2*9+1]=1;CHECK(gate.TeamFinished());
}

TEST_CASE(DaisMultiplayer_MaximumRankStillRebuildsForZeroRequest) { // 최대랭크에 도달했어도 인수0의 기술/안내/저장을 생략하지 않는다.
    RankProbe probe;probe.bytes[4]=9;AdvanceLocalRank(OriginalEdition::Patch1078,0,probe.Hooks());CHECK(probe.bytes[4]==9);CHECK(std::find(probe.trace.begin(),probe.trace.end(),"clear")!=probe.trace.end());CHECK(std::find(probe.trace.begin(),probe.trace.end(),"NewRank(10)")!=probe.trace.end());CHECK(probe.trace.back()=="reconnect");
}
