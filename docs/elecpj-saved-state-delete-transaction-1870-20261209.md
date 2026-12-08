# E1870 EL-9e2c3d 삭제 거래 — Native/기록 삭제·보존의 같은 거래 묶음

2026-12-09. EL-9e2c3 checkpoint 거래의 마지막 단계(d 삭제 거래)를 닫았다. 직전 단위는 [E1869 저장 hooks](docs/elecpj-battle-reconnect-save-hooks-1869-20261209.md)다.

## 구현과 범위

- `elecpj/src/editor/client-saved-state-delete.js` — `deleteClientSavedState(fileNames, device, recovery = null)`에 복구 거래 갈래를 두었다. CPP `SavedStateFiles.cpp:26`(`LanRecoveryStore::DeleteCheckpoint` 묶음) 대응이다. `retireRecovery`·`clearPrepared`가 있으면 삭제 전에 호출하고, `deleteCheckpoint(nativeFile, deleteNative)`가 있으면 Native 삭제와 별도 기록 삭제를 같은 거래 잠금으로 묶는다(Native가 남으면 기록도 보존). 없으면 원래 직접 삭제를 유지한다. 별도 기록 거래 모듈을 직접 import하지 않으므로 렌더러 번들에 안전하다(주입으로만 사용).
- `elecpj/src/network/netstorm-network-client.js` — `deleteLanRecoveryCheckpoint` 주입 장치와 `deleteSavedStateCheckpoint(fileNames, device)` 제품 메서드를 두었다. 거래 장치가 있으면 `existingLanRecovery()`의 `clearPrepared`와 함께 거래 삭제로 가고, 없으면 원래 직접 삭제로 간다.
- `elecpj/src/platform/network-client.js` — `host.deleteLanRecoveryCheckpoint`가 있으면 주입하고 없으면 Legacy로 둔다(E1869의 `createLanRecovery` 주입과 같은 방식).
- `elecpj/src/editor/netstorm-editor-state.js` — `deleteSavedState()`가 자연 Client가 있으면 거래 삭제로 가고 없으면 원래 직접 삭제를 유지한다. 결과별 삭제(중단/이탈/결과 음악 후 EL-8b3a2c2)·Test Battle 복귀·DelStateFile이 같은 갈래를 공유한다.
- Reset All(main)은 이미 같은 묶음을 수행한다: `main/options-file-store.js`의 고정 삭제 목록에 `.lan` 3종이 포함되고 거래 잠금 존재 시 거부한다(기존 `reset-all.test.mjs` 4건 통과). CPP처럼 잠금을 잡은 채 삭제하지는 않으므로 그 차이는 EL-9e3의 main IPC 배선 때 정리한다(아래).

## 검증

- 신규 `elecpj/tests/saved-state-delete-transaction.test.mjs` 5/5. 실제 임시 디스크·실제 Native 파일·실제 `.lan` 기록으로 확인했다.
  - 성공 시 Native와 기록을 함께 지우고 retire·clearPrepared를 먼저 호출한다.
  - Native가 남으면 기록도 남긴다(결과 `-1`·`Blocked` 아님·`Ordinary` 유지).
  - 회복 거래가 없으면 원래 직접 삭제를 유지한다(있음→`0`, 부재→`-1`).
  - 회복 계약 위반은 삭제 전에 거부하고 파일을 건드리지 않는다.
  - 제품 전투 저장 뒤 삭제 거래는 Native와 기록을 함께 지운다(실제 제품 장면: 대기실 Start→강제 시작→Ready→완료→주기 저장→`network.deleteSavedStateCheckpoint`).
- 연관 회귀: 저장 hooks 거래(E1869)·File writer(E1781)·복구 owner(E1868)·저장소(E1861)·직접 삭제 33/33, 편집 `netstorm-editor-state` 24/24·`netstorm-multiplayer-fort-state` 2/2(DelStateFile 갈래 포함) 통과.
- elecpj lint·`port-map`(226행)·`boundaries`(56파일·28곳) 통과. `npm --prefix elecpj run build` 성공(렌더러 6.69 MiB·host, fs 의존이 번들에 섞이지 않음). 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다(전체 회귀 중에는 번들을 다시 빌드하지 않는다).

## 남은 일과 다음 단위

- 렌더러 출하 동작은 Legacy(직접 삭제)이며, 실제 거래는 주입 장치가 있는 Node 검사에서만 동작한다. 출하 렌더러의 실제 거래 활성화(main IPC·host 저장 장치의 `.lan` 거래 노출)와 세션 retire 제품 배선(`services.recoverySession` Retire)은 EL-9e3b/c 제품 배선·실제 두 창에서 잇는다.
- 다음 단위: E1871 EL-9e3b1 `RawBattleReconnect` 이식 → E1872 b2 시작 읽기·실패 안내 → E1873 b3 재접속 요청 인계, 이어 EL-9e3c 제품 배선·실제 두 창.
