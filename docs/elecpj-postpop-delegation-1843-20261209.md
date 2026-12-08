# E1843 postPop 위임 — 공통AI 통지·기억선택 재확인의 Session 결선

2026-12-09, HJOW-Athlon. session·건설 위임의 첫 묶음을 닫았다. 제품 Native 장치 중 호출 빈도가 가장 높은 postPop 쌍(`aiNotice`·`recheckSelection`)을 CPP와 같은 관문·Runtime 보유·Session 본체 전달로 연결하고, 미이식 stub 2종을 걷어냈다. 직전 단위는 [E1842 두 World·Ready](docs/elecpj-two-world-ready-1842-20261209.md)다.

## 구현과 범위

- `webpj/www/core/raw-campaign-session.js` — 공개 메서드 2종 추가(CPP `RawCampaignSession::NotifyAiObject`·`RecheckCurrentSelection` 대응, 기존 `#aiActions()` 전달 패턴).
  - `notifyAiObject(owner, sid, added)` → 장기 AI 본체 통지.
  - `recheckCurrentSelection()` → 현재 UI 선택 원문 재확인(da650).
- `webpj/www/core/raw-campaign-session-ai-actions.js` — 같은 두 전달 구현. `notifyAiObject`는 `aiObjects`가 없으면 `실제 AI 객체 통지 미설치`로 거부한다(CPP `invalid_argument` 대응). `recheckSelection`은 `aiWorldModules`가 없으면 `실제 AI 월드 재확인 미결선`으로 거부한다. 설치(loaded) 여부와 무관하며 장기 본체 존재만 요구한다(CPP와 같은 계약).
- `webpj/www/core/product-native-client-devices.js` — postPop stub 2종을 실제 결선으로 교체(CPP `ClientMain.cpp` 479~486행 대응).
  - `aiNotice`: challenge·owner 범위·Player 물리 범위·brain 비영 관문 뒤 `RequireSession`＋`PinCurrentRuntime`＋`notifyAiObject` 호출·반납. brain 비영·challenge·범위 밖이 아니면 Session을 요구하지 않는다.
  - `recheckSelection`: 선택 TYPE이 있을 때만 `RequireSession`＋pin＋`recheckCurrentSelection` 호출·반납.
- 남김: resource 6종·damageable 5종·제단·운반보충·매몰선택·거주테마·신전/영역·원격수입·커서취소·기억점·지갑 stub 18종과 제품 기본값 켜기는 후속 단위다.

## 검증

- 새 집중 검사.
  - `webpj/tests/raw-campaign-session-ai-notice.test.mjs` 3/3 — AiActions 수준에서 생성/삭제 통계 증감·미설치 거부·월드 재확인 전달을 검증했다.
  - `elecpj/tests/product-postpop-delegation.test.mjs` 3/3 — brain·challenge·범위·선택 관문과 Session 요구, stub Session으로의 전달·pin 보유, 실제 Fort Session 진입점 동작을 검증했다.
- 연관 회귀: ai-world·ai-object-notice·install 2종 25/25(기존 E1839 검사의 미이식 목록에서 postPop 쌍 제외 반영). elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 경계는 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

E1844 resource·damageable·제단·운반 등 다음 위임 묶음 → 제품 기본값 켜기 → EL-9e1d MOD·EL-9e1e 두 앱 시작.
