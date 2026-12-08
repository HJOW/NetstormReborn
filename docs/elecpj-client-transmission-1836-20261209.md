# E1836 Client 장기3장치 — 방송·대상 판정·대상 mutable 송신

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b1c1~c3`을 닫았다. C++ 제품1456(`d00b85970`)의 `ClientMain.cpp` Patch1078 분기 `BindTransmissionDevices` 세 콜백(487~497행)을 웹 `raw-client-transmission.js`에 옮겼다. 첫 Factory/Host/World 앞 제품 설치(`3a1`)는 후속 단위에서 잇는다. 직전 단위는 [E1835 기본 writer](docs/elecpj-process-default-writer-1835-20261209.md)이다.

## 구현과 범위

- 새 모듈 `webpj/www/core/raw-client-transmission.js` — `makeClientTransmissionDevices({records, battleOwner, registry, packetSources, assertDisplay})`가 `{broadcast, connected, send}`를 돌려준다. 값 복사가 아니라 호출 시점의 현재 기록/owner/연결표를 읽는다(CPP의 값형 캡처·참조 읽기 대응).
  - 방송(`c1`): owner 1..8을 돌며 현재 활성 비트(`records[owner*180+0x50]&1`)·현재 연결 token·로컬 제외(battleOwner)를 거쳐 실제 Source 수명을 확인한 뒤 같은 버퍼로 `SendDirect`한다. 4e2e30의 Player→현재 NULL 연결→현재 로컬 제외 순서이며 4e2dc0 관문을 추가 반복하지 않는다.
  - 대상 판정(`c2`): 1..8 밖이면 거짓, 범위 안에서는 활성 비트 그대로. 물리 범위 밖이면 원문과 같은 문구로 거부한다.
  - 대상 mutable 송신(`c3`): token이 있을 때만 Source 수명을 요구하고(NULL 연결은 요구 없이 통과), `SendMutableNative`로 선택된 backend의 observer·큐를 한 번 실행한다. 수신/성공값은 합성하지 않는다.
- 원문 예외 문구는 글자 그대로 보존한다: `Squid방송의현재Player물리범위`, `Squid방송의선택된실제Source수명미공개`, `Squid대상의현재Player물리범위`, `Squid대상송신의실제Source수명미공개`.
- 등록소 원시 연산(`transceivers`·`node`·`SendDirect`·`SendMutableNative`)과 `PacketSources::Resolve`·Player 9기록·battleOwner는 이미 이식된 것을 재사용하며 새로 만들지 않았다.

## 검증

- 새 집중 검사 `elecpj/tests/client-transmission.test.mjs` 7/7.
  - 방송 순서/대상: 활성 1·2·3·5 중 로컬 1 제외·비활성 건너뛰기 뒤 2·3·5에 같은 버퍼로 순서대로 `SendDirect`한다.
  - 방송 거부: Source 미공개·Player 물리 범위 밖.
  - 대상 판정: 범위 밖 거짓·활성 참·비활성 거짓·물리 범위 밖 거부.
  - 대상 송신: token+Source 수명 확인 뒤 backend 한 번 실행(같은 `records`·함수형 assertion 전달), Source 미공개 거부, 빈 연결 자연 통과.
  - 장치 계약 누락은 만들 때 거부한다.
- 이번 단위는 실행 관측이 아니라 CPP 원문(`ClientMain.cpp` 487~497행)과의 분기·순서·문구 대조다. 전체 `ClientMain`을 창 없이 구동하는 관측 장치는 두 앱 Start(`EL-9e1e`)에서 실제 TCP 장면으로 닫는다.
- 웹 lint를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 게임 창 실행은 없다.
- 연관 7건(신규)을 통과했다. 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

`EL-9e1c3b3b2b2a~d` Native Session 결선 → `EL-9e1c3b3b2b3a1·a2·b` 제품 최초 설치·guard/실제7Ah → 전체 지연 TCP Login/이전 World·두 Ready.
