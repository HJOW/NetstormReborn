# E1871 EL-9e3b1 RawBattleReconnect 이식 — 자동/복구 후보 선택과 next7 작성

2026-12-09. EL-9e3b 실제 재접속의 첫 단계(b1 `RawBattleReconnect` 이식)를 닫았다. 직전 단위는 [E1870 삭제 거래](docs/elecpj-saved-state-delete-transaction-1870-20261209.md)다.

## 구현과 범위

- 신규 `elecpj/src/network/raw-battle-reconnect.js` — CPP `o::ReconnectBattle`(`cpppj/src/o/RawBattleReconnect.cpp`, base `97c6d36c6`)과 `BattleReconnectHooks`를 옮긴다. 중단/전투 종료 관문·서버(flags8)·참가(flags1) 집계·현재15 인계·원격 next7 작성·cold 안내/삭제·NUL 복사·x87 절삭을 같은 순서·같은 값으로 수행한다. 월드/소켓/VM/파일을 열지 않으며, cold 인수 거절(`coldRecoveryRequiresLivePeer`)은 호출자(UberReconnect 상당, EL-9e3b3/e3c)가 `takeServer` 갈래에서 수행한다.
  - `reconnectBattle(reloadFile, globals, hooks)` — `globals`는 `{ state: { current, next } (36DWORD Uint32Array), abortPending, scriptBreak/sourceType/mySubscriber/noRestartSerial ({value} 상자), restoreOwner/restoreSubscriber, previousHandle/handle (Uint8Array), players (() => Uint8Array(1620)) }`, `hooks`는 12종(`remoteSelected`만 선택)이다. 미선택 갈래의 장치는 요구하지 않으며(`Need`는 호출된 위치에서만 거부), `remoteSelected`가 없어도 원격 next7을 작성한다.
- `elecpj/PORT_MAP.tsv` — `RawBattleReconnect.cpp` 행을 `todo`→`port`로 판정하고 elec·base(`97c6d36c6`)를 기록했다(226행, 원천 일치).

## 검증

- 신규 `elecpj/tests/raw-battle-reconnect.test.mjs` 15/15. CPP 공개 입력의 State/next·abort·cold 인수 거절·원격 선택 관측을 대조했다.
  - 중단/전투 종료 관문(읽기 전 거짓·상태 보존·호출 순서), 서버 없음/둘(next3·`sourceType` 0).
  - 단일 서버·단일 참가·일치 subscriber 자동 인수(현재15 인계), 복구 입력 자기 후보(진단 켜짐 `assertion("!reloadFile", 0xf24)`/꺼짐 주장 없음).
  - 원격 후보 선택(복구 슬롯·이름·next7 바이트/`next[0/31/33/34]`·로그·`remoteSelected(owner, subscriber)` 일치, 통지 없어도 작성, 제외 비트 건너뛰기, 비정상 SP 절삭 0).
  - cold 자동 후보 없음(살아 있는 안내 파일 유지/죽은 안내 신규+삭제), 수동 후보 없음(안내 없이 삭제).
  - 계약 위반(행 범위·장치 미연결·블록 36DWORD·포트 범위·NUL 없는 복사 범위).
- elecpj lint·`port-map`(226행, port 118)·`boundaries`(56파일·28곳) 통과. `npm --prefix elecpj run build` 성공(렌더러 6.69 MiB·host). 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다(전체 회귀 중에는 번들을 다시 빌드하지 않는다).

## 다음 단위

E1872 EL-9e3b2 시작 읽기·실패 안내(`readSavedState`→`ClientLanRecovery.readSaved`, `TakeFailure`→`ModRecoveryFailed` Tell) → E1873 b3 재접속 요청 인계 → EL-9e3c 제품 배선·실제 두 창. cold 인수 거절·`QueueReconnectBattleWorld` 인계와 Yes 복귀 caller는 그때 잇는다.
