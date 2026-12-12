# 실제 지형 생성 사이의 전체 난수 구간 (E2075)

E2041은 같은 캐시의 Client 2·3에서 자기 Fort 덱을 여는 시점 차이가 한 섬의 프레임 차이를 설명함을 확인했다. 다만 앞선 긴 구간은 처음 128건만 기록되어 전체 호출을 비교할 수 없었다. 이번에는 같은 실제 세 Native Client TCP 전투 계측의 구간별 보존 상한을 8,192건으로 올렸다. Node26·22에서 각각 다시 관측한 모든 구간은 상한 이하였고 누락 0건이다. 실행 시각과 초 단위 시드 경계에 계측이 영향을 줄 수 있다. 게임 창은 열지 않았다.

Node26 관측에서 같은 99개 프레임 캐시를 가진 Client 2·3은 중앙섬 전 3,941건과 첫 참가자 섬 전 1,280건의 난수 호출 기록 전체가 각각 같았다. 긴 첫 구간의 호출은 `#randomFrame` 1, `ScrambledSpStore.set` 1,600, `RawDeckDraw.open` 1, `nextRandom` 1,536, `saveFortMoney` 2와 `next` 801건이다. 그 뒤 Client 2는 자기 덱 열기 `next(10000)`을 한 번 호출한 후 두 번째 참가자 섬을 생성했고, Client 3은 이 구간에 호출하지 않았다. 첫 난수 상태는 각각 2694147707·1646557736이었고 같은 좌표 순서에서 프레임 52개가 달랐다. 다음 참가자 섬 전에는 Client 3만 덱을 열어 양쪽 첫 상태가 2867836372로 다시 같아졌고 프레임 차이는 0개였다. 중앙섬과 첫 참가자 섬의 차이도 0개였다.

Node22 관측은 Client 2·3의 캐시 자체가 달라 프레임 차이를 동일 캐시 사례로 해석하지 않았다. 그 실행에서도 각 구간의 누락은 없었고 두 Client의 자기 덱 호출 경계는 각각 두 번째·세 번째 참가자 섬 전으로 관측됐다. 이는 E2041의 원인 설명을 다른 실행과 전체 긴 구간으로 보강한 것이며, 모든 맵이나 같은 조건의 C++ 전체 LAN 장면이 같다는 증거는 아니다. E2042는 덱 열기 한 호출의 C++ 난수 본문만 별도로 대조했다.

- 계측 세 Client Node26·22 각 1/1, 계측 없는 기본 Node26 1/1, 관련 검사 Node26·22 각 4/4, Electron lint 통과. 관련 영역의 전체 호출은 [Node26](../elecpj/tests/fixtures/three-terrain-complete-interval-e2075-node26.json.gz)·[Node22](../elecpj/tests/fixtures/three-terrain-complete-interval-e2075-node22.json.gz), [검사](../elecpj/tests/three-terrain-complete-interval.test.mjs)에 보존했다. 전체 원시 관측은 `extracted/e2075-interval-full26.json.gz`·`extracted/e2075-interval-full22.json.gz`다.
- 재생은 `NETSTORM_THREE_INITIAL_TRACE_TERRAIN=1`, `NETSTORM_THREE_BATTLE_TERRAIN_TRACE=1`, `NETSTORM_THREE_INITIAL_CAPTURE=<extracted 안 새 파일>`을 지정하고 `lan-battle-reconnect.test.mjs`의 세 Client 초기 전투를 실행한다.

같은 조건의 C++ 전체 전투에서 이 호출·섬 생성 순서를 확인하는 작업, 다른 시드와 클라이언트별 나머지 풀 차이 판정은 후속이다. 8,192건을 초과하는 다른 구간은 여전히 초과 수를 기록한다.
