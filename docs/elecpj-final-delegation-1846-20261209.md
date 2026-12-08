# E1846 최종 위임 — 매몰·거주·신전/영역·원격·커서·기억점·지갑 결선

2026-12-09, HJOW-Athlon. session·건설 위임의 마지막 묶음을 닫았다. 남은 제품 Native 장치 12종을 CPP와 같은 관문·Runtime 보유·Session 본체 전달(또는 같은 실제 전역 직접 결선)로 연결하고 미이식을 모두 걷어냈다. 직전 단위는 [E1845 damageable 위임](docs/elecpj-damageable-delegation-1845-20261209.md)이다.

## 구현과 범위

- `webpj/www/core/raw-campaign-session.js` — 공개 메서드 9종 추가(CPP `RawCampaignSession` 본체 대응).
  - `creditAiWallet` → `o.aiWallet.credit`, 미설치 거부.
  - `chooseBuriedReward` → `o.gemReward.choose`, 미설치 거부.
  - `cancelContentCursor` → `o.cursor.cancel`, 미설치 거부.
  - `ascendVortexTemple` → `o.vortexAscend.tick`, 미설치 거부.
  - `countForeignVortexIslands` → 소유자가 0도 자신도 아닌 섬을 직접 계수(CPP 0046f480 동일).
  - `findVortexIsland` → `o.ownership.islandNumber` (Native 미조립이라 장기 본체 경로).
  - `setVortexOwner` → `o.ownership.setOwner` (신전 가상 표 분배).
  - `preDestroyVortex` → `o.vortexPre.preDestroy`, 미설치 거부.
  - `updateNativeRegion` → `o.ownership.updateRegionNative` (Native 미조립이라 장기 본체 경로).
- `webpj/www/core/product-native-client-devices.js` — 남은 stub 12종을 실제 결선으로 교체(CPP `ClientMain.cpp` 530~566행 대응).
  - 간헐천 등록은 원문처럼 호출마다 `RawGeyserAiRegistration`을 구성하고 하위마다 Runtime을 보유한다.
  - 원격 수입은 0x5a/1/5 헤더의 8바이트 패킷을 같은 현재 연결표·기록으로 `sendMutableNative`에 넘긴다(선언 길이 5).
  - 커서 취소는 빌린 Session이 있으면 pin 뒤 Session에, 없으면 같은 현재 전역의 `cancelClientCursorForState`에 맡긴다.
  - 기억점은 `RawUserSelection`을 같은 현재 선택 상태에 직접 둔다. 거주 테마는 설정 `theammode`를 읽는다(Session 불필요).
  - 남김: 할당 덤프·Tell은 제품 Tell UI가 없어 빈 덤프·원문 같은 거부 그대로 둔다.
- 설치 순서·계약 모듈은 그대로이며 `carrierRegular` 선택 장치는 E1844 범위로 이미 묶여 있다.

## 검증

- 새 집중 `elecpj/tests/product-final-delegation.test.mjs` 3/3 — stub Session으로 9종 전달·pin 보유·반납을 대조하고, Session 없이 요구함을 확인했으며, 실제 Fort Session에서 9종 진입점의 라우팅(원문 진단 도달·무효 입력 거부·무효과 정상 복귀)을 검증했다.
- 연관 회귀: install·postpop·resource 위임·ai-notice 14/14. elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 경계는 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1847 제품 기본값 켜기(`nativeClientDevices: true`)와 메뉴·단독·일반 전투 전체 회귀 → EL-9e1d MOD·EL-9e1e 두 앱 시작.
