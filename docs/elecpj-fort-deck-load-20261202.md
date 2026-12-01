# Electron Fort 덱 읽기 — WB04-E1545

EL-8b2d5b 기존 맵 접합의 선행 `o/RawFortDeckLoad.cpp/.h`를 `elecpj/src/editor/raw-fort-deck-load.js`로 이식했다. 기준 C++ 변경은 `a9af29da799a51ce936892efba004b978b2c71ee`다. 같은 Template의 반환 stream·Deck·변환표를 빌리는 부모이며, 실제 Session의 `ReadExistingFortDeck` 어댑터와 전체 기존 맵 접합은 후속이다.

진입 시 현재 깊이를 증가시키고, 고정 slot의 manager 진단 뒤 owner를1~8/그밖0으로 정한다. 현재 덱 반환과 manager 재조회 → Deck stream 선택 → Clear → Open(0) 뒤 현재 fullDeck을 읽는다. FullDeck 분기는 저장 stream/변환표 장치를 요구하지 않는다.

저장 분기는 현재 data/end가 있는 경우에만 TypeNames를 준비하고, 같은 처음 반환 stream의 countBYTE를 읽는다. 각 항목의 시작 data/pos를 고정해 type/chance/power/remaining 네BYTE를 직접 읽으며, 논리end 대신 실제 물리버퍼 한계에서만 거부한다. 246미만 type과 현재 변환표가 있을 때만 변환한다. type0은 추가하지 않고 나머지 입력도 BYTE를 DWORD로 영확장한다. 각 읽기 후 pos를 원본 순서대로 쓴다. 마지막 현재 변환표를 반납한 뒤0을 쓰고 owner를 갱신한다. 실패 시 자동cleanup/rollback을 덧붙이지 않으며 `unwindFortDeckLoad`가 현재깊이 한 번 감소만 별도로 제공한다.

## 검증

- `cpppj/tests/fixtures/fort-deck-load-x86.tsv`의 독립 원본 **1,020행** 전부를 대조했다. 초기 입력 열만으로 두16BYTE stream·두2048BYTE 물리버퍼·두255BYTE 변환표와 callback 변이를 구성했다. 완료/명시 중단·현재5DWORD·두stream 전체8DWORD·호출trace·중단 뒤 별도cleanup이 모두 같다.
- fixture SHA-256: `b7f42acf232eec9c919c691b42ce44b8cc17668db27bdb4406c818d45051d436`. 기존 파일은 변경하지 않았다.
- full경로의 미선택 장치 누락, Open 누락의 증가깊이·선행 Clear 보존, TypeNames 뒤 물리끝의 pos 보존을 확인했다. 같은 실제 `ClientGameplayGlobals.fullDeck()` DWORD에 Open callback이 쓴0/상위bit값을 읽어 분기가 바뀌고 초기 사본으로 고정되지 않는 것도 확인했다.
- Node26.13.0 집중 **3/3**(1.503초, `elecpj/out/e1545-focused.log`), Node22.23.5 집중 **3/3**(1.992초, `e1545-node22-focused.log`), Electron 전체 **144/144**·실패/취소/미실행0(34.729초, `e1545-electron-tests.log`), Electron lint 통과(`e1545-lint.log`).

E1544의 과거 메뉴 비교 보완·정기 전체 회귀는 별도로 진행 중이다. 이 단위는 공유 웹 소스·번들을 바꾸지 않으며 실제 게임/GUI도 실행하지 않았다. 다음은 같은 실제 Session owner의 Template/productionDeck/TypeNames/난수를 이 부모와 E1543 복원에 연결하는 어댑터다. 이 부모 검사만으로 전체 기존 Fort 설치나 제품 Edit 진입을 완료 처리하지 않는다.
