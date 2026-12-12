# 실제 세 Client의 비항등 TypeNames·저장 Deck 부분 대조 (E2073)

E2068의 항등 변환에 이어 저장 타입 순서가 달라지는 입력을 확인했다. 격리 시험 Fort에서 실제 현재 TYPE 이름 해시 150과 153의 저장 위치를 교환하고 첫 Deck 항목을 저장 인덱스 150으로 작성했다. 다른 저장 섹션은 보존했으며 이 자료는 시험이 만든 입력이지 자연 플레이 저장본이 아니다. 실제 로컬 TCP 세 Client 전투에 Node26·22 각각 진입해 같은 manager의 TypeNames, 변환표, Deck 입력과 실제 재계산 전 결과를 관측했다. 별도 게임 창은 열지 않았다.

여섯 입력 모두 저장 150→현재 TYPE153, 저장 153→현재 TYPE150으로 변환됐고 두 번째 Deck 항목은 TYPE133으로 유지됐다. 관측한 753바이트 TypeNames와 현재 이름 188개로 C++ `LoadFortTypeNames`가 생성한 전체 255바이트는 Electron과 일치했다. 별도 C++ `LoadFortDeck` 실행에도 관측한 변환표·Deck·Open 직전 난수를 주입하자 여섯 입력의 재계산 전 Deck 352바이트·난수·스트림 위치가 일치했다. 두 C++ 로더를 하나의 전체 게임 장면으로 연속 실행한 결과는 아니다. Electron 생산 재계산 중 게임 난수는 유지됐다.

- 실제 TCP 세 Client 관측 Node26·22 각 1/1, 관련 검사 양쪽 각 9/9, Electron lint·대응표·경계 통과. E2066에서 133과 153을 교환해 다른 Fort 내용까지 바꿨던 실패 입력과 달리 이번 입력은 150·153 교환으로 세 전투가 모두 정상 진입했다.
- [실제 입력·관측](../elecpj/tests/fixtures/swapped-deck-e2073.json) · [C++ TypeNames](../elecpj/tests/fixtures/swapped-typenames-cpp-e2073.tsv) · [C++ Deck](../elecpj/tests/fixtures/swapped-deck-cpp-e2073.tsv) · [검사](../elecpj/tests/swapped-deck-cpp.test.mjs). 원시 관측은 `extracted/e2073-swapped26.json.gz`·`extracted/e2073-swapped22.json.gz`다.
- 재생: `node elecpj/tools/type-names-load-input.mjs <두 관측 파일> | extracted/populated-deck-load-oracle/Release/type-names-load-oracle.exe` 및 `node elecpj/tools/populated-deck-load-input.mjs <두 관측 파일> | extracted/populated-deck-load-oracle/Release/populated-deck-load-oracle.exe`. 실제 TCP 관측은 E2068 플래그에 `NETSTORM_THREE_SWAPPED_DECK=1`을 더한다.

한 가지 비항등 변환의 부분 대조다. 실제 C++ 전체 LAN 전투 장면, 자연 플레이에서 생성된 이전 TYPE 순서 Fort, 다른 변환·생산 조합과 Client별 지형 차이 원인은 미완료다.
