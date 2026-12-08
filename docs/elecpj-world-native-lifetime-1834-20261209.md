# E1834 Native 현재 World 소비 — 수명 검사

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c4`의 남은 수명 검사를 닫았다(E1833에서 결선 범위 마감). C++ 제품1456(`d00b85970`)의 `RawSurfaceWorld::BindRuntime`·`BindRuntimePin`·소멸 순서와 대조해, 웹 `raw-surface-world.js`가 같은 장기 대여 수명을 지키는지 확인했다. 직전 단위는 [E1833 결선](elecpj-world-native-runtime-1833-20261209.md)이다.

## 검증

`elecpj/tests/world-native-runtime.test.mjs` 7건(신규 2 + E1833 5) 통과.

- 15종 전체의 직접 중복 대여 거부 — World 결선 뒤 저장소 15개 bind를 직접 호출하면 모두 거부된다. 두 대여 계약 문구(`Dude 실제 현재 이동…`, `거주 구역 현재 Runtime 대여 계약`)에는 '중복/누락'이 없어 정규식을 `/대여/`로 고쳤다(관측 대조로 발견).
- pin 재진입 — `bindRuntimePin(A)` → `bindRuntimePin(null)` → `bindRuntimePin(B)` 뒤 15종 묶음의 `pin`이 차례로 A·null·B와 같은 callable이다(묶음 캡처 후 동일성 비교).
- 반납 뒤 15종 전체 해제 — World 반납 뒤 15종을 직접 다시 빌릴 수 있고(자기 대여만 풀림) release로 정리한다.
- E1833 5건(결선 순서·World 중복 관문·반납 뒤 재결선·pin 전파·typed 경로 불변)도 그대로 통과한다.

## 구현 변경

테스트만 추가했고 제품 코드는 바꾸지 않았다. 웹·Electron lint와 대응표(Electron 226행 원천 일치)·경계를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다. 게임 창 실행은 없다.

## 다음 단위

`c2d` private WriteDefaultForm·Storage.Processes 최초 결선 → `EL-9e1c3b3b2b1c1~c3` Client 장기3장치.
