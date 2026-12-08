# E1842 c3c 실제 두 World/Ready — 같은 두 Client의 전체 Login·Ready·반납

2026-12-09, HJOW-Athlon. `EL-9e1c3c`를 닫았다. E1840 guard 뒤에 깨진 제품 일반 전투 3건을 Native 장면으로 전환하고(깨진 기대가 버그 의존이었음을 확정), 같은 두 Native Client의 전체 Login·Player·시드·월드·Ready·HUD·반납을 실측했다. 직전 단위는 [E1841 실제7Ah 관측](docs/elecpj-native-live-7a-login-1841-20261209.md)이다.

## 구현과 범위

- `elecpj/tests/netstorm-general-battle-start.test.mjs`의 장면 헬퍼에 Native 옵션 통로를 뒀다(`scene(t, reserve, subscriber, options)`·`readyScene(t, options)` → `multiplayerFortScene(t, options)`).
- E1840 guard로 드러난 버그 의존 3건을 Native 장면으로 전환했다. `registerMissionClientPackets`의 typed `register(0x67)`가 0x67 canonical을 지우므로, typed 장면에서 Native 고정본문을 기대한 검사는 Native 장면에서만 성립한다.
  - Native 고정 Login F·Runtime·Fort 복귀, Native Gameplay26F·Runtime·Fort 복귀, 두 제품 Client TCP27h(원격 Fort namespace 준비).
- `bindClient()` hooks에 빠진 `peerAddress`를 보완했다(`this.#transport('peerAddress')`, 서버·메타와 같은 통로). 없으면 비서버 Client의 0x2b Player 수신('*' 주소 치환)에서 명시 실패로 양쪽 Ready까지 진행하지 못한다.
- 새 실측 `두 Native 제품 Client는 전체 Login 뒤 함께 Ready가 되고 HUD·반납을 공유한다`: 메뉴 Host/Join → 대기실 2명 → Start → 루프백 TCP Login 펌프로 양쪽 `localConnectionReady`(phase 14·playerKnown 1), Login 고정 F 양쪽 배송, 전투 seed 공유(`resourcePoolBits` 일치), 호스트 `finishConnection`→HUD·월드 바운드, 양쪽 정리. 두 Ready 동시 성립을 합성값 없이 관측한다.

## 검증

- `netstorm-general-battle-start` 16/16 — 전환 3건·신규 1건 포함, 나머지는 typed 그대로.
- elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 경계는 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1843 session·건설 위임 실장(E1839 미이식 해소: 공통AI·자원·제단·운반·신전·영역 등의 Session 결선)과 제품 기본값 켜기 → EL-9e1d MOD·EL-9e1e 두 앱 시작. 실제 개발/배포 두 창 실물은 e에서 마감한다.
