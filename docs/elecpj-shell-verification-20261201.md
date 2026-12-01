# Electron 실행 셸 검증 — WB04-E1507

2026-12-01 HJOW-Athlon(AGENTS 실행 확인 예외 호스트)에서 EL-1을 검증했다. 기준은 구조 신설 `f2a590fd7`이며 원본 게임·CD·공통 fixture는 변경하지 않았다. 게임 규칙·웹 소스·웹 번들은 변경하지 않았다.

## 실행과 결과

`npm --prefix elecpj install`로 Electron 45.5.0을 설치하고 운영 번들 빌드에 성공했다. 실제 내려받기는 첫 `require('electron')` 때 실행됐으므로 npm 설치 완료만으로 실행 파일 설치를 판정하지 않았다. 실제 런타임은 Electron 45.5.0 / Chromium 156.0.8078.109 / Node 24.22.3이다. Windows x64, 논리/내용 화면 1024×768, DPR 1, 한국어로 검사했다.

`node elecpj/tools/smoke-electron.mjs elecpj/out/el1-shell-r6`는 실제 창에서 클릭하여 시작 → 타이틀 그림 → 메인 메뉴 → Tutorial1 → 첫 안내의 ‘다음’을 마우스로 누른다. 사제 포획·희생·공격·승리는 수행하지 않는다. 검사 저장 루트는 `NETSTORM_USER_DATA`로 분리했다. 상대 경로 지정은 거부하며, 프로필 폴더를 먼저 생성한 뒤 Electron 경로를 설정한다. 호스트 정보도 실제 사용한 루트를 반환한다.

| 항목 | 관측 |
| --- | --- |
| 화면 | 시작·타이틀·메뉴·Tutorial1 안내/월드 PNG 저장, 화면 확인 |
| 글꼴 | Galmuri11 보통/굵은/대체 3 FontFace loaded, 로컬 `/data/fonts/` 요청 |
| 음향 | 네이티브 AudioContext running, 효과음 218개·음악 3개 해독, 날씨별 음악 소스 재생 |
| 모드 | 실제 설치 검증 Worker와 미션 실행 Worker, sessionStart 로그, iframe sandbox=`allow-scripts` |
| Node 격리 | 렌더러와 모드 모두 `process`·`require`가 undefined |
| 클립보드 | 실제 `navigator.clipboard.readText` 허용. 쓰기·본문 기록 없이 성공 여부만 검사 |
| 저장 위치 | userData·sessionData·crashDumps가 검사 루트의 ElectronProfile 하위, APPDATA 신규 폴더 없음 |
| 요청 | 페이지와 메인 session 요청 관찰에서 HTTP/HTTPS 외부 요청 0 |
| 오류 | pageerror·콘솔 error 0, 정상 종료 |

기본 사용자 경로는 기존 단위 검사의 Windows `Saved Games\Netstorm`/Linux·macOS `$HOME/.netstorm` 규칙을 유지한다. Saved Games 위치 변경 반영은 EL-3a다. 실제 청취·다른 OS·패키징 글꼴 위치·일본어 CDN 대체는 각각 사용자 청취/EL-11/EL-2 플랫폼 주입에서 확인한다. 이번 관측을 전체 언어의 외부 요청 차단 검증으로 확대하지 않는다.

권한 허용 목록은 `fullscreen`, `pointerLock`, `clipboard-read`, `clipboard-sanitized-write`이며 나머지 요청은 거부한다. 호출 출처별 권한 검사와 CSP는 EL-12의 검증 대상이다. Chromium 버전이 같아도 현재 기본 실행의 `navigator.modelContext`는 undefined이므로 EL-7에서 기능 활성화 여부와 대안을 판정해야 한다.

## 검사와 교정

- elecpj Node 검사 10/10, lint 통과.
- webpj 경계·번들 신선도 3/3 통과(현재 소스로 재빌드한 웹 번들 바이트 동일).
- 최초 검사 도구가 튜토리얼에 없는 ‘임무 시작’ 단추를 기다린 실패를 수정했다. Tutorial1은 월드 진입 뒤 안내창이 비동기로 나타나므로 ‘다음’ 조작부가 생길 때까지 기다린다.
- 번들 신선도 재빌드와 실제 창 시험을 겹친 1회에서 모드 시작 10초 제한에 걸렸다. 게임/모드 시간 한도는 변경하지 않았고 빌드 종료 뒤 순차 실행으로 검증했다.
- 모드 tick까지 추가로 요구한 회차는 다음 튜토리얼 안내창에서 게임 시계가 정상 정지해 해당 로그가 나오지 않았다. EL-1의 진입·모드 사건 검증은 실제 sessionStart로 판정하고 안내를 강제로 닫거나 시계를 바꾸지 않는다.

검사 원문과 PNG는 Git 제외 `elecpj/out/el1-shell*`에 보존한다. `npm --prefix elecpj run test:shell`로 다시 실행할 수 있으며 창 실행 확인 규칙이 적용된다. 사람의 청취나 자연 완주를 대신하는 검사는 아니다.
