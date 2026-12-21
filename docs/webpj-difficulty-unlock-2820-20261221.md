# 공식 캠페인 결과 해금과 웹 저장(E2820)

시작 소스 `c10d9dfd3`에 이번 변경을 적용했다. HJOW-Athlon에서 WB-DIFF-2를 마쳤다. EL-DIFF-1의 파일 호환·새 Windows ZIP 실행은 다음 단위다.

실제 Guide 생성 때 해금된 옵션 난이도를 Runtime의 `difficultyAtStart`에 고정한다. 결과 창이 실제 생성된 뒤 같은 Script/Runtime과 World를 확인해 해금을 누적한다. 명시 FileSource·데모·편집/Test Battle·스커미시·LAN은 제외한다. `Failed`/`GoodTeamDead`는 패배, `BadTeamDead`는 승리이며 다른 안내·미표시·중단은 해금하지 않는다. 기존 해금을 다시 잠그지 않으며 같은 결과의 중복 저장도 하지 않는다.

공식 TheWarBegins/MasterOfWhirligigs/SaveTheIsland의 쉬움·보통 패배와 FinalConfrontation의 보통·어려움 승리 조건을 모든5단계/3결과/비공식 조합으로 검사했다. 최종 승리는 창 없는 계약 검사만 했으며 실제 최종 자연 승리는 사용자 직접 확인이다. 저장은 기존 버전1 JSON의 두 공통 키를 사용하고 Reset All은 설정·진행과 함께 해금을 제거한다.

## 실제 1-3 패배와 재로딩

브라우저 `debug.html?fixed=25&aspect=4:3&title=1&lang=english`의 공식 SaveTheIsland를 기존 아군 AI 설치기로 실행했다. 옵션/캡처 난이도는 보통2, 명시 FileSource 없음이다. CPP1493과 같은 검사 전용 조건으로 아군 AI 아주 쉬움4/시작0SP, 적 AI 아주 어려움5/시작50000SP를 실제 생성 전에 공급했다. HP·기술·소유권·승패·해금 값은 직접 쓰지 않았다.

13,200프레임·게임338.575초에 실제 `Failed` 창과 아주 쉬움1/아주 어려움0을 관측했다. 페이지를 다시 불러온 뒤에도1/0·주 난이도2가 유지됐고 실제 Options 목록은 Very Easy/Easy/Normal/Hard였다. 두 PNG를 열어 실제 Failure 창과 재로딩 뒤 목록을 확인했다. pageerror/console error0이다. AI 시작 조건을 조정한 검사이므로 일반 플레이 난이도/체감의 증거로 쓰지 않는다. [집계 JSON](webpj-difficulty-unlock-2820-20261221.json)

원시 보고·PNG는 `extracted/webpj-difficulty-2820-natural-defeat/`, 이번 검사 스크립트는 `extracted/difficulty-2820-observe.cjs`에 보존했다(Git 제외). 해당 스크립트는 기존 `installAllyAi`의 허용 미션 검사를 쓰며1-3만 선택한다.

## 나머지 검증

- 웹 집중49/49: 해금 행렬·실제 Guide 캡처/다음 생성·앱 제외 경계·localStorage 재로딩/Reset·기존 종료/설정 전송.
- Electron 관련13/13: 실제 Guide/Fort 요청·World 대여·파일 저장/기록.
- 운영 번들 Chromium5/5: 영어 선택·한국어 최초 숨김/사전 해금5단계·스커미시 저장/재로딩·Reset All 취소 보존/확정 후 해금 제거·한국어 확인 창. 실패/skip0.
- 웹/Electron lint·양쪽 production build, 웹 포트/모듈 완전성·분리·번들 신선도10/10, Electron 대응표/공유 경계 통과. 번들6,170,567바이트를 같은 커밋에 포함한다. 경계56파일·직접 throw28곳/15파일.
- AiDifficulty와 Guide 헤더의 실제 소비를 확인한 대응표 행만 base를 갱신했다. UberGump의 다른 최근 변경은 기존 CP1546/EL 잔여로 유지한다.

로그는 `extracted/webpj-difficulty-2820-focus.log`, `extracted/elecpj-difficulty-2820-focus.log`, `extracted/webpj-difficulty-2820-gates.log`다. 전체 회귀는 차례가 아니어서 실행하지 않았다. 현재 차수는 Electron1/3·웹 Node26 3/4·Node22 4/8이며 다음 EL-DIFF-1 뒤 Node26 전체 차례다.
