# E1873 EL-9e3b3 재접속 요청 인계 — Prepared 캡슐/routes의 reconnect·recovery 요청

2026-12-09. EL-9e3b 실제 재접속의 세 번째 단계(b3 재접속 요청 인계)를 닫았다. 직전 단위는 [E1872 시작 읽기·실패 안내](docs/elecpj-startup-recovery-read-1872-20261209.md)다.

## 구현과 범위

- 신규 `elecpj/src/network/raw-reconnect-request.js` — CPP `UberGump::RequestBattleReconnect`·`QueueReconnectBattleWorld`(`cpppj/src/client/UberReconnect.inc`, base `452b8a9d4`)의 요청 인계 부분을 옮긴다. Prepared 캡슐/routes로 `reconnect`·`recovery` 요청을 만들고 `next[31]` 경로 해석·State 인계를 수행한다.
  - `ReconnectReadRejected` — 거절된 읽기·cold 인수의 재접속 중단을 호출자에 알린다. 호출자는 현재 상태 복원과 실패 Tell 게시를 맡는다.
  - `rejectColdReconnectTakeover(recovery)` — cold 인수 거절(CPP takeServer 갈래: 보유 World 없이 들어가면 `LanRecovery().Reject("coldRecoveryRequiresLivePeer")` 뒤 중단).
  - `queueReconnectBattleWorld({ prepared, routes, remoteSubscriber, next, handle, modBattle })` — 다음 State7 정리 뒤 실제 World 교체 전에 `reconnect: true` 요청을 만든다. `prepared.routes`가 있으면 대기실 경로보다 우선하고 `next[31]`을 `Resolve(remoteSubscriber, next[31])`로 해석한다(경로 없으면 원문 포트 유지). `prepared`가 있으면 불변 사본(`recovery`)·`mods`·`modBattleId`·`recoverySource`를 함께 인계하고, 없으면 복구 갈래를 두지 않는다. 대기실 종료·Zone 보존·이미 인계한 next와의 중복 인계 검사는 제품 부모(EL-9e3c)가 맡는다.
- `elecpj/PORT_MAP.tsv` — `UberReconnect.inc` 행을 `todo`→`partial`로 판정하고 elec·base(`452b8a9d4`)를 기록했다(226행, 원천 일치; 제품 배선·두 창 e3c는 후속).

## 검증

- 신규 `elecpj/tests/raw-reconnect-request.test.mjs` 6/6. routes/캡슐·`next[31]` 경로 해석·State 인계를 대조했다.
  - cold 인수 takeServer는 복구를 거절하고 읽기를 중단한다(장치 미연결 거부 포함).
  - 경로 없이는 다음 상태를 그대로 두고 reconnect 요청만 만든다.
  - 대기실 경로는 원격 후보 포트로 `next[31]`을 해석한다(모르는 후보는 원문 포트 유지).
  - 준비 캡슐은 대기실 경로보다 우선하고 불변 사본(`recovery`·`mods`·`modBattleId`·`recoverySource`)으로 인계한다(입력 변경 격리 포함).
  - 준비 없는 요청은 복구 갈래를 두지 않는다.
  - 이름·상태·인수 계약 위반은 인계 전에 거부한다(NUL 누락·36DWORD·DWORD 범위·경로/구성 형식).
- elecpj lint·`port-map`(226행, partial 12)·`boundaries`(56파일·28곳) 통과. `npm --prefix elecpj run build` 성공(렌더러 6.69 MiB·host). 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다(전체 회귀 중에는 번들을 다시 빌드하지 않는다).

## 다음 단위

E1874 EL-9e3c1 제품 배선(`UberReconnect.inc` LAN 분기를 제품 입력/Poll 경계에 잇고 Electron 대응표 행 판정) → E1875 e3c2 실제 개발/배포 두 창. cold 거절·Queue 인계의 호출자 조립(RequestBattleReconnect 상당)과 Yes 복귀 caller·Zone 보존은 그때 함께 잇는다.
