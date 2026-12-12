# 세 Client 최초 지형 캐시와 프레임 관측 (E2033, 2026-12-12)

세 실제 TCP Client의 초기 전투를 Node26·22에서 각각 다시 실행했다. 시험에서 실제 `RawTerrainStamp.frameAt` 호출을 감싸 첫 99개 캐시가 없는 Client의 CRT·게임 난수 상태를 읽고 원래 함수를 호출한 뒤, 캐시가 실제로 생성된 Client의 값과 상태만 관찰했다. 인수·난수·프레임·성공 신호를 쓰지 않았다. 두 관측의 전체 50바이트 풀과 생성 전후 원자료는 [Node26](../elecpj/tests/fixtures/three-terrain-e2033-node26.json.gz)과 [Node22](../elecpj/tests/fixtures/three-terrain-e2033-node22.json.gz)에 보존한다. 서로 다른 무작위 맵이므로 실행 사이를 직접 비교하지 않는다.

각 Client의 생성 직전 CRT 상태에서 실제 `CrtRandom` 99회를 재생하고 직전 mod 4 조정을 적용한 결과는 생성 직후 캐시와 CRT 상태에 여섯 건 모두 일치했다. 최초 생성 뒤 안정 관측까지 같은 Client의 캐시 값은 유지됐다. 생성 직전 상태는 Node26에서 `1498445869, 1498445869, 4049493282`, Node22에서 `1109451400, 3660498813, 3660498813`이었다. 초기 장면 생성 직후의 CRT 상태와는 달랐던 경우가 있어 그 사이 소비나 재시드를 생략하지 않는다.

| 독립 관측 | Client 쌍 | 99캐시 중 다른 값 | 같은 예측 SID의 다른 프레임 DWORD |
| --- | --- | ---: | ---: |
| Node26 | 1–2 / 1–3 / 2–3 | 0 / 99 / 99 | 200 / 4,287 / 4,282 |
| Node22 | 1–2 / 1–3 / 2–3 | 99 / 99 / 0 | 3,731 / 3,734 / 85 |

각 쌍은 예측 SID 집합과 TYPE·좌표 비트가 같았으며 프레임이 다른 타입은 지면 97, fringe 102, edgeFarm 121이었다. 캐시가 다른 쌍에서 큰 프레임 차이가 함께 관측됐지만, 캐시가 같은 쌍에도 차이가 남고 첫 `frameAt` 좌표와 게임 난수 상태도 서로 다를 수 있다. 이 관측만으로 각 프레임 차이의 원인을 전부 캐시에 돌리거나 무해하다고 판정하지 않는다. 생성 직전 CRT 상태를 같은 입력으로 실제 C++ `RawTerrainStamp`에 넣는 대조와 전체 지형 생성 순서·시계의 영향은 남는다.

실제 세 Client 초기 전투는 계측 모드 Node26·22 각 1/1, 계측 없는 Node26 1/1, 보존 자료와 기존 시계·C++ 종속 순회 집중 검사는 각 4/4, Electron lint 통과다. 게임 창은 열지 않았다. 전체 풀 SHA-256을 재검사하며 게임 난수를 추가 소비하지 않는다. 재생은 `NETSTORM_THREE_INITIAL_TRACE_TERRAIN=1`, `NETSTORM_THREE_INITIAL_CAPTURE`에 저장소 루트 `extracted`의 새 파일을 지정한 뒤 `node --test --test-name-pattern='^세 Client 초기 전투:' elecpj/tests/lan-battle-reconnect.test.mjs`로 실행한다.
