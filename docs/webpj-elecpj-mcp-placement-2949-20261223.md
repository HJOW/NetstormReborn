# E2949 배치 가능 좌표 조회 MCP 도구 (WB/EL-MCP-1, 2026-12-23)

AGENTS 4차(2026-12-23 `6ba6b1d58`) 요구: 덱에서 다리·유닛을 클릭해 집었을 때, 현재 마우스 커서의 지도 위치를 기준으로 그 주변에서 배치할 수 있는 좌표를 조회하는 MCP 도구.

## 구현

| 파일 | 내용 |
| --- | --- |
| `webpj/www/core/raw-campaign-cursor.js` | `probePlacement(mouseX, mouseY)` — 화면점 하나의 배치 허용만 계산한다. `RawCursorPosition.update`와 같은 화면→월드 변환(스냅 포함)을 상태 쓰기 없이 하고, Gump 위면 불허로 끝낸다. 판정(`RawCursorPlacement.query`)이 쓰는 Drop·배치·수명 상태의 값 필드를 보관했다가 되돌린다. 위치 갱신·미리보기 생성·Gump 통지·커서 선택은 하지 않는다. |
| `webpj/www/platform/placement-candidates.js`(새 웹 전용 모듈) | `findPlacementCandidates(app, { radius, limit })` — 현재 Drop의 칸(floor(x+0.5)) 둘레를 거리순으로 보며, 각 칸 중심에 미리보기 기준점이 오는 마우스 좌표(`cell*16 - 카메라 - hotspot + 그림폭/2`)를 `probePlacement`로 판정한다. 반경 1~24(기본8), 후보 1~200(기본40). |
| `webpj/www/platform/game-agent-host.js`·`webmcp-tools.js` | WebMCP 도구 `netstorm_placement_candidates`(읽기 전용 표시). |
| `elecpj/src/platform/mcp-agent.js` | 로컬 MCP 에이전트 메서드 `netstorm_placement_candidates`(같은 웹 호스트 경로). |
| `webpj/tools/port-map.mjs` | 새 모듈을 웹 전용(WEB_ONLY)으로 등록. 원본에 없는 11.01 분석 도구다. |

결과 형식: `{ holding, type, typeName, center:{cellX,cellY}, radius, candidates:[{ cellX, cellY, x, y, distance }] }`. `x`·`y`는 `netstorm_input`의 click 논리 좌표다. 집은 것이 없으면 `{ holding:false, reason:'notHolding'|'noWorld', candidates:[] }`.

## 확인

실제 TheWarBegins(1-1) 월드·커서·UserInput으로 시험했다(창 없음).

| 시험 | 내용 | 결과 |
| --- | --- | --- |
| `webpj/tests/placement-candidates.test.mjs` | 집지 않음·입력 범위, 다리(기술 부모의 다리 조각), 유닛(워크샾의 윈드 타워, 에너지·윈드 공급원 배치) 각각: 조회 전후 객체 풀 전체 바이트·게임/CRT 난수·커서 Drop·배치 값 필드·송신 수가 같고, 돌려준 모든 좌표가 실제 커서 판정에서도 허용되며, 그 좌표에 좌클릭하면 건설 요청(25BYTE `3e`, TYPE 일치)이 나간다 | 3/3 |
| `elecpj/tests/mcp-placement-candidates.test.mjs` | elecpj 에이전트 → 웹 GameAgentHost → 조회 경로로 다리·유닛 각각 같은 확인 | 2/2 |
| 변형 확인 | `probePlacement`의 상태 복원을 빼면 웹 시험 2건이 "조회 전후 게임 상태"로 실패 | 확인 |
| `webmcp-tools`·`mcp-agent` 시험(6도구 등록·읽기 전용 표시) | | 통과 |
| webpj lint·번들 빌드(6,180,988바이트)·`bundle-fresh`·`elecpj-separation`·`port-map`, elecpj lint·`port-map`·`boundaries`(커서 모듈 해시 갱신) | | 통과 |

## 확인하지 않은 것

- 실제 브라우저의 WebMCP 문서 등록과 실제 Electron 창의 `evaluate_script` 호출로 이 도구를 부르는 것은 돌리지 않았다(도구 등록·호출 경로는 단위 시험, 판정은 실제 월드 시험). 다음 실제 창 묶음에서 함께 본다.
- 편집기(Edit)의 유닛·다리 배치는 사용자 지시(2026-12-12)로 시험하지 않는다. 이 도구는 일반 게임의 덱 집기를 대상으로 한다.
