# 멀티플레이 fort의 편집기 차단 조사 (NB14, E2163)

E1991 실제 두 Electron LAN 실행에서 만들어진 `lobbyhost.fort`의 `State+17`은 0이다. 이를 변경하지 않고 `elecpj/tests/fixtures/nb14-generated-multiplayer.fort`에 보존했다(SHA-256 `8718be61c268ea2ef6bf5302e32de7129ff7c5b06398648cacf1062493310cca`). 원본 `TEST01.fort`의 같은 값은 편집 종류 2다. 이 근거는 실제 Electron이 만든 일반 멀티 fort에 한정하며 모든 임의 원본 fort의 의미를 단정하지 않는다.

격리된 실제 Electron 창에서 이 파일의 사본을 `NB14Multiplayer.fort`로 두고 시험했다. 같은 보호 목록 장치의 일반 Fort 모드 0에는 나타나고 편집 모드 2의 전체 행과 Edit 첫 화면에는 나타나지 않았다. 그러나 편집 목록 상태에서 시험 도구가 같은 앱의 `ReadFort` 명령에 이 이름을 직접 넣자 실제 편집 World가 로드되고 State4에 도달했다. 따라서 사용자 목록만으로 우회가 막혔다고 판정하지 않으며 NB14는 미완료다. 실제 목록·직접 호출 결과는 `extracted/e2163-mp-editor/report.json`, 화면은 같은 폴더에 있다. 페이지 오류·외부 HTTP 요청은 없었고 유닛이나 다리는 배치하지 않았다.

재현은 `node elecpj/tools/smoke-editor-multiplayer-filter.mjs <새 결과 폴더>`다. Electron lint가 통과했다. 이후 정상 신규 맵·허용된 편집 맵과 미션 편집 옵션은 유지하면서 이미 존재하는 일반 멀티 fort를 직접 열기 전에 거부하고 실제 창·관련 검사를 다시 해야 한다.
