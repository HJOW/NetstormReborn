# 실제 세 Client의 TypeNames 생성 C++ 부분 대조 (E2068)

E2066에서 실제 덱 복원에 사용된 변환표를 C++ 덱 로더에 주입했지만 변환표 생성은 비교하지 않았다. 이번에는 같은 유형의 격리 시험 Fort와 실제 로컬 TCP 세 Client 전투에서 Deck 선택 시 같은 manager의 `TypeNames` 섹션과 현재 내부 TYPE 이름을 읽기 전용으로 복사하고, Electron 로더가 실제 사용한 변환표와 C++ `LoadFortTypeNames`의 독립 계산 결과를 비교했다. Node 26과 22에서 각각 세 Client이며 실제 창이나 원본 게임 실행은 없다.

각 관측의 실제 섹션은 753바이트, 저장 이름 188개와 현재 내부 이름 188개다. 여섯 입력 모두 C++에서 생성한 255바이트 전체가 Electron 실제 변환표와 일치했고 stream 위치 1, end 753, 깊이 0이었다. C++ 로더에는 관측한 섹션과 이름을 입력했으며, 게임의 실제 C++ 전체 전투·파일 선택 경로는 실행하지 않았다. E2066의 덱 로더에 두 구현의 변환표를 연속 결선해 전체 장면을 돌린 것도 아니다. 이 입력의 두 덱 TYPE 변환은 항등이다.

- 실소켓 관측 Node26·22 각 1/1, C++ Release 빌드 성공, 관련 검사 양쪽 각 13/13, Electron lint·대응표·경계 통과. 관측기 SHA-256 `e6d6d0c93e7eb4e12df2275b27ddbcbddb4d037f0e015e7faa12389f212dea43`.
- [입력·Electron 관측](../elecpj/tests/fixtures/type-names-load-e2068.json) · [C++ 결과](../elecpj/tests/fixtures/type-names-load-cpp-e2068.tsv) · [검사](../elecpj/tests/type-names-load-cpp.test.mjs). 전체 원시 관측은 `extracted/e2068-typenames26.json.gz`·`extracted/e2068-typenames22.json.gz`다.
- 재생: `cmake --build extracted/populated-deck-load-oracle --config Release`, `node elecpj/tools/type-names-load-input.mjs extracted/e2068-typenames26.json.gz extracted/e2068-typenames22.json.gz | extracted/populated-deck-load-oracle/Release/type-names-load-oracle.exe`. 관측 시 E2066의 시험 플래그에 `NETSTORM_THREE_TYPE_NAMES_TRACE=1`을 더한다.

저장 TYPE 순서가 실제로 달라지는 비항등 변환, C++ 생산 재계산과 전체 LAN 전투 장면·Client 차이 원인은 미완료다. 이 부분 결과만으로 상위 작업은 닫지 않는다.
