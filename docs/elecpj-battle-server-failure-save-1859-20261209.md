# E1859 EL-9e2c3 서버 장애 저장 — flags 정리와 실제 Login 재접속 저장 연결

2026-12-09, HJOW-Athlon. EL-9e2c3의 서버 장애 저장 절반을 닫았다(checkpoint 거래/복구 메타데이터와 복구 저장소는 EL-9e3a와 함께 E1860 이후에 잇는다). 직전 단위는 [E1858 선택 관찰/guard](docs/elecpj-saved-state-observation-guard-1858-20261209.md)다.

## 구현과 범위

- 웹 공용 `RawCampaignSession.saveServerFailure()` — CPP 004b6560의 고정 8행(flags 정리) 뒤 실제 Login 재접속 저장을 실행한다. 미션/미확정 Player 관문은 그대로 먼저 반환하고, Login이 있으면 Front의 실제 writer를 쓰고, 없으면 명시 오류다(메타 분기는 EL-9d). 기존 `웹 범위 밖` throw를 제품 writer 호출로 바꾼 것으로, 웹 미션 관문 동작은 그대로다.
- 제품 호출 경로는 이미 연결돼 있었다. 끊김 수신기(0x4b6660)와 연결 감시 훅이 같은 Session 메서드를 부르므로, 실제 서버 장애 때 이전의 명시 throw 대신 실제 `Saves/!state.dat`가 남는다.

## 검증

- 신규 `elecpj/tests/battle-server-failure-save.test.mjs` 2건. 단독 LAN 대기실 Start→강제 시작→Ready→완료 World와 연결 중 World에서 확인했다.
  - Ready 전투: 2번 Player flags에 8을 세우고 저장하면 `((flags & ~0x41) | 0x100)` 규칙대로 정리되고, 실제 `!state.dat` 976바이트·선두 `0x0a004e`·복구 전역(restoreOwner/battleOwner·restoreSubscriber)이 기록된다.
  - 연결 중(known 0 확인): flags만 같은 규칙으로 정리되고 파일 없이 조용히 반환된다.
- 연관 회귀: E1857 주기 저장 2/2, 웹 `raw-campaign-session-load`(관문·반납 포함)·`raw-connection-health`·`raw-connection-ended` 151/151. elecpj lint·`port-map` 226행·`boundaries`(도구 규칙에 따라 `웹 범위 밖` 표지 제거 1건 반영: 56파일·28곳/14파일) 통과. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다.

## 다음 단위

E1860 EL-9e3a 복구 저장소·EL-9e2c3 checkpoint 거래/복구 메타데이터·EL-9e3b 실제 재접속. 메타 Source(c1b)·메타 장면(EL-9d)은 그 다음이다.
