# E1869 EL-9e2c3c 저장 hooks 결선 — Login reconnectFile을 복구 세션 hooks로

2026-12-09. EL-9e2c3 checkpoint 거래의 두 번째 단계(c 저장 hooks 결선)를 닫았다. 직전 단위는 [E1868 복구 owner](docs/elecpj-lan-recovery-owner-1868-20261209.md)다.

## 구현과 범위

- 제품 연결 `elecpj/src/network/netstorm-general-battle-start.js` — CPP `CampaignClientServices.cpp:337`처럼 Login `reconnectFile`을 `LanRecovery().NewSession()`의 hooks(E1862 `LanRecoverySession`)로 바꾼다. 세션이 있으면 `lease.hooks({fileNames, device, currentFort})`로 guard/관찰 hooks를 만들고, 없으면(Legacy) 원래 파일 factory를 유지한다. `services.recoverySession`에 세션을 보관한다(CPP `services.recoverySession` 대응, retire/refresh는 후속에서 잇는다).
- 플랫폼 주입 `elecpj/src/platform/network-client.js` — `host.createLanRecovery`가 있으면 실제 복구 Client 공장으로 주입하고 없으면 Legacy 경로로 둔다. 렌더러 번들에 `node:fs` 의존 모듈을 직접 import하지 않으므로 빌드가 깨지지 않는다(실제 `ClientLanRecovery`·`LanRecoveryStore` import는 주입 공장에서만 사용한다).
- MOD 캡처는 이번 단위에서 null로 둔다. 주기(E1857)·장애(E1859) 저장은 일반 전투의 Ordinary 기록으로 pending→완료를 게시하며, MOD capsule(LanEmpty/LanMods) 결선은 EL-9e3b/c에서 잇는다.

## 검증

- 신규 `elecpj/tests/battle-reconnect-save-transaction.test.mjs` 2/2. 실제 제품 장면(대기실 Start→강제 시작→Ready→완료)과 실제 사용자 저장 장치·실제 Native 파일·실제 `.lan` 기록으로 확인했다.
  - 전투 저장 hooks는 만료 기한에 Native 976바이트(선두 `0x0a004e`)와 완료 기록(kind Ordinary·이미지 일치·digest 일치·빈 capsule)을 함께 게시하고, 다음 프레임에는 만료 전이라 다시 쓰지 않는다.
  - 쓰기 실패(짧은 쓰기 주입)는 완료 게시를 건너뛰고 pending 기록을 보존한다(`Blocked`·`pending` 오류).
- 연관 회귀: 주기 저장(E1857)·재접속 writer(E1780)·File writer(E1781)·복구 읽기/저장소/owner 80/80 통과. 기존 직접 hooks 경로(Legacy)는 그대로 통과한다.
- elecpj lint·`port-map`(226행)·`boundaries`(56파일·28곳) 통과. `npm --prefix elecpj run build` 성공(렌더러 6.69 MiB·host, fs 의존이 번들에 섞이지 않음). 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다(전체 회귀 중에는 번들을 다시 빌드하지 않는다).

## 다음 단위

E1870 EL-9e2c3d 삭제 거래(`SavedStateFiles` 삭제·Reset All과 `deleteLanRecoveryCheckpoint` 묶음, EL-8b3a2c2와 함께) → EL-9e3b 실제 재접속. 메타 Source(c1b)·메타 장면(EL-9d)은 그 다음이다.
