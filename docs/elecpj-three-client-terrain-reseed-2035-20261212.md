# 세 Client 최초 지형 캐시 직전의 실제 재시드 (E2035, 2026-12-12)

E2033의 역산 가설을 실제 호출로 검증했다. Node26·22에서 서로 다른 세 Client 전투를 각각 다시 실행하며, 시험 관측 모드에서 각 실제 `CrtRandom.setState`, `GameRandom.setState/next`를 감싸 원래 함수를 호출하고 반환값을 그대로 유지했다. 첫 지형 캐시 생성 직전에 해당 Client의 마지막 상태 설정·호출 기록을 보존했다. 함수 이름만 저장하고 로컬 파일 경로는 기록하지 않는다. 전체 풀과 원자료는 [Node26](../elecpj/tests/fixtures/three-terrain-reseed-e2035-node26.json.gz), [Node22](../elecpj/tests/fixtures/three-terrain-reseed-e2035-node22.json.gz)에 있다.

여섯 Client 모두 마지막 CRT 설정은 `createNewFortData` → `prepareRandom` → `GameRandomSeed.reseed` 경로였다. 설정한 값은 호출 시 실제 벽시계 초와 일치했다. 그 후 최초 지형 캐시 전까지 게임 난수 호출은 각 두 번이었고, 첫 번째는 Fort 데이터 작성의 제한 65536, 두 번째는 `saveFortMoney`의 제한 1010이었다. 실제 시드의 CRT 103회와 게임 난수 두 호출을 재생하면 관측된 캐시 직전 CRT·게임 난수 상태에 도달하고, 이어 CRT 99회로 저장된 캐시와 종료 상태가 일치한다. `cpppj/client/NativeFortSnapshot.cpp`에도 같은 Fort 준비 재시드·게임 난수 경계가 있으나, 이 단계는 실제 C++ Fort 전체 장면을 실행한 비교가 아니다.

| 독립 실행 | Client별 실제 시드 초 | 쌍 1–2 / 1–3 / 2–3의 캐시 차이 | 같은 예측 SID의 프레임 차이 |
| --- | --- | --- | --- |
| Node26 | 1797038491 / 1797038492 / 1797038492 | 99 / 99 / 0 | 3,628 / 3,648 / 1,312 |
| Node22 | 1797038508 / 1797038508 / 1797038509 | 0 / 99 / 99 | 177 / 4,131 / 4,132 |

여섯 관측에서 같은 초의 마지막 재시드가 같은 99캐시로, 다른 초가 서로 다른 캐시로 이어졌다. 이는 이 실행의 최초 캐시 차이 경로를 직접 설명하지만, 같은 캐시에서도 프레임이 달랐으므로 모든 프레임 차이나 장기 게임 영향을 설명하지 않는다. 시계와 계측은 실제 순차 처리 및 시간 경계에 영향을 받을 수 있으며 모든 실행에서 같은 결과라고 단정하지 않는다. 같은 실제 입력의 C++ 재시드·난수 대조와 전체 지형 생성 순서는 별도다.

실제 세 Client 관측은 Node26·22 각 1/1, 계측 없는 기본 시험 Node26 1/1, 보존 자료·기존 지형/시계 집중은 각 Node 버전 4/4, Electron lint 통과다. 게임 창은 열지 않았다. 기록할 때는 `NETSTORM_THREE_INITIAL_TRACE_TERRAIN=1`과 `NETSTORM_THREE_INITIAL_CAPTURE`에 저장소 루트 `extracted`의 새 파일을 지정하고 `node --test --test-name-pattern='^세 Client 초기 전투:' elecpj/tests/lan-battle-reconnect.test.mjs`를 실행한다.
