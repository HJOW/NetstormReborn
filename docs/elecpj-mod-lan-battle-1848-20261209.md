# E1848 EL-9e1d MOD 전투 — ModLanBattle 고정 구성/seed·입장 정책

2026-12-09, HJOW-Athlon. EL-9e1d(EL-9f2c)의 전투 caller 결선을 닫았다. cpppj `ModLanBattle`를 elecpj에 이식하고 제품 일반 전투 시작에서 MOD 구성이 있을 때만 입장 정책을 전투 전송에 연결했다. 직전 단위는 [E1847 기본값 켜기](docs/elecpj-native-default-on-1847-20261209.md)다.

## 구현과 범위

- 새 모듈 `elecpj/src/network/mod-lan-battle.js` — `ModLanBattle` 클래스(CPP `client/ModLanBattle.h/.cpp` 대응).
  - 생성자 검증: 고정 스냅샷 누락·구성 digest 불일치·복구 seed 누락·DWORD 범위 위반을 거부한다.
  - `policy()`: 빈 구성이면 기존 no-policy 경로를 위한 null, 아니면 offer/rulesFor/accepted/rejected 묶음을 돌려준다. offer는 호스트 미정 seed·수신 측 합의를 기다리며 실패 뒤에는 제안하지 않는다. rules는 `verifyBattle: true`, `verifySeed: 복구 또는 (발신 and 합의 seed 있음)`, `sendEmptyProfile: false`다.
  - `freezeHostSeed` 1회, `Accept` 충돌(전투·구성·seed 재기록) 거부, `Reject`는 송신 실패만 기록, `TakeFailure` 한 번 인계, `MarkFault`는 고정 ID만 누적하고 통지를 한 번씩 호출한다(통지 예외는 삼킨다).
  - `sessionPackages`는 오류 중지 ID를 뺀 고정 사본, `diagnostics`는 합의·오류 값만 공개한다. `dispose` 뒤에는 합의·통지를 모두 막는다.
  - `makeModLanBattleForRequest(request, { randomState })`: MOD 구성이 없으면 null(기존 경로 그대로), 있으면 전투를 만들고 호스트 seed를 고정한다.
- 제품 연결 `elecpj/src/network/netstorm-general-battle-start.js` — 전투 요청에 MOD 구성이 있을 때만 `modAdmission: battle.policy()`를 `createBattleTransport`에 넘긴다. 없으면 기존 호출과 완전히 같다.
- elecpj 대응표는 행 추가 없이 통과한다(E1700~E1702 선례와 같다; 판정은 이 문서에 둔다).

## 검증

- 새 집중 `elecpj/tests/mod-lan-battle.test.mjs` 6/6 — 생성 검증·호스트 seed 고정·클라이언트 미정 seed 제안·합의 수락/거부·실제 `ModLanAdmission` 쌍 펌프로 합의 seed까지 Ready·오류 중지/실패 한 번 인계·반납·요청 결선을 대조했다.
- 제품 인계 `client-campaign-transport` 1건 추가 — MOD 전투 정책이 실제 제품 전송의 입장 장치로 고정됨을 확인했다(해당 파일 8/8).
- 연관 회귀: transport·mod admission/snapshot 21/21(신규 7건 포함), `netstorm-general-battle-start` 16/16. elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1850·웹 Node26 E1851·Node22 E1855)다.

## 다음 단위

E1849 EL-9e1e 개발/배포 두 앱 시작(c4a·c4b3 제품 시작 기준 마감; 실제 두 창 실물은 e에서 마감).
