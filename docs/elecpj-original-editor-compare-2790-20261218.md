# 원본 편집기 같은 장면 대조 — 간헐천·회복 주문 (E2790, 2026-12-18)

## 방법

AGENTS.md의 예외 호스트(HJOW-Athlon)에서 `analyzeManager`의 `start_session`(자동 녹화 끔)으로 원본 10.78 **복사본**을 실행했다(`originals` 폴더는 건드리지 않음). E2137의 격리 맵(`elecpj/tests/fixtures/editor-building-2137/source.fort`, 사제와 섬 하나)을 세션 복사본의 `d/`에 `Aaa.fort`로 넣고(Edit 목록은 앞쪽 약 60개만 보여 알파벳 앞쪽 이름을 썼다) 원본 편집기로 열었다. 생산 패널의 간헐천 항목(20,330)과 회복 주문 항목(60,261)을 고르고 섬 위에 놓은 뒤 메뉴막대(ESC 후 상단)의 Edit ▸ Save as...로 저장했다. 같은 맵·같은 순서의 Electron 결과는 E2138·E2142의 `smoke-editor-geyser.mjs`·`smoke-editor-spell.mjs`다. 실행 기록은 `extracted/analyzeManager/20261217T220053789Z-54d0a12ffb53`, 저장 파일은 `elecpj/tests/fixtures/original-editor-2790`에 보존했다(`original-editor-compare.test.mjs`가 고정).

## EL-8-01 간헐천 — 일치

- 원본이 Save as 직후 쓴 파일은 2003바이트이고 간헐천 기록은 `위치 7a 01`(TYPE 122, 소유자 1)이다. Electron의 Save as 직후 파일도 2003바이트, 같은 `7a 01` 기록이다. 다른 바이트는 매 저장마다 달라지는 무작위 표와 놓은 위치뿐이다.
- 원본에서 그 파일을 다시 열어 같은 위치의 간헐천이 남음을 화면으로 확인했고, 다시 연 맵을 저장하면 간헐천 소유자는 0으로 기록된다(`122:0`). E2141의 "로더가 소유자를 중립화한다" 설명과 같은 동작이다.
- E2138의 최종 파일이 0이었던 것은 다시 연 세션을 다시 저장한 결과이며(이번 계측에서 저장 세 번 중 마지막만 소유자 0), Save as 직후 값은 1로 원본과 같다.

## EL-8-02 회복 주문 — **차이 발견**

- 저장 직후 파일은 같다. 원본 `116:1`, Electron `116:1`.
- **원본은 저장본을 다시 열면 주문이 사라진다**(화면에서 확인, 간헐천은 남음). `originals/d/Lg.english`의 "주문 형태로 두고 편집을 끝내고 돌아오면 주문이 사라진다" 서술과 같다. Electron은 다시 열어도 주문이 남는다(E2142).
- 원인 가설(미확정): cpppj와 Electron의 편집 진입(`UberEditor.inc` 71행·`native-fort-state.js`)은 Fort를 불러오기 **전에** `FortKeepGenus=0xffffffff`·`FullDeck=1`을 쓰므로 로더의 삭제 분기(`fort && !fullDeck`)를 건너뛴다. 원본은 불러오는 동안 기본 값(`fullDeck=0`, 유지 마스크 `0x40480002`, 주문 `flags2=0x100`은 제외)으로 삭제 분기를 평가한 뒤 편집 값을 쓰는 것으로 보인다. cpppj가 디컴파일 순서를 그대로 옮겼다면 cpppj도 같은 차이를 갖는다.
- 후속: LEFT_JOBS.webpj.md `EL-8-06`(원본이 불러올 때 지우는 TYPE 범위를 원본에서 몇 가지 더 관측해 확정한 뒤 로드 순서 수정), 공통 사항은 LEFT_JOBS.md에 기록했다.

## 후속 관측 시도 (EL-8-06)

같은 편집기에서 건물·유닛 아이콘 몇 개를 더 놓아 보려 했으나 모두 "Energy not satisfied"(발전기·다리 에너지 필요)로 놓이지 않았다. 건물류를 재열기 대조하려면 먼저 에너지원을 만드는 시나리오가 필요하다. 이번 대조에서 확인된 것은 간헐천(남음)과 회복 주문(사라짐)뿐이다.
