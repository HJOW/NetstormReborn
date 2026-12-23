# E2968 메타 검색 장면 실제 앱 마감과 진행 창 Cancel 결함 수정 (EL-9-36, 2026-12-23)

## 결론

EL-9-36(공통 확정 프레임의 두 창 마감 — 검색 34/35 재송신·만료·발견/실패·중복 수신·종료/재시도를 개발/배포 실제 앱에서 관측)을 **완료**했다. 관측 중 **elecpj 결함 1건**을 찾아 고쳤다: 메타 접속 중 진행 창의 Cancel(원문 `$ButtonInstant=Cancel,LeaveBattle,3`)을 누르면 elecpj는 웹 단독 미션 이탈 경로(`_leaveCampaignMission`)로 World만 반납하고 네트워크 State는 계속 진행해(35→37→…→28) 매 프레임 `메타 ResetCamera의 실제 Session 없음` 오류를 냈다. cpppj는 같은 단추에 State 3→4로 메인 메뉴에 돌아간다(`extracted/cpp-search-cancel-4`, launch 모드 대기 창에서 Cancel).

## 수정

- **elecpj `editor.command` 확장**(`elecpj/src/platform/editor-runtime.js`): 대화상자 명령 `LeaveBattle`을 일반 Fort·메타 World(전투 아님)에서는 원문처럼 입력 큐의 `LeaveBattle(인자, 인자)`로 보낸다(`NetstormEditorState.queueGeneralLeave`). 그 밖(웹 단독 미션 등)은 기존 공유 경로 그대로다.
- **일반 이탈 부모**(`elecpj/src/editor/netstorm-editor-state.js` `generalBattleCommand`): `LeaveBattle` 이유 2(기존 Fort 선택 창 Cancel, E2796)에 더해 이유 3도 받고, 일반 Fort World뿐 아니라 메타 소유자가 게시한 메타 World(`#metaWorld`)에서도 `leaveNetstormGeneralBattle(이유)`를 실행한다.
- **공유 웹 소스**(`webpj/www/core/campaign-user-input.js`, `raw-campaign-session.js`): 누름에 실행되는 단추(`$ButtonInstant`)가 창을 먼저 닫으면 같은 누름이 큐에 남아 World 입력으로 오는데, 로그인 중(설치 전) Session에서 커서를 읽어 `설치 전 실제 커서 요청` 예외가 났다. `RawCampaignSession.cursorReady()`(예외 없는 확인)를 추가하고, 게임 커서가 필요한데 준비 전이면 사건을 소비만 한다. 이 조건은 원래 예외가 나던 경우에만 해당하며 웹 단독 미션은 World를 먼저 반납해 닿지 않는다. 시험 `webpj/tests/campaign-user-input-left.test.mjs`에 1건 추가(보호를 지우면 실패하는 변형 확인).

## 관측 (`elecpj/tools/smoke-meta-cpp-cross.mjs`, 결과는 `extracted/`)

도구에 `search-frames`·`search-quit`·`search-cancel` 사례와 배포본 실행(`NETSTORM_META_PACKAGE=<package.mjs 출력 폴더>`)을 더했다. State 전환은 렌더러 콘솔의 `State N` 줄로 받는다(배포본은 오류가 없으면 로그 파일을 만들지 않음). 화면 프레임마다 State 다섯 블록의 첫 DWORD도 기록한다.

| 관측 | 개발 | 배포(`elecpj-2968-pkg`, win32 x64) |
| --- | --- | --- |
| 발견·중복 수신(R.exe는 응답을 세 번 보냄) | `meta-search-frames-5`: 36은 1프레임·`State 36` 실행 1회, 35는 6프레임 재송신, 메타33·TCP 양끝 일치 | `meta-pkg-search-frames-2`: 같음 |
| 만료(실패)→내장 서버 | `meta-elec-server-first-12`: 34·35·37·38·…·33, CPP Client가 발견 | `meta-pkg-elec-server-first-1`: 같음 |
| 동시 검색의 토큰 규칙 | E2965 `meta-cpp-cross-8~10` | — |
| 검색 중 정상 종료 | `meta-search-quit-4`: 종료 코드0·129ms, 검색 UDP 반납 | `meta-pkg-search-quit-2`: 0·125ms, 반납 |
| 진행 창 Cancel → 재진입·재시도 | `meta-search-cancel-9`: 35→3→39·40·41(인트로 상태, 시험 설정 `intro` 미지정)→3→4 메인 메뉴, UDP 반납, 오류0 → R.exe 기동 뒤 Multiplayer·검색 36→…→33 | `meta-pkg-search-cancel-2`: 같음 |

프레임 블록 예(배포 `search-frames`, [old, phase, immediate, current, next]): `[0,6,0,0,19]` → `[6,19,0,34,0]` → `[35,35,0,0,35]`(재송신 대기, 다음 예약 35) → `[35,35,0,36,0]`(발견 프레임) → `[26,27,0,0,0]` → `[27,28,0,29,0]` → `[29,33,0,0,33]`. immediate는 프레임 경계에서 늘 0이다(같은 프레임 안에서 소비). 모든 통과 회차의 정상 종료는 0이며 125~154ms였다(EL-5-01 기록용).

**실패·교정 회차.** 표본 추출이 34·26·29를 놓침(로그→콘솔 기록으로 교정), Cancel 경로가 메타 World를 일반 Fort로 보지 못함(`#metaWorld` 추가), 재시도에서 이미 만든 Fort는 이름 창이 없음(도구 교정), 배포본은 로그 파일이 없음(콘솔 기록으로 교정). 원 결함 재현 기록은 `meta-search-cancel-3`(오류 반복)이다.

## 검사

- 웹: lint, `npm --prefix webpj run build`(번들 6,182,449바이트, 같은 커밋), `campaign-user-input-*`·`raw-campaign-session*`·`port-map`·`port-map-session`·`elecpj-separation`·`bundle-fresh` 728/728.
- Electron: lint(전체), 운영 빌드, `netstorm-general-battle-start`·`netstorm-multiplayer-fort`·`raw-battle-can-leave`·`battle-reconnect-input`·`client-login-window`·`lan-battle-reconnect` 78/78, `port-map` 원천 일치, 호스트 경계 갱신(공유 파일 해시·줄 이동만, 56파일·직접 throw 28곳/15파일 유지).
- 실제 창 회귀: `smoke-meta-two.mjs`(`extracted/meta-two-2968`) 오류0·두 앱 종료0, 메타 교차 `cpp-server-first`·`elec-server-first` 재통과.

## 남은 것

- CPP는 검색(34/35) 중 진행 창을 띄우지 않는다(`extracted/cpp-search-cancel-1~3`: 같은 위치 픽셀 불변, 보고의 popup 비어 있음). 원본은 `Searching for local %s server.` 번역 문구를 가지고 있어 표시가 원본일 가능성이 높다 — CP 인계 CP-UDPREUSE-4로 등록(원본 판정·필요 시 CPP 수정). elecpj는 현재 표시한다.
