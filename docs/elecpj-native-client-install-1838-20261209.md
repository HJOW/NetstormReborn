# E1838 Native Client 최초 설치 계약 — 순서·중복 거부

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b3a`의 설치 계약 부분을 닫았다(제품 결선·guard·실제7Ah는 후속 단위). `cpppj/ClientMain.cpp` Patch1078 분기(476~566행)의 `Bind*` 호출과 같은 순서로 장기 장치를 묶는 설치 함수를 웹 공용 모듈로 만들었다. 직전 단위는 [E1837 Native Session 결선](docs/elecpj-native-session-bindings-1837-20261209.md)이다.

## 구현과 범위

- 새 모듈 `webpj/www/core/native-client-device-install.js` — `installNativeClientDevices(storage, devices)`가 아래 24종을 CPP 순서대로 묶는다. `netstorm.js`가 이미 묶는 `bindChecking`·`bindDisplayDiagnostics`·`bindGraphClock`과 `processes.bindDevices`는 여기서 다시 묶지 않는다(순서표에도 넣지 않음).
  - `bindGraphTrace` → `bindPostPopDevices` → `bindTransmissionDevices` → `bindPlayerRegularState` → `bindResourceDevices` → `bindProcessDevices` → `bindFlareDevices` → `bindManaDevices` → `bindRewardDevices` → `bindDeletionDevices` → `bindDamageableDevices` → `bindDaisFinish` → `bindSavedGame` → `bindContentDevices` → `bindContentCommand` → `bindCarrierReplenishment` → `bindBuriedResource` → `bindFenceAlliances` → `bindPlayerRecords` → `bindResidenceDevices` → `bindVortexDevices` → `bindRegionLifecycle` → `bindAttackSound` → `bindAllocationDiagnostics`.
  - 각 장치는 값 복사가 아니라 호출 시점의 현재 전역/owner를 읽는 closure로 넘긴다(CPP의 값형 callable·weak owner 대응).
  - 두 번째 설치는 저장소 대여 전에 거부한다(일부 bind에 중복 관문이 없어 `WeakSet`으로 막는다).
- 제품 호출 지점 결선·guard·실제7Ah(3b)·두 Ready는 후속 단위다. 이 단위는 설치 계약(순서·거부)까지만 닫는다.

## 검증

- 새 집중 검사 `elecpj/tests/native-client-install.test.mjs` 3/3.
  - 설치 호출 순서 24종이 `NATIVE_CLIENT_INSTALL_ORDER`와 같고 CPP 476~566행 순서와 일치한다(스파이 기록 대조).
  - 두 번째 설치는 `Native Client 장치의 중복 설치`로 거부된다.
  - 설치 뒤 전송·소유자 장치가 같은 버퍼·값을 쓴다(`broadcastAssetPacket` 전달, Native 판정, Host 조회).
- 웹 lint를 통과했다. 기존 fixture·원본/CD·cpppj 제품·제품 경로는 수정하지 않았다(제품 코드는 손대지 않았으므로 메뉴/단독 미션 경로가 그대로다). 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1839 3a 제품 결선(실제 앱 장치로 설치 호출 연결) → 3b guard·실제7Ah(두 Client TCP Login 관측) → c3c 두 Ready.
