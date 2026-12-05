# elecpj — NetStorm 11.01 Electron 판

webpj(웹 판)의 게임 소스를 그대로 공유하고, 웹에서 뺀 기능(커스텀 맵 Edit, LAN 멀티플레이, 게임 종료, 해상도·전체화면, 파일 저장·로그, 업스케일링)을 더하는 데스크톱 판이다. Windows(x86-64·ARM64), 리눅스(x86-64·ARM64), 맥(애플실리콘)을 대상으로 한다. 요구 사항의 기준은 [AGENTS.md](../AGENTS.md)의 elecpj 항목이고, 진행 상태와 남은 단계는 [LEFT_JOBS.webpj.md](../LEFT_JOBS.webpj.md)의 elecpj 절, 설계 근거는 [elecpj 계획](../docs/elecpj-plan-20261201.md)이다.

> 현재 단계(2026-12-06 E1783 제품 일반 World 준비 API): **EL-0~EL-4 완료, EL-5·8·9·11 일부(상위 5/14).** Edit 목록/로딩·기존/신규 편집·저장/CPP 교차·객체/섬/지형·Test Battle·시나리오 UI, 내장 Root 서버57단위, Client TCP/UDP 전송과 장기 수명·검색/로그인·CS·Native 전체 저장·일반 Fort/이름/옵션 State6·Connect0을 지원한다. 실제 TCP/MOD 대기실 백엔드(E1759), LAN 선택·주소 확정/취소 복귀(E1760), 대기실 화면/owner·MOD 고정·한 번 next7/Zone 예약(E1761), 메인 Multiplayer와 실제 개발/배포 두 앱의 입장·명단·취소·실패/재참가·포트 재사용/종료(E1762)를 연결했다. 일반 전투 시작 앞단은 완료 규칙·상태 시작 수신/소유 복제(E1763~E1764), State7 캡처/Native 저장·World/owner(E1765~E1766), Login 후반·공통 Begin/비동기 State7(E1767~E1768), 자기/원격 Fort 수신·참가자 섬(E1769~E1772), 일반 중앙섬·거주 구역/군도/Graph(E1773), 고정 Surrounded 지역 Template 읽기/전체 배치/지형/객체·반납과 실제72h metadata(E1774)를 CPP 사례와 대조했다. CPP reader 관문 결함도 제품1448에서 교정했다. 정기 전체는 Electron1,475(E1783)·웹 Node26 7,177(E1780)·웹 Node22 7,173(E1776) 통과다. 같은 Native Client의 FortDescend/전체 저장 API는 E1775에서 CPP15사례/17호출·실제 facade와 대조했다. 직접 Native Join/선행 전체 저장 입력 API는 E1776에서 CPP25사례 전체720BYTE·현재 전역·실제 기록 파일과 실제 App·관련98 검사를 대조했다. 일반 완료 타이머는 E1777에서 CPP24사례/26호출·관련121·반납을 대조했다. E1778은 공개 Session 전송 대여·일반 모듈 준비/Front 공장·World Promise를 CPP18사례·실제 World/편집 World26·관련103·웹95/63/130으로 검증하고 내부 type1 접속 통지와 실행 pin 중 World 반납을 교정했다. E1779는 State8의 실제 OS Promise와 owner/상태 물리 검사 뒤 next9/phase8을 확정하도록 연결했다(x8633행 포함 집중43·실제 TCP3포함 관련44·웹89·메타118). E1780은 CPP32사례의976BYTE/부분 쓰기·현재 전역·SP 진단과 실제 General Front 저장 타이머를 연결했다(집중36·관련84·웹80). E1781은 같은 FileNames·main/preload·사용자 고정 파일 writer를 연결해 실제 Session/Front976BYTE·Native 전체 읽기/삭제·부분 파일/오류와 대여를 집중53개로 검증했다. E1782는 실제 Client/전체 World의 시계·기록·실행·Source/coordinator 공장을 연결했다(실제 App/TCP 집중4 포함 관련30·웹/대응표32·lint). E1783은 실제 대기실 요청·현재 파일/장기 자료·새 World/전송과 비동기 State7~8 준비 API를 조립했고 포트 실패의 커서 반납을 교정했다(집중3 포함 관련32·Client/편집41·웹27·lint/빌드). 다음 E1784는 일반 대기/중단 UI·완료 HUD/입력과 메뉴 Start 자동 소비(EL-9e1c2d2b2b2)를 진행하고 Guide/Gump·ViewMeta 제품 입력(c4b2/c)으로 돌아가며, 대기실 Start 뒤 실제 전투·메타 장면/재접속·실제 검색 두 앱 마감, 편집 일부 확인·업스케일링·MCP·버그·비 Windows 배포·보안은 남았다. 상세 범위와 검증 주기는 [인계7절](../LEFT_JOBS.webpj.md#elecpj)을 따른다.

## 폴더 구조

```
elecpj/
  main/             메인 프로세스. 창·앱 주소·권한·IPC, 저장·로그·Edit 파일, LAN 소켓과 내장 서버의 OS 장치/worker.
    main.js         창 및 netstorm-app://game/ 프로토콜, IPC와 종료 수명을 연결하는 진입점.
    app-paths.js    화면·자료·글꼴과 사용자 데이터 경로 규칙.
    local-root-service.js  내장 로컬 서버의 시작·상태·종료 관리.
    root-presence.js / local-root-presence-query.js / root-presence-root.js  실제 내장 worker의 로컬 존재 IPC와 Windows cpppj Root 창 조회.
    lan-socket-session.js  렌더러의 제한된 MessagePort 요청을 실제 LAN 소켓에 연결.
  preload/
    preload.js      sandbox에서 저장·화면·Edit·LAN 등 제한된 window.netstormHost API를 노출한다.
  src/              렌더러 전용 소스(브라우저 ES 모듈). webpj/www 를 import 해서 함께 묶인다.
    bootstrap-electron.js   렌더러 진입. webpj 의 Netstorm 을 만들어 시작한다.
    platform/host-bridge.js window.netstormHost 를 얻는 단일 통로.
    platform/       저장·화면·편집·네트워크 등 플랫폼 어댑터.
    editor/         편집기 및 시나리오, 저장 상태 관련 구현.
    network/        Client TCP/UDP 전송, 검색·접속과 LAN 프로토콜.
    root/           앱에 내장되는 로컬 Root 서버의 게임 로직.
    host/           메인 프로세스가 사용하는 설정·편집 목록·서버 코덱.
  app/
    index.html      렌더러 문서와 게임 진입점.
    dist/           렌더러 및 메인용 코덱 번들(Git 제외).
  tests/            Node 검사(창을 띄우지 않음).
  tools/            패키징·실제 창 검사·대응표·C++ 관측 도구.
  PORT_MAP.tsv      webpj 가 이식하지 않은 cpppj 단위(멀티·Edit·호스트·로컬 서버)의 elecpj 이식 대응표.
  webpack.config.js / webpack.host.config.js  렌더러와 메인용 코덱 번들 설정.
  eslint.config.cjs elecpj 범위 ESLint 설정.
```

## 공유 원칙

- 게임 코어는 `webpj/www` 하나뿐이다. elecpj 전용 코드는 이 폴더에만 두고, `webpj/www` 는 elecpj 를 import 하지 않는다(`webpj/tests/elecpj-separation.test.mjs` 가 검사). webpj 는 지금처럼 `www` 폴더를 그대로 배포한다.
- webpj 가 "웹 범위 밖"으로 명시 오류를 던지는 지점은 주입된 구현이 있으면 호출하고 없으면 같은 오류를 유지하는 확장 지점이다. 웹은 Electron 구현을 주입하지 않는다.
- 공유 소스를 고친 단위는 webpj 와 elecpj 양쪽 검사를 모두 통과해야 한다.
- 렌더러 진입점은 `new Netstorm({ platform })`에 기능 선언과 로컬 글꼴·저장·Edit·LAN 등의 플랫폼 제공자를 주입한다. LAN 메뉴와 전투는 아직 완성되지 않았다. [검증](../docs/elecpj-platform-declaration-20261201.md)
- 렌더러·모드 실행 환경에는 Node.js API 를 노출하지 않는다(contextIsolation·sandbox·nodeIntegration 꺼짐). 자동 업데이트·충돌 보고 업로드는 쓰지 않는다.
- 게임 저장 프로필을 `NETSTORM_USER_DATA`로 분리해도 내장 서버 존재 조회는 같은 OS 사용자의 표준 Netstorm 폴더를 공유한다. 검사 전용 `NETSTORM_ROOT_PRESENCE_DATA`는 공통 존재 IPC만 격리하며, `smoke-lan-port.mjs`·`smoke-local-root.mjs`는 새 결과 폴더 안의 값을 자동 지정한다. 서버 작업 파일·설정은 각 게임 프로필에 저장한다.

## 준비와 명령

webpj 의존성이 먼저 설치돼 있어야 한다(빌드·lint 도구를 빌려 쓴다).

```powershell
npm --prefix webpj install          # webpj 의존성(webpack·eslint·모딩 패키지)
npm --prefix elecpj install         # Electron(실행 파일 내려받기 포함)
npm --prefix elecpj run build       # 렌더러 번들과 메인용 코덱 번들 생성
npm --prefix elecpj run build:host  # 메인용 코덱 번들만 생성
npm --prefix elecpj run build:dev   # 개발용 렌더러와 메인용 코덱 번들 생성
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
- `platform.extensions.register(키, 함수)`는 앱별 호스트 구현을 등록하고 자신의 해제 함수를 반환한다. 미등록 경로는 원래 오류/동작을 유지한다. 연결 상태와 남은 경계는 [인계7절](../LEFT_JOBS.webpj.md#elecpj)을 따른다. [경계·host37행 판정](../docs/elecpj-host-boundaries-20261201.md)
