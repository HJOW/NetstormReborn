// "Twisted Tide" 화면 문구의 조립이다. (2026-12-30 CP1595: 21차 캠페인)
#include "client/KeepIslandText.h"
#include "o/Config.h"
#include <algorithm>
#include <charconv>
#include <cmath>

namespace netstorm::client {
namespace {
constexpr std::string_view kUpgradeTarget="Patch1101.KeepIslandUpgrade("; // 업그레이드 행이 보내는 Tell 대상의 앞부분이다. 뒤에 `유닛 번호)`가 붙는다.
// 글에서 from을 모두 to로 바꾼다.
std::string Replace(std::string text,std::string_view from,std::string_view to) { for (std::size_t at=text.find(from);at!=text.npos;at=text.find(from,at+to.size())) text.replace(at,from.size(),to);return text; }
}
KeepIslandTexts ReadKeepIslandTexts(o::ConfigRegistry& registry,std::span<const std::uint8_t> script) {
    o::Config config(registry);config.LoadBytes(std::vector<std::uint8_t>(script.begin(),script.end()));const auto text=[&](std::string_view key) { return config.Get(key).value_or(std::string()); };
    return {text("textWave"),text("textCountdown"),text("textEnemies"),text("textNextWave")};
}
std::string KeepIslandStatusText(const KeepIslandWaves& waves,const KeepIslandTexts& texts) {
    if (waves.Finished()) return {};const auto number=std::to_string(std::min(waves.Wave()+1,waves.WaveCount()));
    const auto second=waves.Phase()==KeepIslandPhase::Countdown ? Replace(texts.countdown,"%1",KeepIslandClock(waves.Countdown())) : Replace(texts.enemies,"%1",std::to_string(waves.Remaining()));
    return Replace(Replace(texts.wave,"%1",number),"%2",std::to_string(waves.WaveCount()))+"\n"+second;
}
std::optional<ObjectMenuUpgradeRow> KeepIslandUpgradeRow(o::Sid sid,const std::optional<KeepIslandUpgradeState>& state) {
    if (!state || (state->reason!=KeepIslandUpgradeReason::Ready && state->reason!=KeepIslandUpgradeReason::Money)) return {};
    return ObjectMenuUpgradeRow{state->cost,state->reason==KeepIslandUpgradeReason::Ready,std::string(kUpgradeTarget)+std::to_string(sid.value)+")"};
}
std::optional<o::Sid> ParseKeepIslandUpgradeTarget(std::string_view target) {
    if (!target.starts_with(kUpgradeTarget) || !target.ends_with(')')) return {};const auto digits=target.substr(kUpgradeTarget.size(),target.size()-kUpgradeTarget.size()-1);std::uint16_t number{};
    const auto result=std::from_chars(digits.data(),digits.data()+digits.size(),number);return !digits.empty() && result.ec==std::errc{} && result.ptr==digits.data()+digits.size() ? std::optional(o::Sid{number}) : std::nullopt;
}
std::string FillKeepIslandResult(std::string body,const KeepIslandWaves& waves) { return Replace(Replace(std::move(body),"%KEEP_TIME%",KeepIslandClock(waves.Elapsed())),"%KEEP_KILLS%",std::to_string(waves.Kills())); }
}
