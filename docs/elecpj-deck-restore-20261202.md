# Electron 편집 덱 복원 — WB04-E1543

EL-8b2d5b 기존 맵 접합의 선행 장치인 `o/RawDeckRestore.cpp/.h`를 `elecpj/src/editor/raw-deck-restore.js`로 이식했다. 기준 C++ 변경은 `1ecdfa2a9ffedd927a30a9271ce7bd39043da73d`다. 이 부모는 EL-8c2의 RawDeckRestore 요구도 담당한다. `RawFortDeckLoad`와 실제 Session의 Deck 읽기는 후속이며 전체 기존 맵 접합 체크를 완료로 바꾸지 않는다.

## 동작

같은352BYTE 덱과 공유 `GameRandom`을 빌린다. Open은 기존 `RawDeckDraw.open`을 재사용하며, 저장 Entry 추가는 현재 signed count·중복/용량 진단과 네DWORD의 BYTE 저장·진단·집계 쓰기 순서를 보존한다. 진단 callback 뒤에는 현재 count/집계를 다시 읽는다. count66~69의 Entry가352BYTE 안에서 metadata와 겹치는 원문 동작도 유지하며, 물리 범위를 벗어나는 시점에만 거부한다. power는 signed BYTE를 DWORD로 부호 확장해 원래 입력과 비교한다.

FullDeck은 세 집계DWORD를0으로 만든 뒤 현재 TYPE 수를 읽는다. group10의 두 번째 TYPE 조회와 flags2·너겟/간헐천 예외의 짧은 평가를 유지한다. 포함된 TYPE만 공유 난수 `next(5)`를 소비하고 실제 추가 몸체를 실행한다. `getFullDeckCommand`는 모드1 → 현재 owner의 덱 선택 → FullDeck → 생산dirty1 순서다. 선택 callback이 바꾼 owner/모드를 초기값으로 덮지 않으며 하위 예외 뒤 dirty 쓰기는 하지 않는다.

## 검증

- 고정 원본 `cpppj/tests/fixtures/deck-restore-x86.tsv` **860행**의 전체352BYTE·완료/명시 중단·공유 난수·현재 전역·진단/TYPE trace를 대조했다. 입력 열만으로 장치를 구성하며 기대 열은 실행 뒤 비교에만 쓴다. SHA-256: `0222adba1b6ab80ef308aca07adadfdaf7baf8300ae0af5dd186594190ebcc0a`.
- 고정 원본 `full-deck-command-x86.tsv` **230행**의 전체 덱·난수·현재owner·모드·dirty·타입 수·TYPE trace와 중단4건을 대조했다. CPU store 부가 관측을 JS 실제 store 계측으로 표현하지 않는다. SHA-256: `b74b5bb4c8d4fa91809d46bdd4750d7e303f13b13520fab0e708e252b0bccda1`.
- 실제 공유 `RawProductionDeckStorage.get(players,1,fill)`의 같은 할당을 직접 바꾸고, 비영/0 seed·signed power·누락 진단의 선행 Entry 쓰기·물리 초과·빈 TYPE 수·누락 덱 장치의 모드1만 남는 분기를 확인했다.
- 첫 경계 검사는 시험 코드에서 존재하지 않는 `storage.allocate()`를 호출해1건 실패했다. 실제 저장소의 Player+68 기반 `get`으로 교정했다. 제품 이식의 원본860·230행은 최초에도 통과했다.
- Node26.13.0 집중 **3/3**(1.070초, `elecpj/out/e1543-focused.log`), Node22.23.5 집중 **3/3**(2.194초, `e1543-node22-focused.log`), Electron 전체 **141/141**·실패/취소/미실행0(52.715초, `e1543-electron-tests.log`), Electron lint 통과(`e1543-lint.log`).

공유 웹 소스·운영 번들·기존 원본 fixture는 바꾸지 않았다. 제품 Session/Save UI/실제 창을 연결하거나 실행한 검사가 아니다. 대응표의 RawDeckRestore 한 행만 port로 올린다. Node26 정기 웹 전체는 E1542에서 수행 중이며 역사적 메뉴 오라클2건 실패의 검증 조건 보완이 다음 E1544다. Node22 정기 전체는 E1544 차례로 유지하며 Node26 전체와 동시 실행하지 않는다.
