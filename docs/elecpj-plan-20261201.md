# elecpj 계획과 구조 신설 (WB04-E1506, 2026-12-01)

사용자 결정(2026-12-01)으로 Electron 판 **elecpj** 를 새로 만들고 AGENTS.md 에 요구 사항을 넣었다(사용자 커밋 `5920ad91b`). 이 문서는 그 계획과, 이번 단위에서 만든 폴더 구조·검증 결과를 기록한다. 진행 체크는 [LEFT_JOBS.webpj.md](../LEFT_JOBS.webpj.md)의 elecpj 절이 기준이다(webpj·elecpj 공동 인계, 커밋 코드 WB).

## 1. 배경과 요구

- **배경.** webpj 는 31미션·데모3·스커미시를 플레이할 수 있고 사용자가 캠페인1-1~2-3을 완주했다. 웹 범위에서 뺀 것은 Edit·멀티플레이·게임 종료·해상도/전체화면·파일 저장 등이다. elecpj 는 webpj 소스를 공유하면서 이것들을 더해 Windows·리눅스·맥 데스크톱 판을 만든다.
- **AGENTS 요구 요약.** webpj 소스 공유, 전용 소스·산출물은 `elecpj/`, webpj 배포물에 elecpj 코드 금지, 공유 소스 수정은 양쪽 검사 통과. 4차는 WebMCP 우선·Electron45 미지원 시 [electron-mcp-server](https://github.com/ohah/electron-mcp-server) 사용(E1515 사용자 확정), 5·7·9·15차는 cpppj 방식(파일 저장·로그·시나리오 편집·초기화 후 종료), 리눅스·맥은 `$HOME/.netstorm`, Windows 는 cpppj 와 같은 경로·같은 파일 형식. 8차는 FSR 1.0(WebGL2 셰이더 이식) 또는 준하는 업스케일링(기본 꺼짐, 1920/2560/3840 자동, 실질 1280), 안티앨리어싱은 후순위. 10차는 멀티·Edit 관련 버그 포함, 14차는 webpj JS 모드 API. 클릭하여 시작 화면 유지, 글꼴은 배포판 `fonts`(맥은 `Contents/Resources/fonts`), CDN 금지. 멀티는 TCP/IP 로컬만, 로컬 서버(cpppj `R.exe`)도 elecpj 안에 구현, TCP 불가 때만 대체 통신(외부 서버 금지, elecpj 끼리). 자동 업데이트·충돌 보고 업로드 금지, 렌더러·모드에 Node API 금지. 배포 스크립트는 Windows bat·리눅스/맥 sh, 매개변수·입력·빈 값 취소·압축 해제 후 실행 규칙은 cpppj/dotnetpj 와 같음, 맥은 macOS 에서 ad-hoc 서명. 실제 창 시험은 실행 확인 규칙 대상.

## 2. 구조 (EL-0, 이번 단위)

폴더 설명과 명령은 [elecpj/README.md](../elecpj/README.md)에 있다.

- **메인 프로세스** `elecpj/main/main.js`: 창 하나, 앱 전용 주소 `netstorm-app://game/`(file:// 대신 — fetch·출처 문제), 권한 허용 목록(fullscreen·pointerLock·clipboard 두 가지, EL-1 에서 확정), 외부 링크는 http/https/mailto 만 OS 기본 프로그램으로, IPC `netstorm:host-info`·`netstorm:quit`(최상위 앱 문서 호출만 허용). Electron 프로필(userData·sessionData·crashDumps)을 사용자 데이터 루트의 `ElectronProfile` 로 옮겨 AGENTS 5차(자동 생성 파일은 모두 루트 아래)를 지킨다.
- **경로 규칙** `elecpj/main/app-paths.js`: `/data/fonts/`→글꼴, `/data/`→자료, 나머지→`app/`. URL 파서가 점 조각을 먼저 정규화하고, 디코딩 뒤 폴더 밖·역슬래시·NUL 은 거부한다. 개발 실행은 `webpj/www/data` 를 복사 없이 읽는다.
- **preload** `elecpj/preload/preload.js`: sandbox preload 라 다른 로컬 파일을 require 할 수 없어 IPC 이름을 따로 적고 검사로 대조한다. 모드 iframe 에는 preload 가 실행되지 않는다.
- **렌더러** `elecpj/src/bootstrap-electron.js`: `webpj/www/netstorm.js` 를 import 해서 webpj 와 같은 방식으로 시작한다. `src/package.json`(`"type": "module"`)은 webpj `www/package.json` 과 같은 이유로 둔다(최상위 CommonJS 와 구별).
- **번들** `elecpj/webpack.config.js`: webpj 의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 `createRequire` 로 빌려 써서 webpack 인스턴스를 하나로 맞춘다(자식 컴파일러의 의존성 클래스가 섞이지 않게). 출력은 `elecpj/app/dist/netstorm-electron.bundle.js` 이며 Git 에 넣지 않는다(webpj 와 달리 정적 배포가 아니고 배포 스크립트가 빌드부터 한다 — 사용자 결정 대기 D-EL-1).
- **이식 대응표** `elecpj/PORT_MAP.tsv` 와 `elecpj/tools/port-map-seed.mjs`: webpj 대응표의 제외 행과 `cpppj/src/root` 소스 묶음으로 만든다. `--check` 가 원천과의 차이를 보고하고 `--write` 는 사람 기록을 보존한다.
- **경계 검사** `webpj/tests/elecpj-separation.test.mjs`: `webpj/www` 소스가 elecpj 를 import·require 하지 않는지, webpj 번들 진입·출력이 그대로인지 확인한다(webpj 전체 회귀에 포함).

## 3. 범위 수치 (2026-12-01)

| 항목 | 수 | 비고 |
| --- | --- | --- |
| elecpj 대응표 | 210행 | mp 73 · edit 42 · host 37 · legacy 1(이식 안 함) · root 57(로컬 서버) |
| 로컬 서버 원천 | `cpppj/src/root` 82파일 · 약 3,700줄 | webpj 대응표에는 0행이었다. 서버 내장 요구(AGENTS)의 대상 |
| CP 변경 판정 대기 | 20행 | 웹 예비 판정은 모두 ①이지만 LAN 변경이 대부분이라 elecpj 에서는 ②(반영) 후보다. EL-9f 에서 elecpj 판정을 따로 기록한다 |
| 대응표 밖 cpppj 신규 | 46파일 | LAN 확장(`LanBattleRoutes`·`LanRecovery*`·`ModLan*` 등 14)은 EL-9 의 입력이다 |
| host 37행 | — | 화면 모드·해상도·FSR·GPU 표시는 EL-5/EL-6 에서 Electron 구현으로 대체(adapt), 동영상·CD·캡처/덤프 등은 EL-2c 에서 adapt/skip 판정 |

## 4. 단계 계획

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b(Windows 배포를 일찍 확인) → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 각 단계에서 함께 확인하고 마지막에 닫는다. 각 단계의 체크와 완료 기준은 LEFT_JOBS.webpj.md 의 elecpj 절에 있다.

| 단계 | 내용 | 완료 기준 요지 |
| --- | --- | --- |
| EL-1 | 실행 셸 검증(창 실행, 사용자 확인 필요) | 타이틀→메뉴→Tutorial1 시작·소리·글꼴·모드 iframe 동작, 콘솔 오류 0, 사용자 데이터 루트 밖에 새 폴더 없음, 외부 요청 없음 |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점 목록화와 등록 방식) | webpj 전체 회귀·L2 고정 시각 0픽셀 유지, elecpj 검사 통과 |
| EL-3 | 파일 저장(5·15차): 알려진 폴더·`$HOME/.netstorm`, cpppj 형식 options.cfg·진행, 읽기 전용 설치, 초기화 후 종료 | cpppj 와 같은 파일을 서로 읽고 쓰는 왕복, 초기화 뒤 최초 상태 재실행 |
| EL-4 | 로그 파일(7차) `logs/yyyyMMddHHmmss.log` | 렌더러 오류·프레임 예외·렌더러 프로세스 종료가 파일에 남음 |
| EL-5 | 해상도 목록·전체화면·종료 메뉴·전체화면 가장자리 스크롤 | cpppj 와 같은 목록, 전체화면 재실행 오류 없음 |
| EL-6 | 업스케일링(8차, a FSR 1.0 이식 또는 준하는 방식) · b 안티앨리어싱(후순위) | 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경 처리 |
| EL-7 | 4차 MCP(WebMCP 우선·미지원 시 electron-mcp-server) | 지원 판정 → 선택한 경로 연결 → 실제 조작/캡처/소리 포함 녹화·사용법(EL-7a~c) |
| EL-8 | Edit(5차 맵 목록·9차 시나리오): a 목록·파일 · b 편집 세션 · c 저장 · d Test Battle·english 자동 생성 · e 시나리오 편집 UI | cpppj 와 같은 fort/english 파일 왕복, Test Battle 진입·복귀 |
| EL-9 | LAN 멀티(3차): a 로컬 서버 · b TCP 전송 · c LAN UI·로비 · d 메타 장면 · e 전투 시작·재접속·저장 · f CP 변경·LAN 신규 파일 판정 · g 실물 검증 | elecpj 두 실행본 LAN 전투(사용자 확인), cpppj 와의 교차 접속은 추가 확인 |
| EL-10 | 10차 중 멀티·Edit 관련 버그 재판정 | webpj 제외 13건의 elecpj 판정 기록 |
| EL-11 | 배포: a 패키징 도구·배치(Netstorm 실행 파일·원본 아이콘·resources/data·fonts) · b Windows x64/ARM64 bat · c 리눅스 x64/ARM64 sh · d 맥 arm64 sh | 각 ZIP 압축 해제 후 실행 |
| EL-12 | 보안·외부 접속: CSP(모드 iframe·Worker 호환), 탐색 차단, 외부 접속 문서 | 문서와 검사 |
| EL-13 | 문서: 사용법·README 공통 상태 | 일괄 갱신 |

## 5. 알려진 위험

- **리눅스 압축본 실행:** ZIP 은 `chrome-sandbox` 의 SUID 권한을 보존하지 않고, 비특권 user namespace 를 막는 배포판(예: Ubuntu 24.04)에서는 그대로 실행되지 않을 수 있다. EL-11c 에서 대응(실행 스크립트 옵션·AppImage 등)을 정한다.
- **맥 서명:** 패키징하면 원래 서명이 깨지므로 macOS 에서 ad-hoc 서명을 다시 해야 한다. 공증하지 않으므로 사용자가 처음 실행할 때 경고를 해제해야 한다.
- **WebMCP:** webpj 의 WebMCP 검증(E1372)은 Document API 를 지원하는 Chromium 에서 했다. Electron45.5.0의 지원/활성 가능 여부를 EL-7a에서 확인하고 미지원이면 지정된 electron-mcp-server를 쓴다(E1515).
- **CSP:** 모드 실행기는 sandbox srcdoc iframe 안에서 Blob Worker 를 만든다. 상위 문서 CSP 가 iframe 에 상속되므로, CSP 는 이 경로와 함께 검증하는 EL-12 에서 넣는다.

## 6. 사용자 결정과 남은 대기

- **D-EL-1** elecpj 렌더러 번들을 Git 에 넣지 않는다(이번 단위 기본값). webpj 처럼 추적하려면 `.gitignore` 와 신선도 검사를 추가한다.
- **D-EL-2** 인트로 영상: cpppj 에는 있고 webpj 는 제외(E1202)했다. AGENTS elecpj 항목에 언급이 없어 지금은 제외로 둔다. → 2026-12-26 사용자 지시로 해제하고 [E3035](elecpj-intro-movie-3035-20261226.md)에서 구현했다.
- **D-EL-3 확정(E1515).** 수정 AGENTS.md `29286ba26`와 2026-12-01 사용자 지시에 따라 Electron45 WebMCP 미지원 시 electron-mcp-server를 사용한다. 로컬 설치/동봉·Netstorm 전용 CDP 대상·Node 격리와 실제 소리 포함 녹화까지 EL-7a~c에서 검증한다. [결정 근거](elecpj-webmcp-fallback-20261201.md)
- **AGENTS 남은 줄:** 별도 실행 파일 문서화(182줄)·`wepbj` 오타(183줄)·주석 규칙 대상(195줄)·작업 전 읽을 문서에 LEFT_JOBS.webpj.md 누락(196줄)·배포 스크립트 규칙 대상(206줄)·진행 요약 대상(213줄)에 elecpj 가 아직 없다. 이 단위는 elecpj 코드에도 주석 규칙을 적용했다.

## 7. 검증 (E1506)

창을 띄우는 실행은 하지 않았다(DESKTOP-HJOW 는 실행 확인 예외 호스트가 아니며 EL-1 의 범위다).

| 검사 | 결과 |
| --- | --- |
| `node --test "tests/*.test.mjs"`(elecpj) | 10/10 통과 — 구조·보안 기본값·IPC 이름 대조·주소 해석(이탈 거부)·패키징 글꼴 위치·사용자 데이터 루트·webpack 출력·대응표 규칙/원천 일치 |
| `npm --prefix elecpj run lint` | 통과 |
| `node tools/port-map-seed.mjs --check` | 210행, 원천과 일치 |
| `npm --prefix elecpj run build` | 성공. `netstorm-electron.bundle.js` 5,884,129바이트(webpj 번들 5,883,891바이트보다 238바이트 큼), 모드 실행기 봉투 포함, `netstormHost` 는 elecpj 번들에만 있음 |
| webpj 번들 | 바이트 변화 없음(`git diff` 없음) |
| `npm --prefix webpj run lint` | 통과 |
| webpj `elecpj-separation`·`bundle-fresh`·`fixture-manifest` | 6/6 통과 |

**실패와 교정.**
1. 첫 빌드가 `ses`·`@stdlib/*`·`@endo/*` 해석 실패로 멈췄다. 이 PC 의 `webpj/node_modules` 가 2026-11-28 의존성 추가 전 상태였다(webpj 자체 빌드도 같은 상태). `npm --prefix webpj install` 로 잠금 파일 기준 193패키지를 보충했고 `package.json`·`package-lock.json` 은 바뀌지 않았다.
2. 둘째 빌드가 `src/bootstrap-electron.js` 의 `import` 를 CommonJS 로 해석해 실패했다. `elecpj/src/package.json`(`"type": "module"`)을 추가해 해결했다.
3. 주소 해석 검사에서 `/data/%2e%2e/%2e%2e/secret` 을 거부로 기대했으나, URL 파서가 점 조각을 먼저 정규화해 `app/secret`(폴더 안)으로 해석했다. 이탈이 아니므로 기대값을 고치고, 디코딩 뒤 이탈(`%2e%2e%2f`·`%5c`) 거부 검사를 더했다.

**잠금 파일.** `npm install --ignore-scripts` 로 `elecpj/package-lock.json` 을 만들었다(Electron 45.5.0, 14항목). Electron 실행 파일 내려받기(postinstall)는 EL-1 에서 일반 `npm --prefix elecpj install` 로 한다.
