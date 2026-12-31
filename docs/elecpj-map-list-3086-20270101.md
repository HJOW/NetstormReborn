# E3086 — 커스텀 맵 목록 창 개편(elecpj, 2027-01-01, EL-MAPLIST-1~2)

작업 PC HJOW-Athlon. 창의 모양과 규칙은 [공통 계약](editor-map-list-contract-20270101.md), 기준 구현은 cpppj [1609](cpp-canon-1609-20270101.md)다. webpj에는 Edit가 없어 이 창도 없다.

## 바뀐 것

- 메인 메뉴 → Edit의 맵 목록이 전용 창으로 열린다. 한 줄에 맵 하나, 창 안의 검색 칸, 화살표 페이지 버튼이 있고 Page Up/Down과 Esc도 된다. 치수와 배치는 cpppj와 같다.
- 열 수 없는 맵을 누르면 목록 위에 이유를 알리고, 확인하면 보던 목록과 검색어로 돌아온다. 새 맵 이름을 취소해도 같다.
- MCP의 `netstorm_dialog`가 이 창을 `mapList`로 알린다. 항목과 버튼 이름은 cpppj와 같다.

| 파일(`elecpj/src`) | 맡은 일 |
| --- | --- |
| `editor/map-list-model.js` | 검색, 페이지 계산, 여섯 언어 문구 |
| `editor/map-list-dialog.js` | 창의 틀. `client-fort-name-dialog.js`의 장치로 만든다 |
| `editor/netstorm-map-list-ui.js` | 맵 이름 줄, 입력, 손상 안내, MCP 설명 |
| `platform/editor-catalog.js`·`editor-runtime.js` | 메인 메뉴의 Edit만 새 창으로 잇는다. 멀티플레이 저장 요새 목록과 미션 안에서 대본이 여는 목록은 원래 창이다 |

공유 소스는 `webpj/www/platform/agent-view.js` 한 줄만 바꿨다. 메인 메뉴의 창이 `describeWindow`를 가지면 그 창이 자기 목록을 설명한다. webpj에는 이 함수를 가진 창이 없어 결과가 같다. 웹 번들과 `service-worker.js`를 다시 만들었다.

## 함께 고친 기존 결함

**일본어에서 어떤 맵도 편집기로 열리지 않던 문제.** 컴퓨터 이름 `コンピューター #1`은 끝 표시까지 32바이트다. 이름 칸도 32바이트라 들어가지만, elecpj만 임시 버퍼의 예약 폭 30을 한도로 보고 멈췄다. cpppj와 dotnetpj는 30을 한도로 쓰지 않는다. 배포본 E3085에도 이 결함이 있다. 다른 다섯 언어는 21바이트 이하라 영향이 없었다.

## 다른 판본이 알아야 할 것

- 키를 뗀 사건을 누른 사건과 구분한다. 구분하지 않으면 Page Up 한 번에 두 쪽이 넘어간다. 실제 키보드로만 드러났다.

## 확인

- 공통 표본 132건과 문구 표, 실제 글꼴·입력 장치로 창을 조작하는 시험(`tests/map-list.test.mjs` 7건) 통과. 일본어 이름 시험은 고치기 전 코드에서 실패한다.
- `elecpj/tools/smoke-map-list.mjs`를 실제 Electron 창에서 돌렸다. 640×480 영어·스페인어, 800×600 독일어, 1024×768 프랑스어·한국어(50초 대기 포함), 1280×720 한국어, 1280×1024 영어·일본어 통과. 463개 맵이 한 번씩 나오고 버튼 자리가 움직이지 않는다. 한국어 1280×720에서는 MCP 조회와 버튼 누르기도 봤다.
- 이 목록을 누르던 `smoke-editor-menus.mjs`·`smoke-nsmap.mjs`를 새 창에 맞춰 고치고 통과했다.
- elecpj의 편집기·요새·메뉴·MCP 관련 시험 484건(기대값 1건은 새 동작에 맞춰 고침), webpj의 조회·번들·메뉴 관련 시험 431건 통과. 두 판본의 lint, elecpj의 대응표·웹 경계 검사 통과.

## 하지 않은 것

- 두 판본의 전체 회귀와 배포 ZIP. `dist/`의 E3085에는 이 변경과 일본어 수정이 없다.
- `smoke-package.mjs`의 목록 확인을 새 창용으로 고쳤지만, 배포본을 만들지 않아 돌려 보지 못했다.
