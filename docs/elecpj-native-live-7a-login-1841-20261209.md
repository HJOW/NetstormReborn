# E1841 3b 실제7Ah·Login — 두 Client 루프백 실측 관측

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b3b`의 실측 절반을 닫았다. Native 저장소의 제품 전송(`makeClientCampaignTransport`, E1840에서 guard 완료)에서 실제 루프백 TCP로 상대 7Ah·Login 0x27의 선언 길이가 4바이트 fallback이 아닌 CPP 관찰기 길이임을 관측했다. 직전 단위는 [E1840 수신기 guard](docs/elecpj-native-receiver-guard-1840-20261209.md)다.

## 구현과 범위

- `elecpj/tests/client-campaign-transport.test.mjs`에 실측 2건을 더했다(같은 파일의 루프백 harness·`scene(t, { nativeClientDevices: true })` 재사용).
  - 상대 7Ah: 선언 WORD를 writer가 남긴 4바이트 fallback 그대로 둔 패킷을 `wire.send`(읽기 전용)와 `wire.sendMutable`로 보내 실제 TCP 상대의 수신 바이트를 견준다. 읽기 전용은 4바이트만 가고, mutable은 관찰기가 데이터+9의 CPP 길이를 확정해 전체가 간다. 받은 안쪽 패킷의 WORD·페이로드·`dispatch.validate()`를 함께 확정한다.
  - Login 0x27: 같은 견줌으로 읽기 전용 4바이트 fallback과 mutable의 이름+파일+17 CPP 길이를 관측한다. 송신 분배기의 0x27 고정 F(0x004a7800)·가변 길이와 `validate()`도 함께 확정한다.
  - 클라이언트 연결은 항상 집합 전송이므로 상대 바이트는 집합 프레임으로 받아 안쪽 패킷을 견준다(새 helper `receiveBatchInner`·`receiveExactly`).
- 남김: 전체 Login 핸드셰이크 진행과 두 Ready는 c3c에서 잇는다. 이 단위는 선언 길이·고정 F 라우팅 계약까지만 관측한다.

## 검증

- `client-campaign-transport` 7/7 — 기존 5건 그대로, 신규 실측 2건 통과.
- elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 제품 소스 변경이 없어 경계 갱신이 필요 없었다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1842 c3c 실제 두 World/Ready(같은 두 Client의 전체 Login·Player/시드/월드·Ready/HUD·일반 패킷과 반납) → session·건설 위임과 제품 기본값 켜기.
