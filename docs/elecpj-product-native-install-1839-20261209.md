# E1839 제품 Native 최초 설치 훅·게이팅 — 선택 플래그·LAN 제공·typed 불변

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b3a`의 제품 결선 훅을 닫았다(기본값 꺼짐·LAN 제공 게이팅·실제 앱 장치 팩토리·메뉴/단독 typed 불변 검증). 설치 계약(순서·중복 거부)은 [E1838](docs/elecpj-native-client-install-1838-20261209.md)이 닫았다. 다음은 E1840 3b guard·실제7Ah다.

## 구현과 범위

- 새 모듈 `webpj/www/core/product-native-client-devices.js`.
  - `buildProductNativeClientDevices(app, storage)` — 설치용 24종 장치를 같은 현재 앱 전역/owner에서 조립한다. 전송 3장치는 E1836 `makeClientTransmissionDevices`에 현재 기록 동기화(호출마다 고정 버퍼에 복사)를 덧씌워 base 교체 뒤에도 살아 있게 했다. 값 복사가 아니라 호출 시점의 현재 전역/owner를 읽는 closure로 넘긴다.
  - Session·건설 전역(`ClientConstructionGlobals` 미이식)에 닿는 호출(공통AI통지·자원 5사건·제단·운반보충·매몰선택·거주테마·신전 3·영역 3·원격수입·커서취소·기억점·지갑 등)은 같은 이름의 명시 `미이식` 오류를 던지고 성공을 합성하지 않는다. SP 표시·SID 대화상자는 메뉴에 같은 이름의 실제 장치가 생기면 잇는다고 적었다.
  - `tryInstallProductNativeClientDevices(app, storage)` — `options.nativeClientDevices !== true`면 `skipped-flag-off`, LAN 제공(`_canMultiplayer()`)이 없으면 `skipped-lan-unavailable`, 이미 Native면 `already-installed`, 아니면 설치하고 `installed`를 돌린다. 실제 설치 실패(계약 위반)는 그대로 던진다.
- 제품 연결 `webpj/www/netstorm.js` — `_initializeClientWorldStorage`에서 `new RawSurfaceStorage` 바로 뒤·`processes.bindDevices` 앞(CPP 567행 대응)에 훅을 호출한다. 선택 플래그 기본값은 거짓(`nativeClientDevices: false`)이라 기존 메뉴/단독 미션·전체 검사는 typed 경로 그대로다.

## 검증

- 새 집중 검사 `elecpj/tests/product-native-client-install.test.mjs` 5/5.
  - 플래그 꺼짐 → 건너뜀·Native 아님·typed Host 조회·미대여 유지(메뉴/단독 불변).
  - 플래그 켜짐＋LAN 없음 → 건너뜀·typed 유지.
  - 플래그 켜짐＋LAN 있음 → 설치됨·Native 전환·두 번째 시도는 이미 설치됨·Host 조회·무연결 방송 무동작.
  - 실제 결선(기록 판정·입력 큐 예약·동맹 범위)과 미이식 12곳의 명시 오류.
  - 부족한 앱·저장소 거부와 이미 설치됨 반환.
- 연관 회귀: `native-client-install` 3/3·`client-transmission`＋`netstorm-editor-client` 11/11·웹 `raw-campaign-session-load` 저장소 1/1. 웹 eslint(변경 2파일)·elecpj `port-map`(226행)·`boundaries`(57파일·29곳) 통과. 경계 파일은 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1840 3b guard·실제7Ah(두 Client 실측) → c3c 두 Ready. 제품 기본값 켜기와 Session·건설 위임 실장은 그 뒤에 잇는다.
