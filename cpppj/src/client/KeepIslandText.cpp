// "Twisted Tide" 화면 문구의 조립이다. (2026-12-30 CP1595: 21차 캠페인)
#include "client/KeepIslandText.h"
#include "o/Config.h"
#include "o/OriginalText.h"
#include <algorithm>
#include <charconv>
#include <cmath>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ReadKeepIslandTexts, KeepIslandStatusText, KeepIslandUpgradeRow 등 함수가 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: Replace.
namespace {
constexpr std::string_view kUpgradeTarget="Patch1101.KeepIslandUpgrade("; // 업그레이드 행이 보내는 Tell 대상의 앞부분이다. 뒤에 `유닛 번호)`가 붙는다.
// 글에서 from을 모두 to로 바꾼다.
std::string Replace(std::string text,std::string_view from,std::string_view to) { for (std::size_t at=text.find(from);at!=text.npos;at=text.find(from,at+to.size())) text.replace(at,from.size(),to);return text; }
}
// 목록 대본에서 화면 표시, 승패 창, 무한 모드 행의 문구 틀을 읽는다.
KeepIslandTexts ReadKeepIslandTexts(o::ConfigRegistry& registry,std::span<const std::uint8_t> script) {
    o::Config config(registry);config.LoadBytes(std::vector<std::uint8_t>(script.begin(),script.end()));const auto text=[&](std::string_view key) { return config.Get(key).value_or(std::string()); };
    return {text("textWave"),text("textCountdown"),text("textEnemies"),text("textNextWave"),text("textPlayTime"),text("textKills"),text("textMoney"),text("textReached"),text("textBest"),text("textWaveEndless"),text("textEndless"),text("textEndlessBest")};
}
// 현재 웨이브 번호와 카운트다운 또는 남은 적 수를 두 줄 문구로 만든다.
std::string KeepIslandStatusText(const KeepIslandWaves& waves,const KeepIslandTexts& texts) {
    if (waves.Finished()) return {};const auto number=std::to_string(waves.WaveCount() ? std::min(waves.Wave()+1,waves.WaveCount()) : waves.Wave()+1);
    const auto second=waves.Phase()==KeepIslandPhase::Countdown ? Replace(texts.countdown,"%1",KeepIslandClock(waves.Countdown())) : Replace(texts.enemies,"%1",std::to_string(waves.Remaining()));
    if (!waves.WaveCount()) return Replace(texts.waveEndless,"%1",number)+"\n"+second; // 무한 모드는 전체 수가 없다.
    return Replace(Replace(texts.wave,"%1",number),"%2",std::to_string(waves.WaveCount()))+"\n"+second;
}
// 업그레이드할 수 있거나 자금만 모자란 유닛이면 객체 메뉴의 업그레이드 행을 만든다.
std::optional<ObjectMenuUpgradeRow> KeepIslandUpgradeRow(o::Sid sid,const std::optional<KeepIslandUpgradeState>& state) {
    if (!state || (state->reason!=KeepIslandUpgradeReason::Ready && state->reason!=KeepIslandUpgradeReason::Money)) return {};
    return ObjectMenuUpgradeRow{state->cost,state->reason==KeepIslandUpgradeReason::Ready,std::string(kUpgradeTarget)+std::to_string(sid.value)+")"};
}
// 메뉴 대상 문자열에서 업그레이드할 객체의 SID를 읽어 내며 형식이 틀리면 비어 있다.
std::optional<o::Sid> ParseKeepIslandUpgradeTarget(std::string_view target) {
    if (!target.starts_with(kUpgradeTarget) || !target.ends_with(')')) return {};const auto digits=target.substr(kUpgradeTarget.size(),target.size()-kUpgradeTarget.size()-1);std::uint16_t number{};
    const auto result=std::from_chars(digits.data(),digits.data()+digits.size(),number);return !digits.empty() && result.ec==std::errc{} && result.ptr==digits.data()+digits.size() ? std::optional(o::Sid{number}) : std::nullopt;
}
// 승리 창은 자리표시를 채우고 패배 창은 단추 앞에 실적 줄을 넣는다.
std::string FillKeepIslandResult(std::string body,const KeepIslandWaves& waves,std::string_view section,const KeepIslandTexts& texts,int best) {
    const auto kind=o::AsciiLower(section),clock=KeepIslandClock(waves.Elapsed()),money=Replace(texts.money,"%1",std::to_string(waves.Money().value_or(0)));
    if (kind=="succeeded") return Replace(Replace(std::move(body),"%KEEP_TIME%",clock),"%KEEP_KILLS%",std::to_string(waves.Kills())+"<br>\n"+money);
    const auto button=body.find("$Button=");if (kind!="failed" || button==body.npos) return body;
    auto lines="<p>\n"+Replace(texts.playTime,"%1",clock)+"<br>\n"+Replace(texts.kills,"%1",std::to_string(waves.Kills()))+"<br>\n"+money+"<br>\n"+Replace(texts.reached,"%1",std::to_string(waves.Wave()+1));
    if (best>0) lines+="<br>\n"+Replace(texts.best,"%1",std::to_string(best));
    return body.insert(button,lines+"\n");
}
// 마지막 $Checked= 줄의 바로 아래에 무한 모드 행을 넣는다.
std::string AddKeepIslandEndless(std::string body,const KeepIslandTexts& texts,bool open,int best) {
    const auto entry=",MissionBegin,"+std::string(kKeepIslandEndlessName)+",",label=best>0 ? Replace(texts.endlessBest,"%1",std::to_string(best)) : texts.endless;
    const auto last=body.rfind("$Checked=");if (last==body.npos || label.empty() || body.find(entry)!=body.npos) return body;
    const auto end=body.find('\n',last);const auto row="$Checked="+label+entry+"0,"+(open ? "1" : "0")+"\n";
    return end==body.npos ? body+"\n"+row : body.insert(end+1,row);
}
}
