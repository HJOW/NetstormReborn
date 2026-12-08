# E1863 EL-9e3a 복구 읽기 판정 — ClientLanRecovery 결정 코어

2026-12-09, HJOW-Athlon. EL-9e3a의 읽기 판정(`ClientLanRecovery`)을 닫았다. 직전 단위는 [E1862 세션 묶음](docs/elecpj-lan-recovery-session-1862-20261209.md)다.

## 구현과 범위

- 신규 `elecpj/src/network/client-lan-recovery.js` — CPP `ClientLanRecovery.cpp`의 결정 부분을 옮긴다. 월드/소켓을 만들지 않고, 파일 거래(E1861)·캡슐 검증(E1860)·세션 묶음(E1862)을 재사용한다.
  - `readSaved(expected, expectedBattleId, expectedRoutes)`: 검증 사본만 caller에 공개한다. 없으면 Legacy reader, Blocked면 거절, LAN이면 MOD 강제 종료/고정 시각·신뢰 검증기 확인 뒤 캡슐을 재검증하고 전투 ID·경로·MOD 선언·seed를 대조한다(일치하지 않으면 거절). 보통/LAN이면 Native 사본을 읽는 쪽에 넘긴다.
  - `newSession`·`prepared`/`rejected`/`absent`·`Reject`·`ClearPrepared`·`TakeFailure`(한 번만 소비)·`Diagnostics`(종류·거절·반납·준비·실패·저장 실패)·`Dispose`.
  - `lanRecoveryFailureBody(language)` — 제품 UI용 여섯 언어 복구 실패 안내(CPP 문구 그대로, 한국어 7·일본어 5·독일어 3·프랑스어 2·스페인어 4).
- JS 대응: `ModLanBattle`/광고 경로는 호출자가 넘기는 값 객체(`{battleId, configSha256, hasMods, seed, faultedIds}`·`LanBattleRoutes`)로 받는다. 로더·읽기·강제 종료·고정 시각은 주입한다(제품 배선은 e3c/UberReconnect에서 잇는다).

## 검증

- 신규 `elecpj/tests/client-lan-recovery.test.mjs` 11건. 실제 임시 디스크·실제 Native 파일·실제 캡슐로 확인했다.
  - 없음·단독(기존 경로)·차단(한 번만 UI·진단 보존)·일반(Native 사본 전달).
  - LAN 검증·Native 묶음(LanEmpty/LanMods·준비·이미지 일치), 전투·경로·MOD 선언 불일치 거절, 로컬 오류 합침(이전 checkpoint 해제 금지).
  - MOD 강제 종료·고정 시각·신뢰 누락 차단, 예상 없는 요청의 전투 ID·경로 대조(선언 일치성 포함), 전투 없는 요청의 LAN 거절.
  - NewSession·반납·실패 본문·진단·저장 경로 없음(단독 읽기·세션 비움).
- 연관 회귀: 세션 9건·저장소 13건·캡슐 6건과 함께 39/39. elecpj lint·`port-map`(226행, 행 추가 없음)·`boundaries`(56파일·28곳) 통과. 게임 창 실행은 없다.
- C++ 교차 실행은 하지 않았다(MSVC 도구 없음). EL-9g 실물 검증 때 교차 실행한다.

## 다음 단위

E1864 EL-9e3b 실제 재접속(`RawBattleReconnect`·UberReconnect 배선)과 e2c3 나머지(checkpoint 거래·복구 메타데이터 제품 인계). 메타 Source(c1b)·메타 장면(EL-9d)은 그 다음이다.
