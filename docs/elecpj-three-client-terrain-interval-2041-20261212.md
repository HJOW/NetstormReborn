# 세 Client 지형 생성 사이의 난수 호출 (E2041, 2026-12-12)

E2039에서 같은 캐시를 가진 Client의 한 전투 섬에서 난수 상태가 한 단계 달라진 경계를 실제 TCP 세 Client 시험 두 회에서 다시 관측했다. `GameRandom.next`와 `setState`의 원래 동작을 유지하며 각 지형 생성이 끝난 뒤 다음 생성의 첫 난수 호출 전까지 호출 종류·상태·호출자 이름을 객체별로 기록했다. 각 구간은 앞 128건을 보존하고 초과 건수도 기록한다. 관측은 시간과 초 단위 시드 경계에 영향을 줄 수 있으며 실제 창을 열지는 않았다.

| 실행 | 같은 캐시 Client 2·3의 마지막 세 섬 | 섬별 프레임 차이 | 두 Client의 덱 호출 경계 |
| --- | --- | --- | --- |
| Node26 | 61 / 62 / 63 | 0 / 42 / 0 | Client 2는 61→62, Client 3은 62→63 |
| Node22 | 62 / 63 / 64 | 0 / 48 / 0 | Client 2는 62→63, Client 3은 63→64 |

첫 섬의 두 생성 종료 상태는 같았다. 중간 섬 전에 Client 2는 `RawDeckDraw.open → openRestoredDeck → loadFortDeck → readSessionFortDeck` 경로에서 `next(10000)`을 한 번 호출하고 Client 3은 호출하지 않았다. 마지막 섬 전에는 Client 3만 같은 경로로 한 번 호출했다. 두 호출의 전후 상태는 각 생성 경계와 실제 LCG 계산에 일치하며 구간 누락은 없다. 그 결과 마지막 섬의 첫 난수 상태는 다시 같았다. 이 관측에서 해당 한 번의 호출 위치가 프레임 차이를 설명하지만 다른 맵·시드까지 일반화하거나 C++ 전체 장면과 같다고 판정하지 않는다.

앞선 중앙섬 등 일부 긴 구간에는 128건 상한을 초과한 기록이 있으므로 그 전체 호출을 복원했다고 주장하지 않는다. 호출자가 소유한 실제 Fort와 덱의 본문·원본 C++ 전체 호출 순서가 동일한지는 후속 대조가 필요하다. 두 전체 관측은 [Node26](../elecpj/tests/fixtures/three-terrain-interval-e2041-node26.json.gz), [Node22](../elecpj/tests/fixtures/three-terrain-interval-e2041-node22.json.gz)에 보존했다. `three-terrain-interval-trace.test.mjs`는 좌표·프레임과 두 완전한 경계의 호출·상태·반환값을 확인한다.

실제 TCP 세 Client 계측 시험 Node26·Node22 각 1/1, 계측 없는 기본 시험 Node26 1/1, 연관 집중 검사 각 2/2, Electron lint 통과. 환경 변수 `NETSTORM_THREE_INITIAL_TRACE_TERRAIN=1`, `NETSTORM_THREE_BATTLE_TERRAIN_TRACE=1`, `NETSTORM_THREE_INITIAL_CAPTURE`에 새 `extracted` 파일을 지정해 기존 세 Client 초기 전투 시험을 실행한다.
