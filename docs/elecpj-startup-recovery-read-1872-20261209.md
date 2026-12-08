# E1872 EL-9e3b2 시작 읽기·실패 안내 — 복구 reader와 ModRecoveryFailed Tell 인계

2026-12-09. EL-9e3b 실제 재접속의 두 번째 단계(b2 시작 읽기·실패 안내)를 닫았다. 직전 단위는 [E1871 후보 선택](docs/elecpj-battle-reconnect-logic-1871-20261209.md)다.

## 구현과 범위

- 신규 `elecpj/src/network/lan-recovery-text.js` — 읽기 분류와 여섯 언어 실패 안내(E1863 본문 그대로)의 fs 없는 분리 모듈이다. `client-lan-recovery.js`는 그대로 다시 내보내므로 기존 판정·검사는 그대로 통과한다. 렌더러 번들 안전을 위해 제품 Tell은 이 모듈에서 읽는다.
- 신규 `elecpj/src/editor/startup-recovery-read.js` — CPP `UberEditor.inc:194`(시작 질문 읽기)·`UberGump.cpp:2054`(거절 안내)의 제품 인계다. 실제 복구 Client 공장·파일 거래를 주입으로만 사용하므로 렌더러 번들에 안전하며, 없으면 원래 단독 reader를 유지한다.
  - `tryNetworkClient(app)` — 자연 Client 안전 조회(없으면 null, 파일 없음).
  - `makeRecoveryReadSavedState({ app, readLegacy })` — 실제 공장이 있으면 `lanRecovery().readSaved()`로 읽고 없으면 원래 단독 reader로 읽는다.
  - `takeRecoveryFailure({ network })` — 거절된 읽기의 실패를 한 번만 소비한다(없으면 undefined, 생성·I/O 없음).
  - `postRecoveryFailureTell({ network, language, tell })` — 실패가 있을 때만 E1863 6개 언어 본문으로 Tell을 연다.
  - `checkRecoveryStartupState({ app, startup, language })` — 복구 우선 읽기로 질문하고 묻지 않았으면 거절 안내를 표시한다. 제품 부팅에는 UberGump Tick이 없으므로 시작 질문 뒤 같은 부팅 pass에서 표시한다(EL-9e3c에서 poll 지점으로 옮길 수 있다).
- 제품 연결 — 부팅 메뉴(`netstorm-editor-main-menu.js`)의 `startup`을 `checkRecoveryStartupState`로 감싸 질문·거절 안내를 함께 수행한다. 편집 설치(`netstorm-editor-install.js`)의 `startup.readSavedState`를 복구 우선 읽기로 바꾼다(설치 경로의 거절 Tell은 Yes 재접속 배선인 EL-8b3a2b2c·EL-9e3b3/e3c에서 함께 잇는다).
- `NetstormNetworkClient.hasRealLanRecovery()`·`ProductLanRecoveryOwner.hasFactory()` — 시작 질문의 읽기 경로 선택에 사용하며 파일을 만들지 않는다.

## 검증

- 신규 `elecpj/tests/startup-recovery-read.test.mjs` 11/11. 실제 임시 디스크·실제 Native 파일·실제 `.lan` 기록·실제 `ClientLanRecovery`로 사본별 질문·거절 안내를 대조했다.
  - 없음(Absent): 읽기 0·질문 없음·거절 안내 없음.
  - 단독(Legacy): 최근 기록 질문·거절 안내 없음, 오래된 기록 질문 없음.
  - 차단(Blocked): 질문 없음·한국어 거절 안내 1회·두 번째 없음·진단 실패 유지, Tell 장치 없으면 실패 있을 때만 거부.
  - 완료(Ordinary): Native 이미지 인계·질문, LAN 빈 기록: 캡슐 검증·이미지 인계·질문.
  - 분리 본문과 기존 재내보내기·여섯 언어 일치, 계약 위반 시작 전 거부, Legacy 경로(네트워크 없음·공장 없음) 대체 reader 사용.
- 연관 회귀: 시작 질문 서식·단독 reader(E1304 fixture류)·복구 읽기(E1863)·owner(E1868)·삭제 거래(E1870) 39/39 통과. 부팅 메뉴·설치의 기존 Legacy 동작은 공장 없을 때 바이트 단위로 같다(같은 단독 reader·같은 질문 흐름).
- elecpj lint·`port-map`(226행)·`boundaries`(56파일·28곳) 통과. `npm --prefix elecpj run build` 성공(렌더러 6.69 MiB·host, fs 의존이 번들에 섞이지 않음). 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다(전체 회귀 중에는 번들을 다시 빌드하지 않는다).

## 다음 단위

E1873 EL-9e3b3 재접속 요청 인계(`UberGump::RequestBattleReconnect`·`QueueReconnectBattleWorld`처럼 Prepared 캡슐/routes로 `reconnect`·`recovery` 요청을 다음 State8에) → EL-9e3c 제품 배선·실제 두 창. cold 인수 거절·설치 경로 거절 Tell 통일·poll 지점 이동은 그때 함께 판정한다.
