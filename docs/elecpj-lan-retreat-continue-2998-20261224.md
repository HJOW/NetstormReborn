# E2998 LAN 퇴각 뒤 결과 창이 뜨지 않던 결함(EL-9-90) 수정과 결과 Continue 실제 확인(EL-CP1551-1) (2026-12-24)

작업 PC HJOW-Athlon(실행 확인 예외 호스트). 개발 실행 elecpj 두 창, 영어, 같은 PC, 격리 사용자 루트.

## 발견

EL-CP1551-1(전투 결과 Continue = `GoMultiplayer,1`)을 실제로 보려고 두 창 LAN 전투에서 참가자 입력 큐에 cpppj CP1551 도구와 같은 `LeaveBattle,1`(0x020000c5, 1, 1)을 넣었더니 World는 반납됐지만 결과 창(BattleOver3)이 뜨지 않았다.

- 두 창 관측(`extracted/el-990-probe`): 주최·참가자 모두 `input.command` 확장이 이 명령을 일반 이탈 부모(`generalBattleCommand` → `leaveNetstormGeneralBattle`)로 맡는다.
- 단위 장면(음향 장치 없음)에서는 같은 명령 뒤 한 번의 State 폴링으로 phase 6·결과 창(`Continue` = `GoMultiplayer,1`)까지 간다.
- 실제 앱의 참가자 로그(`extracted/el-cp1551-continue-3/Peer/사용자 자료/logs`): `State 6` → 로컬 연결 반납 직후 `Native 메뉴 정리 중 음악 감독이 교체되었습니다`(`installNativeBattleReturnState` 앞단의 `restore`) 예외, 그 뒤 매 프레임 `활동 송신의 실제 World 없음`.

## 원인과 수정

`elecpj/src/editor/netstorm-fort-music.js` `makeNetstormFortMusic().restore`는 Native 정리 동안 결과 곡 선택/잠금을 가진 감독을 보관했다가 되살린다. 음향 장치가 있는 실제 앱에서는 정리 중 다른 State 경로(장면 시작/종료)가 `app._sceneMusic`을 새 감독으로 바꿔 두었고, `restore`가 이를 "교체"로 보고 예외를 던져 State6 결과 처리가 끝나지 못했다.
수정: 끼어든 새 감독을 `end()`로 끝내고 보관 감독을 되살린다(결과 곡·잠금 유지). 단위 장면은 음향 장치가 없어(`createMenuMusic` null) 이 갈래에 닿지 않아 드러나지 않았다.

## 확인

- `elecpj/tests/netstorm-fort-music.test.mjs` 새 시험(끼어든 감독 종료·보관 감독 복원·결과 곡 유지) 4/4.
- `elecpj/tests/netstorm-general-battle-start.test.mjs` 새 시험: 주최 쪽 LAN 전투의 `LeaveBattle,1`이 결과3·abort1·next6을 예약 → 다음 폴링에서 phase 6과 `Continue`(`GoMultiplayer`,1) 결과 창. 24/24.
- 실제 두 창(`NETSTORM_LAN_TEST_LEAVE_CONTINUE=1 node elecpj/tools/smoke-lan-battle-start.mjs extracted/el-990-fix-2`): 참가자 퇴각 → `Battle Over` 결과 창(phase 6, `Continue` = `GoMultiplayer,1`) → Continue 실제 클릭 → `Local TCP/IP Battle` 선택 창(`Host Local Battle`), 두 앱 오류 0, 도구 통과. cpppj CP1551의 실제 퇴각 결과와 같은 흐름이다.
- 도구: `elecpj/tools/smoke-lan-battle-start.mjs`에 `NETSTORM_LAN_TEST_LEAVE_CONTINUE=1`(위 흐름)을 더했다.

## 정기 Electron 전체 회귀 (E2999)

E2995·E2997·E2998의 3개 비회귀 단위로 도래했다(E2996 웹 회귀는 세지 않음). 소스 `b49b68b5a`(20261224-26)에서 `npm --prefix elecpj test`: 4,082/4,082, 실패·취소·skip·todo 0, 1,216초. 실제 창·번들 빌드·다른 전체 회귀와 겹치지 않았다.
