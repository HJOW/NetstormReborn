# E3063 webpj·elecpj — MCP 메시지 창·플레이 조회 도구 (2026-12-29)

작업 PC HJOW-Athlon. [LEFT_JOBS.webpj.md](../LEFT_JOBS.webpj.md)의 WB-MCP-2와 EL-MCP-2다. 이름과 응답은 [공통 계약](mcp-dialog-play-contract-20261229.md), 기준 구현은 [cpppj 1591](cpp-canon-1591-20261229.md)이다.

## 더한 것

- `webpj/www/platform/agent-view.js`: 창(`describeDialog`), 단추 고르기(`findDialogButton`), 플레이 상태(`describeView`). WebMCP와 elecpj가 함께 쓴다.
- WebMCP 도구 `netstorm_dialog`, `netstorm_dialog_click`, `netstorm_view`와 elecpj `window.netstormAgent`의 같은 이름 메서드. `netstorm_get_state` 등 기존 도구는 그대로다.
- 단추 누르기는 좌표를 찾아 기존 Canvas 포인터 사건으로 보낸다.
- elecpj의 여러 열 목록(`MenuColumns.visibleColumns`): 스크롤로 가려진 줄은 넣지 않는다.
- 웹 창의 `id`는 웹이 붙인 번호다. 번호를 모르는 웹 전용 명령의 `key`는 명령 이름을 그대로 쓴다.
- 팁 창의 「확인」과 「다음 팁」처럼 숫자 인자만 다른 단추는 `key`가 같다. 이때는 `index`나 `label`로 고른다(네 판본 공통).

## 함께 고친 것

웹 한국어 번역표에 공통 표에는 있는 184개 항목이 빠져 있었다. 지식 화면의 원소 제목(WIND 등), 섬 이름, LAN 전투·접속·저장 문구가 영어로 남는 자리였고 공통 표의 번역으로 채웠다. 도움말 주제 접미사 `Type`은 번역하면 안 되므로 넣지 않았다. 미션 문장은 웹이 따로 번역한 것이라 cpppj와 다르며 그대로 두었다.

## 확인

| 확인 | 결과 |
| --- | --- |
| webpj `e2e/agent-play.spec.js` | 한국어·영어 통과. 메인 메뉴에서 시작해 지식 화면, 유닛 설명, 워크샾, 골렘, 채집, 다리, 회수까지 새 도구만 쓴다 |
| 조회가 게임을 바꾸지 않음 | 골렘을 든 채 조회 네 번 앞뒤의 AI 포함 세션 덤프가 같다 |
| cpppj 1591과 응답 비교(한국어) | 1-1의 시작 창·메뉴, 1-5의 브리핑·편지·항복·실패 창에서 단추 수·키·정지 여부·섹션이 같다. 다른 것은 번역 문장과 그에 따른 창 크기, 다리 조각이다 |
| elecpj 실제 창 `tools/smoke-agent-play.mjs` | 한국어·영어 13단계 통과. 환영·팁·Edit 목록·이름 입력·멀티플레이 창과 1-1 조작 |
| elecpj 두 창 LAN 전투 | `NETSTORM_LAN_TEST_AGENT_VIEW=1 smoke-lan-battle-start.mjs` 통과. 상대 사제는 보이고 스톰파워는 내 것 하나만 나온다 |
| 단위 시험·lint | WebMCP·한국어·번들 등 93건, elecpj 집중 3건 통과. 번들 6,268,880바이트(한도 9.9MB) |

## 보지 않은 것

- 실제 플레이로 얻은 승패 창, Edit 화면 안의 창(시나리오 편집 등), 메타맵.
- Linux의 elecpj, 새 배포 ZIP. 전체 회귀는 개선 AI의 사제 안전(WB-AISAFE-1) 뒤에 한다.
