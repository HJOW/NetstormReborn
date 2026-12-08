# E1868 EL-9e2c3b Client 복구 owner — 제품 Client 지연 생성·반납·진단

2026-12-09. EL-9e2c3 checkpoint 거래의 첫 단계(b Client 복구 owner)를 닫았다. 직전 단위는 [E1867 웹 Node22 전체 회귀](docs/webpj-full-regression-1867-20261209.md)다.

## 구현과 범위

- 신규 `elecpj/src/network/product-lan-recovery.js` — CPP `Client::LanRecovery()`(지연 생성, 생성 자체 I/O 없음)·`DisposeLanRecovery`(종료·Reset All·MOD 종료 사건 뒤 늦은 게시 차단)·`ExistingLanRecovery`(새 저장소/파일 없이 진단만) 대응의 제품 owner(`ProductLanRecoveryOwner`)다. `node:fs`를 import하지 않아 렌더러 번들에 안전하며, 실제 Store/파일 거래는 주입된 factory가 만든 Client가 소유한다. factory가 없으면 Native 파일 없는 Legacy 경로(CPP `store_` null 대응: `NewSession`은 null을 돌려 원래 파일 factory를 사용한다)로 둔다.
  - `lanRecovery()` — 필요할 때만 생성하고 같은 사본을 돌려준다. 닫힌 뒤에는 즉시 반납된 사본을 돌려준다(CPP `lanRecoveryClosed_` 대응).
  - `existingLanRecovery()` — 생성된 사본만 돌려주며 없으면 null이다. 새 저장소/파일을 만들지 않는다(MCP 진단용).
  - `disposeLanRecovery()` — 닫힘 표시를 세우고 사본을 반납한다. 이후 생성·게시·쓰기를 함께 차단한다.
  - `diagnostics()` — 메모리만 읽으며 새 파일을 만들지 않는다.
- 제품 연결 `elecpj/src/network/netstorm-network-client.js` — `NetstormNetworkClient`에 owner를 두고 `lanRecovery()`·`existingLanRecovery()`·`disposeLanRecovery()`·`lanRecoveryDiagnostics()`를 제공한다. `createLanRecovery` 공장으로 주입하며 없으면 Legacy 경로로 둔다(실제 Native 파일 factory 결선은 EL-9e2c3c에서 잇는다). `dispose()`에서 `disposeLanRecovery()`를 호출한다(CPP `ClientMain` 307/753/1499의 MOD 종료·Reset All·종료 뒤 반납 대응; Reset All 파일 삭제 거래는 EL-9e2c3d에서 묶는다).

## 검증

- 신규 `elecpj/tests/product-lan-recovery.test.mjs` 6/6. 실제 임시 디스크·실제 Native 파일·실제 `ClientLanRecovery`로 확인했다.
  - 생성 자체 파일 없음·지연 생성 전 진단의 파일 없음.
  - 첫 호출 생성·같은 사본·생성 1회·파일 없음.
  - 반납 뒤 `newSession` 거부·`readSaved` 0 거절·진단 반납 표시·파일 없음.
  - 닫힌 뒤 생성의 즉시 반납·파일 없음.
  - 공장 없는 Legacy의 null 세션·반납 거부.
  - 제품 Client의 네 메서드 제공.
- 연관 회귀: `client-lan-recovery` 11건·`lan-recovery-store` 13건과 함께 30/30.
- elecpj lint·`port-map`(226행)·`boundaries`(56파일·28곳) 통과. `npm --prefix elecpj run build` 성공(렌더러 6.69 MiB·host, fs 의존이 번들에 섞이지 않음). 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다(전체 회귀 중에는 번들을 다시 빌드하지 않는다).

## 다음 단위

E1869 EL-9e2c3c 저장 hooks 결선(`CampaignClientServices.cpp:337`처럼 Login `reconnectFile`을 `LanRecovery().NewSession()` hooks로) → E1870 EL-9e2c3d 삭제 거래 → EL-9e3b 실제 재접속. 메타 Source(c1b)·메타 장면(EL-9d)은 그 다음이다.
