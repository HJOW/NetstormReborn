# 편집기 기존 사제의 건설 메뉴 관찰 (E2136)

이전에 격리된 검사에서 생성한 맵 `livedeletedobject.fort`를 새 사용자 폴더에 복사해 실제 Electron 편집기로 열었다. 맵에는 기존 사제 1명과 섬이 있으며, 사제의 현재 위치를 카메라로 보여 주고 실제 우클릭한 결과 owner 1 사제의 `Construct` 메뉴가 나타났다(`extracted/e2136-priest-menu3`). 유닛이나 다리를 배치하거나 옮기지 않았고 건물도 아직 짓지 않았다. 페이지·콘솔 오류와 외부 요청은 없었으며 Electron lint가 통과했다.

첫 두 시도는 카메라의 새 판정 좌표가 실제 그리기에 반영되기 전에 눌러 메뉴 대기에서 실패했다(`extracted/e2136-priest-menu`, `e2136-priest-menu2`). 화면이 갱신된 뒤 누르도록 수정해 세 번째 시도만 성공으로 세었다. 재현은 `node elecpj/tools/smoke-editor-building.mjs <기존 격리 맵.fort> <새 결과 폴더>`다.

이는 건설 메뉴 진입만 확인한 결과다. 사제를 통한 실제 건물 건설·Save as·재열기는 EL-8b3b2에 남는다. 편집기 유닛·다리 배치는 사용자 직접 확인으로 남긴다.
