# elecpj — NetStorm 11.01 Electron 판

webpj(웹 판)의 게임 소스를 그대로 공유하고, 웹에서 뺀 기능(커스텀 맵 Edit, LAN 멀티플레이, 게임 종료, 해상도·전체화면, 파일 저장·로그, 업스케일링)을 더하는 데스크톱 판이다. Windows(x86-64·ARM64), 리눅스(x86-64·ARM64), 맥(애플실리콘)을 대상으로 한다. 요구 사항의 기준은 [AGENTS.md](../AGENTS.md)의 elecpj 항목이고, 진행 상태와 남은 단계는 [LEFT_JOBS.webpj.md](../LEFT_JOBS.webpj.md)의 elecpj 절, 설계 근거는 [elecpj 계획](../docs/elecpj-plan-20261201.md)이다.

> 현재 단계(2026-12-04 E1704 완료·사용자 일시 중지): **EL-0~EL-4 완료, EL-5·8·9·11 일부(상위5/14).** 실제 Edit 목록/최초 이관 로딩창·기존/신규 편집·Save as·메인 메뉴 복귀·다리/객체/섬/지형 편집·Test Battle 진입/복귀·시나리오 편집/저장과 CPP Fort 양방향 교차 열기를 지원한다(E1526~E1631). 내장 서버는root57 중port45·adapt12·partial0(E1632~E1692)이며 실제 TCP/UDP와 CPP 관측을 대조했다. 제어 수신/옵션/설명·이동·실제 비동기 종료·준비/퇴장·전투 시작/재배치·CCh 로그인·관리자 명령·채팅과 실제 관리 파일 저장소·명령 페이지·공통 추출·길드 저장/입력·현재 관리 표/뉴스 감시·길드/가입 요청 관리·명령 숫자/페이지 이동·관리자 페이지·전체87h 길드/페이지 명령·실제 CCh/공유 파일 고정 부모·원격 세션·실제 printf/고정 생성·4세션 관리 서버·Root 인사/LAN 공지·실제 진단/고정 제어·시작/종료 수명·실제 OS/Registry 장치·같은 실제 서버 owner·내부 worker·보호 preload 서버 기동/reset/종료까지 연결했다. 정기 웹 Node26/22 각7,143·Electron724과 실제 개발 앱/창 닫기·최종 x64 배포 창의 서버 수명 검사를 통과했다. TCP 부분 frame/집합/잔량(CPP12·집중9·Electron738/lint)을 이식했다. 실제 MessagePort TCP 세션과 renderer 실제 완료 기반 IO도 이식했다(E1694~E1695, 집중5/관련46/lint·개발/배포 두 앱, 묶음 Electron751/웹 Node26/22 각7,143 통과). 실제 앱의 보호 preload 포트 인계·문서 교체/reload·게임/창 닫기도 검증했다(E1696). 일반 Client TCP의 현재 Node/Registry/observer/수명도 이식했다(E1697, CPP11·집중7/관련30·lint). 연결 실행 장부/최초 세대·수신기 실제 진입을 C++9관측/관련34/lint로 확인했다(E1698). 실제 소켓 지연 FIFO/EOF Native2 반납도 이식했다(E1699, CPP8·집중16/관련39/lint·E1697~1699 Electron767). MOD LAN 구성/깊은 전투 사본도 CPP CNG29/관련22/lint·웹 Node26 7,143으로 확인했다(E1700). 입장 합의 codec의 부분 wire/Ready/거부/seed/기존 Native 호환은 CPP15/관련29/lint로 확인했다(E1701). 실제 TCP 입장 정책도 CPP10/관련64/lint·개발 두 창 비동기 개시/종료·묶음 Electron789로 확인했다(E1702). hostname의 OS 첫 IPv4/실제 포트 조회·송수신도 CPP15/관련67/lint로 확인했다(E1703). 개별 LAN bind/backlog31과 Root 기본4 보존도 CPP9/집중32/관련87/lint·정기 웹 Node26/22 각7,143으로 확인했다(E1704). 사용자 요청에 따라 이 단위의 문서·로컬 커밋 후 goal을 일시 중지하며 재개 지점은 미착수 E1705 UDP 탐색 전송이다. 다음 Electron 전체는3단위 주기에 따라 E1705다. LAN 클라이언트 제품 결합·로비·전투와 편집 확인·FSR·MCP·버그·비 Windows 배포·보안이 남았다. 자세한 진행/사용자 확인은 [인계7절](../LEFT_JOBS.webpj.md#elecpj)을 따른다. Electron 창 시험에는 AGENTS 실행 확인 규칙을 적용한다.

## 폴더 구조

```
elecpj/
  main/             메인 프로세스(Node.js). 창·앱 전용 주소·IPC 처리기, 파일 저장·로그·Edit 파일, 로컬 서버의 OS 장치(`root-*`).
    main.js         진입점. 창 생성, netstorm-app://game/ 주소 처리, 권한·외부 링크 정책, IPC(host-info·quit).
    app-paths.js    경로 규칙(화면·자료·글꼴 폴더, 주소→파일 해석, 사용자 데이터 루트). Electron 없이 시험한다.
  preload/
    preload.js      sandbox preload. window.netstormHost(kind·info·quit)만 렌더러에 공개한다.
  src/              렌더러 전용 소스(브라우저 ES 모듈). webpj/www 를 import 해서 함께 묶인다.
    bootstrap-electron.js   렌더러 진입. webpj 의 Netstorm 을 만들어 시작한다.
    platform/host-bridge.js window.netstormHost 를 얻는 단일 통로.
  app/
    index.html      렌더러 문서. app/dist 의 번들 하나만 불러온다.
    dist/           빌드 산출물(Git 제외).
  tests/            Node 검사(창을 띄우지 않음).
  tools/
    port-map-seed.mjs  elecpj 이식 대응표 생성·대조 도구.
  PORT_MAP.tsv      webpj 가 이식하지 않은 cpppj 단위(멀티·Edit·호스트·로컬 서버)의 elecpj 이식 대응표.
  webpack.config.js 렌더러 번들 설정(webpj 의 webpack·플러그인을 빌려 씀).
  eslint.config.cjs elecpj 범위 ESLint 설정.
```

## 공유 원칙

- 게임 코어는 `webpj/www` 하나뿐이다. elecpj 전용 코드는 이 폴더에만 두고, `webpj/www` 는 elecpj 를 import 하지 않는다(`webpj/tests/elecpj-separation.test.mjs` 가 검사). webpj 는 지금처럼 `www` 폴더를 그대로 배포한다.
- webpj 가 "웹 범위 밖"으로 명시 오류를 던지는 지점은 EL-2 에서 "주입된 구현이 있으면 부르고, 없으면 같은 오류"인 확장 지점으로 바꾼다. 웹은 아무것도 주입하지 않으므로 동작이 그대로다.
- 공유 소스를 고친 단위는 webpj 와 elecpj 양쪽 검사를 모두 통과해야 한다.
- 렌더러 진입점은 `new Netstorm({ platform })`에 기능 선언·일본어 로컬 글꼴 제공자를 주입한다(EL-2a). 웹 기본값의 화면·덤프는 기존 오라클과 같다. 저장소·Edit·LAN은 각 후속 단계에서 연결한다. [검증](../docs/elecpj-platform-declaration-20261201.md)
- 렌더러·모드 실행 환경에는 Node.js API 를 노출하지 않는다(contextIsolation·sandbox·nodeIntegration 꺼짐). 자동 업데이트·충돌 보고 업로드는 쓰지 않는다.

## 준비와 명령

webpj 의존성이 먼저 설치돼 있어야 한다(빌드·lint 도구를 빌려 쓴다).

```powershell
npm --prefix webpj install          # webpj 의존성(webpack·eslint·모딩 패키지)
npm --prefix elecpj install         # Electron(실행 파일 내려받기 포함)
npm --prefix elecpj run build       # 렌더러 번들 → elecpj/app/dist/netstorm-electron.bundle.js
npm --prefix elecpj test            # Node 검사(창 없음)
npm --prefix elecpj run lint
npm --prefix elecpj run port-map    # 이식 대응표와 원천(webpj 제외 행·cpppj/src/root) 대조
npm --prefix elecpj run boundaries  # 직접 제외 오류와 경계 표지/소스 해시 대조
npm --prefix elecpj start           # 게임 창 실행 — AGENTS 실행 확인 규칙 대상
npm --prefix elecpj run test:shell  # 실제 창 시작·Tutorial1·글꼴·음향·모드 검사(같은 확인 규칙 적용)
npm --prefix elecpj run test:quit   # 실제 종료·취소·창 닫기·초기화·저장 재실행 검사(같은 확인 규칙 적용)
npm --prefix elecpj run test:display # 실제 두 언어 해상도 즉시 적용·같은 미션 유지·저장 재실행 검사
```

## 패키지 폴더 만들기

의존성을 설치하고 두 프로젝트의 운영 번들을 만든 뒤 다음 명령을 실행한다. 패키징에는 고정된 Electron 런타임을 내려받을 수 있는 인터넷 연결이 필요하며, 완성된 게임 실행에는 다운로드가 없다.

```powershell
npm --prefix webpj run build
npm --prefix elecpj run build
node elecpj/tools/package.mjs --platform win32 --arch x64
```

지원 조합은 `win32/x64`, `win32/arm64`, `linux/x64`, `linux/arm64`, `darwin/arm64`다. 맥 패키지는 macOS에서 만든다. 마지막 JSON의 `directory`가 `elecpj/out/packages/build-*/Netstorm-대상-아키텍처` 폴더를 가리킨다. 기존 폴더는 덮어쓰지 않는다. Windows에서는 폴더 전체를 옮겨 `Netstorm.exe`를 실행한다. `resources/data`와 실행 파일 옆 `fonts`도 필요하다(맥은 `Netstorm.app/Contents/Resources/fonts`). `licenses`·`LICENSE-Netstorm.txt`·Electron 고지와 글꼴 허가문을 함께 배포한다.

도구는 자산 매니페스트 509개 파일의 크기·SHA-256, 글꼴 위치, 원본 ICO의 두 프레임과 Windows 실행 파일의 아이콘 바이트, PE 아키텍처, 개발 의존성 비포함을 검사한다. Windows x64의 실제 메뉴·1-1 진입·저장·종료를 확인했다. 다른 OS/아키텍처의 실제 실행은 후속 단계다. [검증 기록](../docs/elecpj-packaging-20261201.md)

Windows ZIP은 다음 bat로 만든다. 파일명까지 포함한 저장 경로를 인수로 주거나, 인수 없이 실행해 입력한다. 입력이 비어 있으면 취소한다. 같은 이름의 파일이 있으면 보존하고 실패한다. 빌드 실패·패키징 실패·압축 실패도 종료코드1이다.

```powershell
elecpj\package-windows-x64.bat "H:\배포\Netstorm-x64.zip"
elecpj\package-windows-arm64.bat "H:\배포\Netstorm-arm64.zip"
```

두 스크립트는 웹·Electron 운영 번들을 순서대로 빌드하고 아키텍처에 맞는 Electron을 묶는다. ZIP 전체를 새 폴더에 압축 해제한 뒤 그 안의 `Netstorm.exe`를 실행한다. 별도 Node.js 설치는 필요하지 않으며 `fonts`·`resources`·런타임 DLL 등 동봉 파일 전체를 유지한다. 저장은 설치 폴더가 아닌 사용자 Saved Games 경로로 간다.

x64 ZIP 압축 해제 후 실제 실행과 ARM64 ZIP 압축 해제 정적 검사를 마쳤다. ARM64 실제 실행은 대상 장치 확인으로 남는다. [Windows 배포 검증](../docs/elecpj-windows-distribution-20261201.md)

## 실행 경로와 저장

- 편집용 기존 loose 맵/시나리오는 배포판 `resources/editor-maps/d`(개발은 보호된 `originals/d`)에서 읽고 사용자 `CustomMaps/d`에 최초 이관한다. 일반 미션 자료 `resources/data`와 분리돼 있다. 목록 IPC·이관 장부/삭제 표식과 종료 때 lease 반납을 확인했고, 메뉴 연결(E1530)과 최초 이관 로딩창·진행률(E1606)도 마쳤다. [목록 IPC 검증](../docs/elecpj-editor-catalog-ipc-20261201.md)

- 원본 ICO를 favicon과 Windows 창16/32픽셀 아이콘으로 사용한다. 실제 배포 창의 두 아이콘은 원본과 차이0픽셀이며 다른 플랫폼의 창은 원본32픽셀 PNG를 사용한다. [검증](../docs/elecpj-icons-20261201.md)

- 렌더러 주소는 `netstorm-app://game/index.html` 이다. `/data/` 는 게임 자료(개발 실행은 `webpj/www/data` 를 그대로 읽음), `/data/fonts/` 는 글꼴(배포판은 실행 파일 옆 `fonts`, 맥은 `Netstorm.app/Contents/Resources/fonts`), 나머지는 `app/` 이다. 폴더 밖으로 나가는 주소는 404 다.
- 사용자 데이터 루트는 Windows `%USERPROFILE%\Saved Games\Netstorm`, 리눅스·맥 `$HOME/.netstorm` 이다. Electron 자체 프로필(Chromium 캐시·저장소·충돌 덤프 폴더)도 그 아래 `ElectronProfile` 로 옮겼다(AGENTS 5차: 자동 생성 파일은 모두 이 루트 아래).
- 독립 검사에는 `NETSTORM_USER_DATA`에 절대 경로를 지정할 수 있다. 실제 창 검사 도구는 `elecpj/out/shell-*` 아래에 별도 저장소·PNG·JSON 보고서를 만들며 기존 사용자의 진행을 변경하지 않는다. [EL-1 검증](../docs/elecpj-shell-verification-20261201.md)
- 설정·진행은 cpppj 호환 `Saves/options.cfg`, 모드는 `Saves/electron-user-state.json`, 색표는 `Cache/!color.dat`에 저장한다. 중간 JSON 이관·실제 C++ 왕복·확인된 Reset All 후 종료·재실행 최초 상태·읽기 전용 설치를 확인했다. [설정 호환](../docs/elecpj-native-options-20261201.md) · [초기화](../docs/elecpj-reset-all-20261201.md) · [색표](../docs/elecpj-color-cache-20261201.md)
- 경고/오류는 사용자 `logs/yyyyMMddHHmmss.log`에 UTF-8로 기록한다. 정상 활동1024개를 보관하다 첫 경고 이상에서 이전 활동/원인/스택/문맥과 함께 파일을 만든다. main/renderer 비정상 종료는 기록 후 종료하며 일반 프레임 오류는 기존 다음 프레임 진행을 유지한다. 독립 강제 오류 검사는 `node elecpj/tools/smoke-logging.mjs`이며 실제 창 실행 확인 규칙을 적용한다. [로그 검증](../docs/elecpj-error-logging-20261201.md)
- 메인 메뉴의 Quit와 게임 메뉴의 Quit Game이 동작한다. 전투 중에는 포기 확인/취소를 거치며 창 닫기는 cpppj처럼 확인을 생략한다. 대기 중 모드 설치·종료 사건과 설정/진행 저장을 마친 뒤 정상 종료한다. [종료 검증](../docs/elecpj-quit-20261201.md)
- 두 Options 메뉴의 Resolution에서 일반7개 해상도를 선택하면 창 크기·논리 화면이 재실행 없이 즉시 바뀐다. 미션 진행은 유지하고 cpppj 호환 SCREENW/H를 저장해 다음 실행에도 복원한다. 업스케일 출력은 EL-6에서 추가한다. [해상도 검증](../docs/elecpj-resolution-20261201.md)
- `platform.extensions.register(키, 함수)`는 앱별 호스트 구현을 등록하고 자신의 해제 함수를 반환한다. 미등록 경로는 원래 오류/동작을 유지한다. 파일 초기화·종료·관련 안내 제공자가 연결됐고, 비미션 전송 생성/메타 이름 조회의 실제 Edit/LAN 제공자는 후속 단계다. [경계·host37행 판정](../docs/elecpj-host-boundaries-20261201.md)
