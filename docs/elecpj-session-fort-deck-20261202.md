# Electron 실제 Session 덱 저장소 접합 — WB04-E1546

EL-8b2d5b 중 CPP `RawCampaignSession::Impl::ReadExistingFortDeck`를 `elecpj/src/editor/session-fort-deck.js`에 연결했다. CPP 기준은 `c7cc50ab025acaf574988e8ebceebfaff79435ed`의 `RawCampaignSession.cpp`다. E1543/1545 부모가 같은 실제 Session owner의 Template·Player 덱·난수·변환표를 사용한다. 전체 ExistingEditor 모드/World/checkpoint·외곽 Session 게시와 GUI 진입은 여전히 후속이다.

슬롯과 명시 공유 FortTypeConversionStorage를 먼저 확인하고 Template 헤더·Core Pool·PlayerRecords·생산 덱의 정체성을 확인한다. Select가 반환한 실제 manager/노드/생성 수명은 동기 읽기 동안 보관하며, TypeNames가 현재 노드를 바꿔도 최초 Deck stream을 읽는다. Clear/Open/FullDeck/Append는 같은 productionDeck의 실제 메모리와 Session의 공유 난수에 연결한다. FullDeck TYPE 수·두 필드·현재 너겟/간헐천 역할은 각 부모의 현재 조회 위치에서 읽는다.

저장 분기의 TypeNames는 공유 Session의 기존 `prepareFortTypeNames`를 그대로 사용하고 마지막 갱신은 같은 `RawCampaignProductionBindings.refresh`로 연결한다. 별도 덱/Player 사본·별도 난수·동기 복사 갱신은 없다. TypeNames나 Deck 읽기 실패는 각 원문 부모의 별도 unwind로 현재깊이만 감소시킨다. 앞선 Deck/Open·선택 stream·변환표·난수는 되돌리지 않는다. loaded는 쓰지 않는다.

## 검증

실제 공유 Session owner 조립 helper(`campaignOwners`)로 `RawCampaignSessionOwners`의 원문 생성자 구간을 만들고 같은 ClientPlayerRecords·CampaignTemplateStorage·FortTypeConversionStorage를 공급했다. 원본 `TEST01.fort`는 읽기만 하고 각 검사 Template에 설치했다. 게임/GUI나 World Load는 실행하지 않았다.

- 실제 Template Deck를2항목으로 쓰고 원본 TypeNames 읽기 → 같은 Player+68 덱의 직접 복원 → 기존 생산 갱신을 확인했다. 갱신 경계를 장식해 기록하되 실제 갱신 몸체는 실행했다. 직전 메모리는75/71 두 항목·찬스7/9·power1·remaining255였고 공장 없는 실제 생산 갱신 뒤 개수/찬스는0이었다. seed/open·공유 난수1회 소비, 같은 덱/Player 메모리·현재 TypeNames 노드·변환표 반납·깊이0·loaded=false를 확인했다.
- 현재 fullDeck 상위bit 분기는 같은 Core의 실제 TYPE와 게임 난수로 실제 덱을 채우며 TypeNames를 선택하지 않았다. 별도 Template나 fallback 난수를 사용하지 않는다.
- 손상 TypeNames의 직접 읽기 실패에서도 실제 Open/난수/현재 변환표를 보존하고 중첩 TypeNames·Deck 깊이는0으로 돌아왔다. 다른 Session의 덱과 범위 밖slot은 읽기 전에 거부했다. 정상 반납 뒤 같은 ClientPlayerRecords의 고정뷰를 다시 빌릴 수 있었다.
- Node26.13.0 집중 **3/3**(11.222초, `elecpj/out/e1546-focused.log`), Node22.23.5 집중 **3/3**(14.031초, `e1546-node22-focused.log`). 최초 Electron 전체 **147/147**(47.941초). 같은 Player 뷰/누락 Core·Deck의 정체성 진단을 명확히 한 최종 코드도 전체 **147/147**·실패/취소/미실행0(38.185초, `e1546-electron-tests-final.log`)·lint(`e1546-lint-final.log`)를 통과했다. 대응표210행 원천 일치와 경계59파일/직접throw29곳을 유지한다.

기존 fixture·공유 웹 소스·운영 번들은 변경하지 않았다. 이 모듈은 아직 제품 편집 진입에서 호출하지 않는다. 남은 기존 맵 접합은 일반 Session 설치 모드·Subscriber/CoreData/Territory/World 네 child·checkpoint/Player/후처리와 전체 설치·실패·반납 검증이다.
