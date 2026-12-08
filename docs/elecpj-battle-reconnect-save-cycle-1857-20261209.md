# E1857 EL-9e2c1 전투 주기 저장 — Kernel 뒤/시간 안내 앞의 10초 재접속 저장 예약

2026-12-09, HJOW-Athlon. EL-9e2c1(전투 주기 저장)의 제품 부모를 닫았다. 직전 단위는 [E1856 제품 입력 caller](docs/elecpj-product-test-battle-input-1856-20261209.md)다.

## 구현과 범위

- 웹 공용 `webpj/www/core/raw-saved-state-write.js` 신설 — E1780이 elecpj에 두었던 writer 3종(`writeSavedState`·`pollSavedStateWrite`·`observeSavedStateWrite`)을 한 글자도 바꾸지 않고 웹 공용으로 옮겼다. elecpj 사본은 같은 경로의 재내보내기로 유지하므로 기존 수신자·검사는 그대로 통과한다.
- 웹 `RawCampaignSession.pollReconnectSave()` — CPP `RawCampaignSession::PollReconnectSave`의 전투 관문이다. 전투가 아니면 조용히 돌아가고, Login이 없으면 명시 오류이며, 주기 저장은 Front에 맡긴다.
- 웹 `RawCampaignSessionLoginFront.pollReconnectSave()` — CPP 004b6730 본체다. 전투에서만 실제 wall로 만료를 검사하고 Login의 실제 재접속 저장을 예약한다(`pollSavedStateWrite(true, reconnectSaveEnd, wallSeconds, saveReconnect)`).
- 공유 `_runCampaignKernelFrame` — CPP ClientMain 00439b39 위치(Kernel 뒤/시간 안내 앞)에 전투 World에서만 `battle.pollReconnectSave` 확장을 호출한다. 웹(핸들러 없음)은 기존 분기로 둔다.
- Electron `editor-runtime`·`NetstormEditorState.pollBattleReconnectSave()` — 전투 World에서만 실제 Session 주기 저장을 예약하고 여부를 돌려준다.

## 검증

- 신규 `elecpj/tests/battle-reconnect-save-cycle.test.mjs` 2건. 단독 LAN 대기실 Start→강제 시작→Ready→완료 뒤 실제 `_runCampaignKernelFrame`으로 확인했다.
  - 비전투 Fort 장면: 호출이 거짓으로 끝나고 파일을 건드리지 않는다.
  - 미래 기한: 실제 wall을 읽되 저장 없이 기한을 보존한다.
  - 만료 기한: 사용자 `Saves/!state.dat` 976바이트·선두 `0x0a004e`를 쓰고 기한을 wall＋10초로 예약한다.
  - 다음 프레임: 기한·파일 mtime이 그대로라 다시 쓰지 않는다.
- 연관 회귀: `general-battle-reconnect-write`(E1780 재내보내기 경로)＋`netstorm-general-battle-start` 53/53, `netstorm-network-client`＋`native-join-test-battle` 35/35, `netstorm-editor-state`＋`netstorm-general-battle-start` 43/43. 웹 `raw-campaign-session`·`login-front`·`mission-timer/client-packets`·`skirmish` 47＋76건 통과. (일반 시작 파일은 두 묶음에 각각 포함)
- elecpj lint·`port-map`(226행)·`boundaries`(56파일·28곳, E1857에서 SHA·행번 갱신) 통과. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다.

## 다음 단위

E1858 EL-9e2c2 선택 관찰/guard(쓰기 실패별 삭제/보존과 guard 관측). 서버 장애 저장·checkpoint 거래(e2c3)와 재접속(e3)·메타 Source(c1b)·메타 장면(EL-9d)은 그 다음이다.
