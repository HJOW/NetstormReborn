# Electron 편집 생산 덱 기본 크기 (E2057)

EL-DECKCOL-1a의 첫 실물 관측이다. HJOW-Athlon(192.168.0.94)은 AGENTS.md의 창 실행 확인 면제 대상이다. `node elecpj/tools/smoke-editor-menus.mjs extracted/e2057-editor-grid --production-grid-existing extracted/analyzeManager/20261212T024248597Z-2f7e9239436b/game/d/grid.fort`로 별도 `UserData`에 맵을 복사해 실제 Electron 창에서 첫 섬을 배치했다.

생산 유닛48개가 순서대로 2열(격자 폭80·칸 폭40)에 나타났고 다리6칸과 후보6개가 확인됐다. 페이지 오류·콘솔 오류·HTTP 요청은 없으며 도구 종료 코드는0이다. [관측 보고](../extracted/e2057-editor-grid/report.json)·[화면](../extracted/e2057-editor-grid/ProductionGrid.png). 이 실행은 표시·배치 확인이며 실제 유닛 클릭·재고와 다른 해상도·다리2/4는 아직 검증하지 않았다. 기존 Electron 실제 창 검사 도구는 종료 코드를 기록하지 않으므로 게임 프로세스 종료 코드0이라고 주장하지 않는다.
