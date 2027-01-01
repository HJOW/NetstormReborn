// 21차 캠페인 "Twisted Tide"의 화면 문구다. 문구 틀은 언어별 목록 대본(KeepIsland.<언어>)에서 읽어 자리표시 %1·%2를 채운다.
// 사용: KeepIslandStatusText(waves,texts)는 위쪽 표시 줄(두 줄), FillKeepIslandResult(본문,waves,구역,texts,최고)는 승패 창 본문, AddKeepIslandEndless(본문,texts,열림,최고)는 무한 모드 행을 넣은 스테이지 목록이다. (2026-12-30 CP1595: 21차 캠페인)
#pragma once
#include "client/KeepIslandUpgrades.h"
#include "client/KeepIslandWaves.h"
#include "client/RawObjectMenu.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandTexts 형식이 있다.
namespace netstorm::client {
inline constexpr std::string_view kKeepIslandNextWaveTarget="Patch1101.KeepIslandNextWave"; // Game 메뉴의 "다음 웨이브 바로 시작" 행이 보내는 Tell 대상이다.
// 목록 대본에서 읽은 문구 틀이다. 앞의 넷은 화면 표시와 메뉴, 그다음 다섯은 승패 창의 실적, 마지막 셋은 무한 모드의 표시와 목록 행이다(뒤의 여덟은 2027-01-01 CP1612에서 추가).
struct KeepIslandTexts { std::string wave,countdown,enemies,nextWave,playTime,kills,money,reached,best,waveEndless,endless,endlessBest; };
KeepIslandTexts ReadKeepIslandTexts(o::ConfigRegistry& registry,std::span<const std::uint8_t> script); // 목록 대본의 바이트에서 문구 틀을 읽는다. 없는 키는 빈 글이다.
std::string KeepIslandStatusText(const KeepIslandWaves& waves,const KeepIslandTexts& texts); // 웨이브 번호와 카운트다운(또는 남은 적 수)의 두 줄이다. 승패가 난 뒤에는 빈 글이다.
std::optional<ObjectMenuUpgradeRow> KeepIslandUpgradeRow(o::Sid sid,const std::optional<KeepIslandUpgradeState>& state); // 유닛 메뉴의 업그레이드 행이다. 지금 올릴 수 없으면(최고 레벨·진행 중·대상 아님) 빈 값이다.
std::optional<o::Sid> ParseKeepIslandUpgradeTarget(std::string_view target); // Tell 대상에서 업그레이드할 유닛 번호를 읽는다. 다른 대상이면 빈 값이다.
// 승패 창 본문에 이번 판의 실적을 넣는다. section은 대본의 구역 이름이며 승리(Succeeded)와 패배(Failed)가 아니면 본문 그대로다. best는 무한 모드의 최고 웨이브이고 아니면 0이다.
// 승리 창은 %KEEP_TIME%과 %KEEP_KILLS%를 채우고 그 아래에 스톰파워를 더한다. 패배 창은 대본에 실적 줄이 없으므로 단추 앞에 시간·적·스톰파워·웨이브를 넣는다. (패배 창과 스톰파워는 2027-01-01 CP1612: CP-KYIS-8에서 추가)
std::string FillKeepIslandResult(std::string body,const KeepIslandWaves& waves,std::string_view section,const KeepIslandTexts& texts,int best=0);
// 스테이지 목록의 마지막 스테이지 아래에 무한 모드 행을 넣는다. open은 고를 수 있는지, best는 최고 웨이브(없으면 0)이며 승리가 없으므로 완료 표시 대신 최고 웨이브를 이름 옆에 보인다. 행이 없거나 이미 넣었거나 문구가 없으면 본문 그대로다. (2027-01-01 CP1612: CP-KYIS-9)
std::string AddKeepIslandEndless(std::string body,const KeepIslandTexts& texts,bool open,int best);
}
