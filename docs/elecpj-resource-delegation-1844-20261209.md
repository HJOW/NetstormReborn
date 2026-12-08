# E1844 resource 위임 — 자원 6종·운반보충의 Session 결선

2026-12-09, HJOW-Athlon. session·건설 위임의 두 번째 묶음을 닫았다. 제품 Native 장치 중 자원 후처리 6종과 운반 보충을 CPP와 같은 관문·Runtime 보유·Session 본체 전달로 연결하고, 미이식 stub 7종을 걷어냈다. 직전 단위는 [E1843 postPop 위임](docs/elecpj-postpop-delegation-1843-20261209.md)이다.

## 구현과 범위

- `webpj/www/core/raw-campaign-session.js` — 공개 메서드 6종 추가(CPP `RawCampaignSession` 대응, E1843과 같은 직접 전달 패턴).
  - `checkCarrierPostPop(sid)` → `o.priests.checkCarrier` (CPP `CheckCarrierPostPop` 대응).
  - `notifyResourceGeyser(token, sid, operation)` → `o.aiWorld.geyser`, 미결선 거부 (CPP `NotifyGeyserAi` 대응).
  - `handleResourceDamageable(sid, event, count, payload)` → `o.assetBindings.regular.damageableHandle`, 미결선 거부 (CPP `HandleDamageableResourceRegular` 대응).
  - `destroyResourceObject(sid, flags)` → `o.world.destroy` 결과 반환 (CPP `DestroyResourceObject` 대응).
  - `handleCarrierResource(sid, event, count, payload)` → `o.carrierRegular.handle`, 미설치 거부 (CPP `HandleCarrierResourceRegular` 대응).
  - `replenishCarrierNuggets()` → `o.priestModules.replenishNuggets`, 미설치 거부.
  - `startConstruction`은 기존 공개 메서드(`session.startConstruction(sid, 0)`)를 그대로 쓴다.
- `webpj/www/core/product-native-client-devices.js` — resource 6종＋운반보충 stub 7종을 실제 결선으로 교체(CPP `ClientMain.cpp` 499~512·552행 대응). 간헐천 등록은 원문처럼 호출마다 `RawGeyserAiRegistration`을 구성하고 하위마다 Runtime을 보유한다. `carrierRegular` 장치도 함께 묶는다(기존 설치 계약의 선택 장치).
- 남김: damageable 5종·제단·매몰선택·거주테마·신전/영역·원격수입·커서취소·기억점·지갑 stub 11종과 제품 기본값 켜기는 후속 단위다.

## 검증

- 새 집중 `elecpj/tests/product-resource-delegation.test.mjs` 3/3 — stub Session으로 전달 인자·pin 보유·반납·값을 대조하고, Session 없이 요구·간헐천 현재 기록 분기를 검증했으며, 실제 Fort Session의 6종 진입점 동작(라우팅 도달·무효과 정상 복귀)을 확인했다. 파괴성 `destroy` 본문 호출은 stub 수준에서만 검증한다.
- 연관 회귀: install 2종＋postpop 위임 2종＋ai-world＋ai-notice 25/25, 웹 `raw-campaign-session-load` 130/130. elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 경계는 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1845 다음 위임 묶음(damageable 5종·제단) → 매몰·거주·신전/영역·원격·커서·기억점·지갑 → 제품 기본값 켜기 → EL-9e1d MOD·EL-9e1e 두 앱 시작.
