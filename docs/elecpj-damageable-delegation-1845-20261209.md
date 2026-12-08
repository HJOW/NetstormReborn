# E1845 damageable·제단 위임 — 큰 효과 5종과 희생 완료의 Session 결선

2026-12-09, HJOW-Athlon. session·건설 위임의 세 번째 묶음을 닫았다. 제품 Native 장치 중 damageable 큰 효과 5종과 제단 희생 완료를 CPP와 같은 관문·Runtime 보유·Session 본체 전달로 연결하고, 미이식 stub 6종을 걷어냈다. 직전 단위는 [E1844 resource 위임](docs/elecpj-resource-delegation-1844-20261209.md)이다.

## 구현과 범위

- `webpj/www/core/raw-campaign-session.js` — 공개 메서드 6종 추가(CPP `RawCampaignSession` 본체 대응).
  - `emitDamageableCollapse`·`emitDamageableExplosion` → `o.collapseEffect`·`o.ritualExplosion`, 미연결 거부.
  - `spawnReleasedPriest` → `o.priests.spawn.spawn`, 미설치 거부.
  - `dropDamageableDude` → `o.dudeDrop.drop`, 미설치 거부.
  - `dropDamageableIsland` → `prepareBuilding` 뒤 `o.buildingEffects.dropIsland`, 미연결 거부.
  - `finishDaisSacrifice` → `prepareRitual` 뒤 `o.daisRegular.finishSacrifice`, 미설치 거부.
- `webpj/www/core/product-native-client-devices.js` — damageable 5종·제단 stub 6종을 실제 결선으로 교체(CPP `ClientMain.cpp` 520~529행 대응). 음향 장치는 E1839 실장 그대로 유지한다.
- 남김: 매몰선택·거주테마·신전/영역·원격수입·커서취소·기억점·지갑 stub 7종과 제품 기본값 켜기는 후속 단위다.

## 검증

- 새 집중 `elecpj/tests/product-damageable-delegation.test.mjs` 3/3 — stub Session으로 전달 인자·pin 보유·반납을 대조하고, Session 없이 요구함을 확인했으며, 실제 Fort Session에서 6종 진입점의 라우팅(원문 진단 도달·무효 입력 거부·무효과 정상 복귀)을 검증했다. 파괴성 본문 호출은 stub 수준에서 검증한다.
- 연관 회귀: install·postpop·resource 위임·ai-notice 14/14. elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 경계는 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1846 남은 stub 7종(매몰·거주·신전/영역·원격·커서·기억점·지갑) → 제품 기본값 켜기 → EL-9e1d MOD·EL-9e1e 두 앱 시작.
