# E2976 MOD 구성 불일치 거절 진단 — 대기실·복구 두 단계 실제 창 대조와 복구 거절 안내 결함 수정 (EL-9-14, 2026-12-23)

## 결론

EL-9-14(MOD 켬 재접속의 고정 사본 일치와 불일치/오류 거절 진단)를 **완료**했다. 고정 사본 일치·오류 중지 유지는 E2974, 이번에는 불일치 거절 진단을 CPP 두 장치와 대조했다. 그 과정에서 **elecpj 결함**을 고쳤다: 복구 단계에서 MOD 입장이 거절되면 elecpj는 이유를 보이지 않고 한 번 더 재시도(시간 초과) 뒤 메인 메뉴의 "재접속하시겠습니까?" 질문으로 되돌아갔다. cpppj는 `modLanBattle_->TakeFailure()`가 있으면 `ModLanAdmissionFailed`로 World를 정리하고 "MOD LAN" 창(원인·Back)을 띄운다.

## 수정 (elecpj 전용)

- `netstorm-network-client.js` `pollReconnectBattleWorld`: 게시할 복구 읽기 실패가 없으면 현재 LAN World의 `modBattle.takeFailure()`(송신 쪽 입장 거절)를 한 번 꺼내 `ModLanAdmissionFailed`(인자=원인)로 게시하고, 그 명령을 `ModRecoveryFailed`와 같은 실행 경로로 받는다.
- `game-platform.js`·`editor-runtime.js`: 거절 콜백이 원인을 넘긴다.
- `netstorm-editor-state.js` `showRecoveryFailure(reason)`: 원인이 있으면 같은 "MOD LAN" 창에 대기실과 같은 현재 언어 문장(`lanErrorText`, E2806 결정)으로 보인다. 원인이 없으면 기존 복구 실패 안내 그대로다.

## 대조

| 단계 | CPP 기준 | elecpj |
| --- | --- | --- |
| 대기실(구성 다른 참가자의 Join) | `tools/cpp_mod_mismatch_lobby.py` 네 사례(list·version·content·runtime) 통과(`extracted/cpp-mod-lobby-2976`): 양쪽 입장 장부에 원인 코드·닫힘, 거절된 참가자는 명단에 없음, 본문에 `modContentMismatch:lan.tcp-probe` | `NETSTORM_LAN_TEST_MOD=mismatch` (`extracted/lan-mod-mismatch-2·3`): 양쪽 장부 `modContentMismatch`·닫힘, 호스트 명단 `1. Host`만, 두 창 본문 "The MOD contents do not match. (lan.tcp-probe)" — 원인 코드 대신 번역 문장은 E2806의 의도된 차이 |
| 복구(A 전투 참가자의 복구 저장을 구성이 다른 B 전투에) | `tools/cpp_mod_mismatch_recovery.py`: 외래 A와 B 호스트 장부에 게임 채널 거절, A는 `mod-lan-error` 창과 World 정리, B 호스트 전투 유지 | `NETSTORM_LAN_TEST_MOD=recovery-mismatch` (`extracted/lan-mod-recovery-mismatch-3`): 양쪽 장부 게임 채널 `modContentMismatch`, 외래 앱 World 정리·"MOD LAN — The MOD contents do not match. (lan.tcp-probe)"·Back, B 호스트 phase14·ready 유지. 수정 전(`-2`)은 재시도 `modAdmissionTimeout` 뒤 재접속 질문으로 되돌아감 |

`recovery-mismatch` 장치: A 전투(검사 MOD 원문)에서 참가자 복구 저장(976B와 `.lan`)이 생기고 정기 저장이 한 번 더 지나도록 10초 기다린 뒤 참가자를 강제 종료(첫 회차 `-1`은 저장 직후 끊어 복구 질문이 뜨지 않았다), 호스트를 정상 종료하고 참가자 폴더를 복사한다. 같은 대기실·게임 포트로 다른 구성(fault 사본)의 B 전투를 연 뒤 사본 폴더로 앱을 띄워 복구 Yes를 누르고 60초 동안 두 쪽을 기록한다.

## 검사

- Electron lint(변경 파일·도구), 운영 빌드, 복구·재접속·네트워크 Client·대기실 관련 254/254, 호스트 경계 일치, `port-map` 원천 일치.
- 실제 창 회귀: `fault`(`lan-mod-fault-3`) 통과, 대기실 `mismatch`(`lan-mod-mismatch-3`) 같은 결과.
- 공유 웹 소스 변경 없음.

## 정기 웹 Node22 전체 회귀 (E2977)

E2967~E2969·E2971~E2974·E2976의 8개 비회귀 단위로 도래했다. 소스 `65823470a`(20261223-64)에서 실제 창 시험과 겹치지 않게 실행했다.

| 검사 | 결과 | 시간 |
| --- | --- | --- |
| 웹 전체 `npm --prefix webpj test`(Node 22.23.3) | 7,533/7,533, 실패·취소·skip·todo 0 | 258초 |
