# E2945 — 재접속 재생의 첫 송신 차이 판정 (EL-9-81, 2026-12-23)

## 판정: 초기화하지 않은 할당 메모리

E2937 이 기록한 호스트 1688프레임 송신(1,357바이트 중 9바이트)은 Fort 의 `State` 섹션 28바이트였다.

| 섹션 안 위치 | C++ | JS(할당 입력 없음) |
| --- | --- | --- |
| 0~3 | `2a 64 2f 74` | `02 00 00 00` |
| 10~11 | `6c 32` | `00 00` |
| 18, 20, 26 | `6e`, `74`, `61` | `00` |

- 다른 위치는 모두 `initializePlayerTemplateStateBytes` 가 쓰지 않는 바이트다(0번 바이트는 하위 3비트만 정하며 그 값은 같다).
- C++ 값은 `host.fort` 파일의 같은 섹션과 같다. 이전 재생들(e2918·e2924 등)은 호스트가 기존 Fort 로 시작해 새 State 를 할당하지 않았다.
- 따라서 필드 이식 차이가 아니다. 제품 소스는 바꾸지 않았다.

## 조치: 같은 실행의 할당 입력 보존

수집 실행본 `extracted/lan-deck-build` 는 State 할당 기록(`LAN_SCENE_RECORD_STATE_ALLOCATION`)이 켜져 있었고, 수집 폴더 `extracted/rc1-runtime` 에 원문이 남아 있었다. E2937 포장에서 `--state-allocation` 만 빠져 있었다.

- 같은 원문을 `--state-allocation` 을 더해 다시 포장했다. 기존 151파일은 `manifest.json` 말고 모두 바이트가 같고, `host`·`peer`·`remote` 의 `state-allocation.tsv.gz` 3개가 늘었다. 결과 파일에서 입력을 만들어 넣지 않았다.
- `remote2` 는 복구 저장의 State 를 읽어 새 할당이 없어 원문이 없다. 포장 도구는 이 역할의 부재만 `manifest.stateAllocationAbsent` 에 선언하고, 로더도 재접속 자료의 `remote2` 에만 허용한다.

## 결과

- e2937 재생이 원격 끊김 프레임(729)까지 통과했다(약 56초). `NETSTORM_REPLAY_RECONNECT` 조건을 없애고 기본 재생 목록에 넣었다.
- State 할당 표·재생 입력·조작 입력 시험 13/13, elecpj lint 통과.
- 남은 것: 그 프레임에서 원격 앱을 반납하고 `remote2` 를 올려 `reconnected` 까지 잇는 일(EL-9-85).
