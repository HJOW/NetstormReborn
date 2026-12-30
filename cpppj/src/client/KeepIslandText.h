// 21차 캠페인 "Twisted Tide"의 화면 문구다. 문구 틀은 언어별 목록 대본(KeepIsland.<언어>)에서 읽어 자리표시 %1·%2를 채운다.
// 사용: KeepIslandStatusText(waves,texts)는 위쪽 표시 줄(두 줄), FillKeepIslandResult(본문,waves)는 승리 창 본문이다. (2026-12-30 CP1595: 21차 캠페인)
#pragma once
#include "client/KeepIslandUpgrades.h"
#include "client/KeepIslandWaves.h"
#include "client/RawObjectMenu.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandTexts 형식이 있다.
namespace netstorm::client {
inline constexpr std::string_view kKeepIslandNextWaveTarget="Patch1101.KeepIslandNextWave"; // Game 메뉴의 "다음 웨이브 바로 시작" 행이 보내는 Tell 대상이다.
struct KeepIslandTexts { std::string wave,countdown,enemies,nextWave; }; // 목록 대본에서 읽은 네 문구 틀이다.
KeepIslandTexts ReadKeepIslandTexts(o::ConfigRegistry& registry,std::span<const std::uint8_t> script); // 목록 대본의 바이트에서 문구 틀을 읽는다. 없는 키는 빈 글이다.
std::string KeepIslandStatusText(const KeepIslandWaves& waves,const KeepIslandTexts& texts); // 웨이브 번호와 카운트다운(또는 남은 적 수)의 두 줄이다. 승패가 난 뒤에는 빈 글이다.
std::optional<ObjectMenuUpgradeRow> KeepIslandUpgradeRow(o::Sid sid,const std::optional<KeepIslandUpgradeState>& state); // 유닛 메뉴의 업그레이드 행이다. 지금 올릴 수 없으면(최고 레벨·진행 중·대상 아님) 빈 값이다.
std::optional<o::Sid> ParseKeepIslandUpgradeTarget(std::string_view target); // Tell 대상에서 업그레이드할 유닛 번호를 읽는다. 다른 대상이면 빈 값이다.
std::string FillKeepIslandResult(std::string body,const KeepIslandWaves& waves); // 승리 창 본문의 %KEEP_TIME%과 %KEEP_KILLS%를 이번 판의 값으로 바꾼다.
}
