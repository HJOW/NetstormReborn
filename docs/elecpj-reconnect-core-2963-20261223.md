# E2963 재접속 시점 객체 풀·난수 대조 (EL-9-11, 2026-12-23)

## 결론

EL-9-11(host·peer `reconnected`의 전체 객체 50BYTE·비영 전투 seed·게임 난수 소비·거주 구역·연결 필드)을 **차이0으로 완료**했다. 새 비교 장치를 만든 것이 아니라, E2947부터 기본 재생인 `elecpj/tests/cpp-runtime-crt-start.test.mjs`의 e2937 재생이 이미 이 범주를 모두 비교하고 있음을 확인하고, 판정 근거를 명시 단언으로 남겼다. E2947 문서 34행의 "50BYTE 전체 객체 비교는 관측 범주에 없다"는 판단은 틀렸다(아래 근거).

## 근거

- **전체 Session 덤프 비교가 객체 풀 원문 전체를 본다.** `cpppj/src/client/SessionStateDump.cpp`와 `webpj/www/core/session-state-dump.js`의 `pool` 행은 32,768×50BYTE 풀 원문 전체(free 슬롯 잔여 포함)의 해시와 free 수·첫 free·예측 커서를 쓴다. 살아 있는 슬롯과 예약 0~4번은 `object`·`slot` 행에 원문과 해석 필드(거주 구역 등 자산 TYPE의 필드 포함)로 따로 쓴다. `random` 행은 게임 난수와 CRT 난수 상태다.
- **비교에서 빼는 행이 없다.** 재생 시험은 `compareSessionDumps(expected, actual)`를 `ignoreSpOwnerZero` 없이 호출하고 `{ differences: [], ignored: [] }`를 단언한다(`webpj/tools/session-dump-compare.mjs`: 모든 행·순서 비교).
- **연결 필드·거주 구역·전역**은 같은 시점의 State·연결 Registry(`compareCppRuntimeJoinedObservations`), 장기 전역·GameAux 원시/배열/송신 물리·별도 소유자 비교가 이미 차이0으로 단언한다(E2947).

## 이번에 더한 단언

`reconnected` 관측마다 기대·실제의 `pool`·`random` 행을 모아, 재접속 재생 끝에서 세 역할(host·peer·remote2)의 풀 크기·폭(32768·50)·풀 해시 일치·난수 상태 일치와 비영 난수를 단언하고 한 줄로 기록한다.

| 역할 | 풀 해시 | 게임 난수 | CRT 난수 |
| --- | --- | --- | --- |
| host | `4e5f9ee3cd3feece` | 1371218334 | 460779337 |
| peer | `3204a882e021b32b` | 946891447 | 2458785965 |
| remote2 | `88e512508cef807c` | 3642905517 | 603913257 |

## 검증

- `node --test --test-name-pattern e2937 tests/cpp-runtime-crt-start.test.mjs`(Node 26.13.0): 1/1 통과(약 98초).
- 변형 확인: peer `reconnected` 직전에 풀 원문의 마지막 free 슬롯 한 바이트를 뒤집으면 `peer reconnected 전체 Session`이 `pool` 행 차이로 실패한다(되돌린 뒤 통과). 고정 자료 쪽 해시를 바꾸는 변형은 재생 입력 해시 검사(`cpp-lan-replay-input.mjs`)가 먼저 막는다.
- elecpj lint 통과.

## 남은 것

EL-9-12(재접속 장면 호출 순서·예측 지형) → 13~15 → EL-9-16(`UberReconnect.inc` 행 판정).
