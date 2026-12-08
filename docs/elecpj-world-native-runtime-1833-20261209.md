# E1833 Native 현재 World 소비 — 장기 대여 15종 결선

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c4a` 기존 대여 결선과 `EL-9e1c3b3b2b1b3c2c4b` 남은 대여의 결선 부분을 완료했다(두 체크의 '결선' 범위. 수명 검사는 후속 단위에서 `bindRuntime`·`bindRuntimePin`·반납 경로와 함께 마저 닫는다). C++ 제품1456(`d00b85970`)의 `RawSurfaceWorld::BindRuntime` 중 `UsesNativeTransmissionDevices` 블록의 대여15종을 웹 `raw-surface-world.js` `bindRuntime`에 결선했다. 직전 단위는 [E1832 다리·방어](elecpj-bridge-defense-regular-1832-20261208.md)이다.

## 구현과 범위

- `bindRuntime(hooks)` 뒤에 Native 분기를 더했다. `storage.usesNativeTransmissionDevices()`가 참일 때만 15종을 CPP 328~342행과 같은 순서로 건다: SurfaceLifetime → Depend → Carrier → Dude → Residence → FactoryRegular → Vortex → Attack → PlayerRegular → Priest → Ritual → Damageable → Bomb → Content → Gump.
- 각 묶음은 hooks의 같은 이름 칸을 펼친 값형 복사(`{...hooks.carrierRegular}` 등, CPP의 값형 `RawSurface*Bindings` 복사 대응)에 현재 `runtimePin`(결선 시점 null, `bindRuntimePin` 뒤 전체 pin)을 덧붙인다. Content는 `{notice, captured}`, Gump는 `{notice}`, SurfaceLifetime은 `{fallWalker, bridgeEffect}`를 쓴다.
- 15개 release 증빙을 `#nativeUses`에, pin 전파용 묶음을 `#nativeRuntimes`에 보관한다. 결선 도중 저장소 bind가 거부하면 앞에서 건 대여만 반납하고(자기 대여만 푼다) 예외를 그대로 올린다.
- `bindRuntimePin(pin)`은 기존 4종(Factory·Display·Pop·Process)에 더해 15종 묶음의 `pin`을 같은 callable로 교체한다(CPP `BindRuntimePin` 353~363행 대응).
- `dispose()`는 기존 해제에 더해 15종을 release하고 보관값을 비운다(CPP의 shared_ptr 소멸 대응). 생성자 실패 경로는 `bindRuntime`을 호출하지 않으므로 손대지 않았다.

## 검증

- 새 집중 검사 `elecpj/tests/world-native-runtime.test.mjs` 5/5.
  - 결선 순서 15종이 CPP 328~342행과 같은지 스파이 기록으로 대조한다.
  - 같은 World의 두 번째 결선(월드 관문)과 저장소 직접 중복 대여 2건을 거부한다.
  - 반납 뒤 같은 저장소에 다시 결선하면 15종 순서가 그대로 나온다.
  - `bindRuntimePin` 전/후/해제의 pin callable이 15종 묶음에 그대로 반영된다(묶음 캡처 후 동일성 비교).
  - typed 판본(전송 장치 미결합)에서는 저장소 bind를 하나도 호출하지 않고 `core()` 경로가 그대로다.
- 결선 순서는 실행 관측이 아닌 CPP 원문(`cpppj/src/client/RawSurfaceWorld.cpp` 328~342행)과의 대조다. 순서는 성공 경로에서 관측되지 않으므로(15종이 모두 성공하면 흔적이 남지 않음), 상수 `NATIVE_BIND_ORDER`와 원문을 함께 고정한다. 순서가 바뀌면 테스트와 원문을 동시에 고쳐야 한다.
- 웹 lint와 양쪽 빌드(웹 번들 재생성·Electron 번들), 대응표(Electron 226행 원천 일치)·경계를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다. 게임 창 실행은 없다.
- 연관 53건(신규 5 + `raw-surface-world` + `raw-surface-storage`)을 통과했다.

## 다음 단위

c2c4의 수명 검사(대여 순서·중복 거부·반납/재진입 수명이 CPP와 같고 typed 경로가 그대로인지 `bindRuntime`·`bindRuntimePin`·반납 경로 전체로 닫기) → `c2d` private writer/Host 최초 결선 → `EL-9e1c3b3b2b1c1~c3` Client 장기3장치.
