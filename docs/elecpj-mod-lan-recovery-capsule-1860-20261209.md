# E1860 EL-9e3a 복구 캡슐 — NSLCAP01/v1 고정 바이트·검증

2026-12-09, HJOW-Athlon. EL-9e3a의 첫 조각으로 복구 캡슐 코덱을 닫았다. 직전 단위는 [E1859 서버 장애 저장](docs/elecpj-battle-server-failure-save-1859-20261209.md)다.

## 구현과 범위

- 신규 `elecpj/src/network/mod-lan-recovery-capsule.js` — CPP `LanRecoveryCapsule.cpp`의 이식이다. 소켓/VM/RNG를 실행하지 않는다.
  - `encodeLanRecoveryCapsule({routes, frozen, battleId, seed, faultedIds})`: 식별·경로(ID 오름차순)·고정 MOD 구성 재인코드 일치·빈 구성 seed 금지·오류 ID 부분집합을 검증하고 `NSLCAP01`·버전1·전투 ID·MOD 유무·seed·경로·구성 wire·패키지(id 정렬)·오류 ID 뒤 SHA256 digest를 붙인다.
  - `decodeLanRecoveryCapsule(bytes, {validatePackage, trusted})`: 크기·magic·버전·digest·전투 ID·경로 정규 순서·구성 wire·패키지 수/선언 일치·동기 재검증(성공·원문 동일·manifest id)·오류 ID 정규 순서·뒤따름 없음·부분집합을 검증하고 고정 스냅샷을 다시 얼려 구성을 재인코드 대조한다. 빈 구성은 검증기/신뢰 자료를 요구하지 않는다.
  - CPP와의 의도적 동일점: 빈 오류 ID의 인코드는 허용·해독은 거부, 비동기 검증기 거부, 신뢰 자료 없는 MOD 구성 거부.

## 검증

- 신규 `elecpj/tests/mod-lan-recovery-capsule.test.mjs` 6건. 고정 스냅샷·경로·신뢰 자료는 실제 모듈로 만들고 guest 코드는 평가하지 않는다.
  - 생성 계약 10종 거부(식별·경로·고정 구성 위조·seed 범위·빈 seed·미선언/과다 오류).
  - 고정 바이트 오프셋(magic·버전·전투 ID·seed·경로·구성 길이·구성 wire)과 digest 재계산·인코드 결정성.
  - 왕복(빈 구성·단일·다중·오류 포함, 패키지 id 정렬·오류 정렬·해시 일치).
  - 해독 거부(크기·magic·버전·digest·잘림·전투 ID·MOD 선언·경로 수/순서·패키지 실패/불일치/비동기·신뢰 누락·빈/비정규/미선언 오류·뒤따름).
- 연관 회귀: mod-lan config/snapshot/admission/battle＋lan-battle-lobby 35/35. elecpj lint·`port-map`(226행, 행 추가 없음)·`boundaries`(56파일·28곳) 통과. 게임 창 실행은 없다.
- C++ 교차 대조는 하지 않았다(MSVC 도구 없음). 고정 바이트는 CPP 소스의 필드 순서·폭과 직접 대조했고, 구성 wire·SHA256·패키지 검증은 기존 JS↔CPP 대조 모듈을 재사용한다. 교차 실행은 EL-9g 실물 검증 때 한다.

## 다음 단위

E1861 EL-9e3a 복구 저장소 파일 거래(`LanRecoveryStore`: 읽기 종류·검증·삭제/보존·세대). 세션 묶음·재접속(e3b)·checkpoint 거래(e2c3 나머지)는 그 다음이다.
