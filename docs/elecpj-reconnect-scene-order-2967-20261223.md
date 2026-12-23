# E2967 재접속 장면 호출 순서·예측 지형 판정 (EL-9-12, 2026-12-23)

## 결론

EL-9-12(C++ 재접속 장면의 호출 순서·입력과 예측 지형 결과를 실제 재접속 장면에 비교)를 **프레임 경계 단위 차이0으로 완료**한다. 비교 장치는 E2947부터 기본 재생인 `elecpj/tests/cpp-runtime-crt-start.test.mjs`의 e2937 재생(현재 CPP 세 창 + 재기동 `remote2` 수집)이며, 이번에 원격 종료 뒤 대조 횟수를 단언·기록으로 더했다.

## 근거

- **입력·호출 순서.** 재생은 C++ 네 프로세스(host·peer·remote·remote2)의 기록 프레임을 원래 벽시계 순서로 섞어 실행하고, 매 프레임 경계마다 `assertBoundary`로 게임 시계(game·wall·delta 비트), **게임 난수·CRT 난수 상태**, Client State(current·phase), **소켓/IO 입력 테이프의 소비 위치**를 C++ 기록과 비교한다. 따라서 각 프레임 안에서 소비한 입력의 양과 난수 호출 수(상태 일치)가 C++와 같다. 프레임 안의 개별 호출 순서까지 따로 추적한 것은 아니며, 그 수준은 E1986의 난수 호출 추적(9,124회 C++ `GameRandom::Next` 재실행)이 같은 경로의 앞 구간을 다뤘다.
- **원격 종료 뒤 범위.** 원격(`remote`) 마지막 기록 프레임 이후에 대조한 프레임 경계 수: host 1,320 · peer 1,321 · remote2 261(기동부터 `reconnected`까지 전체). 끝은 peer `reconnected`+80프레임이다.
- **예측 지형 결과.** `remote2`는 재입장 때 압축 월드를 받아 지형을 다시 만든다(`RawTerrainStamp` 캐시·지형 후보·fringe의 난수 포함). `reconnected` 시점의 표면 TYPE·공간·목록, 청크 지도, 장기 지형 메타데이터(`terrainStamp`·`terrainVariants` 등 전역)와 전체 Session(`pool` 해시·`random`, E2963)을 host·peer·remote2 모두 차이0으로 단언한다.
- **재설정.** 재기동한 `remote2`의 난수·시계 재설정은 기동 직후부터의 프레임 경계 대조에 포함된다.

## 검증

- `node --test --test-name-pattern e2937 tests/cpp-runtime-crt-start.test.mjs`(Node 26.13.0): 1/1 통과. 기록 `EL-9-12 원격 종료 뒤 프레임 경계 대조 {"peer":1321,"host":1320,"remote2":261}`.
- elecpj lint 통과.

## 남은 것

EL-9-13(메타 UDP 상속 복구 수명·반납) → EL-9-14·15(MOD 켬 재접속, C++ MOD 켬 수집 필요) → EL-9-16(`UberReconnect.inc` 행 판정).
