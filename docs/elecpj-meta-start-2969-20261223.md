# E2969 메타 링 전투 Start 시도와 같은 PC 한계 판정 (EL-9-88), 정기 Electron 회귀 (2026-12-23)

## 결론

메타 링 전투 Start(EL-9-88)는 **같은 PC의 두 앱으로는 원리상 재현할 수 없다**고 판정하고 두 대 PC 확인 항목(UV-5)으로 옮겼다. 링 참가자는 방장에게 게임 연결(연결 9)을 열 때 **방장 IP + 자기 `gameServerPort`** 로 접속한다(elecpj `native-meta-connected-state.js` `connectMasterSteps`, cpppj `NativeMetaConnectedState.cpp` 23행 모두 `g.gamePort`). 원본은 LAN의 모든 PC가 같은 게임 포트를 쓴다는 전제다. 같은 PC의 두 앱은 같은 포트를 동시에 들을 수 없어 서로 다른 포트(6799·6999)를 써야 하고, 그러면 참가자는 방장이 아니라 자기 포트로 접속한다.

## 관측 (`elecpj/tools/smoke-meta-start.mjs`, `extracted/meta-start-1~3`)

- 두 elecpj 앱이 같은 내장 서버 메타에서 같은 링(전투 7)의 좌석 2·3에 앉았다. 각자 자기 PlayerInfo 행의 준비 단추를 누르자 두 창의 참가자 플래그가 Host `0x2005→0x2007`, Peer `0x1→0x3`(준비 비트 2)로 함께 바뀌었다(두 창 전파 확인).
- Start 단추는 숨김으로 남았다: 표시 조건이 "다른 모든 참가자의 준비(2)와 방장 접속 승인(0x2000)"인데(`native-player-info-layout.js` 32행), Peer에 0x2000이 생기지 않았다. 0x2000은 참가자가 방장에게 7c 로그인을 보내 승인받은 뒤 방장 통지(1fh)로 켜는 비트다(`client-meta-game-login-receive.js`·`client-meta-master-notify.js`).
- 원인 확인(`meta-start-3` netstat): Peer(PID 76536)가 `192.168.0.94:6999`(자기 게임 포트)로 접속을 반복해 TIME_WAIT 30여 개와 자기 자신과의 ESTABLISHED만 남았고, 방장 포트 6799로의 연결은 없었다.
- 두 앱 오류 0, 종료 코드 0.

도구는 두 대 PC(같은 게임 포트) 확인 때 그대로 쓸 수 있도록 남긴다(같은 PC에서는 위 지점에서 멈춘다).

## 정기 Electron 전체 회귀 (E2969)

E2965·E2967·E2968의 3개 비회귀 단위로 도래했다(E2966 Node22 회귀는 세지 않음). 소스 `c5386b7ac`(20261223-54)에서 실제 창 시험과 겹치지 않게 실행했다.

| 검사 | 결과 | 시간 |
| --- | --- | --- |
| Electron 전체 `npm --prefix elecpj test`(Node 26.13.0) | 4,075/4,075, 실패·취소·skip·todo 0 | 1,287초 |

## 정기 웹 Node26 전체 회귀 (E2970)

E2965·E2967·E2968·E2969의 4개 비회귀 단위로 도래했다. 소스 `c5df40d9d`(20261223-55, 웹 소스는 E2968 이후 변경 없음)에서 실제 창 시험과 겹치지 않게 실행했다.

| 검사 | 결과 | 시간 |
| --- | --- | --- |
| 웹 전체 `npm --prefix webpj test`(Node 26.13.0) | 7,532/7,532(E2968 시험 1건 추가), 실패·취소·skip·todo 0 | 198초 |
