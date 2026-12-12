# 실제 세 Client의 빈 Factory 생산 재계산 C++ 부분 대조 (E2069)

E2066에서 제품의 첫 실제 생산 재계산으로 바뀐 바이트를 관측했으나 C++ 재계산과 비교하지 않았다. 이번에는 격리 시험 Fort의 두 덱 항목을 읽은 실제 로컬 TCP 세 Client에서 재계산 직전 352바이트와 Factory 목록·모드·설정 및 실제 Deck 호출을 관측했다. Node26·22에서 각각 세 Client며 별도 게임 창을 띄우지 않았다.

여섯 관측 모두 Battle 모드, fullDeck 0, `getTeleportTechFree=1`, Factory 목록 0개였고 실제 Deck 호출은 TYPE153 활성화(증분 1) 뒤 compact였다. 같은 직전 Deck·소유자·설정을 C++ `RawCampaignProductionBindings::Refresh`에 넣자 재계산 후 352바이트가 여섯 건 모두 Electron과 일치했다. Electron의 게임 난수는 재계산 전후 유지됐다. C++ 관측기는 실제 생산 부모·Player·Deck을 사용하지만 Factory가 빈 경로에 접근하지 않는 TYPE·프레임·셰이프는 빈 합성 188개이고 나머지 World도 독립 시험 장면이다. C++에서는 난수 객체를 생산 부모에 공급하지 않으며 전체 LAN 전투를 실행하지 않았다. mission은 시험에서 false로 구성했고 이 관측의 fullDeck 0에서는 해당 조기 반환 조건이 선택되지 않는다.

- 실소켓 Node26·22 각 1/1, C++ Release 빌드, 관련 검사 양쪽 각 18/18, Electron lint·대응표·경계 통과. 계측 초안의 Factory 저장소를 typed array로 잘못 가정해 `subarray`에서 실패했고 일반 배열의 `slice`로 수정했다. C++ 초기 빌드의 정수 변환 경고는 바이트형 0으로 수정해 최종 빌드에서 해소했다.
- [입력·Electron 관측](../elecpj/tests/fixtures/production-refresh-e2069.json) · [C++ 결과](../elecpj/tests/fixtures/production-refresh-cpp-e2069.tsv) · [검사](../elecpj/tests/production-refresh-cpp.test.mjs). 원시 관측은 `extracted/e2069-refresh-final26.json.gz`·`extracted/e2069-refresh-final22.json.gz`, 관측기 SHA-256 `78eb3c6e6bc957aaa9822b97362fa01c75ca59f7d4a6f65a4c8c84f73e38d1ab`이다.
- 재생: `cmake --build extracted/populated-deck-load-oracle --config Release`, `node elecpj/tools/production-refresh-input.mjs extracted/e2069-refresh-final26.json.gz extracted/e2069-refresh-final22.json.gz | extracted/populated-deck-load-oracle/Release/production-refresh-oracle.exe`. 관측 시 E2066 플래그에 `NETSTORM_THREE_REFRESH_TRACE=1`을 더한다.

실제 공장과 내용물이 있는 재계산, 비항등 TypeNames 변환, 동일한 C++ 전체 LAN 전투 및 Client 차이의 원인은 후속이다. 빈 Factory에 한정한 이 결과만으로 상위 작업을 닫지 않는다.
