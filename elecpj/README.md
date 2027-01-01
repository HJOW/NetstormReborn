# elecpj — NetStorm 11.01 Electron 판

webpj(웹 판)의 게임 소스를 그대로 공유하고, 웹에서 뺀 기능(커스텀 맵 Edit, LAN 멀티플레이, 게임 종료, 해상도·전체화면, 파일 저장·로그, 업스케일링)을 더하는 데스크톱 판이다. Windows(x86-64·ARM64), 리눅스(x86-64·ARM64), 맥(애플실리콘)을 대상으로 한다. 요구 사항의 기준은 [AGENTS.md](../AGENTS.md)의 elecpj 항목이고, 진행 상태와 남은 단계는 [LEFT_JOBS.webpj.md](../LEFT_JOBS.webpj.md)의 elecpj 절, 설계 근거는 [elecpj 계획](../docs/elecpj-plan-20261201.md)이다.

> 현재 단계(2027-01-02 E3096): 개발 실행과 Windows x64·리눅스 x64·맥(Apple Silicon) 배포본에서 싱글플레이·새 캠페인 "Twisted Tide"·스커미시·Edit·LAN 전투와 재접속, 인트로 영상, 최종 엔딩, FSR 1.0·안티앨리어싱, 향상된 에셋(18차), 모드 관리와 단독 Node.js 서버(19차)가 동작한다. cpppj·dotnetpj와의 교차 접속은 한 PC에서 확인했다. 다른 네트워크의 참가자를 받는 서버는 구현했고 실제 확인은 남았다. 그 밖에 PC 두 대의 메타 전투, 다른 GPU·다중 모니터, Windows·리눅스 ARM64 실행, 맥의 LAN 전투와 소리, 편집기 유닛·다리 배치의 사용자 확인이 남았다. 작업 순서와 검증 수치는 [인계 문서](../LEFT_JOBS.webpj.md)를 따른다.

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
  server/           AGENTS 19차 단독 로컬 서버 진입(netstorm-server.cjs). Electron 없이 Node로 내장 서버 본체를 실행한다.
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

## LAN 두 실행본 확인

직접 확인하는 순서와 항목은 [LAN 확인 절차](../docs/elecpj-lan-user-check-20261222.md)에 있다. 같은 PC에서 두 개를 띄울 때는 `NETSTORM_USER_DATA`를 나누고, 참가자 폴더의 게임 포트를 `node elecpj/tools/set-lan-game-port.mjs <폴더> 6798`로 바꿔야 한다. `options.cfg`의 `gameServerPort`·`lanLobbyPort`·`lanServerAddress`는 cpppj와 같은 키로 읽고, 서버 주소는 입력할 때 저장한다.

## 단독 로컬 서버(19차)

배포 ZIP에서는 게임 실행 파일 옆의 `run-server.bat`(Windows) / `run-server.sh`(리눅스·맥)를 실행한다(Node.js 22.13 이상 필요). 저장소에서 게임 창 없이 cpppj `R.exe` 역할의 로컬 서버만 띄울 때는 `npm --prefix elecpj run build:host` 뒤 `node elecpj/server/netstorm-server.cjs`(기본 포트 6800·검색 8998, 끝내기 `stop`/Ctrl+C)를 쓴다. 인자와 파일 위치는 [단독 서버 사용법](../docs/elecpj-standalone-server-usage.md)에 있다.

단독 서버와 게임 내장 서버는 기본으로 다른 네트워크의 참가자도 받는다. 열어야 할 포트와 끄는 방법(`--allow-remote 0`, `options.cfg`의 `rootAllowRemoteConnections=0`)은 [사용법의 해당 절](../docs/elecpj-standalone-server-usage.md#다른-네트워크의-참가자-받기)에 있다.

## 패키지 폴더 만들기

의존성을 설치하고 두 프로젝트의 운영 번들을 만든 뒤 다음 명령을 실행한다. 패키징에는 고정된 Electron 런타임을 내려받을 수 있는 인터넷 연결이 필요하며, 완성된 게임 실행에는 다운로드가 없다.

```powershell
npm --prefix webpj run build
npm --prefix elecpj run build
node elecpj/tools/package.mjs --platform win32 --arch x64
```

지원 조합은 `win32/x64`, `win32/arm64`, `linux/x64`, `linux/arm64`, `darwin/arm64`다. 맥 패키지는 macOS에서 만든다. 마지막 JSON의 `directory`가 `elecpj/out/packages/build-*/Netstorm-대상-아키텍처` 폴더를 가리킨다. 기존 폴더는 덮어쓰지 않는다. Windows에서는 폴더 전체를 옮겨 `Netstorm.exe`를 실행한다. `resources/data`와 실행 파일 옆 `fonts`도 필요하다(맥은 `Netstorm.app/Contents/Resources/fonts`). `licenses`·`LICENSE-Netstorm.txt`·Electron 고지와 글꼴 허가문을 함께 배포한다. 모드 개발 문서 `moddev`도 실행 파일(맥은 `Netstorm.app`) 옆에 들어간다.

도구는 자산 매니페스트 509개 파일의 크기·SHA-256, 글꼴 위치, 원본 ICO의 두 프레임과 Windows 실행 파일의 아이콘 바이트, PE 아키텍처, 개발 의존성 비포함을 검사한다. Windows x64의 실제 메뉴·1-1 진입·저장·종료를 확인했다. Linux x64도 Debian Wayland/X11에서 메뉴·미션·저장·종료를 확인했다(E2351). 맥(Apple Silicon)은 메뉴·미션·편집·저장·종료를 확인했다([E3096](../docs/elecpj-macos-3096-20270102.md)). Windows·Linux ARM64의 실제 실행은 후속 단계다. [검증 기록](../docs/elecpj-packaging-20261201.md)

Windows ZIP은 다음 bat로 만든다. 파일명까지 포함한 저장 경로를 인수로 주거나, 인수 없이 실행해 입력한다. 입력이 비어 있으면 취소한다. 같은 이름의 파일이 있으면 보존하고 실패한다. 빌드 실패·패키징 실패·압축 실패도 종료코드1이다.

매니페스트에 등록된 글꼴·허가문은 `webpj/www/data/fonts`의 검증된 바이트로 동봉하며, 추가 글꼴은 최상위 `fonts`에서 함께 복사한다. 이전 체크아웃의 `fonts/Galmuri11-LICENSE.txt`에 CRLF 줄바꿈이 남아 있어도 ZIP을 만들 수 있다. 공개 복사본이 손상된 경우에는 해시 검사 오류로 중단한다.

```powershell
elecpj\package-windows-x64.bat "H:\배포\Netstorm-x64.zip"
elecpj\package-windows-arm64.bat "H:\배포\Netstorm-arm64.zip"
```

두 스크립트는 웹·Electron 운영 번들을 순서대로 빌드하고 아키텍처에 맞는 Electron을 묶는다. ZIP 전체를 새 폴더에 압축 해제한 뒤 그 안의 `Netstorm.exe`를 실행한다. 별도 Node.js 설치는 필요하지 않으며 `fonts`·`resources`·런타임 DLL 등 동봉 파일 전체를 유지한다. 저장은 설치 폴더가 아닌 사용자 Saved Games 경로로 간다.

x64 ZIP 압축 해제 후 실제 실행과 ARM64 ZIP 압축 해제 정적 검사를 마쳤다. ARM64 실제 실행은 대상 장치 확인으로 남는다. [Windows 배포 검증](../docs/elecpj-windows-distribution-20261201.md)

Linux ZIP은 `./elecpj/package-linux-x64.sh "/경로/Netstorm.zip"` 또는 `./elecpj/package-linux-arm64.sh "/경로/Netstorm.zip"`으로 만든다. 인수 없이 실행하면 저장 파일을 묻고 빈 입력은 취소한다. Python 3.9 이상이 필요하며 `zip` 명령은 필요하지 않다. x64는 WSLg와 Debian Wayland/X11에서 압축 해제 후 실행을 확인했다. 새 ZIP·실행 권한·실제 이름공간 제한/복구·원본 창 아이콘은 E2351에서 검증했으며 ARM64 실기기는 아직 남는다. [Linux 배포 검증](../docs/elecpj-linux-distribution-2185-20261212.md)

Linux에서 게임이 시작하지 않으면 압축 해제 폴더의 `./run-netstorm.sh`로 실행한다. 비특권 사용자 이름공간을 만들 수 없는 환경이면 필요한 명령을 안내한다. 샌드박스를 끄거나 `sudo`를 대신 실행하지 않는다.

- **경로에 공백이 없을 때:** `chrome-sandbox`를 root 소유 4755로 바꾸는 두 명령을 안내한다.
- **경로에 공백이 있을 때:** 도우미가 제자리에서는 실행되지 않으므로, 게임 폴더를 공백 없는 경로로 옮기거나 도우미를 `/usr/local/lib/netstorm/chrome-sandbox`에 설치하고 제자리 파일을 `chrome-sandbox.unused`로 바꾸는 명령을 안내한다. 설치한 뒤에는 `run-netstorm.sh`로 시작해야 하며, 게임 폴더는 실행하는 사용자 소유여야 한다. 도우미를 지우려면 `sudo rm /usr/local/lib/netstorm/chrome-sandbox`다.

실제 이름공간 제한은 Debian(E2351)과 WSL(E2938)의 시험용 사용자 이름공간에서 확인했다. AppArmor·SELinux·`nosuid` 정책은 확인하지 않았다. [WSL 검증](../docs/elecpj-wsl-linux-2938-20261222.md) · [Debian 검증](../docs/elecpj-linux-verification-2351-20261215.md)

맥(Apple Silicon) ZIP은 macOS에서 `./elecpj/package-mac-arm64.sh "/경로/Netstorm.zip"`으로 만든다. 저장 위치 입력·빈 값 취소·기존 파일 보존 규칙은 위와 같고 `codesign`·`ditto`로 ad-hoc 서명(공증 없음)과 압축을 한다. 받은 사람은 압축 해제 뒤 `xattr -dr com.apple.quarantine Netstorm.app`을 실행하거나 시스템 설정의 개인정보 보호 및 보안에서 열기를 허용해야 할 수 있다. macOS에서 만들고 압축을 풀어 실행했다([E3096](../docs/elecpj-macos-3096-20270102.md)). 앱 아이콘 `app/icon.icns`는 `node elecpj/tools/make-mac-icon.mjs`로 만든다. 맥에서 `npm test`를 돌릴 때는 `TMPDIR=/private/tmp`를 지정한다(기본 임시 폴더의 이름이 길어 서버 시험이 실패한다). [맥 스크립트·Linux 안내](../docs/elecpj-deploy-scripts-2270-20261214.md)

## 소스코드 배포본 만들기

```powershell
.\elecpj\package-source-elecpj.bat "H:\배포\NetstormReborn-elecpj-src.zip"
```

리눅스·맥은 `./elecpj/package-source-elecpj.sh "/경로/NetstormReborn-elecpj-src.zip"`이다. elecpj 빌드에 필요한 소스(공유 webpj 포함)·에셋·문서만 담으며 실행 파일·의존성 폴더·`originals`/`originalCD` 폴더는 넣지 않는다. 받은 쪽은 `npm --prefix webpj ci`, `npm --prefix elecpj ci`, `npm --prefix elecpj run build` 순서로 빌드한다. 패키징에 필요한 원본 지도 사본은 `assets/original-maps`에 담긴다. [구성과 확인](../docs/elecpj-source-package-2942-20261223.md)

## 실행 경로와 저장

- 편집용 기존 loose 맵/시나리오는 배포판 `resources/editor-maps/d`(개발은 `assets/original-maps/d`)에서 읽고 사용자 `CustomMaps/d`에 최초 이관한다. 일반 미션 자료 `resources/data`와 분리돼 있다. 목록 IPC·이관 장부/삭제 표식과 종료 때 lease 반납을 확인했고, 메뉴 연결(E1530)과 최초 이관 로딩창·진행률(E1606)도 마쳤다. [목록 IPC 검증](../docs/elecpj-editor-catalog-ipc-20261201.md)
- 편집한 맵은 사용자 `CustomMaps/d`에 `이름.nsmap` 하나로 저장한다(지도와 여섯 언어의 시나리오). 형식은 [공통 계약](../docs/nsmap-contract-20261231.md)을 따르고 cpppj와 같은 파일을 쓴다.

- 원본 ICO를 favicon과 Windows 창16/32픽셀 아이콘으로 사용한다. 실제 배포 창의 두 아이콘은 원본과 차이0픽셀이며 다른 플랫폼의 창은 원본32픽셀 PNG를 사용한다. Linux X11 실제 창도 원본과 차이0픽셀이고, Wayland 제목 표시줄의 표시를 확인했다(E2351). [검증](../docs/elecpj-icons-20261201.md)

- 인트로 영상은 배포판 `resources/movie`(개발은 `cpppj/assets/MOVIE`)에서 읽는다. 첫 실행에서 한 번 재생하고 메인 메뉴의 Intro로 다시 볼 수 있다. 영어·독일어 외의 언어는 영어 영상을 쓴다. 원격 디버깅 포트나 `--netstorm-mcp`로 띄운 자동화 실행은 자동 재생하지 않으며 `NETSTORM_PLAY_INTRO=1`이면 재생한다. 실제 창 검사는 `node elecpj/tools/smoke-intro-movie.mjs <새 폴더> [english|german|korean] [full]`이다. [검증](../docs/elecpj-intro-movie-3035-20261226.md)
- 렌더러 주소는 `netstorm-app://game/index.html` 이다. `/data/` 는 게임 자료(개발 실행은 `webpj/www/data` 를 그대로 읽음), `/data/fonts/` 는 글꼴(배포판은 실행 파일 옆 `fonts`, 맥은 `Netstorm.app/Contents/Resources/fonts`), 나머지는 `app/` 이다. 폴더 밖으로 나가는 주소는 404 다.
- 사용자 데이터 루트는 Windows `%USERPROFILE%\Saved Games\Netstorm`, 리눅스·맥 `$HOME/.netstorm` 이다. Electron 자체 프로필(Chromium 캐시·저장소·충돌 덤프 폴더)도 그 아래 `ElectronProfile` 로 옮겼다(AGENTS 5차: 자동 생성 파일은 모두 이 루트 아래).
- 독립 검사에는 `NETSTORM_USER_DATA`에 절대 경로를 지정할 수 있다. 실제 창 검사 도구는 `elecpj/out/shell-*` 아래에 별도 저장소·PNG·JSON 보고서를 만들며 기존 사용자의 진행을 변경하지 않는다. [EL-1 검증](../docs/elecpj-shell-verification-20261201.md)
- 설정·진행은 cpppj 호환 `Saves/options.cfg`, 모드는 `Saves/electron-user-state.json`, 색표는 `Cache/!color.dat`에 저장한다. 중간 JSON 이관·실제 C++ 왕복·확인된 Reset All 후 종료·재실행 최초 상태·읽기 전용 설치를 확인했다. [설정 호환](../docs/elecpj-native-options-20261201.md) · [초기화](../docs/elecpj-reset-all-20261201.md) · [색표](../docs/elecpj-color-cache-20261201.md)
- 경고/오류는 사용자 `logs/yyyyMMddHHmmss.log`에 UTF-8로 기록한다. 정상 활동1024개를 보관하다 첫 경고 이상에서 이전 활동/원인/스택/문맥과 함께 파일을 만든다. main/renderer 비정상 종료는 기록 후 종료하며 일반 프레임 오류는 기존 다음 프레임 진행을 유지한다. 독립 강제 오류 검사는 `node elecpj/tools/smoke-logging.mjs`이며 실제 창 실행 확인 규칙을 적용한다. [로그 검증](../docs/elecpj-error-logging-20261201.md)
- 메인 메뉴의 Quit와 게임 메뉴의 Quit Game이 동작한다. 전투 중에는 포기 확인/취소를 거치며 창 닫기는 cpppj처럼 확인을 생략한다. 대기 중 모드 설치·종료 사건과 설정/진행 저장을 마친 뒤 정상 종료한다. [종료 검증](../docs/elecpj-quit-20261201.md)
- 두 Options 메뉴의 Resolution에서 지원 해상도를 선택하면 창 크기·논리 화면이 재실행 없이 즉시 바뀐다. 미션 진행은 유지하고 cpppj 호환 SCREENW/H를 저장한다. 지원 GPU에서는 큰 해상도의 FSR 자동 확대도 제공한다. [해상도 검증](../docs/elecpj-upscale-resolution-product-2108-20261212.md) 두 Options의 Anti-Aliasing(기본 꺼짐, `antiAliasing` 키)은 cpppj와 같은 윤곽선 안티앨리어싱을 FSR과 독립으로 켠다. [안티앨리어싱](../docs/elecpj-anti-aliasing-2759-20261217.md)
- `platform.extensions.register(키, 함수)`는 앱별 호스트 구현을 등록하고 자신의 해제 함수를 반환한다. 미등록 경로는 원래 오류/동작을 유지한다. 연결 상태와 남은 경계는 [인계7절](../LEFT_JOBS.webpj.md#elecpj)을 따른다. [경계·host37행 판정](../docs/elecpj-host-boundaries-20261201.md)
- 배포 실행 파일과 개발 검사·패키징·MCP 도구의 사용법은 [별도 문서](../docs/elecpj-executables-and-tools-2182-20261212.md)에 있다.
- 개발자 `CreateHelpList`는 같은 Help 파서의 조각 목록을 사용자 `Cache/NetStormPieceList.html`에 UTF-8로 저장한다. 원본처럼 실행 단추는 없으며 [호출·파일 계약·실제 검증](../docs/elecpj-help-list-2863-20261221.md)을 따른다.
- Help와 게임 중 About의 Technical Help는 외부 실행기 대신 게임 안에서 버전과 로그 위치를 안내한다. [검증](../docs/elecpj-technical-help-2183-20261212.md)

복구 안내의 조회/반영 실제 검사는 `node elecpj/tools/smoke-state-inspection.mjs <배포폴더> <새결과폴더> <CPP부분적재host/user프로필> [Fort이름]`이다. 입력을 복사해 부분 파일·영어/한국어 질문·No·Yes의 Apply 선택과 Core 보존을 검증한다. 정상 양끝 재접속 완료와 구별한다. [사용법/범위](../docs/elecpj-state-inspection-2870-20261221.md)

Windows 두 실제 창의 정상 시작·활동·비영 통계/재읽기 검사는 `node elecpj/tools/smoke-native-checkpoint.mjs <배포폴더> <새결과폴더> <host·bot프로필부모>`다. 실제 자기 창만 배치하고 원본 프로필을 복사·보존한다. 부분 적재 중 호스트 상실과 전체 재접속 완료는 별도다. [사용법/범위](../docs/elecpj-native-checkpoint-2879-20261221.md)

같은 도구의 마지막 인수에 `early-present` 또는 `early-absent`를 주면 실제 State7 상대를 CDP 중단점으로 잠시 멈추고, Fort1/2의 소유 호스트만 의도적으로 종료한 뒤 기존/부재 체크포인트·통계/재읽기 보존을 확인한다. 생략/`normal`은 정상 대조다. [조건과 의도한 종료의 구별](../docs/elecpj-native-partial-loss-2880-20261222.md)
