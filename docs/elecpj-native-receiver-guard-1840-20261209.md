# E1840 3b guard — Native 수신기 설치·대여의 장기 장치 선행 계약

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b3b`의 guard 절반을 닫았다. cpppj가 `UsesNativeTransmissionDevices()`를 요구하는 다섯 계약 중 웹·elecpj 제품에 존재하는 세 갈래(Login·gameplay 수신기 설치, Session Login/게임플레이 대여 경로)에 장기 장치 선행 계약을 연결하고, typed 경로는 그대로임을 검증했다. 직전 단위는 [E1839 제품 결선 훅](docs/elecpj-product-native-install-1839-20261209.md)이다.

## 구현과 범위

- `elecpj/src/network/native-login-packet-receivers.js` `installNativeLoginPacketReceivers` — 저장소가 Native 장기 장치를 쓰지 않으면 설치를 거부한다(cpppj `NativeLoginPacketReceivers.cpp` 52행의 `invalid_argument` 대응).
- `elecpj/src/network/native-gameplay-packet-receivers.js` `installNativeGameplayPacketReceivers` — 같은 guard(cpppj `NativeGameplayPacketReceivers.cpp` 52행 대응).
- `elecpj/src/network/client-campaign-transport.js` `makeClientCampaignTransport` — Native 저장소에서만 Native Login·gameplay 수신기를 설치하고 대여 장치(`bindLoginPacketReceiver`·`bindGameplayPacketReceiver`)를 공개한다. typed 저장소의 제품 전송은 typed 기본표만 둔다.
- `elecpj/src/network/netstorm-network-client.js` — Client facade 표면에 `usesNativeTransmissionDevices()` 판정을 그대로 읽는 통로를 둔다(값 복사가 아니라 호출 시점의 저장소 판정).
- `webpj/www/core/raw-campaign-session-login-front.js` `registerReceivers` — Native 저장소에서만 Native 0x31·Login 11종·0x3d·0x78 고정 F를 대여하고, typed 저장소에서는 기존 typed 등록을 그대로 쓴다(cpppj `RawCampaignSessionLogin.inc` 265~285행 대응).
- `webpj/www/core/raw-campaign-session.js` `registerCarrierCommandPrefix` — Native 저장소에서만 Native gameplay 25종 대여를 쓰고, typed 저장소에서는 기존 typed 등록을 그대로 쓴다.
- 남김: `NativeCarrierPacketReceivers`·`NativeConstructionPacketReceivers`·`CampaignClientServices` 건설 bind는 웹 대응이 Session 지역 상태라(port E1193) 이번 guard 대상이 아니며, 건설 이식 뒤에 잇는다. 실제7Ah·Login 진행 관측(두 Client 실측)은 E1841에서 잇는다.

## 검증

- 새·수정 집중 검사.
  - `native-login-packet-receivers` 7/7 — Native 장면 설치·대여·observer·거부 그대로, typed 장면 설치 거부 1건 추가.
  - `native-gameplay-packet-receivers` 5/5 — 같은 구성, typed 거부 1건 추가.
  - `client-meta-battle-options` 34/34 — Native 장면으로 전환.
  - `client-campaign-transport` 5/5 — Native 장면 4건 그대로(루프백 TCP 포함), typed 장면은 대여 장치 미합성·typed 기본표 1건 추가.
  - `general-battle-session-login-front` 9/9·`netstorm-network-client` 32/32·`product-native-client-install`＋`native-client-install` 8/8 — typed 경로 불변.
- 웹·elecpj lint(변경 11파일)·elecpj `port-map`(226행)·`boundaries`(57파일·29곳) 통과. 경계는 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 관련 집중 100건(직접 수정 51건·신규 typed 거부/미합성 3건 포함＋불변 49건) 통과. 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1841 3b 실제7Ah·Login 진행(두 Client 루프백 실측: 상대 7Ah 선언 길이가 4바이트 fallback이 아닌 CPP 길이·Login 진행) → c3c 두 Ready.
