# 실제 세 Client의 항목 있는 저장 Deck C++ 부분 대조 (E2065)

EL-9e3c1i3a2d2b의 작은 선행 단위다. 기존 E2045는 빈 저장 Deck만 보았고 E2048의 `fullDeck=1`은 저장 항목 복원이 아니었다. 격리 사용자 Fort마다 시험 설정 `getTeleportTechFree=1`을 사용하고 제품의 `saveCurrentFort(false)` 경로로 실제 저장했다. 같은 프로세스의 세 Native Client가 실제 로컬 TCP 대기실·전투를 시작한 뒤 각자의 실제 Deck 선택·읽기와 첫 생산 재계산을 관측했다. Node26·22 각각 세 Client이며 창이나 원본 실행은 없다. 설정 변경은 시험 입력이고 배포 기본값 변경이 아니다.

여섯 전투 입력은 각각 slot1/2/3, 저장 바이트 `01 99 01 01 ff`(TYPE153 하나), 읽기 위치 `0→0`, `0→1`, `1→5`다. 선택된 변환표는 없었다. 동일 입력과 Open 직전 게임 난수를 C++ `LoadFortDeck`·`OpenRestoredDeck`·`AppendRestoredDeckEntry`에 넣었을 때 여섯 건 모두 생산 재계산 **전** 덱352BYTE 전체·Open 뒤 난수·읽기 순서·최종 위치5·깊이0이 Electron과 일치했다. Electron의 첫 실제 재계산은 이 한 항목과 난수 상태를 그대로 유지했다. C++ 관측기의 재계산은 독립 no-op이므로 C++의 전체 재계산이나 실제 TCP 장면을 비교한 것으로 해석하지 않는다. 초기 Deck은 각 관측과 같은 영 초기화이며 TypeNames·생산 갱신의 C++ 외부 장치는 독립 훅이다.

- 실제 TCP 및 단언: Node26·22 각1/1, 계측 없는 기본 Node26 1/1. Deck 관련 집중은 양쪽 각5/5, Electron lint·대응표·경계 통과. C++ 관측기 최초 빌드는 Deck 크기 선언 헤더 누락으로 실패했고 헤더를 추가한 뒤 Release 빌드에 성공했다.
- [Electron 입력·결과](../elecpj/tests/fixtures/populated-deck-load-e2065.json) · [C++ 결과](../elecpj/tests/fixtures/populated-deck-load-cpp-e2065.tsv) · [비교 검사](../elecpj/tests/populated-deck-load-cpp.test.mjs). 전체 원시 TCP 관측은 `extracted/e2065-populated-final26.json.gz`·`...final22.json.gz`, 빌드 EXE SHA-256 `e528094bbe7967b6cf98bca7a5749708d66213e596fe23ac9316d4e86774b1a1`이다.
- 재생: `cmake -S elecpj/tools/populated-deck-load-oracle -B extracted/populated-deck-load-oracle -A x64`, `cmake --build extracted/populated-deck-load-oracle --config Release`, `node elecpj/tools/populated-deck-load-input.mjs <Node26 관측> <Node22 관측> | extracted/populated-deck-load-oracle/Release/populated-deck-load-oracle.exe`.

변환표가 있는 Deck·여러 저장 항목, 같은 조건의 C++ 전체 LAN 전투 장면·생성/난수 순서와 Client 차이의 원인은 여전히 미완료다. 이 단일 항목 결과로 상위 전체 복원이나 전체 장면을 완료로 처리하지 않는다.
