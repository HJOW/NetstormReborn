# 생산 덱 두 열과 편집 다리 슬롯 비교 (E2050, 2026-12-12)

사용자 제보는 커스텀 맵 편집에서 많은 유닛이 두 열로 보여야 한다는 것이며, 일반 게임도 같은 양상을 점검해 달라는 요청이다. 최초 Electron 개발 창 1024×768 새 맵에서는 유닛 48개가 80×626 격자 한 열(셀 높이 약13.04)에 압축됐고, 현재 옵션 BYTE1은 2인데 패널의 다리 슬롯은 2로 남아 있었다([관측](../extracted/e2050-editor-deck-option/report.json)).

같은 1024×768 조건에서 원본 10.78 복사본으로 새 `GRID` 맵을 만들었다. 최초 생성된 빈 Fort SHA-256은 `d9cb41e80d01bd83896417d30c090da25cbbaa9ec53621a7796f97a30016e59a`다. 첫 섬 배치와 자연 대기 뒤 원본 화면의 다리 후보 6개와 유닛 두 열을 관찰했다([원본 화면](../extracted/e2050-original-deck-driver/shots/original-editor.png), [세션](../extracted/analyzeManager/20261212T024248597Z-2f7e9239436b/report.md)). 원본은 복사본만 실행했다.

cpppj Release에 그 빈 Fort 사본을 열고 같은 첫 섬 후보를 실제 UI로 배치했다. 다리 슬롯은 6이고 자연 진행 680프레임에 실제 후보 6개, 유닛 48개가 두 열이었다([화면](../extracted/e2050-cpp-deck4/editor.bmp), [원시 보고](../extracted/e2050-cpp-deck4/states.tsv)). 원본과 cpppj의 다리 모양은 난수·생성 시각에 따라 다르므로 종류별 동일성은 주장하지 않는다. 원본 게임의 유닛 전체 TYPE을 메모리로 세지 않았으며 화면의 열 배치만 관찰했다.

Electron의 빈 Fort 초기화는 기존 HUD를 먼저 만든 뒤 기본 옵션을 6칸으로 초기화한다. HUD가 생성 당시의 2칸을 계속 써서 위 차이가 생겼다. 실제 초기화 순서는 그대로 두고 옵션 적용 직후 같은 HUD의 다리 격자·아래 배경/격자·패널 슬롯을 동기화한다. 웹과 공유하는 유닛 격자에는 셀이 18논리픽셀보다 낮아질 때 두 열을 선택하는 제한을 생산 목록에만 적용했다. 원본 고정 배치와 다른 격자에는 적용하지 않는다. 일반 게임의 작은 다리 슬롯 조건에서의 두 열은 사용자 요청에 맞춘 동작이며 원본에서 이미 같았다고 주장하지 않는다.

수정 후 같은 원본 생성 Fort 사본을 Electron 개발 창에서 열고 첫 섬을 배치했다. 실제 옵션2·다리 6칸/후보 6개, 유닛 48개·두 열·셀 40×23.0833을 확인했다. 48개 TYPE과 슬롯 순서는 위 cpppj 보고와 모두 같았다([화면](../extracted/e2050-editor-same-map/ProductionGrid.png), [보고](../extracted/e2050-editor-same-map/report.json)). 재생 가능한 검사는 `node elecpj/tools/smoke-editor-menus.mjs <새 결과 폴더> --production-grid-existing <extracted의 grid.fort>`다. 사용자 데이터는 결과 폴더로 격리했다.

웹에는 편집 모드가 없으므로 실제 Chromium 스커미시 진입 후 **시험 입력**으로 위 편집기 48종을 실제 Deck API에 넣고 제품 동기화/격자를 실행했다. 두 열과 슬롯 순서가 같았다. 이것은 일반 플레이로 48종을 자연 획득한 검사가 아니다. 관련 웹 Chromium 4/4(다열·Tutorial 생산 도움말·스커미시 2), 웹 Node26·22 집중 각 20/20, Electron 편집/State 집중 9/9, 웹·Electron lint 및 두 제품 빌드, Electron 대응표/경계 검사 통과. 새 정기 전체 검사는 아직 실행하지 않았으며 재개 시 Node26·Node22 E2051, Electron E2052부터 수행한다.

첫 cpppj 탐색에서 사용자 데이터 경로 격리가 빠져 `Saved Games/Netstorm/CustomMaps`로 434개 맵을 가져왔다. 기존 사용자 파일과 구분할 수 없어 임의 삭제하지 않았다. 후속 cpppj 관측부터 `NETSTORM_USER_DATA`를 `extracted`의 별도 경로로 설정했다. 첫 탐색은 목표 목록 미발견으로 실패했고 성공 관측으로 세지 않는다. 기존 맵 선택이 아니라 새 맵 조작의 별도 E2050 실험에서 F8 이동·Save as 재열기는 성공했지만 삭제까지 완료하지 못했다([이동 보고](../extracted/e2050-new-map-move-save/report.json), [삭제 시도](../extracted/e2050-new-map-delete/report.json), [초안](../extracted/e2050-new-map-objects-draft.mjs)). EL-8b4d는 미완료로 유지한다.
