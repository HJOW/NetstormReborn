# elecpj 메타 전투 시작 관측과 서버 로그 폭증 수정 (E2782, 2026-12-18)

## 서버 로그 폭증 수정

내장 root 서버의 `Root: unconnected incoming transceiver on 1` 진단이 순회마다 남아 메타 세션 한 번에 로그가 분당 약 100MB(1분에 170만 줄)로 불어났다.
원문(cpppj `NetworkPump`)은 순회 사이에 select 대기가 있어 드물게 남지만 Node 비동기 순회는 훨씬 자주 돈다.
`network-pump.js`가 같은 슬롯의 이 진단을 10초에 한 번만 남기고 쓰기 대기 집합 추가와 판정은 그대로 둔다(시험 1건 추가). 두 창 세션의 서버 로그는 137MB에서 약 2KB가 되었다.
슬롯 1이 계속 쓰기 준비가 아닌 이유(Node 소켓 `writableNeedDrain`)는 아직 확정하지 않았다.

## 전투 시작 관측 (`smoke-meta-start.mjs`)

- 정보창 행의 아이콘은 왼쪽부터 준비 체크, 특수 슬롯, 계급, 색이다. 방장도 자기 준비 체크를 켜야 하며 시작 단추(`Start Battle`)는 방의 모든 참가자가 준비(`flags&2`)와 `0x2000`을 가질 때만 방장 행에 나타난다(cpppj `HudNsInfoMeta.cpp` 114~116행).
- `0x2000`은 방장이 방 참가 때, 참가자는 방장에게 접속해 7c 로그인에 성공한 뒤 `NotifyClientMetaMaster`로 켠다. 이 두 창 시험에서 방장은 `2005`, 참가자는 준비만 한 `3`을 서버에 보내 시작 단추가 나타나지 않는다.

## 남은 일 (EL-9-29·30)

1. **7c 수신기(`ReceiveClientMetaGameLogin`)**: cpppj `ClientCampaignTransport.cpp` 244~266행. 방장이 참가자의 7c를 검증해 연결을 배정(`DisconnectNative`·`AssignNative`)하고 응답하며, 응답 1이면 `NotifyClientMetaMaster`한다. Electron에는 송신(`client-meta-game-login.js`)만 있다.
2. **1ah/1bh 시작 수신기와 `dispatchNativeBattleStart`**: cpppj `InstallClientStateBattleStartReceivers`와 `UberGump::DispatchNativeBattleStart`·`RunNativeBattleState`. Electron에는 1bh 본문(`receiveClientBattleStartPeer`)과 State7 앞단만 있고 제품 UI 부모가 없다.
3. **같은 PC 시험의 한계**: 참가자는 방장에게 `자기 gameServerPort`로 접속하므로(`connectMasterSteps`) 두 앱이 같은 포트를 써야 하지만 같은 PC에서는 두 번째 앱이 포트를 열 수 없다(원본도 같은 한계). 실제 시작 인계는 두 대의 PC(예외 호스트 VM)에서 확인해야 한다.
