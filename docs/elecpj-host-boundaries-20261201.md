# 호스트 확장 등록과 제외 경계 감사 — WB04-E1510 / EL-2c

기준은 EL-2b `54307576e`다. 웹 기본 동작과 명시 오류를 보존하면서 후속 Edit/LAN 구현을 앱별로 주입할 등록소를 추가했다. 원본/CD·오라클은 변경하지 않았다. 게임 코어의 LAN/Edit 구현 완료를 뜻하지 않는다.

## 등록 계약

`platform.extensions`는 앱별 HostExtensions다. 호스트는 `register(영문키, 구현함수)`로 등록하고 반환받은 함수로 자신의 등록만 해제한다. 중복/잘못된 이름·비함수는 거부한다. 해제 후 같은 이름을 다시 등록해도 옛 해제 함수가 새 구현을 지우지 않는다. `invoke(키, 기존분기, ...인수)`는 미등록일 때 기존분기를 실행하고 반환값/예외를 바꾸지 않는다. 전역 등록소나 빈 성공 대체 구현은 없다.

연결한 입구는 다음 세 개다. 아직 실제 LAN 제공자는 등록하지 않는다.

| 키 | 연결 |
| --- | --- |
| `transport.composite.create` | 유효한 비미션 역할의 정적 생성. hooks.hostExtensions로 명시한 전체 전송 구현만 받는다. InternalMission과 직접 생성자는 기존 경로를 유지한다. |
| `campaign.warning.challengePlayerName` | 실제 앱 경고의 메타 참가자 이름 조회. 미등록 시 기존 오류. |
| `campaign.warning.challengePlayerText` | 같은 현재 소유자 번호를 받는 텍스트 조회. 미등록 시 기존 오류. |

나머지 원래 오류는 해당 EL-8/EL-9 소비자를 연결할 때 등록/주입 경계를 잇는다. 등록소만으로 TCP·편집기·재접속이 구현됐다고 세지 않는다. 기능이 없는 웹의 기존 오류를 제거하거나 임의 메모리/전송 성공을 만들지 않았다.

## 실제 경계 목록

기존 ‘46파일’ 표기를 같은 검색식의 결과로 가정하지 않고 작성 소스를 전수 재집계했다. `HOST_BOUNDARIES.json`은 **`웹` 뒤 같은 줄에 `범위` 또는 `제외`가 있는 표지59파일**(주석 포함)의 SHA-256과, **throw 인수에 `웹`이 들어 있는 실제29문장/15파일**을 별도로 담는다. 이 수치를 게임 기능 수나 미이식 단위 수로 환산하지 않는다. 주석의 throw 예시를 오류로 세지 않는 Acorn AST 검사이며 생성 번들/복사 데이터는 제외한다.

[전체 파일·원문 식·행·해시](../elecpj/HOST_BOUNDARIES.json), 갱신 도구 `node elecpj/tools/feature-boundaries.mjs --write`, 신선도 검사 `npm --prefix elecpj run boundaries`다. 식·해시는 CRLF/CR을 LF로 정규화해 OS별 Git 줄바꿈 변환에 영향받지 않는다. 소스가 바뀌면 사람 판정 뒤 명시 갱신한다.

| 모듈 | 직접 문장 수 | 판정 |
| --- | --- | --- |
| audio/web-sound-device | 7 | 기존 오디오 인자·수명·버퍼 위치 제약을 유지. 호스트 제외 기능과 구분. |
| core/campaign-game-world | 1 | 편집 좌클릭, EL-8. |
| core/campaign-user-input | 2 | 편집 객체 메뉴/편집·항해 좌클릭, EL-8/EL-9. |
| core/client-fort-current-name | 1 | Fort 파일 삭제, EL-8. |
| core/composite-mission-transport | 2 | 비미션 생성 입구는 등록 연결, 실제 Editor/LAN 제공자와 listener는 EL-8/EL-9. |
| core/main-loop | 1 | 제외 단계 실행 요구. 후속 Editor/네트워크 단계에서 실제 구현을 잇는다. |
| core/raw-campaign-developer-subscriber | 1 | 기존 Fort subscriber 변경, EL-8. |
| core/raw-campaign-mission-start-bindings | 1 | C++ 전용 CampaignTestPlay 주입 거부 유지. 허용된 아군 AI 검사는 기존 webpj helper로 수행. |
| core/raw-campaign-session-login-front | 7 | 원격 주소/Fort·메타·재접속 저장. 현재 단독/스커미시 경로를 보존하며 EL-8/EL-9에서 연결. |
| core/raw-campaign-session | 1 | 비미션 재접속 저장, EL-9. |
| core/raw-campaign-vortex | 1 | 신전 상승 뒤 편집 상태 요청, EL-8. |
| netstorm | 1 | 메타 이름의 기존 오류를 두 조회 등록 입구로 연결. 실제 메타 자료는 EL-9. |
| ui/client-game-menu-bar | 1 | 편집 메뉴는 EL-8. 기존 개발용 Cheat 가지를 임의 활성화하지 않는다. |
| ui/raw-chat-relay | 1 | 다른 subscriber LAN 중계, EL-9. |
| ui/raw-game-menus | 1 | 편집 Game 메뉴, EL-8. |

## host37행 판정

각 대표 소스의 현재 목적/경계를 읽고 마지막 소스 커밋을 base에 기록했다. [elecpj 대응표](../elecpj/PORT_MAP.tsv)의 WB04-E1510 메모가 행별 판정이다. **12 skip·3 adapt·22 todo**이며 todo22개도 적응 방향과 소비 단계를 정했다. ‘적응 계획’을 구현 완료로 표시하지 않는다. 전체 대응표는210행, todo194·adapt3·skip12·legacy제외1이다.

| 그룹 | 수 | 판정과 다음 단계 |
| --- | --- | --- |
| CD 탐색/검증·10.72 CD 전투 완료 | 5 | skip. 출하 자산 직접 적재이며 CD 드라이브를 요구하지 않음. |
| Movie/Smacker/PCM | 5 | skip. 기존 D-EL-2 인트로 제외 결정 유지. |
| CampaignTestPlay/Spectator | 2 | skip. C++ 검사 CLI/관전기. 허용된 실제 AI 검사는 기존 helper를 사용. |
| FontFaceEncoding | 1 | adapt. 기존 FontFace/Unicode와 외장 일본어 TTF(E1508). |
| ReadOnlyFileMap | 1 | adapt. 로컬 앱 프로토콜 읽기·AssetLoader(E1507~1508). Win32 매핑 핸들 수명을 JS에 합성하지 않음. |
| Win32FileError | 1 | adapt. Node 파일 실패의 제한된 IPC 오류(E1509). MSVCRT errno 표의 비트 동일성을 주장하지 않음. 공통 파일 로그는 EL-4. |
| 할당 실패2·객체/프로세스 덤프4 | 6 | adapt 계획, todo. EL-4/EL-7의 JS 예외·렌더러 종료 관찰·logs/Diagnostics. |
| 캡처/BMP5·도움말 HTML2 | 7 | adapt 계획, todo. EL-7의 Canvas PNG/GIF/WebM·Captures/Diagnostics 출력. |
| 화면 모드/F12/해상도3 | 3 | adapt 계획, todo. EL-5. |
| FSR/GPU2 | 2 | adapt 계획, todo. EL-6 WebGL2 또는 준하는 출력. |
| 패킷 기록/등록 메시지2 | 2 | adapt 계획, todo. EL-9의 내장 TCP/IPC와 Diagnostics. |
| TechnicalHelp2 | 2 | adapt. E2183에서 앱 내부 기술 정보/도움말로 대체했다. 렌더러에 임의 프로세스 실행을 공개하지 않는다. [근거](elecpj-technical-help-2183-20261212.md) |

## 검증

집중 Node27/27(기존 복합 전송19·플랫폼4·확장 등록4), Electron21/21(경계 목록 신선도·host37행 판정 포함)과 양쪽 lint/build가 통과했다. 웹 운영 번들은5,887,056바이트, Electron 번들은5,888,337바이트다.

실제 Electron 창의 한국어 메뉴→Tutorial1·음향/모드·클립보드와 종료/새 프로세스 파일 복원은 모두 통과했다(`elecpj/out/e1510-host-extensions/`). 콘솔 오류0·관찰한 외부 요청0·APPDATA 새 폴더0이다. Chromium 고정 시각4/4에서 세 화면비의90프레임 화면0픽셀·90/130프레임 덤프 허용 밖0을 유지했다.

EL-2 마감 Node26.13.0 전체 회귀는7,070/7,070, 실패/미실행0(702.14초)으로 통과했다. 원문은 Git 제외 `elecpj/out/e1510-node26.log`다. 경계 목록의 줄바꿈 정규화 뒤에는 해당 Electron21건과 lint를 다시 확인했다.

HJOW-Athlon(Windows10 Pro10.0.19045,64비트)의 실제 IP192.168.0.94는 AGENTS 창 실행 예외 시스템과 일치한다. 실제 청취·물리 모니터·자연 완주의 범위는 기존 M4/M5 및 사용자의 이번 제한을 유지한다.
